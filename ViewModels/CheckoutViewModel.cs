using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using ShopTheThao.Models;

namespace ShopTheThao.ViewModels
{
    public class CheckoutViewModel
    {
        public CheckoutViewModel()
        {
            Items = new List<CartItem>();
        }

        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        [StringLength(100)]
        [Display(Name = "Họ và tên người nhận")]
        public string ReceiverName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^(0|\+84)\d{9}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        [StringLength(250)]
        [Display(Name = "Địa chỉ giao hàng")]
        public string Address { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        [Display(Name = "Phương thức thanh toán")]
        public string PaymentMethod { get; set; }   // "COD" hoặc "Transfer" (theo comment trong SportShop.sql)

        // Chỉ để hiển thị tóm tắt đơn, không lấy từ form
        public List<CartItem> Items { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
        public string CouponCode { get; set; }
    }
}
