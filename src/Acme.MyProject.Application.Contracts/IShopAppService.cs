using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IShopAppService:IApplicationService
    {
        Task<PagedResultDto<ProductDto>> GetListAsync(GetProductListDto input);
        Task<ProductDto> GetAsync(int id);
        Task <int> AddCart(int id, int quantity);
        Task <int>AddOfferToCart(int offerId, int quantity);
        Task<ProductDetailsDto> GetDetailsAsync(int id);
        Task <int> SetCartQuantityAsync(int productid,int quantity);
        Task RateAsync(int questionId, int rating);
        Task AddFeedbackAsync(int productId, string text);
    }
}
