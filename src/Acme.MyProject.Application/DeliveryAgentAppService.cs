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
    public class DeliveryAgentAppService : ApplicationService, IDeliveryAgentAppService
    {
        private readonly IRepository<DeliveryAgent, int> _agentRepository;
        private readonly IRepository<AgentHandover, int> _handoverRepository;
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IdentityUserManager _userManager;
        private readonly IdentityRoleManager _roleManager;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;

        public DeliveryAgentAppService(
            IRepository<DeliveryAgent, int> agentRepository,
            IRepository<AgentHandover, int> handoverRepository,
            IRepository<Order, int> orderRepository,
            IdentityUserManager userManager,
            IdentityRoleManager roleManager,
            FinanceRecorder financeRecorder,
            JournalPoster journalPoster)
        {
            _agentRepository = agentRepository;
            _handoverRepository = handoverRepository;
            _orderRepository = orderRepository;
            _userManager = userManager;
            _roleManager = roleManager;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }

        public async Task<List<DeliveryAgentDto>> GetListAsync()
        {
            var query = await _agentRepository.GetQueryableAsync();
            var agents = await query
                .OrderBy(a => a.User.UserName)
                .Select(a => new DeliveryAgentDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    UserName = a.User.UserName,
                    Name = a.User.Name,
                    Email = a.User.Email,
                    Phone = a.User.PhoneNumber,
                    Vehicle = a.Vehicle,
                    PlateNumber = a.PlateNumber,
                    IsActive = a.IsActive
                })
                .ToListAsync();

            // balance = cash collected on delivered orders minus handovers
            var orders = await _orderRepository.GetQueryableAsync();
            var collected = await orders
                .Where(o => o.DeliveryAgentId != null && o.CollectedAmount > 0)
                .GroupBy(o => o.DeliveryAgentId)
                .Select(g => new { Id = g.Key, Sum = g.Sum(o => o.CollectedAmount) })
                .ToListAsync();
            var handovers = await _handoverRepository.GetQueryableAsync();
            var handed = await handovers
                .GroupBy(h => h.DeliveryAgentId)
                .Select(g => new { Id = g.Key, Sum = g.Sum(h => h.Amount) })
                .ToListAsync();

            foreach (var a in agents)
            {
                a.CashBalance = (collected.FirstOrDefault(c => c.Id == a.Id)?.Sum ?? 0)
                              - (handed.FirstOrDefault(h => h.Id == a.Id)?.Sum ?? 0);
            }
            return agents;
        }

        public async Task CreateAsync(CreateDeliveryAgentDto input)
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
            CheckLengths(input.Vehicle, input.PlateNumber);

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
            (await _userManager.AddToRoleAsync(user, AppRoles.Delegate)).CheckErrors();

            await _agentRepository.InsertAsync(new DeliveryAgent
            {
                UserId = user.Id,
                Vehicle = Clean(input.Vehicle),
                PlateNumber = Clean(input.PlateNumber)
            }, autoSave: true);
        }

        public async Task UpdateAsync(int id, UpdateDeliveryAgentDto input)
        {
            CheckLengths(input.Vehicle, input.PlateNumber);

            var query = await _agentRepository.GetQueryableAsync();
            var agent = await query.Include(a => a.User).FirstOrDefaultAsync(a => a.Id == id);
            if (agent == null)
            {
                throw new EntityNotFoundException(typeof(DeliveryAgent), id);
            }

            if (agent.IsActive && !input.IsActive)
            {
                var hasOpen = await _orderRepository.AnyAsync(o => o.DeliveryAgentId == id
                    && (o.DeliveryStatus == DeliveryStatus.Assigned || o.DeliveryStatus == DeliveryStatus.OutForDelivery));
                if (hasOpen)
                {
                    throw new UserFriendlyException("This delegate still has open deliveries");
                }
                if (await GetBalanceAsync(id) != 0)
                {
                    throw new UserFriendlyException("This delegate still holds cash. Record the handover first.");
                }
            }

            agent.User.Name = input.Name?.Trim();
            (await _userManager.SetPhoneNumberAsync(agent.User, Clean(input.Phone))).CheckErrors();

            agent.Vehicle = Clean(input.Vehicle);
            agent.PlateNumber = Clean(input.PlateNumber);
            agent.IsActive = input.IsActive;
            await _agentRepository.UpdateAsync(agent, autoSave: true);
        }

        public async Task RecordHandoverAsync(int id, int amount, string? note)
        {
            note = Clean(note);
            if (amount <= 0)
            {
                throw new UserFriendlyException("Amount must be greater than zero");
            }
            if (note != null && note.Length > DeliveryAgentConsts.MaxNoteLength)
            {
                throw new UserFriendlyException($"The note must be at most {DeliveryAgentConsts.MaxNoteLength} characters");
            }
            if (!await _agentRepository.AnyAsync(a => a.Id == id))
            {
                throw new EntityNotFoundException(typeof(DeliveryAgent), id);
            }

            var balance = await GetBalanceAsync(id);
            if (amount > balance)
            {
                throw new UserFriendlyException($"The delegate holds only {balance}");
            }

            var handover = new AgentHandover
            {
                DeliveryAgentId = id,
                Amount = amount,
                Date = DateTime.Now,
                RecordedByUserId = CurrentUser.Id,
                Note = note
            };
            await _handoverRepository.InsertAsync(handover, autoSave: true);
            await _financeRecorder.RecordInAsync(FinanceCategory.CashHandover, amount,
                $"Cash handover, delegate #{id}", handover.Id);
            await _journalPoster.PostHandoverAsync(handover);
        }

        public async Task<List<AgentHandoverDto>> GetHandoversAsync(int id)
        {
            var query = await _handoverRepository.GetQueryableAsync();
            return await query
                .Where(h => h.DeliveryAgentId == id)
                .OrderByDescending(h => h.Date).ThenByDescending(h => h.Id)
                .Take(50)
                .Select(h => new AgentHandoverDto { Date = h.Date, Amount = h.Amount, Note = h.Note })
                .ToListAsync();
        }

        private async Task<int> GetBalanceAsync(int agentId)
        {
            var orders = await _orderRepository.GetQueryableAsync();
            var collected = await orders.Where(o => o.DeliveryAgentId == agentId).SumAsync(o => o.CollectedAmount);
            var handovers = await _handoverRepository.GetQueryableAsync();
            var handed = await handovers.Where(h => h.DeliveryAgentId == agentId).SumAsync(h => h.Amount);
            return collected - handed;
        }

        // the role is created the first time it's needed, in the current tenant (or the host)
        private async Task EnsureRoleAsync()
        {
            if (await _roleManager.FindByNameAsync(AppRoles.Delegate) != null)
            {
                return;
            }
            var role = new IdentityRole(GuidGenerator.Create(), AppRoles.Delegate, CurrentTenant.Id);
            (await _roleManager.CreateAsync(role)).CheckErrors();
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static void CheckLengths(string? vehicle, string? plate)
        {
            if (vehicle != null && vehicle.Trim().Length > DeliveryAgentConsts.MaxVehicleLength)
            {
                throw new UserFriendlyException($"Vehicle must be at most {DeliveryAgentConsts.MaxVehicleLength} characters");
            }
            if (plate != null && plate.Trim().Length > DeliveryAgentConsts.MaxPlateLength)
            {
                throw new UserFriendlyException($"Plate number must be at most {DeliveryAgentConsts.MaxPlateLength} characters");
            }
        }
    }
}