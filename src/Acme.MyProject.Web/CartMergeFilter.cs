using Microsoft.AspNetCore.Mvc.Filters;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Acme.MyProject.Web
{
    public class CartMergeFilter : IAsyncPageFilter, ITransientDependency
    {
        private readonly ICartOwner _cartOwner;
        private readonly ICartAppService _cartAppService;

        public CartMergeFilter(ICartOwner cartOwner, ICartAppService cartAppService)
        {
            _cartOwner = cartOwner;
            _cartAppService = cartAppService;
        }

        public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

        public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
        {
            if (_cartOwner.IsAuthenticated && _cartOwner.GetGuestId() != null)
            {
                await _cartAppService.MergeGuestCartAsync();
            }
            await next();
        }
    }
}