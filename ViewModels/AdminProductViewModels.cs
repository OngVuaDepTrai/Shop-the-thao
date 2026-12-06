using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace ShopTheThao.ViewModels
{
    public class ProductFormViewModel
    {
        public ProductFormViewModel()
        {
            Variants = new List<ProductVariantRow>();
            CurrentImages = new List<string>();
            IsActive = true;
        }

        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã sản phẩm")]
        [StringLength(20, ErrorMessage = "Mã sản phẩm tối đa 20 ký tự")]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, số, '-' hoặc '_' (ví dụ SP005)")]
        public string Code { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
        [StringLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự")]
        public string Name { get; set; }

        [StringLength(200, ErrorMessage = "Slug tối đa 200 ký tự")]
        public string Slug { get; set; }

        public string Description { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá bán")]
        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Giá bán không hợp lệ")]
        public decimal? Price { get; set; }

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Giá khuyến mãi không hợp lệ")]
        public decimal? SalePrice { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int? CategoryId { get; set; }

        public int? BrandId { get; set; }

        public bool IsActive { get; set; }

        public bool IsFeatured { get; set; }

        // Đường dẫn ảnh ngoài (không bắt buộc). Nếu có upload ảnh chính thì bỏ trống.
        public string ImageUrl { get; set; }

        public HttpPostedFileBase MainImage { get; set; }

        public IEnumerable<HttpPostedFileBase> GalleryImages { get; set; }

        // Tên file ảnh hiện có (SP001.jpg, SP001-1.jpg ...) - chỉ để hiển thị
        public List<string> CurrentImages { get; set; }

        public List<ProductVariantRow> Variants { get; set; }
    }

    public class ProductVariantRow
    {
        public int Id { get; set; }   // 0 = biến thể mới

        [StringLength(20, ErrorMessage = "Size tối đa 20 ký tự")]
        public string Size { get; set; }

        [StringLength(30, ErrorMessage = "Màu tối đa 30 ký tự")]
        public string Color { get; set; }

        // Chỉ dùng khi thêm biến thể mới (tồn đầu kỳ). Biến thể cũ chỉnh qua trang Kho.
        [Range(0, 100000, ErrorMessage = "Tồn kho phải từ 0 đến 100000")]
        public int Stock { get; set; }
    }
}
