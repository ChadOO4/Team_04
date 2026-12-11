using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using AndtrWeb.Models;

namespace AndtrWeb.Controllers;

public class AccountController : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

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
        // The cookie scheme is named after the role: "Customer" or "Employee"
        var identity = new ClaimsIdentity(claims, user.Role);
        await HttpContext.SignInAsync(user.Role, new ClaimsPrincipal(identity));

        // Follow the return address only if it belongs to this user's own area
        if (Url.IsLocalUrl(model.ReturnUrl) &&
            model.ReturnUrl!.StartsWith("/" + user.Role, StringComparison.OrdinalIgnoreCase))
            return LocalRedirect(model.ReturnUrl);

        return user.Role == "Employee"
            ? RedirectToAction("Dashboard", "Employee")
            : RedirectToAction("Dashboard", "Customer");
    }

    [HttpPost]
    public async Task<IActionResult> Logout(string? scheme)
    {
        // Sign out only the role that pressed Logout
        await HttpContext.SignOutAsync(scheme == "Employee" ? "Employee" : "Customer");
        return RedirectToAction("Login");
    }

    public IActionResult AccessDenied() => View();
}