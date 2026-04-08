using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020463.BusinessLayers;
using SV23T1020463.Shop.Models;
using System.Text.Json;

namespace SV23T1020463.Shop.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private const string CART_SESSION_KEY = "TaiNguyenShop_Cart";
        private const string BUYNOW_SESSION_KEY = "TaiNguyenShop_BuyNow";

        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        public async Task<IActionResult> AddToCart(int productID, int quantity = 1, bool isBuyNow = false)
        {
            if (isBuyNow)
            {
                var buyNowCart = new List<CartItem>();
                var product = await CatalogDataService.GetProductAsync(productID);
                if (product != null)
                {
                    buyNowCart.Add(new CartItem
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName ?? "",
                        Photo = product.Photo ?? "",
                        Unit = product.Unit ?? "",
                        SalePrice = product.Price,
                        Quantity = quantity
                    });
                }
                HttpContext.Session.SetString(BUYNOW_SESSION_KEY, JsonSerializer.Serialize(buyNowCart));
                return RedirectToAction("Checkout", new { isBuyNow = true });
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == productID);

            if (item == null)
            {
                var product = await CatalogDataService.GetProductAsync(productID);
                if (product != null)
                {
                    cart.Add(new CartItem
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName ?? "",
                        Photo = product.Photo ?? "",
                        Unit = product.Unit ?? "",
                        SalePrice = product.Price,
                        Quantity = quantity
                    });
                }
            }
            else
            {
                item.Quantity += quantity;
            }

            SaveCart(cart);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddToCartAjax(int productID, int quantity = 1)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == productID);

            if (item == null)
            {
                var product = await CatalogDataService.GetProductAsync(productID);
                if (product != null)
                {
                    cart.Add(new CartItem
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName ?? "",
                        Photo = product.Photo ?? "",
                        Unit = product.Unit ?? "",
                        SalePrice = product.Price,
                        Quantity = quantity
                    });
                }
            }
            else
            {
                item.Quantity += quantity;
            }

            SaveCart(cart);

            int totalCartCount = cart.Sum(c => c.Quantity);

            return Json(new { success = true, cartCount = totalCartCount });
        }

        public IActionResult RemoveFromCart(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
            }
            return RedirectToAction("Index");
        }

        public IActionResult ClearCart()
        {
            HttpContext.Session.Remove(CART_SESSION_KEY);
            return RedirectToAction("Index");
        }

        public IActionResult UpdateQuantity(int id, int quantity)
        {
            if (quantity <= 0) return RemoveFromCart(id);

            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                item.Quantity = quantity;
                SaveCart(cart);
            }
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Checkout(bool isBuyNow = false)
        {
            var cart = isBuyNow ? GetBuyNowCart() : GetCart();

            if (cart == null || cart.Count == 0)
                return RedirectToAction("Index");

            ViewBag.Provinces = await SV23T1020463.BusinessLayers.DictionaryDataService.ListProvincesAsync();
            ViewBag.IsBuyNow = isBuyNow;

            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> InitOrder(string deliveryProvince, string deliveryAddress, bool isBuyNow = false, Dictionary<int, int> quantities = null)
        {
            var cart = isBuyNow ? GetBuyNowCart() : GetCart();

            if (cart == null || cart.Count == 0)
                return RedirectToAction("Index");

            ViewBag.Provinces = await SV23T1020463.BusinessLayers.DictionaryDataService.ListProvincesAsync();
            ViewBag.IsBuyNow = isBuyNow;

            if (string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ Tỉnh/Thành và Địa chỉ nhận hàng.");
                return View("Checkout", cart);
            }

            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            var newOrder = new SV23T1020463.Models.Sales.Order()
            {
                CustomerID = userData.CustomerID,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                EmployeeID = 1
            };

            int orderID = await SV23T1020463.BusinessLayers.SalesDataService.AddOrderAsync(newOrder);

            if (orderID > 0)
            {
                foreach (var item in cart)
                {
                    int finalQuantity = item.Quantity;
                    if (quantities != null && quantities.ContainsKey(item.ProductID))
                    {
                        finalQuantity = quantities[item.ProductID];
                    }

                    var detail = new SV23T1020463.Models.Sales.OrderDetail()
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = finalQuantity,
                        SalePrice = item.SalePrice
                    };
                    await SV23T1020463.BusinessLayers.SalesDataService.AddDetailAsync(detail);
                }

                if (isBuyNow)
                    HttpContext.Session.Remove(BUYNOW_SESSION_KEY);
                else
                    ClearCart();

                TempData["OrderSuccess"] = true;
                return RedirectToAction("Index", "Home", new { message = "order_success" });
            }

            ModelState.AddModelError("Error", "Khởi tạo đơn hàng thất bại. Vui lòng thử lại sau.");
            return View("Checkout", cart);
        }

        #region Helper Methods (Xử lý Session)
        private List<CartItem> GetCart()
        {
            var sessionData = HttpContext.Session.GetString(CART_SESSION_KEY);
            if (string.IsNullOrEmpty(sessionData)) return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(sessionData) ?? new List<CartItem>();
        }

        private List<CartItem> GetBuyNowCart()
        {
            var sessionData = HttpContext.Session.GetString(BUYNOW_SESSION_KEY);
            if (string.IsNullOrEmpty(sessionData)) return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(sessionData) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            var sessionData = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString(CART_SESSION_KEY, sessionData);
        }
        #endregion
    }
}