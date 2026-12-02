using ANDtr.Web.Data;
using ANDtr.Web.Models;
using ANDtr.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Web.Services;
public class CustomerService(ApplicationDbContext db)
{
    public Task<List<SharedFinding>> ListAsync(string customer) => db.SharedFindings.AsNoTracking()
        .Where(f => f.CustomerId == customer).OrderByDescending(f => f.SharedAt).ToListAsync();
    public Task<CustomerFindingViewModel?> GetAsync(int id, string customer) => db.SharedFindings.AsNoTracking()
        .Where(f => f.Id == id && f.CustomerId == customer)
        .Include(f => f.Notices).ThenInclude(n => n.ReviewNotice).ThenInclude(n => n.Notice).ThenInclude(n => n.Manufacturer)
        .Include(f => f.Notices).ThenInclude(n => n.ReviewNotice).ThenInclude(n => n.Notice).ThenInclude(n => n.EquipmentType)
        .Select(f => new CustomerFindingViewModel {
            Id = f.Id, Title = f.Title, SharedAt = f.SharedAt,
            Notices = f.Notices.Select(n => new CustomerNoticeViewModel {
                Id = n.Id, Notice = n.ReviewNotice.Notice, EmployeeNote = n.EmployeeNote, AnalysisFinding = n.AnalysisFinding,
                AuthorName = n.AuthorName, AnalysisAt = n.AnalysisAt }).ToList(),
            Comments = f.Comments.Select(c => new CustomerCommentViewModel {
                SharedNoticeId = c.SharedNoticeId, AuthorId = c.AuthorId, Body = c.Body, AuthorName = c.Author.DisplayName, CreatedAt = c.CreatedAt }).ToList()
        }).SingleOrDefaultAsync();
    public async Task<bool> CommentAsync(int id, string customer, string body, int? sharedNoticeId = null)
    {
        if (!await db.SharedFindings.AnyAsync(f => f.Id == id && f.CustomerId == customer)) return false;
        if (sharedNoticeId.HasValue && !await db.SharedNotices.AnyAsync(n => n.Id == sharedNoticeId && n.SharedFindingId == id)) return false;
        db.Comments.Add(new() { SharedFindingId = id, SharedNoticeId = sharedNoticeId, AuthorId = customer, Body = body.Trim() });
        await db.SaveChangesAsync(); return true;
    }
}
