using Dapper;
using Microsoft.Data.SqlClient;
using SV23T1020463.DataLayers.Interfaces;
using SV23T1020463.Models.Common;
using SV23T1020463.Models.Partner;

namespace SV23T1020463.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thao tác dữ liệu với bảng Customers trong CSDL SQL Server
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Bổ sung một khách hàng mới vào CSDL
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng cần thêm</param>
        /// <returns>Mã CustomerID của khách hàng vừa được sinh ra</returns>
        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Customers (CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
                VALUES (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, @IsLocked);
        
                SELECT @@IDENTITY;";

            // Nếu bạn dùng Dapper thì truyền trực tiếp data vào luôn, các thuộc tính sẽ tự map
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Xóa khách hàng theo mã ID
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Customers WHERE CustomerID = @CustomerID";

            int rowsAffected = await connection.ExecuteAsync(sql, new { CustomerID = id });
            return rowsAffected > 0;
        }

        /// <summary>
        /// Lấy chi tiết thông tin của một khách hàng theo mã ID
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Đối tượng Customer hoặc null nếu không tồn tại</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Customers WHERE CustomerID = @CustomerID";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { CustomerID = id });
        }

        /// <summary>
        /// Kiểm tra khách hàng có đang được sử dụng trong hệ thống hay không (ví dụ: đã từng đặt hàng)
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>True nếu đã từng đặt hàng, False nếu chưa</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS(SELECT * FROM Orders WHERE CustomerID = @CustomerID)
                    SELECT 1
                ELSE
                    SELECT 0";

            return await connection.ExecuteScalarAsync<bool>(sql, new { CustomerID = id });
        }

        /// <summary>
        /// Truy vấn và tìm kiếm khách hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả danh sách khách hàng và thông tin phân trang</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            // Tìm tương đối theo Tên khách hàng, Tên giao dịch hoặc Email
            string searchValue = string.IsNullOrWhiteSpace(input.SearchValue) ? "" : $"%{input.SearchValue}%";

            using var connection = new SqlConnection(_connectionString);

            // 1. Đếm tổng số dòng dữ liệu
            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Customers 
                WHERE (@SearchValue = N'') 
                   OR (CustomerName LIKE @SearchValue) 
                   OR (ContactName LIKE @SearchValue)
                   OR (Email LIKE @SearchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            // 2. Lấy danh sách phân trang
            if (result.RowCount > 0)
            {
                string sqlList = @"
                    SELECT * FROM Customers 
                    WHERE (@SearchValue = N'') 
                       OR (CustomerName LIKE @SearchValue) 
                       OR (ContactName LIKE @SearchValue)
                       OR (Email LIKE @SearchValue)
                    ORDER BY CustomerName";

                if (input.PageSize > 0)
                {
                    sqlList += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                }

                var data = await connection.QueryAsync<Customer>(sqlList, new
                {
                    SearchValue = searchValue,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

                result.DataItems = data.ToList();
            }

            return result;
        }

        /// <summary>
        /// Cập nhật thông tin của khách hàng
        /// </summary>
        /// <param name="data">Dữ liệu cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Customers 
                SET CustomerName = @CustomerName,
                    ContactName = @ContactName,
                    Province = @Province,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    Password = @Password,
                    IsLocked = @IsLocked
                WHERE CustomerID = @CustomerID";

            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        /// <summary>
        /// Kiểm tra địa chỉ Email có bị trùng lặp trong hệ thống không
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">Mã khách hàng (id = 0 khi tạo mới, id > 0 khi cập nhật)</param>
        /// <returns>True nếu hợp lệ (không trùng), False nếu Email đã bị người khác sử dụng</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            // Đếm số lượng khách hàng đang sử dụng email này, nhưng KHÁC VỚI id truyền vào
            string sql = @"
                SELECT COUNT(*) 
                FROM Customers 
                WHERE Email = @Email AND CustomerID <> @CustomerID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, CustomerID = id });

            // Nếu count == 0 tức là chưa có ai dùng => Hợp lệ (True)
            return count == 0;
        }

        public async Task<Customer?> AuthenticateAsync(string email, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT * FROM Customers 
                   WHERE Email = @Email AND Password = @Password AND IsLocked = 0";

            var parameters = new { Email = email, Password = password };

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, parameters);
        }
    }
}