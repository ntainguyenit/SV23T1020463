using Dapper;
using Microsoft.Data.SqlClient;
using SV23T1020463.DataLayers.Interfaces;
using ProvinceModel = SV23T1020463.Models.DataDictionary.Province;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SV23T1020463.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho bảng Province (Tỉnh/Thành)
    /// </summary>
    public class ProvinceRepository : IDataDictionaryRepository<ProvinceModel>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Hàm khởi tạo nhận vào chuỗi kết nối CSDL
        /// </summary>
        /// <param name="connectionString"></param>
        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Hàm hỗ trợ mở kết nối đến SQL Server
        /// </summary>
        private IDbConnection OpenConnection()
        {
            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();
            return connection;
        }

        /// <summary>
        /// Lấy danh sách tất cả các Tỉnh/Thành
        /// </summary>
        public async Task<List<ProvinceModel>> ListAsync()
        {
            List<ProvinceModel> data = new List<ProvinceModel>();

            using (var connection = OpenConnection())
            {
                var sql = "SELECT ProvinceName FROM Provinces ORDER BY ProvinceName";
                data = (await connection.QueryAsync<ProvinceModel>(sql: sql, commandType: CommandType.Text)).ToList();
            }

            return data;
        }
    }
}