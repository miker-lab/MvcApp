using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;

namespace MvcApp.Controllers
{
    public class AccountController : Controller
    {
        //public async Task<IActionResult> LoginCallback()
        //{
        //    var authResult = await HttpContext.AuthenticateAsync(
        //        OpenIdConnectDefaults.AuthenticationScheme
        //    );
        //    if (authResult?.Succeeded != true)
        //    {
        //        return RedirectToAction("Login");
        //    }

        //    var accessToken = authResult.Properties.GetTokenValue("access_token");
        //    var refreshToken = authResult.Properties.GetTokenValue("refresh_token");

        //    HttpContext.Session.SetString("access_token", accessToken);
        //    HttpContext.Session.SetString("refresh_token", refreshToken);

        //    return RedirectToAction("Index");
        //}
    }
}
