using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;

namespace ShopTheThao.Helpers
{
    // Upload ảnh cho trang quản trị (sản phẩm, banner)
    public static class AdminUpload
    {
        public const string ProductFolder = "~/Content/images/products/";
        public const string BannerFolder = "~/Content/images/banners/";
        public const int MaxFileBytes = 2 * 1024 * 1024; // 2MB / ảnh
        public const int MaxGallery = 8;                  // SP001-1 ... SP001-8

        public static readonly string[] AllowedExts = { ".jpg", ".jpeg", ".png", ".webp" };

        public static bool HasFile(HttpPostedFileBase file)
        {
            return file != null && file.ContentLength > 0 && !string.IsNullOrEmpty(file.FileName);
        }

        // Trả về null nếu hợp lệ, ngược lại là câu báo lỗi
        public static string Validate(HttpPostedFileBase file)
        {
            if (!HasFile(file)) return null;

            var ext = (Path.GetExtension(file.FileName) ?? "").ToLowerInvariant();
            if (!AllowedExts.Contains(ext))
                return "Chỉ nhận ảnh .jpg, .jpeg, .png, .webp (file \"" + Path.GetFileName(file.FileName) + "\")";

            if (file.ContentLength > MaxFileBytes)
                return "Ảnh \"" + Path.GetFileName(file.FileName) + "\" vượt quá 2MB";

            if (file.ContentType == null || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return "File \"" + Path.GetFileName(file.FileName) + "\" không phải ảnh";

            return null;
        }

        public static string SafeCode(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : Regex.Replace(code.Trim(), @"[^A-Za-z0-9_-]", "");
        }

        static string Map(string virtualPath)
        {
            return HttpContext.Current.Server.MapPath(virtualPath);
        }

        static void EnsureFolder(string virtualFolder)
        {
            Directory.CreateDirectory(Map(virtualFolder));
        }

        static void DeleteAllExts(string virtualFolder, string baseName)
        {
            foreach (var e in AllowedExts)
            {
                var p = Map(virtualFolder + baseName + e);
                if (File.Exists(p)) File.Delete(p);
            }
        }

        static string FindExisting(string virtualFolder, string baseName)
        {
            foreach (var e in AllowedExts)
            {
                if (File.Exists(Map(virtualFolder + baseName + e))) return baseName + e;
            }
            return null;
        }

        // ===== Ảnh sản phẩm: lưu theo mã SP (SP001.jpg, SP001-1.jpg ...) =====

        public static void SaveProductMain(string code, HttpPostedFileBase file)
        {
            var c = SafeCode(code);
            if (c == null || !HasFile(file)) return;

            EnsureFolder(ProductFolder);
            DeleteAllExts(ProductFolder, c);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            file.SaveAs(Map(ProductFolder + c + ext));
        }

        // Lưu ảnh phụ vào ô trống đầu tiên (1..8). Trả về false nếu đã đủ 8 ảnh.
        public static bool SaveProductGallery(string code, HttpPostedFileBase file)
        {
            var c = SafeCode(code);
            if (c == null || !HasFile(file)) return false;

            EnsureFolder(ProductFolder);
            for (int i = 1; i <= MaxGallery; i++)
            {
                if (FindExisting(ProductFolder, c + "-" + i) != null) continue;

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                file.SaveAs(Map(ProductFolder + c + "-" + i + ext));
                return true;
            }
            return false;
        }

        // Danh sách file ảnh của sản phẩm (tên file, không có đường dẫn)
        public static List<string> ProductFiles(string code)
        {
            var list = new List<string>();
            var c = SafeCode(code);
            if (c == null) return list;

            var main = FindExisting(ProductFolder, c);
            if (main != null) list.Add(main);

            for (int i = 1; i <= MaxGallery; i++)
            {
                var f = FindExisting(ProductFolder, c + "-" + i);
                if (f != null) list.Add(f);
            }
            return list;
        }

        public static int ProductGalleryCount(string code)
        {
            var c = SafeCode(code);
            if (c == null) return 0;

            var count = 0;
            for (int i = 1; i <= MaxGallery; i++)
            {
                if (FindExisting(ProductFolder, c + "-" + i) != null) count++;
            }
            return count;
        }

        public static string ProductFileUrl(string fileName)
        {
            var path = Map(ProductFolder + fileName);
            var v = File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks.ToString() : "0";
            return VirtualPathUtility.ToAbsolute(ProductFolder + fileName) + "?v=" + v;
        }

        // Chỉ cho xóa file thuộc đúng sản phẩm này
        public static bool DeleteProductFile(string code, string fileName)
        {
            var c = SafeCode(code);
            if (c == null || string.IsNullOrEmpty(fileName)) return false;

            fileName = Path.GetFileName(fileName);
            if (!ProductFiles(c).Contains(fileName)) return false;

            File.Delete(Map(ProductFolder + fileName));
            return true;
        }

        public static void DeleteProductFiles(string code)
        {
            foreach (var f in ProductFiles(code))
            {
                File.Delete(Map(ProductFolder + f));
            }
        }

        // Đổi mã SP -> đổi tên toàn bộ file ảnh theo mã mới
        public static void RenameProductFiles(string oldCode, string newCode)
        {
            var o = SafeCode(oldCode);
            var n = SafeCode(newCode);
            if (o == null || n == null || string.Equals(o, n, StringComparison.Ordinal)) return;

            foreach (var f in ProductFiles(o))
            {
                var newName = n + f.Substring(o.Length);
                var target = Map(ProductFolder + newName);
                if (File.Exists(target)) File.Delete(target);
                File.Move(Map(ProductFolder + f), target);
            }
        }

        // ===== Ảnh banner =====

        public static string SaveBanner(HttpPostedFileBase file)
        {
            if (!HasFile(file)) return null;

            EnsureFolder(BannerFolder);
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var name = "banner-" + DateTime.Now.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
            file.SaveAs(Map(BannerFolder + name));
            return BannerFolder + name;
        }

        // Xóa file banner nếu nó nằm trong thư mục banners (link ngoài thì bỏ qua)
        public static void DeleteBannerFile(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith(BannerFolder, StringComparison.OrdinalIgnoreCase)) return;

            var path = Map(BannerFolder + Path.GetFileName(imageUrl));
            if (File.Exists(path)) File.Delete(path);
        }

        // "~/..." -> "/..." để dùng trong thẻ img
        public static string ToUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            return url.StartsWith("~/") ? VirtualPathUtility.ToAbsolute(url) : url;
        }
    }
}
