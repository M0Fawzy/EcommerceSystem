using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class GeneralLedgerModel : PageModel
    {
        private readonly ILedgerReportAppService _reports;
        private readonly IStatementAppService _statements;
        public GeneralLedgerModel(ILedgerReportAppService reports, IStatementAppService statements)
        {
            _reports = reports;
            _statements = statements;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnGetPartiesAsync(StatementPartyType type)
        {
            var parties = await _statements.GetPartiesAsync(type);
            return new JsonResult(parties.Select(p => new { id = p.Id, name = p.Name }));
        }

        public async Task<IActionResult> OnGetAccountsAsync()
        {
            var accounts = await _reports.GetAccountsAsync();
            return new JsonResult(accounts.Select(a => new { id = a.Id, name = a.Name }));
        }

        public async Task<IActionResult> OnGetDataAsync(int accountId, DateTime? from, DateTime? to,
            JournalPartyType? partyType, string? partyKey)
        {
            var l = await _reports.GetLedgerAsync(accountId, from, to, partyType, partyKey);
            return new JsonResult(new
            {
                account = l.AccountName,
                side = l.DebitNormal ? "debit" : "credit",
                opening = l.Opening,
                closing = l.Closing,
                truncated = l.Truncated,
                rows = l.Rows.Select(r => new
                {
                    date = r.Date.ToString("g"),
                    entry = r.EntryId,
                    description = r.Description,
                    source = r.Source.ToString(),
                    party = r.PartyName,
                    debit = r.Debit > 0 ? r.Debit : (int?)null,
                    credit = r.Credit > 0 ? r.Credit : (int?)null,
                    balance = r.Balance
                })
            });
        }
    }
}