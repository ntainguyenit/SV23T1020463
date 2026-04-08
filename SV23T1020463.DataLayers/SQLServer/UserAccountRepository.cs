using Dapper;
using Microsoft.Data.SqlClient;
using SV23T1020463.DataLayers.Interfaces;
using SV23T1020463.Models.Security;

namespace SV23T1020463.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp xử lý thao tác dữ liệu xác thực tài khoản (Dựa trên bảng Employees)
    /// </summary>
    public class UserAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public UserAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Kiểm tra xem tên đăng nhập và mật khẩu có hợp lệ không.
        /// Trả về thông tin tài khoản nếu đúng, ngược lại trả về null.
        /// </summary>
        /// <param name="userName">Email nhân viên</param>
        /// <param name="password">Mật khẩu (đã mã hóa)</param>
        /// <returns></returns>
        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT 
                    CAST(EmployeeID AS NVARCHAR(50)) AS UserId, 
                    Email AS UserName, 
                    FullName AS DisplayName, 
                    Email AS Email, 
                    Photo AS Photo, 
                    RoleNames AS RoleNames
                FROM Employees 
                WHERE Email = @Email AND Password = @Password AND IsWorking = 1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new
            {
                Email = userName,
                Password = password
            });
        }

        /// <summary>
        /// Đổi mật khẩu của tài khoản trong CSDL
        /// </summary>
        /// <param name="userName">Email nhân viên</param>
        /// <param name="password">Mật khẩu mới (đã mã hóa)</param>
        /// <returns></returns>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Employees 
                SET Password = @Password 
                WHERE Email = @Email";

            int rowsAffected = await connection.ExecuteAsync(sql, new
            {
                Email = userName,
                Password = password
            });

            return rowsAffected > 0;
        }
    }
}