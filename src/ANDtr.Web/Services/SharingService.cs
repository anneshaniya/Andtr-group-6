using ANDtr.Web.Data;
using ANDtr.Web.Models;
using ANDtr.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Web.Services;
public class SharingService(ApplicationDbContext db, UserManager<ApplicationUser> users)
{
    public async Task<int?> ShareAsync(string owner, ShareInput input)
    {
        var review = await db.Reviews.Include(r => r.Employee).Include(r => r.Notices)
            .SingleOrDefaultAsync(r => r.Id == input.ReviewId && r.EmployeeId == owner);
        var customer = await users.FindByIdAsync(input.CustomerId);
        if (review is null || customer is null || !await users.IsInRoleAsync(customer, "Customer")) return null;
        var ids = input.SelectedIds.Distinct().ToArray();
        if (ids.Length is 0 or > 100 || ids.Any(id => review.Notices.All(n => n.Id != id))) return null;
        var finding = new SharedFinding { ReviewId = review.Id, CustomerId = customer.Id, Title = review.Title };
        foreach (var row in review.Notices.Where(n => ids.Contains(n.Id))) finding.Notices.Add(new() {
            ReviewNoticeId = row.Id, EmployeeNote = input.IncludeAllComments || input.CommentIds.Contains(row.Id) ? row.EmployeeNote : "",
            AnalysisFinding = input.IncludeAllComments || input.CommentIds.Contains(row.Id) ? row.AnalysisFinding : "",
            AuthorName = review.Employee.DisplayName, AnalysisAt = row.UpdatedAt });
        db.SharedFindings.Add(finding); await db.SaveChangesAsync(); return finding.Id;
    }
    public Task<List<SharedFinding>> FeedbackAsync(string owner) => db.SharedFindings.AsNoTracking()
        .Where(f => f.Review.EmployeeId == owner).Include(f => f.Customer)
        .Include(f => f.Review)
        .Include(f => f.Notices).ThenInclude(n => n.ReviewNotice).ThenInclude(rn => rn.Notice).ThenInclude(n => n.Manufacturer)
        .Include(f => f.Notices).ThenInclude(n => n.ReviewNotice).ThenInclude(rn => rn.Notice).ThenInclude(n => n.EquipmentType)
        .Include(f => f.Comments).ThenInclude(c => c.Author).OrderByDescending(f => f.SharedAt).ToListAsync();
    public async Task MarkFeedbackReadAsync(int findingId, string owner, int[] commentIds)
    {
        if (commentIds.Length == 0) return;

        var readAt = DateTime.UtcNow;
        await db.Comments.Where(c => c.SharedFindingId == findingId &&
            c.SharedFinding.Review.EmployeeId == owner && c.AuthorId == c.SharedFinding.CustomerId &&
            c.ReadAt == null && commentIds.Contains(c.Id))
            .ExecuteUpdateAsync(update => update.SetProperty(c => c.ReadAt, readAt));
    }
    public async Task<bool> ReplyAsync(int id, string owner, string body, int? sharedNoticeId = null)
    {
        if (!await db.SharedFindings.AnyAsync(f => f.Id == id && f.Review.EmployeeId == owner)) return false;
        if (sharedNoticeId.HasValue && !await db.SharedNotices.AnyAsync(n => n.Id == sharedNoticeId && n.SharedFindingId == id)) return false;
        db.Comments.Add(new() { SharedFindingId = id, SharedNoticeId = sharedNoticeId, AuthorId = owner, Body = body.Trim() });
        await db.SaveChangesAsync(); return true;
    }
    public async Task<bool> RevokeAsync(int id, string owner)
    {
        var finding = await db.SharedFindings.Include(f => f.Notices).Include(f => f.Comments)
            .SingleOrDefaultAsync(f => f.Id == id && f.Review.EmployeeId == owner);
        if (finding is null) return false;
        db.RemoveRange(finding.Comments); db.RemoveRange(finding.Notices); db.Remove(finding);
        await db.SaveChangesAsync(); return true;
    }
}
