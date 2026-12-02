using System.Security.Claims;
using ANDtr.Web.Services;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ANDtr.Web.Controllers;
[Authorize(Roles = "Employee")]
public class NoticesController(NoticeSearchService search, ReviewService reviews, SmartSearchService smart) : Controller
{
    public async Task<IActionResult> Index([FromQuery] NoticeFilterViewModel filter)
    {
        if (!ModelState.IsValid) { filter.Keyword = null; filter.Page = 1; }
        ViewBag.Suggestions = await smart.SuggestAsync(filter.Keyword ?? "");
        await search.SearchAsync(filter);
        filter.SelectedNotice = filter.SelectedId.HasValue ? await search.DetailsAsync(filter.SelectedId.Value) : filter.Results.FirstOrDefault();
        if (filter.SelectedId.HasValue && filter.SelectedNotice is null) return NotFound();
        filter.SelectedId = filter.SelectedNotice?.Id;
        var owner = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        filter.Reviews = await reviews.ListAsync(owner);
        if (filter.SelectedId.HasValue) filter.AnalysisRows = await reviews.NoticeRowsAsync(filter.SelectedId.Value, owner);
        return View(filter);
    }
    [HttpPost]
    public async Task<IActionResult> ClearAnalysis(int id)
    {
        var owner = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var row = await reviews.AnalysisAsync(id, owner); if (row is null) return NotFound();
        await reviews.SaveAnalysisAsync(id, owner, new() { GroupName = row.GroupName, Priority = row.Priority });
        TempData["Success"] = "Private comments and analysis deleted. Previously shared snapshots are unchanged.";
        return RedirectToAction(nameof(Index), new { selectedId = row.NoticeId });
    }
    [HttpPost]
    public async Task<IActionResult> SaveFromLibrary(LibraryAnalysisInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Check the analysis length, group and priority."; return RedirectToAction(nameof(Index), new { selectedId = input.NoticeId }); }
        var owner = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!await reviews.AddAsync(input.ReviewId, owner, [input.NoticeId])) return NotFound();
        var review = await reviews.GetAsync(input.ReviewId, owner);
        var row = review!.Notices.Single(n => n.NoticeId == input.NoticeId);
        if (!await reviews.SaveAnalysisAsync(row.Id, owner, input)) return NotFound();
        TempData["Success"] = "Comment and analysis saved to your review.";
        return RedirectToAction(nameof(Index), new { selectedId = input.NoticeId });
    }
    public async Task<IActionResult> Details(int id)
    {
        var notice = await search.DetailsAsync(id); return notice is null ? NotFound() : View(notice);
    }
    public async Task<IActionResult> Analysis(int id)
    {
        var row = await reviews.AnalysisAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (row is null) return NotFound();
        ViewBag.Row = row;
        return View(new AnalysisInput { GroupName = row.GroupName, Priority = row.Priority,
            EmployeeNote = row.EmployeeNote, AnalysisFinding = row.AnalysisFinding });
    }
    [HttpPost]
    public async Task<IActionResult> Analysis(int id, AnalysisInput input)
    {
        var owner = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var row = await reviews.AnalysisAsync(id, owner); if (row is null) return NotFound();
        if (!ModelState.IsValid) { ViewBag.Row = row; return View(input); }
        if (!await reviews.SaveAnalysisAsync(id, owner, input)) return NotFound();
        TempData["Success"] = "Analysis saved. Share again when you want to publish this version.";
        return RedirectToAction("Edit", "Reviews", new { id = row.ReviewId });
    }
}
