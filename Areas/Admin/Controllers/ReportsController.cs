using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Reports
        public ActionResult Index(DateTime? fromDate, DateTime? toDate, string groupBy = "day")
        {
            ViewBag.Title = "Báo cáo thống kê";
            var vm = BuildReport(fromDate, toDate, groupBy);
            return View(vm);
        }

        // GET: Admin/Reports/ExportCsv
        public ActionResult ExportCsv(DateTime? fromDate, DateTime? toDate, string groupBy = "day", string type = "revenue")
        {
            var range = NormalizeRange(fromDate, toDate);
            var sb = new StringBuilder();

            if (type == "orders")
            {
                var orders = db.Orders.Include(o => o.User)
                    .Where(o => o.OrderDate >= range.Item1 && o.OrderDate < range.Item2)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();

                sb.AppendLine("MaDon,NgayDat,KhachHang,SDT,ThanhToan,TrangThai,GiamGia,TongTien");
                foreach (var o in orders)
                {
                    var name = string.IsNullOrEmpty(o.ReceiverName) ? (o.User != null ? o.User.FullName : "") : o.ReceiverName;
                    sb.AppendLine(string.Join(",",
                        "#" + o.Id,
                        EscapeCsv(o.OrderDate.ToString("dd/MM/yyyy HH:mm")),
                        EscapeCsv(name),
                        EscapeCsv(o.Phone),
                        EscapeCsv(o.PaymentMethod),
                        EscapeCsv(o.Status),
                        o.DiscountAmount.ToString("0"),
                        o.Total.ToString("0")));
                }

                return CsvFile(sb.ToString(), "baocao-donhang-" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
            }

            var vm = BuildReport(fromDate, toDate, groupBy);

            if (type == "products")
            {
                sb.AppendLine("MaSP,TenSanPham,SoLuongBan,DoanhThu");
                foreach (var p in vm.TopProducts)
                {
                    sb.AppendLine(string.Join(",",
                        EscapeCsv(p.Code),
                        EscapeCsv(p.Name),
                        p.SoldQuantity,
                        p.Revenue.ToString("0")));
                }
                return CsvFile(sb.ToString(), "baocao-sanpham-" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
            }

            sb.AppendLine("KyThongKe,SoDonHang,GiamGia,DoanhThu");
            foreach (var r in vm.PeriodRows)
            {
                sb.AppendLine(string.Join(",",
                    EscapeCsv(r.Label),
                    r.OrderCount,
                    r.DiscountTotal.ToString("0"),
                    r.Revenue.ToString("0")));
            }
            return CsvFile(sb.ToString(), "baocao-doanhthu-" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
        }

        // GET: Admin/Reports/ExportExcel
        public ActionResult ExportExcel(DateTime? fromDate, DateTime? toDate, string groupBy = "day", string type = "revenue")
        {
            var range = NormalizeRange(fromDate, toDate);
            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8' /></head><body><table border='1'>");

            string fileName;
            if (type == "orders")
            {
                var orders = db.Orders.Include(o => o.User)
                    .Where(o => o.OrderDate >= range.Item1 && o.OrderDate < range.Item2)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();

                sb.Append("<tr><th>Mã đơn</th><th>Ngày đặt</th><th>Khách hàng</th><th>SĐT</th><th>Thanh toán</th><th>Trạng thái</th><th>Giảm giá</th><th>Tổng tiền</th></tr>");
                foreach (var o in orders)
                {
                    var name = string.IsNullOrEmpty(o.ReceiverName) ? (o.User != null ? o.User.FullName : "") : o.ReceiverName;
                    sb.AppendFormat("<tr><td>#{0}</td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4}</td><td>{5}</td><td>{6}</td><td>{7}</td></tr>",
                        o.Id,
                        o.OrderDate.ToString("dd/MM/yyyy HH:mm"),
                        HttpUtility.HtmlEncode(name),
                        HttpUtility.HtmlEncode(o.Phone),
                        HttpUtility.HtmlEncode(o.PaymentMethod),
                        HttpUtility.HtmlEncode(o.Status),
                        o.DiscountAmount.ToString("0"),
                        o.Total.ToString("0"));
                }
                fileName = "baocao-donhang-" + DateTime.Now.ToString("yyyyMMdd") + ".xls";
            }
            else if (type == "products")
            {
                var vm = BuildReport(fromDate, toDate, groupBy);
                sb.Append("<tr><th>Mã SP</th><th>Tên sản phẩm</th><th>Số lượng bán</th><th>Doanh thu</th></tr>");
                foreach (var p in vm.TopProducts)
                {
                    sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td></tr>",
                        HttpUtility.HtmlEncode(p.Code),
                        HttpUtility.HtmlEncode(p.Name),
                        p.SoldQuantity,
                        p.Revenue.ToString("0"));
                }
                fileName = "baocao-sanpham-" + DateTime.Now.ToString("yyyyMMdd") + ".xls";
            }
            else
            {
                var vm = BuildReport(fromDate, toDate, groupBy);
                sb.Append("<tr><th>Kỳ thống kê</th><th>Số đơn hàng</th><th>Giảm giá</th><th>Doanh thu</th></tr>");
                foreach (var r in vm.PeriodRows)
                {
                    sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td></tr>",
                        HttpUtility.HtmlEncode(r.Label),
                        r.OrderCount,
                        r.DiscountTotal.ToString("0"),
                        r.Revenue.ToString("0"));
                }
                fileName = "baocao-doanhthu-" + DateTime.Now.ToString("yyyyMMdd") + ".xls";
            }

            sb.Append("</table></body></html>");
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "application/vnd.ms-excel; charset=utf-8", fileName);
        }

        private ReportViewModel BuildReport(DateTime? fromDate, DateTime? toDate, string groupBy)
        {
            var range = NormalizeRange(fromDate, toDate);
            var start = range.Item1;
            var endExclusive = range.Item2;
            groupBy = groupBy == "month" ? "month" : "day";

            var allOrders = db.Orders
                .Where(o => o.OrderDate >= start && o.OrderDate < endExclusive)
                .ToList();

            var validOrders = allOrders.Where(o => o.Status != "Cancelled").ToList();

            var vm = new ReportViewModel
            {
                FromDate = start,
                ToDate = endExclusive.AddDays(-1),
                GroupBy = groupBy,
                TotalOrders = allOrders.Count,
                CompletedOrders = allOrders.Count(o => o.Status == "Completed"),
                CancelledOrders = allOrders.Count(o => o.Status == "Cancelled"),
                TotalRevenue = validOrders.Sum(o => o.Total),
                TotalDiscount = validOrders.Sum(o => o.DiscountAmount),
                AverageOrderValue = validOrders.Count > 0 ? Math.Round(validOrders.Average(o => o.Total), 0) : 0m
            };

            if (groupBy == "month")
            {
                var cursor = new DateTime(start.Year, start.Month, 1);
                var lastMonth = new DateTime(vm.ToDate.Year, vm.ToDate.Month, 1);
                while (cursor <= lastMonth)
                {
                    var mOrders = validOrders.Where(o => o.OrderDate.Year == cursor.Year && o.OrderDate.Month == cursor.Month).ToList();
                    vm.PeriodRows.Add(new ReportPeriodRow
                    {
                        Label = "Tháng " + cursor.Month + "/" + cursor.Year,
                        OrderCount = mOrders.Count,
                        DiscountTotal = mOrders.Sum(o => o.DiscountAmount),
                        Revenue = mOrders.Sum(o => o.Total)
                    });
                    cursor = cursor.AddMonths(1);
                }
            }
            else
            {
                var cursor = start.Date;
                while (cursor < endExclusive)
                {
                    var dOrders = validOrders.Where(o => o.OrderDate.Date == cursor).ToList();
                    vm.PeriodRows.Add(new ReportPeriodRow
                    {
                        Label = cursor.ToString("dd/MM/yyyy"),
                        OrderCount = dOrders.Count,
                        DiscountTotal = dOrders.Sum(o => o.DiscountAmount),
                        Revenue = dOrders.Sum(o => o.Total)
                    });
                    cursor = cursor.AddDays(1);
                }
            }

            // Top sản phẩm bán chạy trong khoảng thời gian
            var validOrderIds = validOrders.Select(o => o.Id).ToList();
            if (validOrderIds.Any())
            {
                var groupedItems = db.OrderItems
                    .Where(oi => validOrderIds.Contains(oi.OrderId))
                    .GroupBy(oi => oi.ProductId)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        SoldQuantity = g.Sum(x => x.Quantity),
                        Revenue = g.Sum(x => x.UnitPrice * x.Quantity)
                    })
                    .OrderByDescending(x => x.SoldQuantity)
                    .Take(10)
                    .ToList();

                var pIds = groupedItems.Select(x => x.ProductId).ToList();
                var products = db.Products.Where(p => pIds.Contains(p.Id)).ToDictionary(p => p.Id);

                foreach (var g in groupedItems)
                {
                    Product p;
                    products.TryGetValue(g.ProductId, out p);
                    vm.TopProducts.Add(new TopProductItem
                    {
                        ProductId = g.ProductId,
                        Code = p != null ? p.Code : ("SP" + g.ProductId),
                        Name = p != null ? p.Name : ("Sản phẩm #" + g.ProductId),
                        SoldQuantity = g.SoldQuantity,
                        Revenue = g.Revenue
                    });
                }
            }

            return vm;
        }

        private Tuple<DateTime, DateTime> NormalizeRange(DateTime? fromDate, DateTime? toDate)
        {
            var end = (toDate ?? DateTime.Today).Date;
            var start = (fromDate ?? end.AddDays(-29)).Date;
            if (start > end)
            {
                var tmp = start;
                start = end;
                end = tmp;
            }
            return Tuple.Create(start, end.AddDays(1));
        }

        private FileResult CsvFile(string content, string fileName)
        {
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(content)).ToArray();
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
