using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class SupplierAppService : ApplicationService, ISupplierAppService
    {
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;
        private readonly IdentityUserManager _userManager;
        private readonly IdentityRoleManager _roleManager;
        private readonly FinanceRecorder _financeRecorder;

        public SupplierAppService(
            IRepository<Supplier, int> supplierRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository,
            IdentityUserManager userManager,
            IdentityRoleManager roleManager,
            FinanceRecorder financeRecorder)
        {
            _supplierRepository = supplierRepository;
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
            _userManager = userManager;
            _roleManager = roleManager;
            _financeRecorder = financeRecorder; 
        }

        public async Task<List<SupplierDto>> GetListAsync()
        {
            var query = await _supplierRepository.GetQueryableAsync();
            var suppliers = await query
                .OrderBy(s => s.User.UserName)
                .Select(s => new SupplierDto
                {
                    Id = s.Id,
                    UserId = s.UserId,
                    UserName = s.User.UserName,
                    Name = s.User.Name,
                    Email = s.User.Email,
                    Phone = s.User.PhoneNumber,
                    IsActive = s.IsActive
                })
                .ToListAsync();

            // debt = everything we bought minus everything we paid
            var purchases = await _purchaseRepository.GetQueryableAsync();
            var bought = await purchases
                .GroupBy(p => p.SupplierId)
                .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Total) })
                .ToListAsync();
            var payments = await _paymentRepository.GetQueryableAsync();
            var paid = await payments
                .GroupBy(p => p.SupplierId)
                .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Amount) })
                .ToListAsync();

            foreach (var s in suppliers)
            {
                s.Debt = (bought.FirstOrDefault(b => b.Id == s.Id)?.Sum ?? 0)
                       - (paid.FirstOrDefault(p => p.Id == s.Id)?.Sum ?? 0);
            }
            return suppliers;
        }

        public async Task CreateAsync(CreateSupplierDto input)
        {
            var userName = input.UserName?.Trim();
            var email = input.Email?.Trim();
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(email))
            {
                throw new UserFriendlyException("Username and email are required");
            }
            if (string.IsNullOrEmpty(input.Password))
            {
                throw new UserFriendlyException("Password is required");
            }

            await EnsureRoleAsync();

            var user = new IdentityUser(GuidGenerator.Create(), userName, email, CurrentTenant.Id)
            {
                Name = input.Name?.Trim()
            };
            (await _userManager.CreateAsync(user, input.Password)).CheckErrors();
            if (!string.IsNullOrWhiteSpace(input.Phone))
            {
                (await _userManager.SetPhoneNumberAsync(user, input.Phone.Trim())).CheckErrors();
            }
            (await _userManager.AddToRoleAsync(user, AppRoles.Supplier)).CheckErrors();

            await _supplierRepository.InsertAsync(new Supplier { UserId = user.Id }, autoSave: true);
        }

        public async Task UpdateAsync(int id, UpdateSupplierDto input)
        {
            var query = await _supplierRepository.GetQueryableAsync();
            var supplier = await query.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
            if (supplier == null)
            {
                throw new EntityNotFoundException(typeof(Supplier), id);
            }

            supplier.User.Name = input.Name?.Trim();
            (await _userManager.SetPhoneNumberAsync(supplier.User, Clean(input.Phone))).CheckErrors();
            supplier.IsActive = input.IsActive;
            await _supplierRepository.UpdateAsync(supplier, autoSave: true);
        }

        public async Task PayDebtAsync(int id, int amount, string? note)
        {
            note = Clean(note);
            if (amount <= 0)
            {
                throw new UserFriendlyException("Amount must be greater than zero");
            }
            if (note != null && note.Length > FinanceConsts.MaxNoteLength)
            {
                throw new UserFriendlyException($"The note must be at most {FinanceConsts.MaxNoteLength} characters");
            }
            if (!await _supplierRepository.AnyAsync(s => s.Id == id))
            {
                throw new EntityNotFoundException(typeof(Supplier), id);
            }

            var debt = await GetDebtAsync(id);
            if (amount > debt)
            {
                throw new UserFriendlyException($"The debt is only {debt}");
            }

            var payment = await _paymentRepository.InsertAsync(new SupplierPayment
            {
                SupplierId = id,
                Type = SupplierPaymentType.DebtPayment,
                Amount = amount,
                Date = DateTime.Now,
                RecordedByUserId = CurrentUser.Id,
                Note = note
            }, autoSave: true);
            await _financeRecorder.RecordOutAsync(FinanceCategory.SupplierPayment, amount,
    $"Debt payment, supplier #{id}", payment.Id);
        }

        public async Task<List<SupplierPaymentDto>> GetPaymentsAsync(int id)
        {
            var query = await _paymentRepository.GetQueryableAsync();
            return await query
                .Where(p => p.SupplierId == id)
                .OrderByDescending(p => p.Date).ThenByDescending(p => p.Id)
                .Take(50)
                .Select(p => new SupplierPaymentDto
                {
                    Date = p.Date,
                    Type = p.Type,
                    Amount = p.Amount,
                    PurchaseId = p.PurchaseId,
                    Note = p.Note
                })
                .ToListAsync();
        }

        private async Task<int> GetDebtAsync(int supplierId)
        {
            var purchases = await _purchaseRepository.GetQueryableAsync();
            var bought = await purchases.Where(p => p.SupplierId == supplierId).SumAsync(p => p.Total);
            var payments = await _paymentRepository.GetQueryableAsync();
            var paid = await payments.Where(p => p.SupplierId == supplierId).SumAsync(p => p.Amount);
            return bought - paid;
        }

        private async Task EnsureRoleAsync()
        {
            if (await _roleManager.FindByNameAsync(AppRoles.Supplier) != null)
            {
                return;
            }
            var role = new IdentityRole(GuidGenerator.Create(), AppRoles.Supplier, CurrentTenant.Id);
            (await _roleManager.CreateAsync(role)).CheckErrors();
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}