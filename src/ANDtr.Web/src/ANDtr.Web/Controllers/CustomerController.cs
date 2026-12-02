using System.Security.Claims;
using ANDtr.Web.Services;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ANDtr.Web.Controllers;
[Authorize(Roles = "Customer")]
public class CustomerController(CustomerService customers) : Controller
{
    private string CustomerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Dashboard() => View(await customers.ListAsync(CustomerId));
    public async Task<IActionResult> SharedFindings() => View("Dashboard", await customers.ListAsync(CustomerId));
    public async Task<IActionResult> Details(int id, int? noticeId)
    {
        var finding = await customers.GetAsync(id, CustomerId);
        if (finding is null || (noticeId.HasValue && finding.Notices.All(n => n.Id != noticeId))) return NotFound();
        ViewBag.SelectedNoticeId = noticeId ?? finding.Notices.FirstOrDefault()?.Id;
        return View(finding);
    }
    [HttpPost] public async Task<IActionResult> Comment(int id, CommentInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Enter a comment of at most 4,000 characters."; return RedirectToAction(nameof(Details), new { id, noticeId = input.SharedNoticeId }); }
        if (!await customers.CommentAsync(id, CustomerId, input.Body, input.SharedNoticeId)) return NotFound();
        TempData["Success"] = "Comment added."; return RedirectToAction(nameof(Details), new { id, noticeId = input.SharedNoticeId });
    }
}
