using Acme.MyProject.Entities;
using Microsoft.EntityFrameworkCore;
using Polly;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using System.Linq;

namespace Acme.MyProject
{
    public class CategoryAppService : ApplicationService, ICategoryAppService
    {
        private readonly IRepository<Category, int> _categoryRepository;
        public CategoryAppService(
            IRepository<Category, int> categoryRepository
            )
        {
            _categoryRepository = categoryRepository;
        }
        public async Task<CategoryDto> CreateAsync(CreateEditCategoryDto input)
        {
            var category= ObjectMapper.Map<CreateEditCategoryDto,Category>(input);
            await _categoryRepository.InsertAsync(category,autoSave: true);
            var count = await _categoryRepository.GetCountAsync();
            return ObjectMapper.Map<Category,CategoryDto>(category);
        }

        public async Task DeleteAsync(int id)
        {
            await _categoryRepository.DeleteAsync(id);
        }

        public async Task<CategoryDto> GetAsync(int id)
        {
            var queryable =await _categoryRepository.GetQueryableAsync();
            var category=await queryable.Include(p=>p.Parent).FirstOrDefaultAsync(c=>c.Id==id);
            if(category == null)
            {
                throw new EntityNotFoundException(typeof(Category),id);
            }
            return ObjectMapper.Map<Category, CategoryDto>(category);
        }

        public async Task<PagedResultDto<CategoryDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var queryable= await _categoryRepository.GetQueryableAsync();
            var totalCount=await queryable.CountAsync();

            var categories=await queryable.Include(p=>p.Parent).Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            var categoryDtos=ObjectMapper.Map<List<Category>, List<CategoryDto>>(categories);
            return new PagedResultDto<CategoryDto>(totalCount, categoryDtos);
        }

        public async Task UpdateAsync(int id, CreateEditCategoryDto input)
        {
            var queryable=await _categoryRepository.GetQueryableAsync();
            var category=await queryable.Include(p=>p.Parent).FirstOrDefaultAsync(c=>c.Id==id);
            if (category == null) {
                throw new EntityNotFoundException(typeof(Category), id);
            }
            ObjectMapper.Map(input,category);
            await _categoryRepository.UpdateAsync(category,autoSave:true);
            
        }
    }
}
