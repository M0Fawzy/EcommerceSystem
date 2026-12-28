using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class SupplierAppService : ApplicationService, ISupplierAppService
    {
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;


        public SupplierAppService(
            IRepository<Supplier, int> supplierRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository,
            FinanceRecorder financeRecorder,
            JournalPoster journalPoster)
        {
            _supplierRepository = supplierRepository;
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }

        public async Task<List<SupplierDto>> GetListAsync()
        {
            var query = await _supplierRepository.GetQueryableAsync();
            var suppliers = await query
                .OrderBy(s => s.Name)
                .Select(s => new SupplierDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Phone = s.Phone,
                    Address = s.Address,
                    IsActive = s.IsActive
                })
                .ToListAsync();

            // debt = everything we bought minus everything we paid
            var purchases = await _purchaseRepository.GetQueryableAsync();
            var bought = await purchases.GroupBy(p => p.SupplierId)
                .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Total) }).ToListAsync();
            var payments = await _paymentRepository.GetQueryableAsync();
            var paid = await payments.GroupBy(p => p.SupplierId)
                .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();

            foreach (var s in suppliers)
            {
                s.Debt = (bought.FirstOrDefault(b => b.Id == s.Id)?.Sum ?? 0)
                       - (paid.FirstOrDefault(p => p.Id == s.Id)?.Sum ?? 0);
            }
            return suppliers;
        }

        public async Task CreateAsync(CreateEditSupplierDto input)
        {
            Normalize(input);
            await EnsureNameFreeAsync(input.Name!, null);
            await _supplierRepository.InsertAsync(new Supplier
            {
                Name = input.Name!,
                Phone = input.Phone,
                Address = input.Address,
                IsActive = input.IsActive
            }, autoSave: true);
        }

        public async Task UpdateAsync(int id, CreateEditSupplierDto input)
        {
            Normalize(input);
            var supplier = await _supplierRepository.FindAsync(id);
            if (supplier == null)
            {
                throw new EntityNotFoundException(typeof(Supplier), id);
            }
            await EnsureNameFreeAsync(input.Name!, id);
            supplier.Name = input.Name!;
            supplier.Phone = input.Phone;
            supplier.Address = input.Address;
            supplier.IsActive = input.IsActive;
            await _supplierRepository.UpdateAsync(supplier, autoSave: true);
        }

        public async Task DeleteAsync(int id)
        {
            var supplier = await _supplierRepository.FindAsync(id);
            if (supplier == null)
            {
                throw new EntityNotFoundException(typeof(Supplier), id);
            }
            if (await _purchaseRepository.AnyAsync(p => p.SupplierId == id)
                || await _paymentRepository.AnyAsync(p => p.SupplierId == id))
            {
                throw new UserFriendlyException("This supplier has purchases or payments. Deactivate it instead.");
            }
            await _supplierRepository.DeleteAsync(supplier, autoSave: true);
        }

        public async Task PayDebtAsync(int id, int amount, string? note)
        {
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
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

            await _journalPoster.PostSupplierPaymentAsync(payment);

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
            var bought = await purchases.Where(p => p.SupplierId == supplierId).SumAsync(p => (int?)p.Total) ?? 0;
            var payments = await _paymentRepository.GetQueryableAsync();
            var paid = await payments.Where(p => p.SupplierId == supplierId).SumAsync(p => (int?)p.Amount) ?? 0;
            return bought - paid;
        }

        private static void Normalize(CreateEditSupplierDto input)
        {
            input.Name = input.Name?.Trim();
            input.Phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();
            input.Address = string.IsNullOrWhiteSpace(input.Address) ? null : input.Address.Trim();

            if (string.IsNullOrWhiteSpace(input.Name))
            {
                throw new UserFriendlyException("Name cannot be empty");
            }
            if (input.Name.Length > SupplierConsts.MaxNameLength)
            {
                throw new UserFriendlyException($"Name must be at most {SupplierConsts.MaxNameLength} characters");
            }
            if (input.Phone != null && input.Phone.Length > SupplierConsts.MaxPhoneLength)
            {
                throw new UserFriendlyException($"Phone must be at most {SupplierConsts.MaxPhoneLength} characters");
            }
            if (input.Address != null && input.Address.Length > SupplierConsts.MaxAddressLength)
            {
                throw new UserFriendlyException($"Address must be at most {SupplierConsts.MaxAddressLength} characters");
            }
        }

        private async Task EnsureNameFreeAsync(string name, int? exceptId)
        {
            if (await _supplierRepository.AnyAsync(s => s.Name == name && s.Id != exceptId))
            {
                throw new UserFriendlyException("A supplier with this name already exists");
            }
        }
    }
}