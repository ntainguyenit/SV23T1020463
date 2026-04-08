using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Catalog;
using SV23T1020463.Models.Common;
using System.IO;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin Mặt hàng (Product), bao gồm Thuộc tính (Attribute) và Thư viện ảnh (Photo)
    /// </summary>
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "SearchProduct";

        /// <summary>
        /// Hiển thị giao diện danh sách mặt hàng, khởi tạo hoặc lấy lại trạng thái tìm kiếm từ Session
        /// </summary>
        /// <returns>Giao diện danh sách mặt hàng</returns>
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Quản lý Mặt hàng";

            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0
                };
            }

            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { PageSize = 1000 });
            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { PageSize = 1000 });

            ViewBag.Categories = categories.DataItems;
            ViewBag.Suppliers = suppliers.DataItems;

            return View(input);
        }

        /// <summary>
        /// Thực hiện tìm kiếm và lấy dữ liệu mặt hàng theo trang để hiển thị lên View
        /// </summary>
        /// <param name="input">Các tiêu chí tìm kiếm và phân trang</param>
        /// <returns>Kết quả danh sách mặt hàng đã lọc</returns>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.PageSize == 0) input.PageSize = ApplicationContext.PageSize;
            if (input.SearchValue == null) input.SearchValue = "";

            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            var data = await CatalogDataService.ListProductsAsync(input);
            return View(data);
        }

        /// <summary>
        /// Hiển thị form để nhập thông tin bổ sung một mặt hàng mới
        /// </summary>
        /// <returns>Giao diện Form thêm mới</returns>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";

            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { PageSize = 1000 });
            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { PageSize = 1000 });
            ViewBag.Categories = categories.DataItems;
            ViewBag.Suppliers = suppliers.DataItems;

            var model = new Product() { ProductID = 0, IsSelling = true, Photo = "nophoto.png" };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form để cập nhật thông tin của một mặt hàng đã có trong hệ thống
        /// </summary>
        /// <param name="id">Mã mặt hàng cần chỉnh sửa</param>
        /// <returns>Giao diện Form cập nhật kèm dữ liệu cũ</returns>
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";

            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { PageSize = 1000 });
            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { PageSize = 1000 });
            ViewBag.Categories = categories.DataItems;
            ViewBag.Suppliers = suppliers.DataItems;

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            if (string.IsNullOrEmpty(model.Photo)) model.Photo = "nophoto.png";

            return View(model);
        }

        /// <summary>
        /// Xử lý lưu thông tin mặt hàng vào cơ sở dữ liệu (Dành cho cả Thêm mới và Cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Product data, IFormFile? uploadPhoto)
        {
            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

            if (data.CategoryID == null || data.CategoryID == 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

            if (data.SupplierID == null || data.SupplierID == 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");

            if (data.Price <= 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán phải lớn hơn 0");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật thông tin mặt hàng";
                var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { PageSize = 1000 });
                var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { PageSize = 1000 });
                ViewBag.Categories = categories.DataItems;
                ViewBag.Suppliers = suppliers.DataItems;
                return View("Edit", data);
            }

            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            data.Photo = data.Photo ?? "nophoto.png";
            data.ProductDescription = data.ProductDescription ?? "";
            data.Unit = data.Unit ?? "";
            data.ProductName = data.ProductName ?? "";

            if (data.ProductID == 0)
            {
                await CatalogDataService.AddProductAsync(data);
                TempData["Message"] = "Bổ sung mặt hàng thành công!";
            }
            else
            {
                await CatalogDataService.UpdateProductAsync(data);
                TempData["Message"] = "Cập nhật thông tin mặt hàng thành công!";
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị giao diện cảnh báo và xác nhận trước khi xóa mặt hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);
            return View(model);
        }

        /// <summary>
        /// Thực thi lệnh xóa mặt hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy)
        {
            bool result = await CatalogDataService.DeleteProductAsync(id);

            if (result)
            {
                TempData["Message"] = "Xóa mặt hàng thành công!";
            }
            else
            {
                TempData["Message"] = "Không thể xóa mặt hàng này vì đang có dữ liệu liên quan!";
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Lấy danh sách các thuộc tính của mặt hàng để hiển thị
        /// </summary>
        public async Task<IActionResult> ListAttribute(int id)
        {
            var data = await CatalogDataService.ListAttributesAsync(id);
            return View(data);
        }

        /// <summary>
        /// Hiển thị giao diện để bổ sung hoặc cập nhật một thuộc tính cho mặt hàng
        /// </summary>
        public async Task<IActionResult> EditAttribute(int id, int attributeId = 0)
        {
            ViewBag.Title = attributeId == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";
            ViewBag.ProductID = id;

            var model = attributeId == 0 ? new ProductAttribute() { ProductID = id, DisplayOrder = 1 }
                                         : await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id = id });

            return View(model);
        }

        /// <summary>
        /// Xử lý lưu thông tin thuộc tính của mặt hàng vào CSDL
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");

            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";
                ViewBag.ProductID = data.ProductID;
                return View("EditAttribute", data);
            }

            data.AttributeName = data.AttributeName ?? "";
            data.AttributeValue = data.AttributeValue ?? "";

            if (data.AttributeID == 0)
            {
                await CatalogDataService.AddAttributeAsync(data);
                TempData["Message"] = "Thêm thuộc tính thành công!";
            }
            else
            {
                await CatalogDataService.UpdateAttributeAsync(data);
                TempData["Message"] = "Cập nhật thuộc tính thành công!";
            }

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        /// <summary>
        /// Hiển thị giao diện xác nhận xóa thuộc tính
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> DeleteAttribute(int id, int attributeId)
        {
            ViewBag.Title = "Xóa thuộc tính";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id = id });

            return View(model);
        }

        /// <summary>
        /// Thực thi lệnh xóa một thuộc tính của mặt hàng sau khi xác nhận
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeleteAttribute(int id, int attributeId, string dummy)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            TempData["Message"] = "Xóa thuộc tính thành công!";
            return RedirectToAction("Edit", new { id = id });
        }

        /// <summary>
        /// Lấy danh sách ảnh mặt hàng để hiển thị
        /// </summary>
        public async Task<IActionResult> ListPhotos(int id)
        {
            var data = await CatalogDataService.ListPhotosAsync(id);
            return View(data);
        }

        /// <summary>
        /// Hiển thị giao diện để bổ sung hoặc cập nhật một hình ảnh
        /// </summary>
        public async Task<IActionResult> EditPhoto(int id, int photoId = 0)
        {
            ViewBag.Title = photoId == 0 ? "Bổ sung ảnh mặt hàng" : "Cập nhật ảnh mặt hàng";
            ViewBag.ProductID = id;

            var model = photoId == 0 ? new ProductPhoto() { ProductID = id, DisplayOrder = 1, Photo = "nophoto.png" }
                                     : await CatalogDataService.GetPhotoAsync(photoId);

            if (model == null) return RedirectToAction("Edit", new { id = id });
            if (string.IsNullOrEmpty(model.Photo)) model.Photo = "nophoto.png";

            return View(model);
        }

        /// <summary>
        /// Xử lý upload file ảnh vật lý lên máy chủ và lưu thông tin vào CSDL
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            if (string.IsNullOrWhiteSpace(data.Photo))
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn file ảnh");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.PhotoID == 0 ? "Bổ sung ảnh mặt hàng" : "Cập nhật ảnh mặt hàng";
                ViewBag.ProductID = data.ProductID;
                return View("EditPhoto", data);
            }

            data.Photo = data.Photo ?? "nophoto.png";
            data.Description = data.Description ?? "";

            if (data.PhotoID == 0)
            {
                await CatalogDataService.AddPhotoAsync(data);
                TempData["Message"] = "Thêm ảnh vào thư viện thành công!";
            }
            else
            {
                await CatalogDataService.UpdatePhotoAsync(data);
                TempData["Message"] = "Cập nhật thư viện ảnh thành công!";
            }

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        /// <summary>
        /// Hiển thị giao diện xác nhận xóa ảnh
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> DeletePhoto(int id, int photoId)
        {
            ViewBag.Title = "Xóa ảnh";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null) return RedirectToAction("Edit", new { id = id });

            return View(model);
        }

        /// <summary>
        /// Thực thi lệnh xóa một bức ảnh khỏi CSDL sau khi xác nhận
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeletePhoto(int id, int photoId, string dummy)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            TempData["Message"] = "Xóa ảnh khỏi thư viện thành công!";
            return RedirectToAction("Edit", new { id = id });
        }
    }
}