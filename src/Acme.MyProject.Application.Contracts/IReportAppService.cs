using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public interface IReportAppService : IApplicationService
    {
        Task<SalesReportDto> GetSalesReportAsync(DateTime from, DateTime to, ReportGroupBy groupBy);
        Task<ForecastDto> GetForecastAsync(ReportGroupBy period, int periods);
    }
}