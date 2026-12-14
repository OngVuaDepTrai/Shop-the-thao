using System;
using System.Collections.Generic;
using System.Linq;
using ShopTheThao.Models;

namespace ShopTheThao.Helpers
{
    public class CartSummary
    {
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
        public int Count { get; set; }
        public Coupon Coupon { get; set; }       // null nếu không có / không hợp lệ
        public string CouponCode { get { return Coupon != null ? Coupon.Code : null; } }
    }

    // Gom logic giá, mã giảm giá, nhãn hiển thị về một chỗ cho phần Giỏ hàng / Thanh toán / Đơn hàng
    public static class CartHelper
    {
        // Giá bán thực tế (giống cách _ProductCard tính): có SalePrice < Price thì dùng SalePrice
        public static decimal UnitPrice(Product p)
        {
            return (p.SalePrice.HasValue && p.SalePrice.Value < p.Price) ? p.SalePrice.Value : p.Price;
        }

        public static string VariantLabel(string size, string color)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(size)) parts.Add("Size " + size);
            if (!string.IsNullOrWhiteSpace(color)) parts.Add(color);
            return string.Join(" / ", parts);
        }

        // Kiểm tra mã giảm giá; trả về Coupon hợp lệ hoặc null kèm thông báo lỗi
        public static Coupon FindValid(ShopTheThaoEntities11 db, string code, decimal subtotal, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(code)) { error = "Vui lòng nhập mã giảm giá"; return null; }

            code = code.Trim().ToUpper();
            var c = db.Coupons.FirstOrDefault(x => x.Code.ToUpper() == code);

            if (c == null || !c.IsActive) { error = "Mã giảm giá không tồn tại"; return null; }
            if (c.ExpireDate < DateTime.Now) { error = "Mã giảm giá đã hết hạn"; return null; }
            if (c.UsageLimit > 0 && c.UsedCount >= c.UsageLimit) { error = "Mã giảm giá đã hết lượt sử dụng"; return null; }
            if (subtotal < c.MinOrder)
            {
                error = "Đơn tối thiểu " + c.MinOrder.ToString("N0") + " ₫ để dùng mã này";
                return null;
            }
            return c;
        }

        // Giảm theo %, có trần MaxDiscount (nếu có)
        public static decimal Discount(Coupon c, decimal subtotal)
        {
            if (c == null) return 0;
            decimal d = Math.Round(subtotal * c.DiscountPercent / 100m, 0);
            if (c.MaxDiscount.HasValue && d > c.MaxDiscount.Value) d = c.MaxDiscount.Value;
            if (d > subtotal) d = subtotal;
            return d;
        }

        public static CartSummary Summarize(ShopTheThaoEntities11 db, IList<CartItem> items, string couponCode)
        {
            var s = new CartSummary
            {
                Subtotal = items.Sum(i => i.Quantity * UnitPrice(i.ProductVariant.Product)),
                Count = items.Sum(i => i.Quantity)
            };
            if (!string.IsNullOrEmpty(couponCode))
            {
                string err;
                s.Coupon = FindValid(db, couponCode, s.Subtotal, out err);
                s.Discount = Discount(s.Coupon, s.Subtotal);
            }
            s.Total = s.Subtotal - s.Discount;
            return s;
        }

        public static string StatusLabel(string status)
        {
            switch (status)
            {
                case "Pending": return "Chờ xử lý";
                case "Confirmed": return "Đã xác nhận";
                case "Shipping": return "Đang giao";
                case "Completed": return "Hoàn tất";
                case "Cancelled": return "Đã hủy";
                default: return status;
            }
        }
    }
}
