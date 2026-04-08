using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Common;
using SV23T1020463.Models.Catalog;
using Microsoft.Extensions.Configuration;

namespace SV23T1020463.Shop.Controllers
{
    public class ProductController : Controller
    {
        private readonly IConfiguration _config;

        public ProductController(IConfiguration config)
        {
            _config = config;
        }

        /// <summary>
        /// Hiển thị danh sách mặt hàng, hỗ trợ lọc theo loại hàng, tên hàng và khoảng giá. Kết quả có phân trang.
        /// </summary>
        /// <param name="categoryID"></param>
        /// <param name="searchValue"></param>
        /// <param name="minPrice"></param>
        /// <param name="maxPrice"></param>
        /// <param name="priceRange"></param>
        /// <param name="page"></param>
        /// <returns></returns>
        public async Task<IActionResult> Index(int categoryID = 0, string searchValue = "", decimal minPrice = 0, decimal maxPrice = 0, string priceRange = "", int page = 1)
        {
            int pageSize = _config.GetValue<int>("PageSize", 12);

            if (!string.IsNullOrEmpty(priceRange))
            {
                switch (priceRange)
                {
                    case "under5": minPrice = 0; maxPrice = 5000000; break;
                    case "5to10": minPrice = 5000000; maxPrice = 10000000; break;
                    case "10to20": minPrice = 10000000; maxPrice = 20000000; break;
                    case "above20": minPrice = 20000000; maxPrice = 0; break; 
                }
            }

            if (minPrice < 0) minPrice = 0;
            if (maxPrice > 0 && maxPrice < minPrice) maxPrice = minPrice + 100000; 

            ViewBag.RealMaxPrice = await CatalogDataService.GetMaxPriceAsync(categoryID);

            var productInput = new ProductSearchInput()
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue ?? "",
                CategoryID = categoryID,
                SupplierID = 0, 
                MinPrice = minPrice, 
                MaxPrice = maxPrice  
            };
            var data = await CatalogDataService.ListProductsAsync(productInput);

            var categoryInput = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            };
            var categoriesData = await CatalogDataService.ListCategoriesAsync(categoryInput);
            ViewBag.Categories = categoriesData.DataItems;

            ViewBag.CategoryID = categoryID;
            ViewBag.SearchValue = searchValue;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.PriceRange = priceRange; 

            return View(data);
        }

        /// <summary>
        /// Hiển thị chi tiết mặt hàng, bao gồm thông tin cơ bản, ảnh phụ và thuộc tính (nếu có)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> Details(int id = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View(product);
        }
    }
}