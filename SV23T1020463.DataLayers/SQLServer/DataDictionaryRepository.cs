using Dapper;
using Microsoft.Data.SqlClient;
using SV23T1020463.DataLayers.Interfaces;
using SV23T1020463.Models.Common;

namespace SV23T1020463.DataLayers.SQLServer
{
    public class Province
    {
        public string ProvinceName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Lớp lấy các dữ liệu từ điển, danh mục tĩnh (như Tỉnh thành)
    /// </summary>
    public class DataDictionaryRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        public DataDictionaryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ Tỉnh/Thành phố
        /// </summary>
        public async Task<List<Province>> ListAsync() 
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT ProvinceName FROM Provinces ORDER BY ProvinceName";

            var data = await connection.QueryAsync<Province>(sql);
            return data.ToList();
        }
    }
}