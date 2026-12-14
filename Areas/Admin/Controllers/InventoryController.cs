using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

using ShopTheThao.Helpers;
using ShopTheThao.Models;
using ShopTheThao.ViewModels;

namespace ShopTheThao.Areas.Admin.Controllers
{
    // Quản lý kho: tồn kho theo biến thể, nhập / xuất, lịch sử, cảnh báo sắp hết
    [Authorize(Roles = "Admin")]
    public class InventoryController : Controller
    {
        private readonly ShopTheThaoEntities11 db = new ShopTheThaoEntities11();

        // GET: Admin/Inventory?q=&categoryId=&level=&page=
        public ActionResult Index(string q, int? categoryId, string level, int page = 1)
        {
            ViewBag.Title = "Kho hàng";

            var low = StockLevel.LowThreshold;

            ViewBag.Summary = new InventorySummaryViewModel
            {
                TotalVariants = db.ProductVariants.Count(),
                TotalStock = db.ProductVariants.Sum(v => (int?)v.Stock) ?? 0,
                LowStock = db.ProductVariants.Count(v => v.Stock > 0 && v.Stock <= low),
                OutOfStock = db.ProductVariants.Count(v => v.Stock <= 0)
            };

            var query = db.ProductVariants
                          .Include(v => v.Product)
                          .Include(v => v.Product.Category)
                          .AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(v => v.Product.Name.Contains(q) || v.Product.Code.Contains(q)
                                         || v.Size.Contains(q) || v.Color.Contains(q));
            }

            if (categoryId.HasValue)
                query = query.Where(v => v.Product.CategoryId == categoryId.Value);

            if (level == "low") query = query.Where(v => v.Stock > 0 && v.Stock <= low);
            else if (level == "out") query = query.Where(v => v.Stock <= 0);
            else if (level == "warning") query = query.Where(v => v.Stock <= low);
            else if (level == "ok") query = query.Where(v => v.Stock > low);

            // Hàng sắp hết / hết lên đầu khi đang xem cảnh báo
            if (level == "low" || level == "out" || level == "warning")
                query = query.OrderBy(v => v.Stock).ThenBy(v => v.Product.Name);
            else
                query = query.OrderBy(v => v.Product.Name).ThenBy(v => v.Size).ThenBy(v => v.Color);

            ViewBag.Q = q;
            ViewBag.Level = level;
            ViewBag.CategoryList = new SelectList(db.Categories.OrderBy(c => c.Name).ToList(), "Id", "Name", categoryId);

            return View(PagedList<ProductVariant>.Create(query, page, 15));
        }

        [HttpGet]
        public ActionResult Import(int? variantId)
        {
            return MovementForm(StockLevel.TypeImport, variantId);
        }

        [HttpGet]
        public ActionResult Export(int? variantId)
        {
            return MovementForm(StockLevel.TypeExport, variantId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Import(StockMovementViewModel model)
        {
            model.Type = StockLevel.TypeImport;
            return SaveMovement(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Export(StockMovementViewModel model)
        {
            model.Type = StockLevel.TypeExport;
            return SaveMovement(model);
        }

        // GET: Admin/Inventory/History?q=&variantId=&type=&from=&to=&page=
        public ActionResult History(string q, int? variantId, string type, DateTime? from, DateTime? to, int page = 1)
        {
            ViewBag.Title = "Lịch sử kho";

            var query = db.InventoryLogs
                          .Include(l => l.ProductVariant)
                          .Include(l => l.ProductVariant.Product)
                          .AsQueryable();

            q = q == null ? null : q.Trim();
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(l => l.ProductVariant.Product.Name.Contains(q)
                                         || l.ProductVariant.Product.Code.Contains(q)
                                         || l.Note.Contains(q));
            }

            if (variantId.HasValue)
            {
                query = query.Where(l => l.ProductVariantId == variantId.Value);
                ViewBag.Variant = db.ProductVariants.Include(v => v.Product).FirstOrDefault(v => v.Id == variantId.Value);
            }

            if (type == StockLevel.TypeImport || type == StockLevel.TypeExport)
                query = query.Where(l => l.Type == type);

            if (from.HasValue)
            {
                var f = from.Value.Date;
                query = query.Where(l => l.CreatedAt >= f);
            }

            if (to.HasValue)
            {
                var t = to.Value.Date.AddDays(1);
                query = query.Where(l => l.CreatedAt < t);
            }

            query = query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id);

            ViewBag.Q = q;
            ViewBag.VariantId = variantId;
            ViewBag.Type = type;
            ViewBag.From = from.HasValue ? from.Value.ToString("yyyy-MM-dd") : "";
            ViewBag.To = to.HasValue ? to.Value.ToString("yyyy-MM-dd") : "";

            return View(PagedList<InventoryLog>.Create(query, page, 20));
        }

        // ================= Hàm phụ =================

        private ActionResult MovementForm(string type, int? variantId)
        {
            ViewBag.Title = type == StockLevel.TypeImport ? "Nhập kho" : "Xuất kho";

            var model = new StockMovementViewModel { Type = type, ProductVariantId = variantId };
            LoadVariants(model.ProductVariantId);
            return View("Movement", model);
        }

        private ActionResult SaveMovement(StockMovementViewModel model)
        {
            var isImport = model.Type == StockLevel.TypeImport;
            ViewBag.Title = isImport ? "Nhập kho" : "Xuất kho";

            model.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();

            ProductVariant variant = null;
            if (model.ProductVariantId.HasValue)
            {
                variant = db.ProductVariants.Include(v => v.Product).FirstOrDefault(v => v.Id == model.ProductVariantId.Value);
                if (variant == null) ModelState.AddModelError("ProductVariantId", "Biến thể không tồn tại");
            }

            if (variant != null && !isImport && model.Quantity.HasValue && model.Quantity.Value > variant.Stock)
            {
                ModelState.AddModelError("Quantity", "Không đủ hàng để xuất. Tồn hiện tại: " + variant.Stock);
            }

            if (!ModelState.IsValid)
            {
                LoadVariants(model.ProductVariantId);
                return View("Movement", model);
            }

            var qty = model.Quantity.Value;
            variant.Stock += isImport ? qty : -qty;

            db.InventoryLogs.Add(new InventoryLog
            {
                ProductVariantId = variant.Id,
                Change = isImport ? qty : -qty,
                Type = model.Type,
                Note = model.Note ?? (isImport ? "Nhập kho" : "Xuất kho"),
                CreatedAt = DateTime.Now
            });

            db.SaveChanges();

            var name = variant.Product.Name + " (" + StockLevel.VariantText(variant) + ")";
            TempData["Success"] = (isImport ? "Đã nhập " : "Đã xuất ") + qty + " sản phẩm " + name +
                                  ". Tồn mới: " + variant.Stock + ".";

            if (StockLevel.IsLow(variant.Stock) || StockLevel.IsOut(variant.Stock))
                TempData["Error"] = "Cảnh báo: " + name + " " + StockLevel.Label(variant.Stock).ToLower() + " (còn " + variant.Stock + ").";

            return RedirectToAction("Index");
        }

        private void LoadVariants(int? selectedId)
        {
            var variants = db.ProductVariants
                             .Include(v => v.Product)
                             .OrderBy(v => v.Product.Name).ThenBy(v => v.Size).ThenBy(v => v.Color)
                             .ToList();

            var groups = new Dictionary<int, SelectListGroup>();
            var items = new List<SelectListItem>();

            foreach (var v in variants)
            {
                SelectListGroup g;
                if (!groups.TryGetValue(v.ProductId, out g))
                {
                    g = new SelectListGroup { Name = (string.IsNullOrEmpty(v.Product.Code) ? "" : v.Product.Code + " - ") + v.Product.Name };
                    groups[v.ProductId] = g;
                }

                items.Add(new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = StockLevel.VariantText(v) + "  (tồn " + v.Stock + ")",
                    Group = g,
                    Selected = selectedId.HasValue && selectedId.Value == v.Id
                });
            }

            ViewBag.VariantList = items;
            ViewBag.SelectedVariant = selectedId.HasValue ? variants.FirstOrDefault(v => v.Id == selectedId.Value) : null;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
