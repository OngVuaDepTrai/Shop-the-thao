using System.Collections.Generic;
using ShopTheThao.Models;

namespace ShopTheThao.Helpers
{
    // Quy ước mức tồn kho dùng chung cho Sản phẩm và Kho
    public static class StockLevel
    {
        // Tồn <= ngưỡng này (và > 0) là "Sắp hết"
        public const int LowThreshold = 5;

        public const string TypeImport = "Import";
        public const string TypeExport = "Export";

        public static bool IsOut(int stock) { return stock <= 0; }

        public static bool IsLow(int stock) { return stock > 0 && stock <= LowThreshold; }

        public static string Label(int stock)
        {
            if (IsOut(stock)) return "Hết hàng";
            if (IsLow(stock)) return "Sắp hết";
            return "Còn hàng";
        }

        public static string BadgeClass(int stock)
        {
            if (IsOut(stock)) return "admin-badge-danger";
            if (IsLow(stock)) return "admin-badge-warning";
            return "admin-badge-active";
        }

        public static string TypeLabel(string type)
        {
            if (type == TypeImport) return "Nhập kho";
            if (type == TypeExport) return "Xuất kho";
            return string.IsNullOrEmpty(type) ? "Khác" : type;
        }

        // "Size 40 · Cam"
        public static string VariantText(ProductVariant v)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(v.Size)) parts.Add("Size " + v.Size);
            if (!string.IsNullOrEmpty(v.Color)) parts.Add(v.Color);
            return parts.Count == 0 ? "Mặc định" : string.Join(" · ", parts);
        }
    }
}
