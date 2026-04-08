using SV23T1020463.Models.Common;

namespace SV23T1020463.Models.Catalog
{
    /// <summary>
    /// Lưu giữ các điều kiện tìm kiếm mặt hàng
    /// </summary>
    public class ProductSearchInput : PaginationSearchInput
    {
        public int CategoryID { get; set; } = 0;
        public int SupplierID { get; set; } = 0;
        public decimal MinPrice { get; set; } = 0;
        public decimal MaxPrice { get; set; } = 0;
    }
}