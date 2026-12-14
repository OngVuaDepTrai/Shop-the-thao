using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        private List<CartItem> LoadItems()
        {
            int userId = User.UserId();
            return db.CartItems
                     .Include(ci => ci.ProductVariant.Product)
                     .Where(ci => ci.Cart.UserId == userId).ToList();
        }

        // Điền phần tóm tắt đơn (tính ở server). Trả về coupon hợp lệ hoặc null.
        private Coupon Fill(CheckoutViewModel vm, List<CartItem> items)
        {
            string code = Session["CouponCode"] as string;
            var s = CartHelper.Summarize(db, items, code);
            if (!string.IsNullOrEmpty(code) && s.Coupon == null) Session.Remove("CouponCode");

            vm.Items = items;
            vm.Subtotal = s.Subtotal;
            vm.Discount = s.Discount;
            vm.Total = s.Total;
            vm.CouponCode = s.CouponCode;
            return s.Coupon;
        }

        // GET /Checkout
        public ActionResult Index()
        {
            var items = LoadItems();
            if (!items.Any()) return RedirectToAction("Index", "Cart");

            var u = db.Users.Find(User.UserId());
            var vm = new CheckoutViewModel
            {
                ReceiverName = u != null ? u.FullName : null,
                Phone = u != null ? u.Phone : null,
                Address = u != null ? u.Address : null,
                PaymentMethod = "COD"
            };
            Fill(vm, items);
            return View(vm);
        }

        // POST /Checkout
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Index(CheckoutViewModel model)
        {
            var items = LoadItems();
            if (!items.Any()) return RedirectToAction("Index", "Cart");

            var coupon = Fill(model, items);

            if (model.PaymentMethod != "COD" && model.PaymentMethod != "Transfer")
                ModelState.AddModelError("PaymentMethod", "Phương thức thanh toán không hợp lệ");

            // Kiểm tra tồn kho từng biến thể
            foreach (var it in items)
            {
                if (it.Quantity > it.ProductVariant.Stock)
                    ModelState.AddModelError("", it.ProductVariant.Product.Name + " ("
                        + CartHelper.VariantLabel(it.ProductVariant.Size, it.ProductVariant.Color)
                        + ") chỉ còn " + it.ProductVariant.Stock + " sản phẩm. Vui lòng cập nhật giỏ hàng.");
            }

            if (!ModelState.IsValid) return View(model);

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    var order = new Order
                    {
                        UserId = User.UserId(),
                        OrderDate = DateTime.Now,
                        Status = "Pending",
                        ReceiverName = model.ReceiverName.Trim(),
                        Phone = model.Phone.Trim(),
                        Address = model.Address.Trim(),
                        PaymentMethod = model.PaymentMethod,
                        CouponCode = coupon != null ? coupon.Code : null,
                        DiscountAmount = model.Discount,
                        Total = model.Total
                    };
                    db.Orders.Add(order);
                    db.SaveChanges();   // có order.Id

                    foreach (var it in items)
                    {
                        var v = it.ProductVariant;
                        db.OrderItems.Add(new OrderItem
                        {
                            OrderId = order.Id,
                            ProductId = v.ProductId,
                            ProductName = v.Product.Name,        // lưu lại tên + giá tại thời điểm mua
                            Size = v.Size,
                            Color = v.Color,
                            UnitPrice = CartHelper.UnitPrice(v.Product),
                            Quantity = it.Quantity
                        });

                        // Trừ kho + tăng số lượng đã bán + ghi lịch sử kho
                        v.Stock -= it.Quantity;
                        v.Product.SoldCount += it.Quantity;
                        db.InventoryLogs.Add(new InventoryLog
                        {
                            ProductVariantId = v.Id,
                            Change = -it.Quantity,
                            Type = "Export",
                            Note = "Bán hàng - đơn #" + order.Id,
                            CreatedAt = DateTime.Now
                        });
                    }

                    if (coupon != null) coupon.UsedCount += 1;
                    db.CartItems.RemoveRange(items);   // xóa giỏ
                    db.SaveChanges();
                    tx.Commit();

                    Session.Remove("CouponCode");
                    return RedirectToAction("Success", new { id = order.Id });
                }
                catch (Exception)
                {
                    tx.Rollback();
                    ModelState.AddModelError("", "Không thể tạo đơn hàng, vui lòng thử lại.");
                    return View(model);
                }
            }
        }

        // GET /Checkout/Success/5
        public ActionResult Success(int id)
        {
            int userId = User.UserId();
            var order = db.Orders.FirstOrDefault(o => o.Id == id && o.UserId == userId);
            if (order == null) return HttpNotFound();
            return View(order);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
