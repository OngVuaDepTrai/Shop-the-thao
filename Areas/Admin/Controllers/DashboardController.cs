using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        public ActionResult Index()
        {
            ViewBag.Title = "Dashboard";

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var nextMonth = monthStart.AddMonths(1);

            var validOrders = db.Orders.Where(o => o.Status != "Cancelled");

            var vm = new DashboardViewModel
            {
                TotalOrders = db.Orders.Count(),
                PendingOrders = db.Orders.Count(o => o.Status == "Pending"),
                CompletedOrders = db.Orders.Count(o => o.Status == "Completed"),
                TotalProducts = db.Products.Count(p => p.IsActive),
                TotalCustomers = db.Users.Count(u => u.Role == "Customer"),
                UnreadContacts = db.Contacts.Count(c => !c.IsRead),
                PendingReviews = db.Reviews.Count(r => !r.IsApproved),

                TodayRevenue = validOrders
                    .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow)
                    .Select(o => (decimal?)o.Total).Sum() ?? 0m,
                MonthRevenue = validOrders
                    .Where(o => o.OrderDate >= monthStart && o.OrderDate < nextMonth)
                    .Select(o => (decimal?)o.Total).Sum() ?? 0m,
                TotalRevenue = validOrders
                    .Select(o => (decimal?)o.Total).Sum() ?? 0m
            };

            // Doanh thu 14 ngày gần nhất
            var start14 = today.AddDays(-13);
            var orders14 = validOrders
                .Where(o => o.OrderDate >= start14 && o.OrderDate < tomorrow)
                .Select(o => new { o.OrderDate, o.Total })
                .ToList();

            for (int i = 0; i < 14; i++)
            {
                var d = start14.AddDays(i);
                var dayOrders = orders14.Where(o => o.OrderDate.Date == d).ToList();
                vm.DailyLabels.Add(d.ToString("dd/MM"));
                vm.DailyRevenues.Add(dayOrders.Sum(o => o.Total));
                vm.DailyOrderCounts.Add(dayOrders.Count);
            }

            // Doanh thu 12 tháng gần nhất
            var start12Months = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            var orders12Months = validOrders
                .Where(o => o.OrderDate >= start12Months && o.OrderDate < nextMonth)
                .Select(o => new { o.OrderDate, o.Total })
                .ToList();

            for (int i = 0; i < 12; i++)
            {
                var m = start12Months.AddMonths(i);
                var mOrders = orders12Months.Where(o => o.OrderDate.Year == m.Year && o.OrderDate.Month == m.Month).ToList();
                vm.MonthlyLabels.Add("T" + m.Month + "/" + m.Year);
                vm.MonthlyRevenues.Add(mOrders.Sum(o => o.Total));
                vm.MonthlyOrderCounts.Add(mOrders.Count);
            }

            // Thống kê theo trạng thái đơn hàng
            var statuses = new[]
            {
                new { Key = "Pending", Label = "Chờ xác nhận" },
                new { Key = "Confirmed", Label = "Đã xác nhận" },
                new { Key = "Shipping", Label = "Đang giao" },
                new { Key = "Completed", Label = "Hoàn tất" },
                new { Key = "Cancelled", Label = "Đã hủy" }
            };
            var statusGroups = db.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            foreach (var s in statuses)
            {
                var found = statusGroups.FirstOrDefault(x => x.Status == s.Key);
                vm.StatusLabels.Add(s.Label);
                vm.StatusCounts.Add(found != null ? found.Count : 0);
            }

            // Top 5 sản phẩm bán chạy (theo SoldCount hoặc OrderItems)
            var topProducts = db.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.SoldCount)
                .ThenByDescending(p => p.Id)
                .Take(5)
                .ToList();

            var productIds = topProducts.Select(p => p.Id).ToList();
            var itemRevenues = db.OrderItems
                .Where(oi => productIds.Contains(oi.ProductId) && oi.Order.Status != "Cancelled")
                .GroupBy(oi => oi.ProductId)
                .Select(g => new { ProductId = g.Key, Revenue = g.Sum(x => x.UnitPrice * x.Quantity) })
                .ToList();

            foreach (var p in topProducts)
            {
                var rev = itemRevenues.FirstOrDefault(r => r.ProductId == p.Id);
                vm.TopProducts.Add(new TopProductItem
                {
                    ProductId = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    CategoryName = p.Category != null ? p.Category.Name : "",
                    ImageUrl = ProductImage.For(p),
                    Price = p.SalePrice ?? p.Price,
                    SoldQuantity = p.SoldCount,
                    Revenue = rev != null ? rev.Revenue : p.SoldCount * (p.SalePrice ?? p.Price)
                });
            }

            // 6 đơn hàng gần đây
            vm.RecentOrders = db.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .Take(6)
                .ToList();

            return View(vm);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
