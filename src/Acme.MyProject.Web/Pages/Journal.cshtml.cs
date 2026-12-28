using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Acme.MyProject.Localization;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class JournalModel : PageModel
    {
        private readonly ILedgerReportAppService _reports;
        private readonly IStringLocalizer<MyProjectResource> _l;
        public JournalModel(ILedgerReportAppService reports, IStringLocalizer<MyProjectResource> l)
        {
            _reports = reports;
            _l = l;
        }

        public List<SelectListItem> SourceList { get; set; }
        private string Label(JournalSource s)
        {
            var text = _l["Journal:Source:" + s];
            return text.ResourceNotFound ? s.ToString() : text.Value;      // a missing key falls back to the enum name
        }
        public void OnGet()
        {
            SourceList = System.Enum.GetValues<JournalSource>()
                .Select(s => new SelectListItem { Text = Label(s), Value = s.ToString() }).ToList();
        }

        public async Task<IActionResult> OnGetDataAsync(DateTime? from, DateTime? to, JournalSource? source,
            int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _reports.GetJournalAsync(from, to, source, new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(e => new
            {
                id = e.Id,
                date = e.Date.ToString("g"),
                description = e.Description,
                source = Label(e.Source),
                lines = e.Lines.Select(l => new
                {
                    side = l.Debit > 0 ? "Dr" : "Cr",
                    account = l.AccountName,
                    amount = l.Debit > 0 ? l.Debit : l.Credit,
                    party = l.PartyName
                })
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
    }
}