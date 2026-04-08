using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Catalog;
using SV23T1020463.Models.Common;
using System.Text.Json;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin và các nghiệp vụ liên quan đến Loại hàng (Category)
    /// </summary>
    [Authorize]
    public class CategoryController : Controller
    {
        private const string CATEGORY_SEARCH = "CategorySearchInput";

        /// <summary>
        /// Hiển thị danh sách loại hàng, có hỗ trợ tìm kiếm và phân trang
        /// </summary>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "")
        {
            PaginationSearchInput? input = null;
            var sessionString = HttpContext.Session.GetString(CATEGORY_SEARCH);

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

            HttpContext.Session.SetString(CATEGORY_SEARCH, JsonSerializer.Serialize(input));

            var data = await CatalogDataService.ListCategoriesAsync(input);
            ViewBag.SearchValue = input.SearchValue;

            return View(data);
        }

        /// <summary>
        /// Tạo mới một loại hàng
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung loại hàng";
            return View("Edit", new Category());
        }

        /// <summary>
        /// Cập nhật thông tin một loại hàng
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin loại hàng";

            var data = await CatalogDataService.GetCategoryAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            return View(data);
        }

        /// <summary>
        /// Xử lý lưu thông tin một loại hàng (cả tạo mới và cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(int categoryID, string categoryName, string description)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ModelState.AddModelError("CategoryName", "Tên loại hàng không được để trống");
                ViewBag.Title = categoryID == 0 ? "Bổ sung loại hàng" : "Cập nhật thông tin loại hàng";

                return View("Edit", new Category { CategoryID = categoryID, CategoryName = categoryName, Description = description });
            }

            var data = new Category()
            {
                CategoryID = categoryID,
                CategoryName = categoryName,
                Description = description ?? ""
            };

            if (categoryID == 0)
            {
                await CatalogDataService.AddCategoryAsync(data);
            }
            else
            {
                await CatalogDataService.UpdateCategoryAsync(data);
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Xác nhận xóa một loại hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa loại hàng";

            var data = await CatalogDataService.GetCategoryAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy)
        {
            await CatalogDataService.DeleteCategoryAsync(id);
            return RedirectToAction("Index");
        }
    }
}