using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Products?q=&categoryId=&brandId=&status=&stock=&sort=&page=
        public ActionResult Index(string q, int? categoryId, int? brandId, string status, string stock, string sort, int page = 1)
        {
            ViewBag.Title = "Sản phẩm";

            var query = db.Products
                          .Include(p => p.Category)
                          .Include(p => p.Brand)
                          .Include(p => p.ProductVariants)
                          .AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
                query = query.Where(p => p.Name.Contains(q) || p.Code.Contains(q));

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (brandId.HasValue)
                query = query.Where(p => p.BrandId == brandId.Value);

            if (status == "active") query = query.Where(p => p.IsActive);
            else if (status == "hidden") query = query.Where(p => !p.IsActive);
            else if (status == "featured") query = query.Where(p => p.IsFeatured);
            else if (status == "sale") query = query.Where(p => p.SalePrice != null);

            var low = StockLevel.LowThreshold;
            if (stock == "low")
                query = query.Where(p => p.ProductVariants.Any(v => v.Stock > 0 && v.Stock <= low));
            else if (stock == "out")
                query = query.Where(p => !p.ProductVariants.Any(v => v.Stock > 0));

            switch (sort)
            {
                case "name": query = query.OrderBy(p => p.Name); break;
                case "code": query = query.OrderBy(p => p.Code); break;
                case "price_asc": query = query.OrderBy(p => p.SalePrice ?? p.Price); break;
                case "price_desc": query = query.OrderByDescending(p => p.SalePrice ?? p.Price); break;
                case "stock": query = query.OrderBy(p => p.ProductVariants.Sum(v => (int?)v.Stock) ?? 0); break;
                case "sold": query = query.OrderByDescending(p => p.SoldCount); break;
                default: query = query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id); break;
            }

            ViewBag.Q = q;
            ViewBag.CategoryList = new SelectList(db.Categories.OrderBy(c => c.Name).ToList(), "Id", "Name", categoryId);
            ViewBag.BrandList = new SelectList(db.Brands.OrderBy(b => b.Name).ToList(), "Id", "Name", brandId);
            ViewBag.Status = status;
            ViewBag.Stock = stock;
            ViewBag.Sort = sort;

            return View(PagedList<Product>.Create(query, page));
        }

        [HttpGet]
        public ActionResult Create()
        {
            ViewBag.Title = "Thêm sản phẩm";

            var model = new ProductFormViewModel
            {
                Code = SuggestCode(),
                IsActive = true
            };
            model.Variants.Add(new ProductVariantRow());

            LoadLists(model);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(ProductFormViewModel model)
        {
            ViewBag.Title = "Thêm sản phẩm";

            Normalize(model);
            Validate(model, null, 0);

            if (!ModelState.IsValid)
            {
                if (model.Variants.Count == 0) model.Variants.Add(new ProductVariantRow());
                LoadLists(model);
                return View(model);
            }

            var now = DateTime.Now;
            var product = new Product
            {
                Code = model.Code,
                Name = model.Name,
                Slug = FinalSlug(model, null),
                Description = model.Description,
                Price = model.Price.Value,
                SalePrice = model.SalePrice,
                ImageUrl = AdminUpload.HasFile(model.MainImage) ? null : model.ImageUrl,
                CategoryId = model.CategoryId.Value,
                BrandId = model.BrandId,
                IsActive = model.IsActive,
                IsFeatured = model.IsFeatured,
                SoldCount = 0,
                CreatedAt = now
            };

            foreach (var row in model.Variants)
            {
                product.ProductVariants.Add(NewVariant(row, now));
            }

            db.Products.Add(product);
            db.SaveChanges();

            SaveImages(model, product.Code);

            TempData["Success"] = "Đã thêm sản phẩm \"" + product.Name + "\" (" + product.Code + ").";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            var product = db.Products
                            .Include(p => p.ProductVariants)
                            .FirstOrDefault(p => p.Id == id);
            if (product == null) return HttpNotFound();

            ViewBag.Title = "Sửa sản phẩm";

            var model = new ProductFormViewModel
            {
                Id = product.Id,
                Code = product.Code,
                Name = product.Name,
                Slug = product.Slug,
                Description = product.Description,
                Price = product.Price,
                SalePrice = product.SalePrice,
                CategoryId = product.CategoryId,
                BrandId = product.BrandId,
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured,
                ImageUrl = product.ImageUrl,
                Variants = product.ProductVariants
                                  .OrderBy(v => v.Size).ThenBy(v => v.Color)
                                  .Select(v => new ProductVariantRow { Id = v.Id, Size = v.Size, Color = v.Color, Stock = v.Stock })
                                  .ToList()
            };

            LoadLists(model);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(ProductFormViewModel model)
        {
            ViewBag.Title = "Sửa sản phẩm";

            var product = db.Products
                            .Include(p => p.ProductVariants)
                            .FirstOrDefault(p => p.Id == model.Id);
            if (product == null) return HttpNotFound();

            Normalize(model);
            Validate(model, model.Id, AdminUpload.ProductGalleryCount(product.Code));

            if (!ModelState.IsValid)
            {
                // Hiển thị lại tồn kho thật của biến thể cũ
                foreach (var row in model.Variants.Where(r => r.Id > 0))
                {
                    var v = product.ProductVariants.FirstOrDefault(x => x.Id == row.Id);
                    if (v != null) row.Stock = v.Stock;
                }
                if (model.Variants.Count == 0) model.Variants.Add(new ProductVariantRow());
                LoadLists(model);
                return View(model);
            }

            var oldCode = product.Code;
            var now = DateTime.Now;

            product.Code = model.Code;
            product.Name = model.Name;
            product.Slug = FinalSlug(model, model.Id);
            product.Description = model.Description;
            product.Price = model.Price.Value;
            product.SalePrice = model.SalePrice;
            product.ImageUrl = AdminUpload.HasFile(model.MainImage) ? null : model.ImageUrl;
            product.CategoryId = model.CategoryId.Value;
            product.BrandId = model.BrandId;
            product.IsActive = model.IsActive;
            product.IsFeatured = model.IsFeatured;

            // Biến thể bị xóa khỏi form
            var keptIds = model.Variants.Where(r => r.Id > 0).Select(r => r.Id).ToList();
            var removed = product.ProductVariants.Where(v => !keptIds.Contains(v.Id)).ToList();
            foreach (var v in removed)
            {
                var vid = v.Id;
                db.InventoryLogs.RemoveRange(db.InventoryLogs.Where(l => l.ProductVariantId == vid));
                db.CartItems.RemoveRange(db.CartItems.Where(c => c.ProductVariantId == vid));
                db.ProductVariants.Remove(v);
            }

            foreach (var row in model.Variants)
            {
                if (row.Id > 0)
                {
                    var v = product.ProductVariants.FirstOrDefault(x => x.Id == row.Id);
                    if (v == null) continue;
                    v.Size = row.Size;
                    v.Color = row.Color;
                    // Tồn kho của biến thể cũ chỉ thay đổi qua trang Kho (có lịch sử)
                }
                else
                {
                    product.ProductVariants.Add(NewVariant(row, now));
                }
            }

            db.SaveChanges();

            AdminUpload.RenameProductFiles(oldCode, product.Code);
            SaveImages(model, product.Code);

            TempData["Success"] = "Đã cập nhật sản phẩm \"" + product.Name + "\".";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteImage(int id, string fileName)
        {
            var product = db.Products.Find(id);
            if (product == null) return HttpNotFound();

            if (AdminUpload.DeleteProductFile(product.Code, fileName))
                TempData["Success"] = "Đã xóa ảnh " + fileName + ".";
            else
                TempData["Error"] = "Không tìm thấy ảnh cần xóa.";

            return RedirectToAction("Edit", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleActive(int id, string returnUrl)
        {
            var product = db.Products.Find(id);
            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại.";
            }
            else
            {
                product.IsActive = !product.IsActive;
                db.SaveChanges();
                TempData["Success"] = (product.IsActive ? "Đã hiện" : "Đã ẩn") + " sản phẩm \"" + product.Name + "\".";
            }

            return BackToList(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(int id, string returnUrl)
        {
            var product = db.Products
                            .Include(p => p.ProductVariants)
                            .FirstOrDefault(p => p.Id == id);

            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại.";
                return BackToList(returnUrl);
            }

            if (db.OrderItems.Any(o => o.ProductId == id))
            {
                TempData["Error"] = "Không thể xóa \"" + product.Name +
                                    "\" vì đã có trong đơn hàng. Hãy dùng nút Ẩn để ngừng bán.";
                return BackToList(returnUrl);
            }

            var variantIds = product.ProductVariants.Select(v => v.Id).ToList();
            db.InventoryLogs.RemoveRange(db.InventoryLogs.Where(l => variantIds.Contains(l.ProductVariantId)));
            db.CartItems.RemoveRange(db.CartItems.Where(c => variantIds.Contains(c.ProductVariantId)));
            db.ProductVariants.RemoveRange(product.ProductVariants.ToList());
            db.Reviews.RemoveRange(db.Reviews.Where(r => r.ProductId == id));
            db.Wishlists.RemoveRange(db.Wishlists.Where(w => w.ProductId == id));
            db.Products.Remove(product);
            db.SaveChanges();

            AdminUpload.DeleteProductFiles(product.Code);

            TempData["Success"] = "Đã xóa sản phẩm \"" + product.Name + "\".";
            return BackToList(returnUrl);
        }

        // ================= Hàm phụ =================

        private ActionResult BackToList(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index");
        }

        private static ProductVariant NewVariant(ProductVariantRow row, DateTime now)
        {
            var variant = new ProductVariant
            {
                Size = row.Size,
                Color = row.Color,
                Stock = row.Stock
            };

            if (row.Stock > 0)
            {
                variant.InventoryLogs.Add(new InventoryLog
                {
                    Change = row.Stock,
                    Type = StockLevel.TypeImport,
                    Note = "Tồn đầu khi tạo biến thể",
                    CreatedAt = now
                });
            }

            return variant;
        }

        private void LoadLists(ProductFormViewModel model)
        {
            ViewBag.CategoryList = new SelectList(db.Categories.OrderBy(c => c.Name).ToList(), "Id", "Name", model.CategoryId);
            ViewBag.BrandList = new SelectList(db.Brands.OrderBy(b => b.Name).ToList(), "Id", "Name", model.BrandId);

            model.CurrentImages = model.Id > 0
                ? AdminUpload.ProductFiles(db.Products.Where(p => p.Id == model.Id).Select(p => p.Code).FirstOrDefault())
                : new List<string>();
        }

        private string SuggestCode()
        {
            var max = 0;
            foreach (var code in db.Products.Where(p => p.Code.StartsWith("SP")).Select(p => p.Code).ToList())
            {
                int n;
                if (int.TryParse(code.Substring(2), out n) && n > max) max = n;
            }
            return "SP" + (max + 1).ToString("000");
        }

        private static void Normalize(ProductFormViewModel model)
        {
            model.Code = model.Code == null ? null : model.Code.Trim().ToUpperInvariant();
            model.Name = model.Name == null ? null : model.Name.Trim();
            model.Slug = model.Slug == null ? null : model.Slug.Trim();
            model.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            model.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();

            if (model.SalePrice.HasValue && model.SalePrice.Value <= 0) model.SalePrice = null;

            if (model.Variants == null) model.Variants = new List<ProductVariantRow>();

            foreach (var row in model.Variants)
            {
                row.Size = string.IsNullOrWhiteSpace(row.Size) ? null : row.Size.Trim();
                row.Color = string.IsNullOrWhiteSpace(row.Color) ? null : row.Color.Trim();
            }

            // Bỏ các dòng biến thể mới để trống hoàn toàn
            model.Variants = model.Variants
                                  .Where(r => r.Id > 0 || r.Size != null || r.Color != null || r.Stock > 0)
                                  .ToList();
        }

        private void Validate(ProductFormViewModel model, int? id, int existingGalleryCount)
        {
            if (!string.IsNullOrEmpty(model.Code) &&
                db.Products.Any(p => p.Code == model.Code && (!id.HasValue || p.Id != id.Value)))
            {
                ModelState.AddModelError("Code", "Mã sản phẩm đã tồn tại");
            }

            if (!string.IsNullOrEmpty(model.Slug))
            {
                var slug = SlugHelper.ToSlug(model.Slug);
                if (slug != null && db.Products.Any(p => p.Slug == slug && (!id.HasValue || p.Id != id.Value)))
                    ModelState.AddModelError("Slug", "Slug đã được dùng cho sản phẩm khác");
            }

            if (model.Price.HasValue && model.SalePrice.HasValue && model.SalePrice.Value >= model.Price.Value)
            {
                ModelState.AddModelError("SalePrice", "Giá khuyến mãi phải nhỏ hơn giá bán");
            }

            if (model.CategoryId.HasValue && !db.Categories.Any(c => c.Id == model.CategoryId.Value))
            {
                ModelState.AddModelError("CategoryId", "Danh mục không tồn tại");
            }

            if (model.BrandId.HasValue && !db.Brands.Any(b => b.Id == model.BrandId.Value))
            {
                ModelState.AddModelError("BrandId", "Thương hiệu không tồn tại");
            }

            // Biến thể
            if (model.Variants.Count == 0)
            {
                ModelState.AddModelError("Variants", "Cần ít nhất 1 biến thể (size / màu) để khách đặt hàng");
            }

            if (model.Variants.Any(r => r.Size == null && r.Color == null))
            {
                ModelState.AddModelError("Variants", "Mỗi biến thể cần có size hoặc màu");
            }

            var duplicate = model.Variants
                                 .GroupBy(r => ((r.Size ?? "") + "|" + (r.Color ?? "")).ToLowerInvariant())
                                 .FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null)
            {
                var r0 = duplicate.First();
                ModelState.AddModelError("Variants", "Biến thể bị trùng: size \"" + (r0.Size ?? "—") + "\", màu \"" + (r0.Color ?? "—") + "\"");
            }

            // Ảnh
            var mainError = AdminUpload.Validate(model.MainImage);
            if (mainError != null) ModelState.AddModelError("MainImage", mainError);

            var gallery = (model.GalleryImages ?? Enumerable.Empty<HttpPostedFileBase>()).Where(AdminUpload.HasFile).ToList();
            foreach (var f in gallery)
            {
                var err = AdminUpload.Validate(f);
                if (err != null) ModelState.AddModelError("GalleryImages", err);
            }

            if (existingGalleryCount + gallery.Count > AdminUpload.MaxGallery)
            {
                ModelState.AddModelError("GalleryImages", "Mỗi sản phẩm tối đa " + AdminUpload.MaxGallery +
                                                          " ảnh phụ (hiện có " + existingGalleryCount + ")");
            }
        }

        private string FinalSlug(ProductFormViewModel model, int? id)
        {
            if (!string.IsNullOrEmpty(model.Slug)) return SlugHelper.ToSlug(model.Slug);

            var slug = SlugHelper.ToSlug(model.Name);
            if (slug == null) return null;

            if (db.Products.Any(p => p.Slug == slug && (!id.HasValue || p.Id != id.Value)))
                slug = slug + "-" + model.Code.ToLowerInvariant();

            return slug;
        }

        private void SaveImages(ProductFormViewModel model, string code)
        {
            if (AdminUpload.HasFile(model.MainImage))
                AdminUpload.SaveProductMain(code, model.MainImage);

            if (model.GalleryImages == null) return;

            foreach (var f in model.GalleryImages.Where(AdminUpload.HasFile))
            {
                AdminUpload.SaveProductGallery(code, f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
