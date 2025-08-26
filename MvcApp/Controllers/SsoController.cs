using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace MvcApp.Controllers
{
    public class SsoController : Controller
    {
        [HttpGet("challange")]
        public async Task Index(string returnUrl)
        {
            if (string.IsNullOrEmpty(returnUrl))
            {
                returnUrl = "/";
            }

            var authProperties = new AuthenticationProperties { RedirectUri = returnUrl };
            await HttpContext.ChallengeAsync("keycloak", authProperties);
        }
    }
}
