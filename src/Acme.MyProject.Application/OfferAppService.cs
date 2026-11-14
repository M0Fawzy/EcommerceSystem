using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Polly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.ObjectMapping;

namespace Acme.MyProject
{
    
    public class OfferAppService:ApplicationService,IOfferAppService
    {
        private readonly IRepository<Offer, int> _offerRepository;
        public OfferAppService(
            IRepository<Offer, int> offerRepository
            )
        {
            _offerRepository = offerRepository;
        }
        [Authorize(Roles = "admin")]
        public async Task<OfferDto> CreateAsync(CreateEditOfferDto input)
        {
            var offer = ObjectMapper.Map<CreateEditOfferDto, Offer>(input);
            await _offerRepository.InsertAsync(offer, autoSave: true);
            return ObjectMapper.Map<Offer, OfferDto>(offer);
        }
        [Authorize(Roles = "admin")]
        public async Task DeleteAsync(int id)
        {
            await _offerRepository.DeleteAsync(id);
        }

        public async Task<OfferDto> GetAsync(int id)
        {
            var queryable = await _offerRepository.GetQueryableAsync();
            var offer = await queryable.FirstOrDefaultAsync(c => c.Id == id);
            if (offer == null)
            {
                throw new EntityNotFoundException(typeof(Offer), id);
            }
            return ObjectMapper.Map<Offer, OfferDto>(offer);
        }

        public async Task<List<OfferDto>> GetListAsync()
        {
            var queryable = await _offerRepository.GetQueryableAsync();

            var offers = await queryable.Include(p=>p.OfferProducts).ThenInclude(n=>n.Product).ToListAsync();
            return ObjectMapper.Map<List<Offer>, List<OfferDto>>(offers);
            
        }
        [Authorize(Roles = "admin")]
        public async Task UpdateAsync(int id, CreateEditOfferDto input)
        {
            var queryable = await _offerRepository.GetQueryableAsync();
            var offer = await queryable.FirstOrDefaultAsync(c => c.Id == id);
            if (offer == null)
            {
                throw new EntityNotFoundException(typeof(Offer), id);
            }
            var existingPicture = offer.Picture;
            var existingContentType = offer.PictureContentType;
            ObjectMapper.Map(input, offer);
            if (input.Picture == null)
            {
                offer.Picture = existingPicture;
                offer.PictureContentType = existingContentType;
            }
            await _offerRepository.UpdateAsync(offer, autoSave: true);

        }

    }
}
