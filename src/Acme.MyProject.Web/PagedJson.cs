using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;

namespace Acme.MyProject.Web
{
    public static class PagedJson
    {
        public static (int Page, int Size) Normalize(int page, int size)
            => (Math.Max(1, page), Math.Clamp(size, 1, 50));

        public static JsonResult Create<T>(IEnumerable<T> items, long totalCount, int page, int size)
            => new JsonResult(new
            {
                items,
                totalCount,
                pageNumber = page,
                totalPages = (int)Math.Ceiling(totalCount / (double)size)
            });
    }
}