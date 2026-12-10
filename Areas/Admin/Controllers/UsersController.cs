using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Users
        public ActionResult Index(string q, string role, string status, int page = 1)
        {
            ViewBag.Title = "Quản lý người dùng";

            var query = db.Users.AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(u =>
                    u.FullName.Contains(q) ||
                    u.Email.Contains(q) ||
                    (u.Phone != null && u.Phone.Contains(q)));
            }

            if (role == "Admin" || role == "Customer")
            {
                query = query.Where(u => u.Role == role);
            }

            if (status == "active")
            {
                query = query.Where(u => u.IsActive);
            }
            else if (status == "locked")
            {
                query = query.Where(u => !u.IsActive);
            }

            query = query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id);

            var paged = PagedList<User>.Create(query, page);
            var userIds = paged.Items.Select(u => u.Id).ToList();

            var orderCounts = db.Orders
                .Where(o => userIds.Contains(o.UserId))
                .GroupBy(o => o.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.UserId, x => x.Count);

            ViewBag.Q = q;
            ViewBag.Role = role;
            ViewBag.Status = status;
            ViewBag.OrderCounts = orderCounts;
            ViewBag.CurrentUserId = User.UserId();

            return View(paged);
        }

        // POST: Admin/Users/ToggleActive
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleActive(int id, string returnUrl)
        {
            var user = db.Users.Find(id);
            if (user == null) return HttpNotFound();

            if (user.Id == User.UserId())
            {
                TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
                return RedirectBack(returnUrl);
            }

            user.IsActive = !user.IsActive;
            db.SaveChanges();

            TempData["Success"] = user.IsActive
                ? "Đã mở khóa tài khoản " + user.Email + "."
                : "Đã khóa tài khoản " + user.Email + ".";

            return RedirectBack(returnUrl);
        }

        // POST: Admin/Users/ChangeRole
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ChangeRole(int id, string role, string returnUrl)
        {
            if (role != "Admin" && role != "Customer")
            {
                TempData["Error"] = "Vai trò không hợp lệ.";
                return RedirectBack(returnUrl);
            }

            var user = db.Users.Find(id);
            if (user == null) return HttpNotFound();

            if (user.Id == User.UserId() && role != "Admin")
            {
                TempData["Error"] = "Không thể tự hạ quyền tài khoản đang đăng nhập.";
                return RedirectBack(returnUrl);
            }

            if (user.Role != role)
            {
                user.Role = role;
                db.SaveChanges();
                TempData["Success"] = "Đã cập nhật quyền của " + user.Email + " thành " + (role == "Admin" ? "Quản trị viên" : "Khách hàng") + ".";
            }

            return RedirectBack(returnUrl);
        }

        private ActionResult RedirectBack(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
