using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Common;
using SV23T1020463.Models.Partner;
using System.Text.Json;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin Nhà cung cấp (Supplier)
    /// </summary>
    [Authorize]
    public class SupplierController : Controller
    {
        private const string SUPPLIER_SEARCH = "SupplierSearchInput";

        /// <summary>
        /// Hiển thị danh sách nhà cung cấp, có hỗ trợ tìm kiếm và phân trang
        /// </summary>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "")
        {
            PaginationSearchInput? input = null;
            var sessionString = HttpContext.Session.GetString(SUPPLIER_SEARCH);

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

            HttpContext.Session.SetString(SUPPLIER_SEARCH, JsonSerializer.Serialize(input));

            var data = await PartnerDataService.ListSuppliersAsync(input);
            ViewBag.SearchValue = input.SearchValue;

            return View(data);
        }

        /// <summary>
        /// Hiển thị giao diện bổ sung nhà cung cấp mới.
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhà cung cấp";
            var model = new Supplier() { SupplierID = 0 }; // Truyền model rỗng
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị giao diện cập nhật thông tin của một nhà cung cấp đã có
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật nhà cung cấp";

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Xử lý lưu dữ liệu nhà cung cấp vào cơ sở dữ liệu.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Supplier data)
        {
            if (string.IsNullOrWhiteSpace(data.SupplierName))
                ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên nhà cung cấp");

            if (string.IsNullOrWhiteSpace(data.ContactName))
                ModelState.AddModelError(nameof(data.ContactName), "Vui lòng nhập tên giao dịch");

            if (string.IsNullOrWhiteSpace(data.Phone))
                ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập địa chỉ email");

            if (string.IsNullOrWhiteSpace(data.Province))
                ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn Tỉnh/Thành phố");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.SupplierID == 0 ? "Bổ sung nhà cung cấp" : "Cập nhật nhà cung cấp";
                return View("Edit", data);
            }

            if (string.IsNullOrWhiteSpace(data.Address)) data.Address = "";

            if (data.SupplierID == 0)
            {
                await PartnerDataService.AddSupplierAsync(data);
            }
            else
            {
                await PartnerDataService.UpdateSupplierAsync(data);
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị giao diện xác nhận trước khi xóa một nhà cung cấp
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa nhà cung cấp";

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.CanDelete = !await PartnerDataService.IsUsedSupplierAsync(id);
            return View(model);
        }

        /// <summary>
        /// Thực thi lệnh xóa nhà cung cấp khỏi cơ sở dữ liệu sau khi người dùng đã xác nhận
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy)
        {
            await PartnerDataService.DeleteSupplierAsync(id);
            return RedirectToAction("Index");
        }
    }
}