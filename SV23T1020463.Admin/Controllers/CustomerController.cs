using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Common;
using SV23T1020463.Models.Partner;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin và các nghiệp vụ liên quan đến Khách hàng (Customer)
    /// </summary>
    [Authorize]
    public class CustomerController : Controller
    {
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";

        /// <summary>
        /// Hiển thị danh sách khách hàng, có hỗ trợ tìm kiếm, phân trang và lưu trạng thái Session
        /// </summary>
        /// <returns>Giao diện danh sách khách hàng</returns>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "")
        {
            PaginationSearchInput? input = null;
            var sessionString = HttpContext.Session.GetString(CUSTOMER_SEARCH);

            if (!string.IsNullOrEmpty(sessionString))
            {
                input = JsonSerializer.Deserialize<PaginationSearchInput>(sessionString);
            }

            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }

            if (HttpContext.Request.Query.ContainsKey("searchValue") || HttpContext.Request.Query.ContainsKey("page"))
            {
                input.Page = HttpContext.Request.Query.ContainsKey("page") ? page : 1;
                input.SearchValue = searchValue ?? "";
            }

            HttpContext.Session.SetString(CUSTOMER_SEARCH, JsonSerializer.Serialize(input));

            var result = await PartnerDataService.ListCustomersAsync(input);

            ViewBag.SearchValue = input.SearchValue;

            return View(result);
        }

        /// <summary>
        /// Hiển thị giao diện bổ sung khách hàng mới.
        /// Sử dụng chung View "Edit" để tối ưu hóa việc quản lý giao diện.
        /// </summary>
        /// <returns>Giao diện nhập liệu thông tin khách hàng</returns>
        public IActionResult Create()
        {
            var model = new Customer()
            {
                CustomerID = 0,
                IsLocked = false
            };
            ViewBag.Title = "Bổ sung khách hàng";
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị giao diện cập nhật thông tin của một khách hàng đã có trong hệ thống
        /// </summary>
        /// <param name="id">Mã của khách hàng cần cập nhật</param>
        /// <returns>Giao diện nhập liệu kèm theo dữ liệu hiện tại của khách hàng</returns>
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Xử lý lưu dữ liệu khách hàng vào cơ sở dữ liệu.
        /// Action này dùng chung cho cả chức năng Thêm mới (Create) và Cập nhật (Edit).
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng từ form</param>
        /// <returns>Chuyển hướng về trang danh sách khách hàng (Index)</returns>
        [HttpPost]
        public async Task<IActionResult> Save(Customer data)
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bổ sung khách hàng" : "Cập nhật thông tin khách hàng";

                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên khách hàng");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
                else if (!await PartnerDataService.ValidateCustomerEmailAsync(data.Email, data.CustomerID))
                    ModelState.AddModelError(nameof(data.Email), "Email này đã được sử dụng");

                if (string.IsNullOrEmpty(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn Tỉnh/Thành");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                if (string.IsNullOrWhiteSpace(data.ContactName)) data.ContactName = data.CustomerName;
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";

                if (data.CustomerID == 0)
                {
                    await PartnerDataService.AddCustomerAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau.");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Hiển thị giao diện xác nhận xóa hoặc thực thi lệnh xóa khách hàng
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>Giao diện xác nhận xóa hoặc danh sách khách hàng</returns>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = !await PartnerDataService.IsUsedCustomerAsync(id);
            return View(model);
        }

        /// <summary>
        /// Hiển thị giao diện đặt lại mật khẩu cho khách hàng (dành cho Admin quản lý)
        /// </summary>
        /// <param name="id">Mã khách hàng cần đổi mật khẩu</param>
        /// <returns>Giao diện nhập mật khẩu mới</returns>
        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            ViewBag.Title = "Đặt lại mật khẩu khách hàng";

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Xử lý lưu mật khẩu mới của khách hàng vào hệ thống
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <param name="newPassword">Mật khẩu mới</param>
        /// <param name="confirmPassword">Mật khẩu xác nhận (phải trùng khớp với mật khẩu mới)</param>
        /// <returns>Chuyển hướng về trang danh sách (Index)</returns>
        [HttpPost]
        public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
        {
            ViewBag.Title = "Đặt lại mật khẩu khách hàng";

            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");
            else if (newPassword.Length < 6)
                ModelState.AddModelError("newPassword", "Mật khẩu phải có ít nhất 6 ký tự");

            if (string.IsNullOrWhiteSpace(confirmPassword))
                ModelState.AddModelError("confirmPassword", "Vui lòng xác nhận mật khẩu");

            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View(customer);

            using (var md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(newPassword);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                customer.Password = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }

            await PartnerDataService.UpdateCustomerAsync(customer);

            return RedirectToAction("Index");
        }
    }
}