using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace SV23T1020463.Shop
{
    public class WebCustomerData
    {
        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Address { get; set; } = "";

        public ClaimsPrincipal CreatePrincipal()
        {
            var claims = new List<Claim>
            {
                new Claim(nameof(CustomerID), CustomerID.ToString()),
                new Claim(nameof(CustomerName), CustomerName),
                new Claim(nameof(Email), Email),
                new Claim(nameof(Address), Address),
                new Claim(ClaimTypes.Role, "Customer") 
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }

    public static class WebUserExtensions
    {
        public static WebCustomerData? GetUserData(this ClaimsPrincipal principal)
        {
            try
            {
                if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated) return null;

                return new WebCustomerData
                {
                    CustomerID = int.Parse(principal.FindFirstValue(nameof(WebCustomerData.CustomerID)) ?? "0"),
                    CustomerName = principal.FindFirstValue(nameof(WebCustomerData.CustomerName)) ?? "",
                    Email = principal.FindFirstValue(nameof(WebCustomerData.Email)) ?? "",
                    Address = principal.FindFirstValue(nameof(WebCustomerData.Address)) ?? ""
                };
            }
            catch { return null; }
        }
    }
}