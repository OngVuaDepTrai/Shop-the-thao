using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Helpers;
using ShopTheThao.Models;

namespace ShopTheThao.Controllers
{
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET /Wishlist
        public ActionResult Index()
        {
            int userId = User.UserId();
            var items = db.Wishlists.Include(w => w.Product)
                          .Where(w => w.UserId == userId && w.Product.IsActive)
                          .OrderByDescending(w => w.Id).ToList();
            return View(items);
        }

        // POST /Wishlist/Toggle - thích / bỏ thích (AJAX)
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Toggle(int productId)
        {
            int userId = User.UserId();
            var w = db.Wishlists.FirstOrDefault(x => x.UserId == userId && x.ProductId == productId);
            bool added;
            if (w == null)
            {
                if (db.Products.Find(productId) == null) return Json(new { success = false });
                db.Wishlists.Add(new Wishlist { UserId = userId, ProductId = productId });
                added = true;
            }
            else { db.Wishlists.Remove(w); added = false; }

            db.SaveChanges();
            return Json(new { success = true, added });
        }

        // POST /Wishlist/Remove
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(int id)
        {
            int userId = User.UserId();
            var w = db.Wishlists.FirstOrDefault(x => x.Id == id && x.UserId == userId);
            if (w != null) { db.Wishlists.Remove(w); db.SaveChanges(); }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
