using System.Security.Claims;
using ANDtr.Web.Services;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ANDtr.Web.Controllers;
[Authorize(Roles = "Employee")]
public class FeedbackController(SharingService sharing) : Controller
{
    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index(int? id, int? noticeId)
    {
        var owner = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var findings = await sharing.FeedbackAsync(owner);
        var selected = id.HasValue ? findings.SingleOrDefault(f => f.Id == id) : findings.FirstOrDefault();
        if (id.HasValue && selected is null) return NotFound();
        if (noticeId.HasValue && (selected is null || selected.Notices.All(n => n.Id != noticeId))) return NotFound();
        ViewBag.SelectedFinding = selected;
        var selectedNoticeId = noticeId ?? selected?.Notices.FirstOrDefault()?.Id;
        ViewBag.SelectedNoticeId = selectedNoticeId;
        if (selected is not null && selectedNoticeId.HasValue)
        {
            var unreadIds = selected.Comments.Where(c => c.AuthorId == selected.CustomerId && c.ReadAt is null &&
                (c.SharedNoticeId is null || c.SharedNoticeId == selectedNoticeId)).Select(c => c.Id).ToArray();
            await sharing.MarkFeedbackReadAsync(selected.Id, owner, unreadIds);
            ViewBag.NewlyReadCommentIds = unreadIds.ToHashSet();
        }
        return View(findings);
    }
    [HttpPost] public async Task<IActionResult> Reply(int id, CommentInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Enter a response of at most 4,000 characters."; return RedirectToAction(nameof(Index), new { id, noticeId = input.SharedNoticeId }); }
        if (!await sharing.ReplyAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!, input.Body, input.SharedNoticeId)) return NotFound();
        TempData["Success"] = "Response sent."; return RedirectToAction(nameof(Index), new { id, noticeId = input.SharedNoticeId });
    }
}
