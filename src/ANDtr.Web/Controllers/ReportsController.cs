using System.Security.Claims;
using System.Text;
using ANDtr.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ANDtr.Web.Controllers;
[Authorize(Roles = "Employee")]
public class ReportsController(ReviewService reviews) : Controller
{
    public async Task<IActionResult> Index(int id)
    {
        var review = await reviews.GetAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return review is null ? NotFound() : View(review);
    }
    public async Task<IActionResult> Preview(int id, [FromQuery] int[] selectedIds, bool includeComments = true, [FromQuery] int[]? commentIds = null)
    {
        var review = await reviews.GetAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!); if (review is null) return NotFound();
        if (selectedIds.Length > 100 || selectedIds.Any(rowId => review.Notices.All(n => n.Id != rowId))) return NotFound();
        var rows = selectedIds.Length == 0 ? review.Notices : review.Notices.Where(n => selectedIds.Contains(n.Id));
        ViewBag.Lines = ReportDocumentService.Lines(review, rows, includeComments, commentIds ?? []);
        return View(review);
    }
    public async Task<IActionResult> Download(int id, string format = "txt", [FromQuery] int[]? selectedIds = null, bool includeComments = true, [FromQuery] int[]? commentIds = null)
    {
        var review = await reviews.GetAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!); if (review is null) return NotFound();
        selectedIds ??= [];
        if (selectedIds.Length > 100 || selectedIds.Any(rowId => review.Notices.All(n => n.Id != rowId))) return NotFound();
        var rows = review.Notices.Where(n => selectedIds.Length == 0 || selectedIds.Contains(n.Id)).OrderBy(n => n.GroupName).ThenByDescending(n => n.Priority);
        var lines = ReportDocumentService.Lines(review, rows, includeComments, commentIds ?? []);
        return format switch {
            "pdf" => File(ReportDocumentService.Pdf(lines), "application/pdf", $"review-{id}.pdf"),
            "docx" => File(ReportDocumentService.Word(lines), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", $"review-{id}.docx"),
            "txt" => File(Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines)), "text/plain; charset=utf-8", $"review-{id}.txt"),
            _ => BadRequest("Choose PDF, Word or plain text.")
        };
    }
}
