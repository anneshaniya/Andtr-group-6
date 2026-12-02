using ANDtr.Web.Data;
using ANDtr.Web.Models;
using ANDtr.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Web.Services;
public class ReviewService(ApplicationDbContext db)
{
    public Task<List<Review>> ListAsync(string owner) => db.Reviews.AsNoTracking().Where(r => r.EmployeeId == owner)
        .OrderByDescending(r => r.UpdatedAt).ToListAsync();
    public Task<Review?> GetAsync(int id, string owner) => db.Reviews.Include(r => r.Employee)
        .Include(r => r.Notices).ThenInclude(rn => rn.Notice).ThenInclude(n => n.Manufacturer)
        .Include(r => r.Notices).ThenInclude(rn => rn.Notice).ThenInclude(n => n.EquipmentType)
        .SingleOrDefaultAsync(r => r.Id == id && r.EmployeeId == owner);
    public async Task<Review> CreateAsync(string owner, ReviewInput input)
    {
        var review = new Review { EmployeeId = owner, Title = input.Title.Trim(), Description = input.Description ?? "", Status = input.Status };
        db.Reviews.Add(review); await db.SaveChangesAsync(); return review;
    }
    public async Task<bool> UpdateAsync(int id, string owner, ReviewInput input)
    {
        var review = await GetAsync(id, owner); if (review is null) return false;
        review.Title = input.Title.Trim(); review.Description = input.Description ?? ""; review.Status = input.Status;
        review.UpdatedAt = DateTime.UtcNow; await db.SaveChangesAsync(); return true;
    }
    public async Task<bool> AddAsync(int id, string owner, int[] selected)
    {
        var review = await GetAsync(id, owner); if (review is null) return false;
        var ids = selected.Distinct().Take(100).ToArray();
        if (ids.Length == 0 || await db.Notices.CountAsync(n => ids.Contains(n.Id)) != ids.Length) return false;
        var existing = review.Notices.Select(n => n.NoticeId).ToHashSet();
        foreach (var noticeId in ids.Where(x => !existing.Contains(x))) review.Notices.Add(new() { NoticeId = noticeId });
        review.UpdatedAt = DateTime.UtcNow; await db.SaveChangesAsync(); return true;
    }
    public Task<ReviewNotice?> AnalysisAsync(int id, string owner) => db.ReviewNotices.Include(n => n.Notice)
        .SingleOrDefaultAsync(n => n.Id == id && n.Review.EmployeeId == owner);
    public async Task<bool> SaveAnalysisAsync(int id, string owner, AnalysisInput input)
    {
        var row = await db.ReviewNotices.Include(n => n.Review).SingleOrDefaultAsync(n => n.Id == id && n.Review.EmployeeId == owner);
        if (row is null) return false;
        row.GroupName = input.GroupName ?? ""; row.Priority = input.Priority; row.EmployeeNote = input.EmployeeNote ?? "";
        row.AnalysisFinding = input.AnalysisFinding ?? ""; row.UpdatedAt = DateTime.UtcNow; row.Review.UpdatedAt = row.UpdatedAt;
        await db.SaveChangesAsync(); return true;
    }
    public Task<List<ReviewNotice>> NoticeRowsAsync(int noticeId, string owner) => db.ReviewNotices.AsNoTracking()
        .Include(n => n.Review).ThenInclude(r => r.Employee).Where(n => n.NoticeId == noticeId && n.Review.EmployeeId == owner).ToListAsync();
    public async Task<bool> SaveWorkspaceAsync(int id, string owner, WorkspaceSaveInput input)
    {
        var review = await GetAsync(id, owner); if (review is null) return false;
        if (input.Rows.Select(r => r.Id).Distinct().Count() != input.Rows.Count || input.Rows.Any(r => review.Notices.All(n => n.Id != r.Id))) return false;
        review.Title = input.Title.Trim(); review.Description = input.Description ?? ""; review.Status = input.Status;
        review.UpdatedAt = DateTime.UtcNow;
        foreach (var item in input.Rows) {
            var row = review.Notices.Single(n => n.Id == item.Id);
            row.GroupName = item.GroupName?.Trim() ?? ""; row.Priority = item.Priority; row.UpdatedAt = review.UpdatedAt;
        }
        await db.SaveChangesAsync(); return true;
    }
    public async Task<bool> RemoveAsync(int id, string owner)
    {
        var row = await db.ReviewNotices.Include(n => n.Review).SingleOrDefaultAsync(n => n.Id == id && n.Review.EmployeeId == owner);
        if (row is null || await db.SharedNotices.AnyAsync(s => s.ReviewNoticeId == id)) return false;
        row.Review.UpdatedAt = DateTime.UtcNow; db.ReviewNotices.Remove(row); await db.SaveChangesAsync(); return true;
    }
}
