using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class CarrierAppService : ApplicationService, ICarrierAppService
    {
        private readonly IRepository<Carrier, int> _carrierRepository;
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<ReturnRequest, int> _returnRepository;

        public CarrierAppService(
            IRepository<Carrier, int> carrierRepository,
            IRepository<Order, int> orderRepository,
            IRepository<ReturnRequest, int> returnRepository)
        {
            _carrierRepository = carrierRepository;
            _orderRepository = orderRepository;
            _returnRepository = returnRepository;
        }

        public async Task<List<CarrierDto>> GetListAsync()
        {
            var queryable = await _carrierRepository.GetQueryableAsync();
            return await queryable
                .OrderBy(c => c.Name)
                .Select(c => new CarrierDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Phone = c.Phone,
                    Address = c.Address,
                    IsActive = c.IsActive
                })
                .ToListAsync();
        }

        public async Task CreateAsync(CreateEditCarrierDto input)
        {
            Normalize(input);
            await EnsureNameFreeAsync(input.Name, null);
            await _carrierRepository.InsertAsync(new Carrier
            {
                Name = input.Name,
                Phone = input.Phone,
                Address = input.Address,
                IsActive = input.IsActive
            }, autoSave: true);
        }

        public async Task UpdateAsync(int id, CreateEditCarrierDto input)
        {
            Normalize(input);
            var carrier = await _carrierRepository.FindAsync(id);
            if (carrier == null)
            {
                throw new EntityNotFoundException(typeof(Carrier), id);
            }
            await EnsureNameFreeAsync(input.Name, id);
            carrier.Name = input.Name;
            carrier.Phone = input.Phone;
            carrier.Address = input.Address;
            carrier.IsActive = input.IsActive;
            await _carrierRepository.UpdateAsync(carrier, autoSave: true);
        }

        public async Task DeleteAsync(int id)
        {
            var carrier = await _carrierRepository.FindAsync(id);
            if (carrier == null)
            {
                throw new EntityNotFoundException(typeof(Carrier), id);
            }
            if (await _orderRepository.AnyAsync(o => o.CarrierId == id)
                || await _returnRepository.AnyAsync(r => r.CarrierId == id))
            {
                throw new UserFriendlyException("This carrier is used by orders or returns. Deactivate it instead.");
            }
            await _carrierRepository.DeleteAsync(carrier, autoSave: true);
        }

        private static void Normalize(CreateEditCarrierDto input)
        {
            input.Name = input.Name?.Trim();
            input.Phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();
            input.Address = string.IsNullOrWhiteSpace(input.Address) ? null : input.Address.Trim();

            if (string.IsNullOrWhiteSpace(input.Name))
            {
                throw new UserFriendlyException("Name cannot be empty");
            }
            if (input.Name.Length > CarrierConsts.MaxNameLength)
            {
                throw new UserFriendlyException($"Name must be at most {CarrierConsts.MaxNameLength} characters");
            }
            if (input.Phone != null && input.Phone.Length > CarrierConsts.MaxPhoneLength)
            {
                throw new UserFriendlyException($"Phone must be at most {CarrierConsts.MaxPhoneLength} characters");
            }
            if (input.Address != null && input.Address.Length > CarrierConsts.MaxAddressLength)
            {
                throw new UserFriendlyException($"Address must be at most {CarrierConsts.MaxAddressLength} characters");
            }
        }

        private async Task EnsureNameFreeAsync(string name, int? exceptId)
        {
            if (await _carrierRepository.AnyAsync(c => c.Name == name && c.Id != exceptId))
            {
                throw new UserFriendlyException("A carrier with this name already exists");
            }
        }
    }
}