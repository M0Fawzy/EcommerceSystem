using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ICategoryAppService:IApplicationService
    {
        Task<PagedResultDto<CategoryDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<CategoryDto> GetAsync(int id);
        Task<CategoryDto> CreateAsync(CreateEditCategoryDto input);
        Task UpdateAsync(int id, CreateEditCategoryDto input);
        Task DeleteAsync(int id);
    }
}
