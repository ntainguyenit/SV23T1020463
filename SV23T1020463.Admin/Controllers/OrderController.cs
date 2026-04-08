using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Catalog;
using SV23T1020463.Models.Common;
using SV23T1020463.Models.Partner;
using SV23T1020463.Models.Sales;

namespace SV23T1020463.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin và các nghiệp vụ liên quan đến Đơn hàng (Order)
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.Sales}")]
    public class OrderController : Controller
    {
        private const string PRODUCT_SEARCH = "SearchProductToSale";

        private const string ORDER_SEARCH = "SearchOrder";

        /// <summary>
        /// Quản lý đơn hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            ViewBag.Title = "Quản lý đơn hàng";

            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0,
                    DateFrom = null,
                    DateTo = null
                };
            }
            return View(input);
        }

        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.PageSize == 0) input.PageSize = ApplicationContext.PageSize;
            if (input.SearchValue == null) input.SearchValue = "";

            ApplicationContext.SetSessionData(ORDER_SEARCH, input);

            var data = await SalesDataService.ListOrdersAsync(input);
            return View(data);
        }

        /// <summary>
        /// Lập đơn hàng mới
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Lập đơn hàng";
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput() { Page = 1, PageSize = ApplicationContext.PageSize, SearchValue = "" };
            }
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm mặt hàng để lập đơn hàng mới
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            if (input.PageSize == 0) input.PageSize = ApplicationContext.PageSize;
            if (input.SearchValue == null) input.SearchValue = "";

            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }

        /// <summary>
        /// Xem giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Thêm mặt hàng vào giỏ hàng
        /// </summary>
        /// <param name="productId"></param>
        /// <param name="quantity"></param>
        /// <param name="salePrice"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (salePrice < 0) return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null) return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            if (product.IsSelling == false) return Json(new ApiResult(0, "Mặt hàng này hiện đã ngưng bán"));

            ShoppingCartService.AddToCartItem(new OrderDetailViewInfo()
            {
                ProductID = productId,
                Quantity = quantity,
                SalePrice = salePrice,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            });
            return Json(new ApiResult(1, ""));
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của một mặt hàng trong giỏ hàng
        /// </summary>
        /// <param name="productId"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            if (item == null) return Json(new ApiResult(0, "Mặt hàng không có trong giỏ hàng"));
            return View(item);
        }

        [HttpPost]
        public IActionResult EditCartItem(int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (salePrice < 0) return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            ShoppingCartService.UpdateCartItem(productId, quantity, salePrice);
            return Json(new ApiResult(1, "Cập nhật thành công"));
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi giỏ hàng
        /// </summary>
        /// <param name="productId"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult DeleteCartItem(int productId = 0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            if (item == null) return RedirectToAction("Create");
            return View(item);
        }

        [HttpPost]
        public IActionResult DeleteCartItem(int productId, string dummy = "")
        {
            ShoppingCartService.RemoveCartItem(productId);
            return Json(new ApiResult(1, ""));
        }

        /// <summary>
        /// Xóa sạch giỏ hàng
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ClearCart() { return View(); }

        [HttpPost]
        public IActionResult ClearCart(string dummy = "")
        {
            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1, "Đã xóa sạch giỏ hàng"));
        }

        /// <summary>
        /// Lập đơn hàng mới dựa trên thông tin khách hàng, địa chỉ giao hàng và danh sách mặt hàng trong giỏ hàng
        /// </summary>
        /// <param name="customerID"></param>
        /// <param name="deliveryProvince"></param>
        /// <param name="deliveryAddress"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string deliveryProvince = "", string deliveryAddress = "")
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0) return Json(new ApiResult(0, "Giỏ hàng trống. Không lập được đơn hàng"));
            if (customerID == 0) return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));
            if (string.IsNullOrWhiteSpace(deliveryProvince)) return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành"));
            if (string.IsNullOrWhiteSpace(deliveryAddress)) return Json(new ApiResult(0, "Vui lòng nhập địa chỉ"));

            var order = new Order()
            {
                CustomerID = customerID,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                EmployeeID = 1,
                OrderTime = DateTime.Now
            };

            int orderID = await SalesDataService.AddOrderAsync(order);
            foreach (var item in cart)
            {
                await SalesDataService.AddDetailAsync(new OrderDetail() { OrderID = orderID, ProductID = item.ProductID, Quantity = item.Quantity, SalePrice = item.SalePrice });
            }

            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1, orderID.ToString()));
        }

        /// <summary>
        /// Xem chi tiết đơn hàng, bao gồm thông tin đơn hàng và danh sách mặt hàng trong đơn hàng
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> Details(int id = 0)
        {
            ViewBag.Title = "Chi tiết đơn hàng";

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);

            ViewBag.Shippers = await PartnerDataService.ListShippersAsync();

            return View(order);
        }

        /// <summary>
        /// Duyệt đơn hàng (áp dụng cho đơn hàng mới, chưa được xử lý)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Accept(int id = 0)
        {
            int employeeID = Convert.ToInt32(User.GetUserData()?.UserId ?? "1");
            await SalesDataService.AcceptOrderAsync(id, employeeID);
            return RedirectToAction("Details", new { id = id });
        }

        /// <summary>
        /// Giao đơn hàng (áp dụng cho đơn hàng đã được duyệt)
        /// </summary>
        /// <param name="id"></param>
        /// <param name="shipperID"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            await SalesDataService.ShipOrderAsync(id, shipperID);
            return RedirectToAction("Details", new { id = id });
        }

        /// <summary>
        /// Kết thúc đơn hàng (áp dụng cho đơn hàng đang giao)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Finish(int id = 0)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return RedirectToAction("Details", new { id = id });
        }

        /// <summary>
        /// Hủy đơn hàng (áp dụng cho đơn hàng mới, đã được chấp nhận hoặc đang giao)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Cancel(int id = 0)
        {
            await SalesDataService.CancelOrderAsync(id);
            return RedirectToAction("Details", new { id = id });
        }

        /// <summary>
        /// Từ chối đơn hàng (áp dụng cho đơn hàng mới, chưa được xử lý)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Reject(int id = 0)
        {
            int employeeID = Convert.ToInt32(User.GetUserData()?.UserId ?? "1");
            await SalesDataService.RejectOrderAsync(id, employeeID);
            return RedirectToAction("Details", new { id = id });
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult Delete(int id = 0) { ViewBag.Title = "Xóa đơn hàng"; return View(); }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy)
        {
            await SalesDataService.DeleteOrderAsync(id);
            return RedirectToAction("Index");
        }
    }
}