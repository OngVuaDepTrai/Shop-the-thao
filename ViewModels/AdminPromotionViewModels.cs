using System;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace ShopTheThao.ViewModels
{
    public class CouponFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã giảm giá")]
        [StringLength(30, ErrorMessage = "Mã tối đa 30 ký tự")]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, số, '-' hoặc '_'")]
        public string Code { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập % giảm")]
        [Range(1, 100, ErrorMessage = "% giảm phải từ 1 đến 100")]
        public int? DiscountPercent { get; set; }

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Giảm tối đa không hợp lệ")]
        public decimal? MaxDiscount { get; set; }

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Đơn tối thiểu không hợp lệ")]
        public decimal? MinOrder { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày hết hạn")]
        [DataType(DataType.Date)]
        public DateTime? ExpireDate { get; set; }

        [Range(0, 1000000, ErrorMessage = "Số lượt dùng phải từ 0 trở lên")]
        public int UsageLimit { get; set; }

        public int UsedCount { get; set; }

        public bool IsActive { get; set; }
    }

    public class BannerFormViewModel
    {
        public int Id { get; set; }

        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        public string Title { get; set; }

        // Ảnh hiện tại hoặc đường dẫn ảnh ngoài
        public string ImageUrl { get; set; }

        public HttpPostedFileBase ImageFile { get; set; }

        [StringLength(500, ErrorMessage = "Liên kết tối đa 500 ký tự")]
        public string Link { get; set; }

        [Range(0, 1000, ErrorMessage = "Thứ tự từ 0 đến 1000")]
        public int SortOrder { get; set; }

        public bool IsActive { get; set; }
    }
}
