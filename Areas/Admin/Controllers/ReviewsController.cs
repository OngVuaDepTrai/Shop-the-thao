using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReviewsController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Reviews?tab=reviews|contacts
        public ActionResult Index(string tab = "reviews", string q = null, int? rating = null, string status = null, int page = 1)
        {
            tab = tab == "contacts" ? "contacts" : "reviews";
            ViewBag.Tab = tab;
            ViewBag.Q = q == null ? null : q.Trim();
            ViewBag.Rating = rating;
            ViewBag.Status = status;

            ViewBag.UnreadContacts = db.Contacts.Count(c => !c.IsRead);
            ViewBag.PendingReviews = db.Reviews.Count(r => !r.IsApproved);

            if (tab == "contacts")
            {
                ViewBag.Title = "Tin nhắn liên hệ";
                var cQuery = db.Contacts.AsQueryable();

                string kw = ViewBag.Q;
                if (!string.IsNullOrEmpty(kw))
                {
                    cQuery = cQuery.Where(c =>
                        (c.Name != null && c.Name.Contains(kw)) ||
                        (c.Email != null && c.Email.Contains(kw)) ||
                        (c.Message != null && c.Message.Contains(kw)));
                }

                if (status == "unread") cQuery = cQuery.Where(c => !c.IsRead);
                else if (status == "read") cQuery = cQuery.Where(c => c.IsRead);

                cQuery = cQuery.OrderBy(c => c.IsRead).ThenByDescending(c => c.CreatedAt);
                ViewBag.Contacts = PagedList<Contact>.Create(cQuery, page);
                return View();
            }

            ViewBag.Title = "Quản lý đánh giá";
            var rQuery = db.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .AsQueryable();

            string rKw = ViewBag.Q;
            if (!string.IsNullOrEmpty(rKw))
            {
                rQuery = rQuery.Where(r =>
                    (r.Comment != null && r.Comment.Contains(rKw)) ||
                    (r.Product != null && r.Product.Name.Contains(rKw)) ||
                    (r.User != null && (r.User.FullName.Contains(rKw) || r.User.Email.Contains(rKw))));
            }

            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
            {
                rQuery = rQuery.Where(r => r.Rating == rating.Value);
            }

            if (status == "approved") rQuery = rQuery.Where(r => r.IsApproved);
            else if (status == "hidden") rQuery = rQuery.Where(r => !r.IsApproved);

            rQuery = rQuery.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id);
            ViewBag.Reviews = PagedList<Review>.Create(rQuery, page);
            return View();
        }

        // POST: Admin/Reviews/ToggleApprove
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleApprove(int id, string returnUrl)
        {
            var review = db.Reviews.Find(id);
            if (review == null) return HttpNotFound();

            review.IsApproved = !review.IsApproved;
            db.SaveChanges();

            TempData["Success"] = review.IsApproved ? "Đã duyệt hiển thị đánh giá." : "Đã ẩn đánh giá.";
            return RedirectBack(returnUrl, "reviews");
        }

        // POST: Admin/Reviews/Delete
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(int id, string returnUrl)
        {
            var review = db.Reviews.Find(id);
            if (review == null) return HttpNotFound();

            db.Reviews.Remove(review);
            db.SaveChanges();

            TempData["Success"] = "Đã xóa đánh giá.";
            return RedirectBack(returnUrl, "reviews");
        }

        // POST: Admin/Reviews/ToggleContactRead
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleContactRead(int id, string returnUrl)
        {
            var contact = db.Contacts.Find(id);
            if (contact == null) return HttpNotFound();

            contact.IsRead = !contact.IsRead;
            db.SaveChanges();

            TempData["Success"] = contact.IsRead ? "Đã đánh dấu đã đọc tin nhắn." : "Đã đánh dấu chưa đọc.";
            return RedirectBack(returnUrl, "contacts");
        }

        // POST: Admin/Reviews/DeleteContact
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteContact(int id, string returnUrl)
        {
            var contact = db.Contacts.Find(id);
            if (contact == null) return HttpNotFound();

            db.Contacts.Remove(contact);
            db.SaveChanges();

            TempData["Success"] = "Đã xóa tin nhắn liên hệ.";
            return RedirectBack(returnUrl, "contacts");
        }

        private ActionResult RedirectBack(string returnUrl, string defaultTab)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", new { tab = defaultTab });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
