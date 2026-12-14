using System.Linq;
using System.Web.Mvc;

using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    // Banner slider trang chủ: chỉ banner IsActive = true, sắp theo SortOrder tăng dần
    [Authorize(Roles = "Admin")]
    public class BannersController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Banners?q=&status=&page=
        public ActionResult Index(string q, string status, int page = 1)
        {
            ViewBag.Title = "Banner";

            var query = db.Banners.AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
                query = query.Where(b => b.Title.Contains(q) || b.Link.Contains(q));

            if (status == "active") query = query.Where(b => b.IsActive);
            else if (status == "hidden") query = query.Where(b => !b.IsActive);

            query = query.OrderBy(b => b.SortOrder).ThenBy(b => b.Id);

            ViewBag.Q = q;
            ViewBag.Status = status;

            return View(PagedList<Banner>.Create(query, page));
        }

        [HttpGet]
        public ActionResult Create()
        {
            ViewBag.Title = "Thêm banner";

            var nextOrder = (db.Banners.Max(b => (int?)b.SortOrder) ?? 0) + 1;
            return View(new BannerFormViewModel { IsActive = true, SortOrder = nextOrder });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(BannerFormViewModel model)
        {
            ViewBag.Title = "Thêm banner";

            Normalize(model);
            Validate(model, null);

            if (!ModelState.IsValid) return View(model);

            var banner = new Banner
            {
                Title = model.Title,
                ImageUrl = AdminUpload.HasFile(model.ImageFile) ? AdminUpload.SaveBanner(model.ImageFile) : model.ImageUrl,
                Link = model.Link,
                SortOrder = model.SortOrder,
                IsActive = model.IsActive
            };

            db.Banners.Add(banner);
            db.SaveChanges();

            TempData["Success"] = "Đã thêm banner" + (string.IsNullOrEmpty(banner.Title) ? "" : " \"" + banner.Title + "\"") + ".";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            var banner = db.Banners.Find(id);
            if (banner == null) return HttpNotFound();

            ViewBag.Title = "Sửa banner";

            return View(new BannerFormViewModel
            {
                Id = banner.Id,
                Title = banner.Title,
                ImageUrl = banner.ImageUrl,
                Link = banner.Link,
                SortOrder = banner.SortOrder,
                IsActive = banner.IsActive
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(BannerFormViewModel model)
        {
            ViewBag.Title = "Sửa banner";

            var banner = db.Banners.Find(model.Id);
            if (banner == null) return HttpNotFound();

            Normalize(model);
            Validate(model, model.Id);

            if (!ModelState.IsValid) return View(model);

            var oldImage = banner.ImageUrl;

            banner.Title = model.Title;
            banner.Link = model.Link;
            banner.SortOrder = model.SortOrder;
            banner.IsActive = model.IsActive;
            banner.ImageUrl = AdminUpload.HasFile(model.ImageFile) ? AdminUpload.SaveBanner(model.ImageFile) : model.ImageUrl;
            db.SaveChanges();

            if (oldImage != banner.ImageUrl) AdminUpload.DeleteBannerFile(oldImage);

            TempData["Success"] = "Đã cập nhật banner.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleActive(int id, string returnUrl)
        {
            var banner = db.Banners.Find(id);
            if (banner == null)
            {
                TempData["Error"] = "Banner không tồn tại.";
            }
            else
            {
                banner.IsActive = !banner.IsActive;
                db.SaveChanges();
                TempData["Success"] = banner.IsActive ? "Đã hiện banner." : "Đã ẩn banner.";
            }

            return BackToList(returnUrl);
        }

        // Đổi thứ tự nhanh: đổi SortOrder với banner liền trước / liền sau
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Move(int id, string direction, string returnUrl)
        {
            var list = db.Banners.OrderBy(b => b.SortOrder).ThenBy(b => b.Id).ToList();
            var index = list.FindIndex(b => b.Id == id);
            var target = direction == "up" ? index - 1 : index + 1;

            if (index >= 0 && target >= 0 && target < list.Count)
            {
                // Đánh số lại 1..n rồi hoán đổi để tránh trùng SortOrder
                for (int i = 0; i < list.Count; i++) list[i].SortOrder = i + 1;

                list[index].SortOrder = target + 1;
                list[target].SortOrder = index + 1;
                db.SaveChanges();
            }

            return BackToList(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(int id, string returnUrl)
        {
            var banner = db.Banners.Find(id);
            if (banner == null)
            {
                TempData["Error"] = "Banner không tồn tại.";
                return BackToList(returnUrl);
            }

            db.Banners.Remove(banner);
            db.SaveChanges();

            AdminUpload.DeleteBannerFile(banner.ImageUrl);

            TempData["Success"] = "Đã xóa banner.";
            return BackToList(returnUrl);
        }

        private ActionResult BackToList(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index");
        }

        private static void Normalize(BannerFormViewModel model)
        {
            model.Title = string.IsNullOrWhiteSpace(model.Title) ? null : model.Title.Trim();
            model.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();
            model.Link = string.IsNullOrWhiteSpace(model.Link) ? null : model.Link.Trim();
        }

        private void Validate(BannerFormViewModel model, int? id)
        {
            var fileError = AdminUpload.Validate(model.ImageFile);
            if (fileError != null) ModelState.AddModelError("ImageFile", fileError);

            if (!AdminUpload.HasFile(model.ImageFile) && string.IsNullOrEmpty(model.ImageUrl))
            {
                ModelState.AddModelError("ImageFile", "Vui lòng chọn ảnh banner hoặc nhập đường dẫn ảnh");
            }

            if (!string.IsNullOrEmpty(model.Link) && !model.Link.StartsWith("/") && !model.Link.StartsWith("~/")
                && !model.Link.StartsWith("http://") && !model.Link.StartsWith("https://"))
            {
                ModelState.AddModelError("Link", "Liên kết phải bắt đầu bằng /, ~/, http:// hoặc https://");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
