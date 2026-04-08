using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Models.Sales;

namespace SV23T1020463.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        /// <summary>
        /// Hiển thị toàn bộ danh sách đơn hàng (Lịch sử đơn hàng)
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            var orders = await SalesDataService.ListOrdersByCustomerAsync(userData.CustomerID);

            ViewBag.PageTitle = "Lịch sử mua hàng của bạn";

            return View(orders);
        }

        /// <summary>
        /// Hiển thị CÁC ĐƠN ĐANG XỬ LÝ (Theo dõi đơn hàng)
        /// </summary>
        public async Task<IActionResult> Tracking()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            var orders = await SalesDataService.ListOrdersByCustomerAsync(userData.CustomerID);

            var activeOrders = orders.Where(o => (int)o.Status == 1 || (int)o.Status == 2 || (int)o.Status == 3).ToList();

            ViewBag.PageTitle = "Theo dõi đơn hàng đang xử lý";

            return View("Index", activeOrders);
        }

        /// <summary>
        /// Xem chi tiết một đơn hàng cụ thể
        /// </summary>
        public async Task<IActionResult> Details(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != userData.CustomerID)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = details;

            return View(order);
        }

        /// <summary>
        /// Xử lý Hủy đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null || order.CustomerID != userData.CustomerID)
                return RedirectToAction("Index");

            if (order.Status == OrderStatusEnum.New || order.Status == OrderStatusEnum.Accepted)
            {
                bool result = await SalesDataService.CancelOrderAsync(id);

                if (result)
                {
                    TempData["SuccessMsg"] = "Đã hủy đơn hàng thành công!";
                }
            }

            return RedirectToAction("Details", new { id = id });
        }
    }
}