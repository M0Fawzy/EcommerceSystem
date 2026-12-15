using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class StatementsModel : PageModel
    {
        private readonly IStatementAppService _statementAppService;
        private readonly IPurchaseAppService _purchaseAppService;

        public StatementsModel(IStatementAppService statementAppService, IPurchaseAppService purchaseAppService)
        {
            _statementAppService = statementAppService;
            _purchaseAppService = purchaseAppService;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnGetPartiesAsync(StatementPartyType type)
        {
            var parties = await _statementAppService.GetPartiesAsync(type);
            return new JsonResult(parties.Select(p => new { id = p.Id, name = p.Name }));
        }

        public async Task<IActionResult> OnGetDataAsync(StatementPartyType type, string partyId, DateTime? from, DateTime? to)
        {
            try
            {
                var s = await _statementAppService.GetStatementAsync(type, partyId, from, to);
                return new JsonResult(new
                {
                    showBalance = s.ShowBalance,
                    opening = s.Opening,
                    closing = s.Closing,
                    rows = s.Rows.Select(r => new
                    {
                        date = r.Date.ToString("g"),
                        type = r.Type,
                        reference = r.Reference,
                        purchaseId = r.PurchaseId,
                        description = r.Description,
                        quantity = r.Quantity,
                        unitPrice = r.UnitPrice,
                        vat = r.Vat,
                        amount = r.Amount,
                        balance = r.Balance
                    })
                });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        // the shared receipt modal calls this handler
        public async Task<IActionResult> OnGetReceiptAsync(int id)
        {
            var r = await _purchaseAppService.GetAsync(id);
            return new JsonResult(new
            {
                id = r.Id,
                date = r.Date.ToString("g"),
                supplier = r.SupplierName,
                warehouse = r.WarehouseName,
                subtotal = r.Subtotal,
                vat = r.VatAmount,
                total = r.Total,
                downPayment = r.DownPaymentAmount + " (" + r.DownPaymentPercent + "%)",
                lines = r.Lines.Select(l => new
                {
                    product = l.ProductName,
                    quantity = l.Quantity,
                    unitCost = l.UnitCost,
                    vat = l.Vat,
                    total = l.LineTotal
                })
            });
        }
    }
}