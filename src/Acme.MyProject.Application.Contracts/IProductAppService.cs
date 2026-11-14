using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IProductAppService:IApplicationService
    {
        Task<PagedResultDto<ProductDto>> GetListAsync(GetProductListDto input);
        Task<List<ProductDto>> GetListAsync();
        Task<ProductDto> GetAsync(int id);
        Task<ProductDto> CreateAsync(CreateEditProductDto input);
        Task UpdateAsync(int id, CreateEditProductDto input);
        Task DeleteAsync(int id);
        Task AddImagesAsync(int productId, List<(byte[] Bytes, string? ContentType)> images);
        Task DeleteImageAsync(int imageId);
    }
}
