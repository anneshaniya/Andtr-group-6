using System.Security.Claims;
using ANDtr.Web.Models;
using ANDtr.Web.Services;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace ANDtr.Web.Controllers;
[Authorize(Roles = "Employee")]
public class SharingController(ReviewService reviews, SharingService sharing, UserManager<ApplicationUser> users, NoticeSearchService search, SmartSearchService smart) : Controller
{
    public async Task<IActionResult> Index(int id, string? keyword, bool similar = true)
    {
        var review = await reviews.GetAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (review is null) return NotFound();
        if (keyword?.Length > 100) return BadRequest();
        var suggestions = await smart.SuggestAsync(keyword ?? "");
        var results = (await search.SearchAsync(new() { Keyword = keyword })).Results;
        if (similar && !string.IsNullOrWhiteSpace(keyword)) {
            foreach (var term in suggestions) results.AddRange((await search.SearchAsync(new() { Keyword = term })).Results);
            results = results.DistinctBy(n => n.Id).Take(50).ToList();
        }
        ViewBag.Keyword = keyword; ViewBag.Similar = similar; ViewBag.Suggestions = suggestions;
        ViewBag.Results = results;
        ViewBag.Customers = await users.GetUsersInRoleAsync("Customer"); return View(review);
    }
    [HttpPost] public async Task<IActionResult> Share(ShareInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Choose a customer and at least one notice."; return RedirectToAction(nameof(Index), new { id = input.ReviewId }); }
        var id = await sharing.ShareAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, input);
        if (id is null) return NotFound();
        TempData["Success"] = "Selected findings shared with the customer."; return RedirectToAction("Index", "Feedback");
    }
    [HttpPost] public async Task<IActionResult> Revoke(int id)
    {
        if (!await sharing.RevokeAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!)) return NotFound();
        TempData["Success"] = "Customer access revoked."; return RedirectToAction("Index", "Feedback");
    }
}
