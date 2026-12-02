using ANDtr.Web.Data;
using ANDtr.Web.Models;
using ANDtr.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Web.Services;
public class NoticeSearchService(ApplicationDbContext db)
{
    public IQueryable<Notice> Query(NoticeFilterViewModel f)
    {
        var q = db.Notices.AsNoTracking().Include(n => n.Manufacturer).Include(n => n.EquipmentType).AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.Keyword)) {
            var term = f.Keyword.Trim().ToLower();
            q = q.Where(n => n.Title.ToLower().Contains(term) || n.Description.ToLower().Contains(term)
                || n.Reference.ToLower().Contains(term) || n.Model.ToLower().Contains(term)
                || n.EquipmentType.Name.ToLower().Contains(term) || n.Manufacturer.Name.ToLower().Contains(term));
        }
        if (f.ManufacturerId.HasValue) q = q.Where(n => n.ManufacturerId == f.ManufacturerId);
        if (f.EquipmentTypeId.HasValue) q = q.Where(n => n.EquipmentTypeId == f.EquipmentTypeId);
        if (f.Severity.HasValue) q = q.Where(n => n.Severity == f.Severity);
        if (f.Severities.Count > 0) q = q.Where(n => f.Severities.Contains(n.Severity));
        if (f.EquipmentTypeIds.Count > 0) q = q.Where(n => f.EquipmentTypeIds.Contains(n.EquipmentTypeId));
        if (f.From.HasValue) q = q.Where(n => n.NoticeDate >= f.From.Value.Date);
        if (f.To.HasValue) { var end = f.To.Value.Date; q = q.Where(n => n.NoticeDate.Date <= end); }
        return f.Sort switch {
            "oldest" => q.OrderBy(n => n.NoticeDate).ThenBy(n => n.Id),
            "severity" => q.OrderByDescending(n => n.Severity).ThenBy(n => n.Id),
            "manufacturer" => q.OrderBy(n => n.Manufacturer.Name).ThenBy(n => n.Id),
            "equipment" => q.OrderBy(n => n.EquipmentType.Name).ThenBy(n => n.Id),
            _ => q.OrderByDescending(n => n.NoticeDate).ThenBy(n => n.Id)
        };
    }
    public async Task<NoticeFilterViewModel> SearchAsync(NoticeFilterViewModel f)
    {
        var query = Query(f);
        f.Total = await query.CountAsync();
        f.Results = await query.Skip((Math.Clamp(f.Page, 1, 100000) - 1) * 20).Take(20).ToListAsync();
        f.Manufacturers = await db.Manufacturers.OrderBy(x => x.Name).ToListAsync();
        f.EquipmentTypes = await db.EquipmentTypes.OrderBy(x => x.Name).ToListAsync();
        return f;
    }
    public Task<Notice?> DetailsAsync(int id) => db.Notices.AsNoTracking().Include(n => n.Manufacturer)
        .Include(n => n.EquipmentType).SingleOrDefaultAsync(n => n.Id == id);
}
