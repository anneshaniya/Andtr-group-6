using ANDtr.Web.Models;
using ANDtr.Web.Data;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace ANDtr.Web.Controllers;
public class AccountController(SignInManager<ApplicationUser> signIn, RoleManager<IdentityRole> roles, ApplicationDbContext db) : Controller
{
    [HttpGet, AllowAnonymous] public IActionResult CustomerLogin(string? returnUrl) => RedirectToAction(nameof(Login), new { accountType = "Customer", returnUrl });
    [HttpGet, AllowAnonymous] public IActionResult EmployeeLogin(string? returnUrl) => RedirectToAction(nameof(Login), new { accountType = "Employee", returnUrl });
    [HttpGet, AllowAnonymous] public IActionResult Register() => View(new CustomerRegistrationInput());
    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Register(CustomerRegistrationInput input)
    {
        if (!ModelState.IsValid) return View(input);
        // The client never supplies a role. Public registration always creates a Customer.
        if (!await roles.RoleExistsAsync("Customer")) {
            var roleResult = await roles.CreateAsync(new IdentityRole("Customer"));
            if (!roleResult.Succeeded && !await roles.RoleExistsAsync("Customer")) {
                ModelState.AddModelError("", "Registration is temporarily unavailable. Please try again later."); return View(input);
            }
        }
        var email = input.Email.Trim();
        var displayName = email.Split('@')[0];
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = displayName[..Math.Min(displayName.Length,120)] };
        // Account and role membership are saved together; failure cannot leave a partial account.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await signIn.UserManager.CreateAsync(user, input.Password);
        if (!result.Succeeded) {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(input);
        }
        var assigned = await signIn.UserManager.AddToRoleAsync(user, "Customer");
        if (!assigned.Succeeded) {
            ModelState.AddModelError("", "Your account could not be created. Please try again."); return View(input);
        }
        await transaction.CommitAsync();
        TempData["Success"] = "Your customer account has been created. Sign in with your email and password.";
        return RedirectToAction(nameof(Login), new { accountType = "Customer" });
    }
    [HttpGet, AllowAnonymous] public IActionResult Login(string? returnUrl, string? accountType) => View(new LoginInput { ReturnUrl = returnUrl, AccountType = accountType == "Employee" ? "Employee" : "Customer" });
    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        input.AccountType ??= "Customer";
        var result = await signIn.PasswordSignInAsync(input.Email, input.Password, false, lockoutOnFailure: true);
        if (result.Succeeded) {
            var user = await signIn.UserManager.FindByEmailAsync(input.Email);
            if (input.AccountType is not null && !await signIn.UserManager.IsInRoleAsync(user!, input.AccountType)) {
                await signIn.SignOutAsync();
                ModelState.AddModelError("", "This account does not match the selected sign-in type."); return View(input);
            }
            if (Url.IsLocalUrl(input.ReturnUrl)) return LocalRedirect(input.ReturnUrl!);
            return await signIn.UserManager.IsInRoleAsync(user!, "Customer")
                ? RedirectToAction("Dashboard", "Customer") : RedirectToAction("Index", "Home");
        }
        ModelState.AddModelError("", "Unable to sign in. Check your details or try again later.");
        return View(input);
    }
    [HttpPost, Authorize] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction(nameof(Login)); }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
    [AllowAnonymous] public IActionResult Help() => View();
    [Authorize] public IActionResult Profile() => View();
}
