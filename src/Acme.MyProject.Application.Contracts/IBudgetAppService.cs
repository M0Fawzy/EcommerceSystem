using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IBudgetAppService : IApplicationService
    {
        Task<BudgetGridDto> GetBudgetAsync(int year);
        Task SaveBudgetAsync(SaveBudgetDto input);
        Task<BudgetGridDto> GetSuggestionAsync(int year, int percent);      // last year's actuals plus a percentage
        Task<BudgetCompareDto> GetComparisonAsync(int year, int fromMonth, int toMonth);
    }
}