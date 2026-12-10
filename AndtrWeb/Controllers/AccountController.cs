using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using AndtrWeb.Models;

namespace AndtrWeb.Controllers;

public class AccountController : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = UserStore.Validate(model.Username, model.Password);
        if (user is null)
        {
            ModelState.AddModelError("", "Incorrect username or password.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.DisplayName),
            new(ClaimTypes.Role, user.Role)
        };

        // One sign-in cookie per role ("Customer" or "Employee"), so both can be signed in at once
        var identity = new ClaimsIdentity(claims, user.Role);
        await HttpContext.SignInAsync(user.Role, new ClaimsPrincipal(identity));

        // Only follow return addresses that stay inside this site
        if (Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl!);

        return user.Role == "Employee"
            ? RedirectToAction("Dashboard", "Employee")
            : RedirectToAction("Dashboard", "Customer");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(string? scheme)
    {
        if (scheme == "Employee" || scheme == "Customer")
            await HttpContext.SignOutAsync(scheme);
        return RedirectToAction("Login");
    }

    public IActionResult AccessDenied() => View();
}