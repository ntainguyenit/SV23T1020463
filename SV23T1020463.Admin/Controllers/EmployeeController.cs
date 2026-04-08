using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Common;
using SV23T1020463.Models;
using System.Text.Json;
using SV23T1020463.Models.HR;
using Microsoft.AspNetCore.Authorization;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin và các nghiệp vụ liên quan đến Nhân viên (Employee)
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Administrator}")]
    public class EmployeeController : Controller
    {
        private const string EMPLOYEE_SEARCH = "EmployeeSearchInput";

        /// <summary>
        /// Hiển thị danh sách nhân viên (Search + Paging)
        /// </summary>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "")
        {
            PaginationSearchInput? input = null;
            var sessionString = HttpContext.Session.GetString(EMPLOYEE_SEARCH);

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

            if (HttpContext.Request.Query.ContainsKey("searchValue")
                || HttpContext.Request.Query.ContainsKey("page"))
            {
                input.Page = HttpContext.Request.Query.ContainsKey("page") ? page : 1;
                input.SearchValue = searchValue ?? "";
            }

            HttpContext.Session.SetString(
                EMPLOYEE_SEARCH,
                JsonSerializer.Serialize(input)
            );

            var data = await HRDataService.ListEmployeesAsync(input);
            ViewBag.SearchValue = input.SearchValue;

            return View(data);
        }

        /// <summary>
        /// Bổ sung nhân viên
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";

            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };

            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật thông tin nhân viên
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";

            var model = await HRDataService.GetEmployeeAsync(id);

            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu thông tin nhân viên (dùng chung cho cả Create và Edit)
        /// </summary>
        /// <param name="data"></param>
        /// <param name="uploadPhoto"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0
                    ? "Bổ sung nhân viên"
                    : "Cập nhật thông tin nhân viên";

                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName),
                        "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email),
                        "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(
                            data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email),
                        "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                if (uploadPhoto != null)
                {
                    var fileName =
                        $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";

                    var filePath = Path.Combine(
                        ApplicationContext.WWWRootPath,
                        "images/employees",
                        fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError(string.Empty,
                    "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng kiểm tra dữ liệu hoặc thử lại sau");

                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa nhân viên
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult Delete(int id = 0)
        {
            ViewBag.Title = "Xóa nhân viên";
            return View();
        }

        [HttpPost]
        public IActionResult Delete(int id, string dummy)
        {
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Thay đổi mật khẩu của nhân viên
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ChangePassword(int id)
        {
            ViewBag.Title = "Thay đổi mật khẩu";
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(int id,
            string newPassword,
            string confirmPassword)
        {
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Phân quyền cho nhân viên
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ChangeRole(int id)
        {
            ViewBag.Title = "Phân quyền nhân viên";
            return View();
        }

        [HttpPost]
        public IActionResult ChangeRole(int id, string roleID)
        {
            return RedirectToAction("Index");
        }
    }
}