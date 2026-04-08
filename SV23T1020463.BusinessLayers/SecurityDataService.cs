using SV23T1020463.DataLayers.Interfaces;
using SV23T1020463.DataLayers.SQLServer;
using SV23T1020463.Models.Security;

namespace SV23T1020463.BusinessLayers
{
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository userAccountDB;

        static SecurityDataService()
        {
            userAccountDB = new UserAccountRepository(Configuration.ConnectionString);
        }
        /// <summary>
        /// Xác thực tài khoản người dùng dựa trên tên đăng nhập và mật khẩu.
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public static async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            return await userAccountDB.AuthorizeAsync(userName, password);
        }
        /// <summary>
        /// Đổi mật khẩu của tài khoản người dùng
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="oldPassword"></param>
        /// <param name="newPassword"></param>
        /// <returns></returns>
        public static async Task<bool> ChangePasswordAsync(string userName, string oldPassword, string newPassword)
        {
            var user = await userAccountDB.AuthorizeAsync(userName, oldPassword);
            if (user == null)
                return false;

            return await userAccountDB.ChangePasswordAsync(userName, newPassword);
        }
    }
}