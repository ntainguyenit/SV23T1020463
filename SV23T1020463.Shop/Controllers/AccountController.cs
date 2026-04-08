using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;

namespace SV23T1020463.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string returnUrl = "")
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);
                return RedirectToAction("Index", "Home");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string email = "", string password = "", string returnUrl = "")
        {
            ViewBag.Email = email;
            ViewBag.ReturnUrl = returnUrl; 

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập email và mật khẩu!");
                return View();
            }

            string hashedPassword = CryptHelper.HashMD5(password);

            var customer = await PartnerDataService.AuthenticateCustomerAsync(email, hashedPassword);

            if (customer == null)
            {
                ModelState.AddModelError("Error", "Email hoặc mật khẩu không đúng, hoặc tài khoản đang bị khóa!");
                return View();
            }

            var userData = new WebCustomerData()
            {
                CustomerID = customer.CustomerID,
                CustomerName = customer.CustomerName ?? "",
                Email = customer.Email,
                Address = customer.Address ?? ""
            };

            var principal = userData.CreatePrincipal();
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            TempData["SuccessMsg"] = "Đăng nhập thành công!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(string customerName, string phone, string email, string address, string province, string password, string confirmPassword)
        {
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            ViewBag.CustomerName = customerName;
            ViewBag.Phone = phone;
            ViewBag.Email = email;
            ViewBag.Address = address;
            ViewBag.Province = province;

            if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ Tên, Email và Mật khẩu!");
                return View();
            }
            if (password != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp!");
                return View();
            }

            if (string.IsNullOrWhiteSpace(province))
            {
                ModelState.AddModelError("Error", "Vui lòng chọn Tỉnh/Thành phố!");
                return View();
            }

            bool isEmailValid = await PartnerDataService.ValidateCustomerEmailAsync(email, 0);
            if (!isEmailValid)
            {
                ModelState.AddModelError("Error", "Email này đã được sử dụng. Vui lòng chọn email khác!");
                return View();
            }

            var newData = new SV23T1020463.Models.Partner.Customer()
            {
                CustomerName = customerName,
                ContactName = customerName, 
                Phone = phone ?? "",
                Email = email,
                Address = address ?? "",
                Province = province, 
                Password = CryptHelper.HashMD5(password),
                IsLocked = false
            };

            int newId = await PartnerDataService.AddCustomerAsync(newData);

            if (newId > 0)
            {
                TempData["SuccessMsg"] = "Đăng ký tài khoản thành công!";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError("Error", "Có lỗi xảy ra trong quá trình đăng ký. Vui lòng thử lại!");
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            var customer = await PartnerDataService.GetCustomerAsync(userData.CustomerID);
            if (customer == null) return RedirectToAction("Login");

            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> Profile(string customerName, string phone, string address, string province)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            var customer = await PartnerDataService.GetCustomerAsync(userData.CustomerID);
            if (customer == null) return RedirectToAction("Login");

            customer.CustomerName = customerName ?? "";
            customer.ContactName = customerName ?? "";
            customer.Phone = phone ?? "";
            customer.Address = address ?? "";
            customer.Province = province ?? "";

            bool result = await PartnerDataService.UpdateCustomerAsync(customer);

            if (result)
            {
                var newUserData = new WebCustomerData()
                {
                    CustomerID = customer.CustomerID,
                    CustomerName = customer.CustomerName,
                    Email = customer.Email,
                    Address = customer.Address
                };
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, newUserData.CreatePrincipal());

                TempData["Message"] = "Cập nhật hồ sơ thành công!";
            }
            else
            {
                TempData["Error"] = "Cập nhật thất bại. Vui lòng thử lại!";
            }

            return RedirectToAction("Profile");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin mật khẩu!");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu mới không khớp!");
                return View();
            }

            var customer = await PartnerDataService.GetCustomerAsync(userData.CustomerID);
            if (customer == null) return RedirectToAction("Login");

            if (customer.Password != CryptHelper.HashMD5(oldPassword))
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không chính xác!");
                return View();
            }

            customer.Password = CryptHelper.HashMD5(newPassword);
            bool result = await PartnerDataService.UpdateCustomerAsync(customer);

            if (result)
            {
                TempData["Message"] = "Đã đổi mật khẩu thành công!";

                return RedirectToAction("ChangePassword");
            }

            ModelState.AddModelError("Error", "Đổi mật khẩu thất bại!");
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear(); 
            return RedirectToAction("Login");
        }
    }
}