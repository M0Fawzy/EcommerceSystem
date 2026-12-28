using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class ReportAppService : ApplicationService, IReportAppService
    {
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<ReturnRequest, int> _returnRepository;
        private readonly IRepository<CostConsumption, int> _consumptionRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<FinanceEntry, int> _financeRepository;
        private readonly IRepository<Product, int> _productRepository;
        private readonly IRepository<Inventory, int> _inventoryRepository;

        public ReportAppService(
            IRepository<Order, int> orderRepository,
            IRepository<ReturnRequest, int> returnRepository,
            IRepository<CostConsumption, int> consumptionRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<FinanceEntry, int> financeRepository,
            IRepository<Product, int> productRepository,
            IRepository<Inventory, int> inventoryRepository)
        {
            _orderRepository = orderRepository;
            _returnRepository = returnRepository;
            _consumptionRepository = consumptionRepository;
            _purchaseRepository = purchaseRepository;
            _financeRepository = financeRepository;
            _productRepository = productRepository;
            _inventoryRepository = inventoryRepository;
        }

        public async Task<SalesReportDto> GetSalesReportAsync(DateTime from, DateTime to, ReportGroupBy groupBy)
        {
            var outputVat = 0;
            if (to.Date < from.Date)
            {
                throw new UserFriendlyException("The end date is before the start date");
            }
            var start = from.Date;
            var end = to.Date.AddDays(1);
            var days = (end - start).Days;
            if (days > 366 * 5)
            {
                throw new UserFriendlyException("Choose a period of at most 5 years");
            }
            if (groupBy == ReportGroupBy.Day && days > 366)
            {
                throw new UserFriendlyException("For more than a year, group by week or month");
            }

            // one empty point per day, week or month, so gaps show as zero instead of disappearing
            var points = new SortedDictionary<DateTime, ReportPointDto>();
            for (var b = BucketStart(start, groupBy); b < end; b = NextBucket(b, groupBy))
            {
                points[b] = new ReportPointDto { Label = BucketLabel(b, groupBy) };
            }

            var orderQuery = await _orderRepository.GetQueryableAsync();
            var sold = orderQuery.Where(o => o.OrderStatus == Order.Status.Accepted && o.DeliveryStatus != DeliveryStatus.Failed);

            var lines = await sold
                .Where(o => o.Date >= start && o.Date < end)
                .SelectMany(o => o.OrderProducts!, (o, p) => new { o.Id, o.Date, p.ProductId, p.quantity, p.price })
                .ToListAsync();

            var units = 0;
            foreach (var l in lines)
            {
                var gross = l.price * l.quantity;
                var vat = VatMath.VatIn(gross);
                points[BucketStart(l.Date, groupBy)].GrossSales += gross - vat;       // sales without VAT
                outputVat += vat;
                units += l.quantity;
            }
            foreach (var o in lines.GroupBy(l => l.Id).Select(g => g.First()))
            {
                points[BucketStart(o.Date, groupBy)].Orders++;
            }

            var returnQuery = await _returnRepository.GetQueryableAsync();
            var returnLines = await returnQuery
    .Where(r => r.Status == ReturnStatus.Accepted && r.Date >= start && r.Date < end)
    .SelectMany(r => r.Order.OrderProducts!, (r, p) => new { r.Date, p.price, p.quantity })
    .ToListAsync();
            foreach (var r in returnLines)
            {
                var gross = r.price * r.quantity;
                var vat = VatMath.VatIn(gross);
                points[BucketStart(r.Date, groupBy)].Returns += gross - vat;
                outputVat -= vat;
            }

            // cost of the units on the orders of this period; returned or failed orders were put back, so they are skipped
            var consumptionQuery = await _consumptionRepository.GetQueryableAsync();
            var costs = await (from c in consumptionQuery
                               join o in sold on c.OrderId equals (int?)o.Id
                               where !c.Reversed && o.Date >= start && o.Date < end
                               select new { o.Date, Cost = c.Quantity * c.UnitCost }).ToListAsync();
            foreach (var c in costs)
            {
                points[BucketStart(c.Date, groupBy)].CostOfGoods += c.Cost;
            }

            foreach (var p in points.Values)
            {
                p.NetSales = p.GrossSales - p.Returns;
                p.GrossProfit = p.NetSales - p.CostOfGoods;
            }

            var summary = new ReportSummaryDto
            {
                GrossSales = points.Values.Sum(p => p.GrossSales),
                Returns = points.Values.Sum(p => p.Returns),
                CostOfGoods = points.Values.Sum(p => p.CostOfGoods),
                Orders = points.Values.Sum(p => p.Orders),
                UnitsSold = units
            };
            summary.NetSales = summary.GrossSales - summary.Returns;
            summary.GrossProfit = summary.NetSales - summary.CostOfGoods;
            summary.MarginPercent = summary.NetSales > 0 ? Math.Round(summary.GrossProfit * 100.0 / summary.NetSales, 1) : 0;
            summary.AverageOrderValue = summary.Orders > 0 ? summary.GrossSales / summary.Orders : 0;

            var purchaseQuery = await _purchaseRepository.GetQueryableAsync();
            summary.PurchasesTotal = await purchaseQuery.Where(p => p.Date >= start && p.Date < end)
                .SumAsync(p => (int?)p.Total) ?? 0;

            summary.InputVat = await purchaseQuery.Where(p => p.Date >= start && p.Date < end)
    .SumAsync(p => (int?)p.VatAmount) ?? 0;
            summary.OutputVat = outputVat;
            summary.VatPayable = summary.OutputVat - summary.InputVat;

            var financeQuery = await _financeRepository.GetQueryableAsync();
            var cash = financeQuery.Where(e => e.Date >= start && e.Date < end);
            summary.CashIn = await cash.Where(e => e.Direction == CashDirection.In).SumAsync(e => (int?)e.Amount) ?? 0;
            summary.CashOut = await cash.Where(e => e.Direction == CashDirection.Out).SumAsync(e => (int?)e.Amount) ?? 0;
            summary.NetCashFlow = summary.CashIn - summary.CashOut;          // NCF = TCI - TCO

            var top = lines.GroupBy(l => l.ProductId)
                .Select(g => new { ProductId = g.Key, Units = g.Sum(x => x.quantity), Revenue = g.Sum(x => x.price * x.quantity - VatMath.VatIn(x.price * x.quantity)) })
                .OrderByDescending(x => x.Revenue).Take(10).ToList();
            var topIds = top.Select(t => t.ProductId).ToList();
            var names = (await _productRepository.GetListAsync(p => topIds.Contains(p.Id)))
                .ToDictionary(p => p.Id, p => p.Name ?? "");

            return new SalesReportDto
            {
                Summary = summary,
                Points = points.Values.ToList(),
                TopProducts = top.Select(t => new TopProductDto
                {
                    Name = names.TryGetValue(t.ProductId, out var n) ? n : "#" + t.ProductId,
                    Units = t.Units,
                    Revenue = t.Revenue
                }).ToList()
            };
        }

        // expected units sold (average per period over the last N periods) x average unit price
        public async Task<ForecastDto> GetForecastAsync(ReportGroupBy period, int periods)
        {
            if (periods < 1 || periods > 24)
            {
                throw new UserFriendlyException("Use between 1 and 24 periods");
            }
            var periodDays = period == ReportGroupBy.Week ? 7 : 30;         // a month counts as 30 days
            var end = DateTime.Now.Date.AddDays(1);
            var start = end.AddDays(-periods * periodDays);

            var orderQuery = await _orderRepository.GetQueryableAsync();
            var lines = await orderQuery
                .Where(o => o.OrderStatus == Order.Status.Accepted && o.DeliveryStatus != DeliveryStatus.Failed
                            && o.Date >= start && o.Date < end)
                .SelectMany(o => o.OrderProducts!, (o, p) => new { p.ProductId, p.quantity, p.price })
                .ToListAsync();

            var sums = lines.GroupBy(l => l.ProductId)
                .Select(g => new { ProductId = g.Key, Units = g.Sum(x => x.quantity), Revenue = g.Sum(x => x.price * x.quantity - VatMath.VatIn(x.price * x.quantity)) })
                .Where(x => x.Units > 0).ToList();

            var ids = sums.Select(s => s.ProductId).ToList();
            var names = (await _productRepository.GetListAsync(p => ids.Contains(p.Id)))
                .ToDictionary(p => p.Id, p => p.Name ?? "");
            var stock = (await _inventoryRepository.GetListAsync(i => ids.Contains(i.ProductId)))
                .ToDictionary(i => i.ProductId, i => i.CurrentStock);

            var rows = sums.Select(s =>
            {
                var expected = (double)s.Units / periods;
                var avgPrice = (double)s.Revenue / s.Units;
                var current = stock.TryGetValue(s.ProductId, out var c) ? c : 0;
                return new ForecastRowDto
                {
                    Name = names.TryGetValue(s.ProductId, out var n) ? n : "#" + s.ProductId,
                    UnitsInWindow = s.Units,
                    ExpectedUnits = Math.Round(expected, 1),
                    AverageUnitPrice = Math.Round(avgPrice, 1),
                    ForecastRevenue = (int)Math.Round(expected * avgPrice),
                    CurrentStock = current,
                    Shortfall = Math.Max(0, (int)Math.Ceiling(expected) - current)
                };
            }).OrderByDescending(r => r.ForecastRevenue).ToList();

            return new ForecastDto
            {
                Periods = periods,
                PeriodDays = periodDays,
                TotalForecastRevenue = rows.Sum(r => r.ForecastRevenue),
                Rows = rows
            };
        }

        private static DateTime BucketStart(DateTime d, ReportGroupBy g) => g switch
        {
            ReportGroupBy.Day => d.Date,
            ReportGroupBy.Week => d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7)),     // weeks start on Monday
            _ => new DateTime(d.Year, d.Month, 1)
        };

        private static DateTime NextBucket(DateTime b, ReportGroupBy g) => g switch
        {
            ReportGroupBy.Day => b.AddDays(1),
            ReportGroupBy.Week => b.AddDays(7),
            _ => b.AddMonths(1)
        };

        private static string BucketLabel(DateTime b, ReportGroupBy g) => g switch
        {
            ReportGroupBy.Day => b.ToString("yyyy-MM-dd"),
            ReportGroupBy.Week => "Week of " + b.ToString("yyyy-MM-dd"),
            _ => b.ToString("yyyy-MM")
        };
    }
}