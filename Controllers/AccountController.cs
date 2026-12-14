using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;
using Microsoft.AspNet.Identity;

using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Controllers
{
    public class AccountController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();
        private readonly PasswordHasher hasher = new PasswordHasher();

        [HttpGet, AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel m, string returnUrl)
        {
            if (!ModelState.IsValid) return View(m);
            var email = m.Email.Trim().ToLower();
            var user = db.Users.FirstOrDefault(u => u.Email == email);

            if (user == null || hasher.VerifyHashedPassword(user.PasswordHash, m.Password) == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                return View(m);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa, vui lòng liên hệ cửa hàng");
                return View(m);
            }

            AuthHelper.SignIn(Response, user, m.RememberMe);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return user.Role == "Admin"
                ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
                : RedirectToAction("Index", "Home");
        }

        [HttpGet, AllowAnonymous]
        public ActionResult Register() => View();

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel m)
        {
            if (!ModelState.IsValid) return View(m);
            var email = m.Email.Trim().ToLower();
            if (db.Users.Any(u => u.Email == email))
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký");
                return View(m);
            }
            var user = new User
            {
                FullName = m.FullName.Trim(),
                Email = email,
                Phone = m.Phone,
                PasswordHash = hasher.HashPassword(m.Password),
                Role = "Customer",
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            db.Users.Add(user);
            db.SaveChanges();
            AuthHelper.SignIn(Response, user, false);
            TempData["Success"] = "Đăng ký thành công, chào mừng bạn đến với SportHub!";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet, AllowAnonymous]
        public ActionResult ForgotPassword() => View();

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(ForgotPasswordViewModel m)
        {
            if (!ModelState.IsValid) return View(m);
            var email = m.Email.Trim().ToLower();
            var user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                ModelState.AddModelError("Email", "Không tìm thấy tài khoản nào đăng ký với email này");
                return View(m);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa, vui lòng liên hệ cửa hàng");
                return View(m);
            }

            var token = PasswordResetHelper.CreateToken(db, user, 15);
            var scheme = Request?.Url?.Scheme ?? "https";
            var resetUrl = Url.Action("ResetPassword", "Account", new { email = user.Email, token }, scheme);

            try
            {
                EmailHelper.SendPasswordResetEmail(user.Email, user.FullName, token, resetUrl);
            }
            catch (InvalidOperationException ex)
            {
                PasswordResetHelper.InvalidateActiveTokens(db, user.Id);
                ModelState.AddModelError("", ex.Message);
                return View(m);
            }
            catch (Exception ex)
            {
                PasswordResetHelper.InvalidateActiveTokens(db, user.Id);
                ModelState.AddModelError("", "Không thể gửi email xác nhận. Vui lòng kiểm tra cấu hình Gmail SMTP trong Web.config (" + ex.Message + ").");
                return View(m);
            }

            TempData["Success"] = "Mã token đã được gửi đến " + user.Email + ". Vui lòng kiểm tra hộp thư (kể cả mục Spam) và nhập mã bên dưới.";
            return RedirectToAction("ResetPassword", new { email = user.Email });
        }

        [HttpGet, AllowAnonymous]
        public ActionResult ResetPassword(string email, string token)
        {
            return View(new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult ResetPassword(ResetPasswordViewModel m)
        {
            if (!ModelState.IsValid) return View(m);
            var email = m.Email.Trim().ToLower();
            var user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                ModelState.AddModelError("Email", "Không tìm thấy tài khoản nào đăng ký với email này");
                return View(m);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa, vui lòng liên hệ cửa hàng");
                return View(m);
            }

            if (!PasswordResetHelper.VerifyAndConsumeToken(db, user, m.Token, out string errorMessage))
            {
                ModelState.AddModelError("Token", errorMessage);
                return View(m);
            }

            user.PasswordHash = hasher.HashPassword(m.NewPassword);
            db.SaveChanges();
            TempData["Success"] = "Đặt lại mật khẩu thành công, hãy đăng nhập lại.";
            return RedirectToAction("Login");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}