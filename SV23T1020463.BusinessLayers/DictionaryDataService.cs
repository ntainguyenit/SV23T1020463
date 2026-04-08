using SV23T1020463.DataLayers.Interfaces;
using SV23T1020463.Models.DataDictionary;

namespace SV23T1020463.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến từ điển dữ liệu
    /// </summary>
    public static class DictionaryDataService
    {
        private static readonly IDataDictionaryRepository<Province> provinceDB;

        /// <summary>
        /// Hàm khởi tạo tĩnh để khởi tạo các đối tượng cần thiết cho lớp DictionaryDataService
        /// </summary>
        static DictionaryDataService()
        {
            provinceDB = (IDataDictionaryRepository<Province>)new SV23T1020463.DataLayers.SQLServer.ProvinceRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Lấy danh sách tỉnh thành
        /// </summary>
        public static async Task<List<Province>> ListProvincesAsync()
        {
            return await provinceDB.ListAsync();
        }
    }
}