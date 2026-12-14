using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Helpers;
using ShopTheThao.Models;

namespace ShopTheThao.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        private Cart GetOrCreateCart()
        {
            int userId = User.UserId();
            var cart = db.Carts.FirstOrDefault(c => c.UserId == userId);
            if (cart == null)
            {
                cart = new Cart { UserId = userId, CreatedAt = DateTime.Now };
                db.Carts.Add(cart);
                db.SaveChanges();
            }
            return cart;
        }

        private List<CartItem> LoadItems()
        {
            int userId = User.UserId();
            return db.CartItems
                     .Include(ci => ci.ProductVariant.Product)
                     .Where(ci => ci.Cart.UserId == userId)
                     .OrderBy(ci => ci.Id).ToList();
        }

        // Tính lại tổng tiền; nếu mã giảm giá không còn hợp lệ thì tự bỏ khỏi Session
        private CartSummary Summary(List<CartItem> items)
        {
            string code = Session["CouponCode"] as string;
            var s = CartHelper.Summarize(db, items, code);
            if (!string.IsNullOrEmpty(code) && s.Coupon == null) Session.Remove("CouponCode");
            return s;
        }

        private static object TotalsJson(CartSummary s)
        {
            return new { subtotal = s.Subtotal, discount = s.Discount, total = s.Total, count = s.Count };
        }

        // GET /Cart
        public ActionResult Index()
        {
            var items = LoadItems();
            ViewBag.Summary = Summary(items);
            return View(items);
        }

        // Số lượng hiển thị trên icon giỏ ở header (dùng trong _Layout)
        [AllowAnonymous, ChildActionOnly]
        public ActionResult Badge()
        {
            if (!User.Identity.IsAuthenticated) return Content("0");
            int userId = User.UserId();
            int n = db.CartItems.Where(ci => ci.Cart.UserId == userId).Select(ci => (int?)ci.Quantity).Sum() ?? 0;
            return Content(n.ToString());
        }

        // POST /Cart/Add - thêm 1 biến thể (size/màu) vào giỏ
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Add(int productVariantId, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;

            var variant = db.ProductVariants.Include(v => v.Product).FirstOrDefault(v => v.Id == productVariantId);
            if (variant == null || !variant.Product.IsActive)
                return Json(new { success = false, message = "Sản phẩm không tồn tại hoặc đã ẩn" });

            var cart = GetOrCreateCart();
            var item = db.CartItems.FirstOrDefault(i => i.CartId == cart.Id && i.ProductVariantId == productVariantId);
            int newQty = (item != null ? item.Quantity : 0) + quantity;

            if (newQty > variant.Stock)
                return Json(new { success = false, message = "Chỉ còn " + variant.Stock + " sản phẩm trong kho" });

            if (item == null)
                db.CartItems.Add(new CartItem { CartId = cart.Id, ProductVariantId = productVariantId, Quantity = quantity });
            else
                item.Quantity = newQty;

            db.SaveChanges();
            return Json(new { success = true, count = LoadItems().Sum(i => i.Quantity) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Update(int itemId, int quantity)
        {
            var item = db.CartItems.Include(i => i.ProductVariant).Include(i => i.Cart).FirstOrDefault(i => i.Id == itemId);
            if (item == null || item.Cart.UserId != User.UserId())
                return Json(new { success = false });

            string message = null;
            if (quantity <= 0) db.CartItems.Remove(item);
            else
            {
                if (quantity > item.ProductVariant.Stock)
                {
                    quantity = item.ProductVariant.Stock;
                    message = "Chỉ còn " + quantity + " sản phẩm trong kho";
                }
                item.Quantity = quantity;
            }
            db.SaveChanges();
            return Json(new { success = true, message, totals = TotalsJson(Summary(LoadItems())) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(int itemId)
        {
            var item = db.CartItems.Include(i => i.Cart).FirstOrDefault(i => i.Id == itemId);
            if (item == null || item.Cart.UserId != User.UserId())
                return Json(new { success = false });

            db.CartItems.Remove(item);
            db.SaveChanges();
            return Json(new { success = true, totals = TotalsJson(Summary(LoadItems())) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ApplyCoupon(string code)
        {
            var items = LoadItems();
            decimal subtotal = items.Sum(i => i.Quantity * CartHelper.UnitPrice(i.ProductVariant.Product));
            string err;
            var c = CartHelper.FindValid(db, code, subtotal, out err);
            if (c == null) return Json(new { success = false, message = err });

            Session["CouponCode"] = c.Code;
            return Json(new { success = true, message = "Áp dụng mã thành công" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult RemoveCoupon()
        {
            Session.Remove("CouponCode");
            return Json(new { success = true });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
