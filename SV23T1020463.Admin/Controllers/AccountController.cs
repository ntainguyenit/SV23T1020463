using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Security;

namespace SV23T1020463.Admin.Controllers
{
    [Authorize] 
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị trang đăng nhập cho người dùng
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous] 
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            return View();
        }

        /// <summary>
        /// Xử lý đăng nhập của người dùng
        /// </summary>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username = "", string password = "")
        {
            ViewBag.UserName = username; 

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập tên và mật khẩu!");
                return View();
            }

            string hashedPassword = CryptHelper.HashMD5(password);

            var userAccount = await SecurityDataService.AuthenticateAsync(username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không đúng!");
                return View();
            }

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName, 
                Email = userAccount.Email,
                Photo = string.IsNullOrEmpty(userAccount.Photo) ? "nophoto.png" : userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',').ToList()
            };

            var principal = userData.CreatePrincipal();

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            TempData["LoginSuccess"] = "Đã đăng nhập thành công!";

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Xử lý đăng xuất của người dùng
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Hiển thị trang thông báo lỗi khi người dùng không có quyền truy cập
        /// </summary>
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        /// <summary>
        /// Hiển thị trang thay đổi mật khẩu cho người dùng
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["Message"] = "Vui lòng nhập đầy đủ thông tin!";
                TempData["IsSuccess"] = false;
                return View();
            }

            if (newPassword != confirmPassword)
            {
                TempData["Message"] = "Xác nhận mật khẩu mới không khớp!";
                TempData["IsSuccess"] = false;
                return View();
            }

            string userName = User.GetUserData()?.UserName ?? "";

            string hashedOld = CryptHelper.HashMD5(oldPassword);
            string hashedNew = CryptHelper.HashMD5(newPassword);

            bool result = await SecurityDataService.ChangePasswordAsync(userName, hashedOld, hashedNew);

            if (result)
            {
                TempData["Message"] = "Thay đổi mật khẩu thành công!";
                TempData["IsSuccess"] = true;
                return View();
            }
            else
            {
                TempData["Message"] = "Mật khẩu cũ không chính xác!";
                TempData["IsSuccess"] = false;
                return View();
            }
        }
    }
}