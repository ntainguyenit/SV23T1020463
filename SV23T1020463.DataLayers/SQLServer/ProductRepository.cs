using Dapper;
using Microsoft.Data.SqlClient;
using SV23T1020463.DataLayers.Interfaces;
using SV23T1020463.Models.Catalog;
using SV23T1020463.Models.Common;

namespace SV23T1020463.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thao tác dữ liệu với bảng Products, ProductAttributes và ProductPhotos
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }
        /// <summary>
        /// Lấy giá cao nhất của mặt hàng trong một nhóm mặt hàng
        /// </summary>
        /// <param name="categoryID"></param>
        /// <returns></returns>
        public async Task<decimal> GetMaxPriceAsync(int categoryID = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT ISNULL(MAX(Price), 0) FROM Products WHERE (@CategoryID = 0 OR CategoryID = @CategoryID)";
            return await connection.ExecuteScalarAsync<decimal>(sql, new { CategoryID = categoryID });
        }

        /// <summary>
        /// Bổ sung một mặt hàng mới vào CSDL
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Products (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                VALUES (@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                SELECT CAST(SCOPE_IDENTITY() as int);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Xóa mặt hàng theo mã ID
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Products WHERE ProductID = @ProductID";
            int rowsAffected = await connection.ExecuteAsync(sql, new { ProductID = productID });
            return rowsAffected > 0;
        }

        /// <summary>
        /// Lấy chi tiết thông tin của một mặt hàng theo mã ID (trả về null nếu không có)
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Products WHERE ProductID = @ProductID";
            return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { ProductID = productID });
        }

        /// <summary>
        /// Kiểm tra mặt hàng có dữ liệu liên quan không (đã từng được bán trong chi tiết đơn hàng nào chưa)
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS(SELECT * FROM OrderDetails WHERE ProductID = @ProductID)
                    SELECT 1
                ELSE
                    SELECT 0";
            return await connection.ExecuteScalarAsync<bool>(sql, new { ProductID = productID });
        }

        /// <summary>
        /// Lấy danh sách mặt hàng theo điều kiện tìm kiếm, có phân trang
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            var result = new PagedResult<Product> { Page = input.Page, PageSize = input.PageSize };
            string searchValue = string.IsNullOrWhiteSpace(input.SearchValue) ? "" : $"%{input.SearchValue}%";

            using var connection = new SqlConnection(_connectionString);

            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Products 
                WHERE (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                  AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                  AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                  AND (Price >= @MinPrice)
                  AND (@MaxPrice = 0 OR Price <= @MaxPrice)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new
            {
                SearchValue = searchValue,
                CategoryID = input.CategoryID,
                SupplierID = input.SupplierID,
                MinPrice = input.MinPrice,
                MaxPrice = input.MaxPrice
            });

            if (result.RowCount > 0)
            {
                string sqlList = @"
                    SELECT * FROM Products 
                    WHERE (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                      AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                      AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                      AND (Price >= @MinPrice)
                      AND (@MaxPrice = 0 OR Price <= @MaxPrice)
                    ORDER BY ProductName";

                if (input.PageSize > 0)
                    sqlList += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                var data = await connection.QueryAsync<Product>(sqlList, new
                {
                    SearchValue = searchValue,
                    CategoryID = input.CategoryID,
                    SupplierID = input.SupplierID,
                    MinPrice = input.MinPrice,
                    MaxPrice = input.MaxPrice,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });
                result.DataItems = data.ToList();
            }

            return result;
        }

        /// <summary>
        /// Cập nhật thông tin của một mặt hàng
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Products
                SET ProductName = @ProductName,
                    ProductDescription = @ProductDescription,
                    SupplierID = @SupplierID,
                    CategoryID = @CategoryID,
                    Unit = @Unit,
                    Price = @Price,
                    Photo = @Photo,
                    IsSelling = @IsSelling
                WHERE ProductID = @ProductID";
            int rowsAffected = await connection.ExecuteAsync(sql, data);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Bổ sung một thuộc tính mới cho mặt hàng (trả về mã ID của thuộc tính vừa thêm)
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ProductAttributes (ProductID, AttributeName, AttributeValue, DisplayOrder)
                VALUES (@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                SELECT CAST(SCOPE_IDENTITY() as bigint);";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        /// <summary>
        /// Xóa một thuộc tính của mặt hàng theo mã ID
        /// </summary>
        /// <param name="attributeID"></param>
        /// <returns></returns>
        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM ProductAttributes WHERE AttributeID = @AttributeID";
            return await connection.ExecuteAsync(sql, new { AttributeID = attributeID }) > 0;
        }

        /// <summary>
        /// Lấy chi tiết thông tin của một thuộc tính mặt hàng theo mã ID (trả về null nếu không có)
        /// </summary>
        /// <param name="attributeID"></param>
        /// <returns></returns>
        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductAttributes WHERE AttributeID = @AttributeID";
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { AttributeID = attributeID });
        }

        /// <summary>
        /// Lấy danh sách thuộc tính của một mặt hàng theo mã mặt hàng
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductAttributes WHERE ProductID = @ProductID ORDER BY DisplayOrder";
            var data = await connection.QueryAsync<ProductAttribute>(sql, new { ProductID = productID });
            return data.ToList();
        }

        /// <summary>
        /// Cập nhật thông tin của một thuộc tính mặt hàng
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ProductAttributes 
                SET AttributeName = @AttributeName, AttributeValue = @AttributeValue, DisplayOrder = @DisplayOrder
                WHERE AttributeID = @AttributeID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Bổ sung một ảnh mới cho mặt hàng (trả về mã ID của ảnh vừa thêm)
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ProductPhotos (ProductID, Photo, Description, DisplayOrder, IsHidden)
                VALUES (@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                SELECT CAST(SCOPE_IDENTITY() as bigint);";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        /// <summary>
        /// Xóa một ảnh của mặt hàng theo mã ID
        /// </summary>
        /// <param name="photoID"></param>
        /// <returns></returns>
        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM ProductPhotos WHERE PhotoID = @PhotoID";
            return await connection.ExecuteAsync(sql, new { PhotoID = photoID }) > 0;
        }

        /// <summary>
        /// Lấy chi tiết thông tin của một ảnh mặt hàng theo mã ID (trả về null nếu không có)
        /// </summary>
        /// <param name="photoID"></param>
        /// <returns></returns>
        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductPhotos WHERE PhotoID = @PhotoID";
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { PhotoID = photoID });
        }

        /// <summary>
        /// Lấy danh sách ảnh của một mặt hàng theo mã mặt hàng
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductPhotos WHERE ProductID = @ProductID ORDER BY DisplayOrder";
            var data = await connection.QueryAsync<ProductPhoto>(sql, new { ProductID = productID });
            return data.ToList();
        }

        /// <summary>
        /// Cập nhật thông tin của một ảnh mặt hàng
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ProductPhotos 
                SET Photo = @Photo, Description = @Description, DisplayOrder = @DisplayOrder, IsHidden = @IsHidden
                WHERE PhotoID = @PhotoID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }
    }
}