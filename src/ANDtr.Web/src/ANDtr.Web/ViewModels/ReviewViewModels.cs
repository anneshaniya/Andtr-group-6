using System.ComponentModel.DataAnnotations;
using ANDtr.Web.Models;
namespace ANDtr.Web.ViewModels;
public class ReviewInput
{
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [StringLength(4000)] public string Description { get; set; } = "";
    [EnumDataType(typeof(ReviewStatus))] public ReviewStatus Status { get; set; }
}
public class AnalysisInput
{
    [StringLength(100)] public string GroupName { get; set; } = "";
    [EnumDataType(typeof(Priority))] public Priority Priority { get; set; } = Priority.Medium;
    [StringLength(4000)] public string EmployeeNote { get; set; } = "";
    [StringLength(8000)] public string AnalysisFinding { get; set; } = "";
}
public class WorkspaceViewModel
{
    public Review Review { get; set; } = null!;
    public List<Review> SavedReviews { get; set; } = [];
    public List<Notice> Available { get; set; } = [];
    public string? Keyword { get; set; }
    public string? SavedSearch { get; set; }
    public int? EquipmentTypeId { get; set; }
    public Severity? Severity { get; set; }
    public int Page { get; set; } = 1;
    public int Total { get; set; }
    public string Organise { get; set; } = "groups";
    public List<EquipmentType> EquipmentTypes { get; set; } = [];
}
public class WorkspaceSaveInput : ReviewInput
{
    [MaxLength(500)] public List<OrganiseRowInput> Rows { get; set; } = [];
}
public class OrganiseRowInput
{
    public int Id { get; set; }
    [StringLength(100)] public string GroupName { get; set; } = "";
    [EnumDataType(typeof(Priority))] public Priority Priority { get; set; }
}
public class LibraryAnalysisInput : AnalysisInput
{
    public int NoticeId { get; set; }
    public int ReviewId { get; set; }
}
