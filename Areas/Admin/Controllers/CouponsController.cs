using System;
using System.Linq;
using System.Web.Mvc;

using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CouponsController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Coupons?q=&status=&page=
        public ActionResult Index(string q, string status, int page = 1)
        {
            ViewBag.Title = "Mã giảm giá";

            var today = DateTime.Today;
            var query = db.Coupons.AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
                query = query.Where(c => c.Code.Contains(q));

            switch (status)
            {
                case "valid":
                    query = query.Where(c => c.IsActive && c.ExpireDate >= today && (c.UsageLimit == 0 || c.UsedCount < c.UsageLimit));
                    break;
                case "expired":
                    query = query.Where(c => c.ExpireDate < today);
                    break;
                case "usedup":
                    query = query.Where(c => c.UsageLimit > 0 && c.UsedCount >= c.UsageLimit);
                    break;
                case "disabled":
                    query = query.Where(c => !c.IsActive);
                    break;
            }

            query = query.OrderByDescending(c => c.ExpireDate).ThenBy(c => c.Code);

            ViewBag.Q = q;
            ViewBag.Status = status;

            return View(PagedList<Coupon>.Create(query, page));
        }

        [HttpGet]
        public ActionResult Create()
        {
            ViewBag.Title = "Thêm mã giảm giá";

            return View(new CouponFormViewModel
            {
                IsActive = true,
                MinOrder = 0,
                ExpireDate = DateTime.Today.AddMonths(1)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(CouponFormViewModel model)
        {
            ViewBag.Title = "Thêm mã giảm giá";

            Normalize(model);
            Validate(model, null);

            if (!ModelState.IsValid) return View(model);

            db.Coupons.Add(new Coupon
            {
                Code = model.Code,
                DiscountPercent = model.DiscountPercent.Value,
                MaxDiscount = model.MaxDiscount,
                MinOrder = model.MinOrder ?? 0,
                ExpireDate = model.ExpireDate.Value.Date.AddDays(1).AddSeconds(-1), // hết hạn cuối ngày
                UsageLimit = model.UsageLimit,
                UsedCount = 0,
                IsActive = model.IsActive
            });
            db.SaveChanges();

            TempData["Success"] = "Đã thêm mã giảm giá " + model.Code + ".";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            var coupon = db.Coupons.Find(id);
            if (coupon == null) return HttpNotFound();

            ViewBag.Title = "Sửa mã giảm giá";

            return View(new CouponFormViewModel
            {
                Id = coupon.Id,
                Code = coupon.Code,
                DiscountPercent = coupon.DiscountPercent,
                MaxDiscount = coupon.MaxDiscount,
                MinOrder = coupon.MinOrder,
                ExpireDate = coupon.ExpireDate.Date,
                UsageLimit = coupon.UsageLimit,
                UsedCount = coupon.UsedCount,
                IsActive = coupon.IsActive
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(CouponFormViewModel model)
        {
            ViewBag.Title = "Sửa mã giảm giá";

            var coupon = db.Coupons.Find(model.Id);
            if (coupon == null) return HttpNotFound();

            model.UsedCount = coupon.UsedCount;
            Normalize(model);
            Validate(model, model.Id);

            if (!ModelState.IsValid) return View(model);

            coupon.Code = model.Code;
            coupon.DiscountPercent = model.DiscountPercent.Value;
            coupon.MaxDiscount = model.MaxDiscount;
            coupon.MinOrder = model.MinOrder ?? 0;
            coupon.ExpireDate = model.ExpireDate.Value.Date.AddDays(1).AddSeconds(-1);
            coupon.UsageLimit = model.UsageLimit;
            coupon.IsActive = model.IsActive;
            db.SaveChanges();

            TempData["Success"] = "Đã cập nhật mã giảm giá " + coupon.Code + ".";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleActive(int id, string returnUrl)
        {
            var coupon = db.Coupons.Find(id);
            if (coupon == null)
            {
                TempData["Error"] = "Mã giảm giá không tồn tại.";
            }
            else
            {
                coupon.IsActive = !coupon.IsActive;
                db.SaveChanges();
                TempData["Success"] = (coupon.IsActive ? "Đã bật" : "Đã tắt") + " mã " + coupon.Code + ".";
            }

            return BackToList(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(int id, string returnUrl)
        {
            var coupon = db.Coupons.Find(id);
            if (coupon == null)
            {
                TempData["Error"] = "Mã giảm giá không tồn tại.";
                return BackToList(returnUrl);
            }

            if (coupon.UsedCount > 0)
            {
                TempData["Error"] = "Mã " + coupon.Code + " đã được dùng " + coupon.UsedCount +
                                    " lần nên không xóa được. Hãy tắt mã thay vì xóa.";
                return BackToList(returnUrl);
            }

            db.Coupons.Remove(coupon);
            db.SaveChanges();

            TempData["Success"] = "Đã xóa mã giảm giá " + coupon.Code + ".";
            return BackToList(returnUrl);
        }

        private ActionResult BackToList(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index");
        }

        private static void Normalize(CouponFormViewModel model)
        {
            model.Code = model.Code == null ? null : model.Code.Trim().ToUpperInvariant();
            if (model.MaxDiscount.HasValue && model.MaxDiscount.Value <= 0) model.MaxDiscount = null;
        }

        private void Validate(CouponFormViewModel model, int? id)
        {
            if (!string.IsNullOrEmpty(model.Code) &&
                db.Coupons.Any(c => c.Code == model.Code && (!id.HasValue || c.Id != id.Value)))
            {
                ModelState.AddModelError("Code", "Mã giảm giá đã tồn tại");
            }

            // Chỉ bắt buộc ngày tương lai khi tạo mới (sửa mã cũ đã hết hạn vẫn được)
            if (!id.HasValue && model.ExpireDate.HasValue && model.ExpireDate.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("ExpireDate", "Ngày hết hạn không được ở quá khứ");
            }

            if (model.UsageLimit > 0 && model.UsageLimit < model.UsedCount)
            {
                ModelState.AddModelError("UsageLimit", "Giới hạn không được nhỏ hơn số lần đã dùng (" + model.UsedCount + ")");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
