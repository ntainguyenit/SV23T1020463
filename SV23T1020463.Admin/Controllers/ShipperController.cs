using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Common;
using SV23T1020463.Models.Partner;
using System.Text.Json;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin và các nghiệp vụ liên quan đến Người giao hàng (Shipper)
    /// </summary>
    [Authorize]
    public class ShipperController : Controller
    {
        private const string SHIPPER_SEARCH = "ShipperSearchInput";

        /// <summary>
        /// Hiển thị danh sách người giao hàng, có hỗ trợ tìm kiếm và phân trang
        /// </summary>
        /// <returns>Giao diện danh sách người giao hàng</returns>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "")
        {
            PaginationSearchInput? input = null;
            var sessionString = HttpContext.Session.GetString(SHIPPER_SEARCH);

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

            HttpContext.Session.SetString(SHIPPER_SEARCH, JsonSerializer.Serialize(input));

            var data = await PartnerDataService.ListShippersAsync(input);
            ViewBag.SearchValue = input.SearchValue;

            return View(data);
        }

        /// <summary>
        /// Hiển thị giao diện bổ sung người giao hàng mới.
        /// Sử dụng chung View "Edit" để tối ưu hóa code giao diện.
        /// </summary>
        /// <returns>Giao diện nhập liệu thông tin người giao hàng</returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";
            var model = new Shipper() { ShipperID = 0 }; // Tạo đối tượng rỗng
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị giao diện cập nhật thông tin của một người giao hàng đã có trong hệ thống
        /// </summary>
        /// <param name="id">Mã của người giao hàng cần cập nhật</param>
        /// <returns>Giao diện nhập liệu kèm theo dữ liệu hiện tại của người giao hàng</returns>
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin người giao hàng";

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null) return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Xử lý lưu dữ liệu người giao hàng vào cơ sở dữ liệu.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Shipper data)
        {
            if (string.IsNullOrWhiteSpace(data.ShipperName))
                ModelState.AddModelError(nameof(data.ShipperName), "Vui lòng nhập tên người giao hàng");

            if (string.IsNullOrWhiteSpace(data.Phone))
                ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.ShipperID == 0 ? "Bổ sung người giao hàng" : "Cập nhật thông tin người giao hàng";
                return View("Edit", data);
            }

            if (data.ShipperID == 0)
            {
                await PartnerDataService.AddShipperAsync(data);
            }
            else
            {
                await PartnerDataService.UpdateShipperAsync(data);
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị giao diện cảnh báo và xác nhận trước khi xóa một người giao hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.CanDelete = !await PartnerDataService.IsUsedShipperAsync(id);
            return View(model);
        }

        /// <summary>
        /// Thực thi lệnh xóa người giao hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy)
        {
            await PartnerDataService.DeleteShipperAsync(id);
            return RedirectToAction("Index");
        }
    }
}