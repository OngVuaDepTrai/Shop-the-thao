using System.ComponentModel.DataAnnotations;

namespace ShopTheThao.ViewModels
{
    public class StockMovementViewModel
    {
        // "Import" (nhập kho) hoặc "Export" (xuất kho)
        public string Type { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn sản phẩm / biến thể")]
        public int? ProductVariantId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng")]
        [Range(1, 100000, ErrorMessage = "Số lượng phải từ 1 đến 100000")]
        public int? Quantity { get; set; }

        [StringLength(250, ErrorMessage = "Ghi chú tối đa 250 ký tự")]
        public string Note { get; set; }
    }

    public class InventorySummaryViewModel
    {
        public int TotalVariants { get; set; }
        public int TotalStock { get; set; }
        public int LowStock { get; set; }
        public int OutOfStock { get; set; }
    }
}
