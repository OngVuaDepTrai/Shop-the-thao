using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Helpers;
using ShopTheThao.Models;

namespace ShopTheThao.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET /Order/History
        public ActionResult History()
        {
            int userId = User.UserId();
            var orders = db.Orders.Where(o => o.UserId == userId)
                                  .OrderByDescending(o => o.OrderDate).ToList();
            return View(orders);
        }

        // GET /Order/Details/5
        public ActionResult Details(int id)
        {
            int userId = User.UserId();
            var order = db.Orders.Include(o => o.OrderItems)
                                 .FirstOrDefault(o => o.Id == id && o.UserId == userId);
            if (order == null) return HttpNotFound();

            // các sản phẩm user đã đánh giá rồi (để ẩn form đánh giá)
            ViewBag.Reviewed = db.Reviews.Where(r => r.UserId == userId).Select(r => r.ProductId).ToList();
            return View(order);
        }

        // POST /Order/Cancel/5 - chỉ hủy khi đang Pending, hoàn lại kho
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            int userId = User.UserId();
            var order = db.Orders.Include(o => o.OrderItems)
                                 .FirstOrDefault(o => o.Id == id && o.UserId == userId);
            if (order == null) return HttpNotFound();

            if (order.Status != "Pending")
            {
                TempData["Error"] = "Chỉ hủy được đơn đang chờ xử lý";
                return RedirectToAction("Details", new { id });
            }

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    order.Status = "Cancelled";
                    foreach (var oi in order.OrderItems)
                    {
                        var v = db.ProductVariants.Include(x => x.Product).FirstOrDefault(x =>
                                    x.ProductId == oi.ProductId && x.Size == oi.Size && x.Color == oi.Color);
                        if (v == null) continue;
                        v.Stock += oi.Quantity;
                        v.Product.SoldCount = Math.Max(0, v.Product.SoldCount - oi.Quantity);
                        db.InventoryLogs.Add(new InventoryLog
                        {
                            ProductVariantId = v.Id,
                            Change = oi.Quantity,
                            Type = "Import",
                            Note = "Hủy đơn #" + order.Id,
                            CreatedAt = DateTime.Now
                        });
                    }
                    db.SaveChanges();
                    tx.Commit();
                    TempData["Success"] = "Đã hủy đơn hàng #" + order.Id;
                }
                catch (Exception)
                {
                    tx.Rollback();
                    TempData["Error"] = "Không thể hủy đơn, vui lòng thử lại";
                }
            }
            return RedirectToAction("Details", new { id });
        }

        // POST /Order/Review - chỉ đánh giá sản phẩm của đơn đã Completed
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Review(int orderId, int productId, int rating, string comment)
        {
            int userId = User.UserId();

            bool bought = db.OrderItems.Any(oi => oi.OrderId == orderId && oi.ProductId == productId
                                                && oi.Order.UserId == userId && oi.Order.Status == "Completed");
            if (!bought)
                TempData["Error"] = "Bạn chỉ có thể đánh giá sản phẩm đã mua và nhận hàng";
            else if (rating < 1 || rating > 5)
                TempData["Error"] = "Số sao phải từ 1 đến 5";
            else if (db.Reviews.Any(r => r.UserId == userId && r.ProductId == productId))
                TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi";
            else
            {
                db.Reviews.Add(new Review
                {
                    UserId = userId,
                    ProductId = productId,
                    Rating = rating,
                    Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                    CreatedAt = DateTime.Now,
                    IsApproved = true
                });
                db.SaveChanges();
                TempData["Success"] = "Cảm ơn bạn đã đánh giá!";
            }
            return RedirectToAction("Details", new { id = orderId });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
