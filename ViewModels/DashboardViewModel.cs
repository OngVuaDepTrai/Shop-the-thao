using System;
using System.Collections.Generic;
using ShopTheThao.Models;

namespace ShopTheThao.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCustomers { get; set; }
        public int UnreadContacts { get; set; }
        public int PendingReviews { get; set; }

        public decimal TodayRevenue { get; set; }
        public decimal MonthRevenue { get; set; }
        public decimal TotalRevenue { get; set; }

        // Biểu đồ doanh thu theo ngày (14 ngày gần nhất)
        public List<string> DailyLabels { get; set; } = new List<string>();
        public List<decimal> DailyRevenues { get; set; } = new List<decimal>();
        public List<int> DailyOrderCounts { get; set; } = new List<int>();

        // Biểu đồ doanh thu theo tháng (12 tháng gần nhất)
        public List<string> MonthlyLabels { get; set; } = new List<string>();
        public List<decimal> MonthlyRevenues { get; set; } = new List<decimal>();
        public List<int> MonthlyOrderCounts { get; set; } = new List<int>();

        // Thống kê trạng thái đơn hàng cho biểu đồ tròn
        public List<string> StatusLabels { get; set; } = new List<string>();
        public List<int> StatusCounts { get; set; } = new List<int>();

        // Sản phẩm bán chạy & đơn hàng gần đây
        public List<TopProductItem> TopProducts { get; set; } = new List<TopProductItem>();
        public List<Order> RecentOrders { get; set; } = new List<Order>();
    }

    public class TopProductItem
    {
        public int ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string CategoryName { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int SoldQuantity { get; set; }
        public decimal Revenue { get; set; }
    }

    public class ReportViewModel
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string GroupBy { get; set; }

        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal AverageOrderValue { get; set; }

        public List<ReportPeriodRow> PeriodRows { get; set; } = new List<ReportPeriodRow>();
        public List<TopProductItem> TopProducts { get; set; } = new List<TopProductItem>();
    }

    public class ReportPeriodRow
    {
        public string Label { get; set; }
        public int OrderCount { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal Revenue { get; set; }
    }
}
