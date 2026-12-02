using System.Security.Claims;
using ANDtr.Web.Services;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Web.Controllers;
[Authorize(Roles = "Employee")]
public class ReviewsController(ReviewService reviews, NoticeSearchService search) : Controller
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index() => View(await reviews.ListAsync(Owner));
    public async Task<IActionResult> SmartSearch() => View(await reviews.ListAsync(Owner));
    [HttpGet] public IActionResult Create() => View(new ReviewInput());
    [HttpPost] public async Task<IActionResult> Create(ReviewInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var review = await reviews.CreateAsync(Owner, input); return RedirectToAction(nameof(Edit), new { id = review.Id });
    }
    public async Task<IActionResult> Details(int id) => await Edit(id);
    [HttpGet] public async Task<IActionResult> Edit(int id, string? keyword = null, string? savedSearch = null, int? equipmentTypeId = null, ANDtr.Web.Models.Severity? severity = null, int page = 1, string organise = "groups")
    {
        var review = await reviews.GetAsync(id, Owner); if (review is null) return NotFound();
        if (keyword?.Length > 150) return BadRequest();
        if (!ModelState.IsValid || page < 1 || page > 100000 || savedSearch?.Length > 150 || (organise != "groups" && organise != "priority")) return BadRequest();
        var results = await search.SearchAsync(new() { Keyword = keyword, EquipmentTypeId = equipmentTypeId, Severity = severity, Page = page });
        var saved = await reviews.ListAsync(Owner);
        if (!string.IsNullOrWhiteSpace(savedSearch)) saved = saved.Where(r => r.Title.Contains(savedSearch, StringComparison.OrdinalIgnoreCase)).ToList();
        return View("Edit", new WorkspaceViewModel { Review = review, SavedReviews = saved, Keyword = keyword, SavedSearch = savedSearch,
            Available = results.Results, EquipmentTypes = results.EquipmentTypes, EquipmentTypeId = equipmentTypeId, Severity = severity,
            Total = results.Total, Page = page, Organise = organise });
    }
    [HttpPost] public async Task<IActionResult> SaveWorkspace(int id, WorkspaceSaveInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Check title, groups and priorities. Your changes were not saved."; return RedirectToAction(nameof(Edit), new { id }); }
        if (!await reviews.SaveWorkspaceAsync(id, Owner, input)) return NotFound();
        TempData["Success"] = "Review, groups and priorities saved."; return RedirectToAction(nameof(Edit), new { id });
    }
    [HttpPost] public async Task<IActionResult> Remove(int id, int rowId)
    {
        var row = await reviews.AnalysisAsync(rowId, Owner); if (row is null || row.ReviewId != id) return NotFound();
        if (await reviews.RemoveAsync(rowId, Owner)) TempData["Success"] = "Notice removed from the review.";
        else TempData["Error"] = "Revoke existing shares before removing this notice, so the published findings remain consistent.";
        return RedirectToAction(nameof(Edit), new { id });
    }
    [HttpPost] public async Task<IActionResult> Save(int id, ReviewInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Check the title, description and status. Changes were not saved."; return RedirectToAction(nameof(Edit), new { id }); }
        if (!await reviews.UpdateAsync(id, Owner, input)) return NotFound();
        TempData["Success"] = "Review saved."; return RedirectToAction(nameof(Edit), new { id });
    }
    [HttpPost] public async Task<IActionResult> Add(int id, [FromForm] int[] selectedIds)
    {
        if (selectedIds.Length is 0 or > 100) return BadRequest("Select between 1 and 100 notices.");
        if (!await reviews.AddAsync(id, Owner, selectedIds)) return NotFound();
        TempData["Success"] = "Selected notices added."; return RedirectToAction(nameof(Edit), new { id });
    }
}
