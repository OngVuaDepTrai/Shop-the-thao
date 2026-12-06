using System;
using System.Collections.Generic;
using System.Linq;

namespace ShopTheThao.ViewModels
{
    // Thông tin phân trang dùng chung cho partial _Pager
    public interface IPagination
    {
        int Page { get; }
        int PageSize { get; }
        int TotalItems { get; }
        int TotalPages { get; }
    }

    public class PagedList<T> : IPagination
    {
        public const int DefaultPageSize = 10;

        public List<T> Items { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }

        public int TotalPages
        {
            get { return PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalItems / (double)PageSize)); }
        }

        public int FirstItemNumber
        {
            get { return TotalItems == 0 ? 0 : (Page - 1) * PageSize + 1; }
        }

        public int LastItemNumber
        {
            get { return Math.Min(Page * PageSize, TotalItems); }
        }

        // query phải được OrderBy trước khi gọi (EF yêu cầu khi Skip/Take)
        public static PagedList<T> Create(IQueryable<T> orderedQuery, int page, int pageSize = DefaultPageSize)
        {
            var total = orderedQuery.Count();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));

            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;

            return new PagedList<T>
            {
                Items = orderedQuery.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalItems = total
            };
        }
    }
}
