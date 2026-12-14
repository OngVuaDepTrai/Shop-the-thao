using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        private static readonly Dictionary<string, string> StatusLabels = new Dictionary<string, string>
        {
            { "Pending", "Chờ xác nhận" },
            { "Confirmed", "Đã xác nhận" },
            { "Shipping", "Đang giao" },
            { "Completed", "Hoàn tất" },
            { "Cancelled", "Đã hủy" }
        };

        // GET: Admin/Orders
        public ActionResult Index(string q, string status, DateTime? fromDate, DateTime? toDate, int page = 1)
        {
            ViewBag.Title = "Quản lý đơn hàng";

            var query = db.Orders.Include(o => o.User).AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
            {
                int idVal;
                var qClean = q.StartsWith("#") ? q.Substring(1) : q;
                if (int.TryParse(qClean, out idVal))
                {
                    query = query.Where(o => o.Id == idVal || o.ReceiverName.Contains(q) || o.Phone.Contains(q));
                }
                else
                {
                    query = query.Where(o =>
                        o.ReceiverName.Contains(q) ||
                        o.Phone.Contains(q) ||
                        (o.User != null && (o.User.FullName.Contains(q) || o.User.Email.Contains(q))));
                }
            }

            if (!string.IsNullOrEmpty(status) && StatusLabels.ContainsKey(status))
            {
                query = query.Where(o => o.Status == status);
            }

            if (fromDate.HasValue)
            {
                var start = fromDate.Value.Date;
                query = query.Where(o => o.OrderDate >= start);
            }

            if (toDate.HasValue)
            {
                var end = toDate.Value.Date.AddDays(1);
                query = query.Where(o => o.OrderDate < end);
            }

            query = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);

            ViewBag.Q = q;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate.HasValue ? fromDate.Value.ToString("yyyy-MM-dd") : "";
            ViewBag.ToDate = toDate.HasValue ? toDate.Value.ToString("yyyy-MM-dd") : "";

            // Đếm số lượng theo trạng thái cho thanh lọc nhanh
            var counts = db.Orders.GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionary(x => x.Status, x => x.Count);
            ViewBag.StatusCounts = counts;
            ViewBag.AllCount = counts.Values.Sum();

            return View(PagedList<Order>.Create(query, page));
        }

        // GET: Admin/Orders/Details/5
        public ActionResult Details(int id)
        {
            var order = db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .FirstOrDefault(o => o.Id == id);

            if (order == null) return HttpNotFound();

            ViewBag.Title = "Đơn hàng #" + order.Id;
            return View(order);
        }

        // POST: Admin/Orders/UpdateStatus
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(int id, string status, string returnUrl)
        {
            if (string.IsNullOrEmpty(status) || !StatusLabels.ContainsKey(status))
            {
                TempData["Error"] = "Trạng thái đơn hàng không hợp lệ.";
                return RedirectBack(id, returnUrl);
            }

            var order = db.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.Id == id);
            if (order == null) return HttpNotFound();

            if (order.Status == status)
            {
                TempData["Success"] = "Trạng thái đơn hàng #" + order.Id + " không thay đổi.";
                return RedirectBack(id, returnUrl);
            }

            if (order.Status == "Cancelled")
            {
                TempData["Error"] = "Đơn hàng #" + order.Id + " đã bị hủy, không thể chuyển sang trạng thái khác.";
                return RedirectBack(id, returnUrl);
            }

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    // Nếu chuyển sang Hủy -> hoàn lại tồn kho và giảm SoldCount
                    if (status == "Cancelled")
                    {
                        foreach (var oi in order.OrderItems)
                        {
                            var variant = db.ProductVariants
                                .Include(v => v.Product)
                                .FirstOrDefault(v => v.ProductId == oi.ProductId && v.Size == oi.Size && v.Color == oi.Color);

                            if (variant == null) continue;

                            variant.Stock += oi.Quantity;
                            if (variant.Product != null)
                            {
                                variant.Product.SoldCount = Math.Max(0, variant.Product.SoldCount - oi.Quantity);
                            }

                            db.InventoryLogs.Add(new InventoryLog
                            {
                                ProductVariantId = variant.Id,
                                Change = oi.Quantity,
                                Type = "Import",
                                Note = "Admin hủy đơn #" + order.Id,
                                CreatedAt = DateTime.Now
                            });
                        }
                    }

                    order.Status = status;
                    db.SaveChanges();
                    tx.Commit();

                    TempData["Success"] = "Đã cập nhật đơn #" + order.Id + " sang trạng thái: " + StatusLabels[status] + ".";
                }
                catch (Exception)
                {
                    tx.Rollback();
                    TempData["Error"] = "Không thể cập nhật trạng thái đơn hàng. Vui lòng thử lại.";
                }
            }

            return RedirectBack(id, returnUrl);
        }

        private ActionResult RedirectBack(int id, string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Details", new { id });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
