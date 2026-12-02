using ANDtr.Web.Models;
namespace ANDtr.Web.ViewModels;
// Customer screens receive only public notice data and explicitly shared snapshots.
public class CustomerFindingViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime SharedAt { get; set; }
    public List<CustomerNoticeViewModel> Notices { get; set; } = [];
    public List<CustomerCommentViewModel> Comments { get; set; } = [];
}
public class CustomerNoticeViewModel
{
    public int Id { get; set; }
    public Notice Notice { get; set; } = null!;
    public string EmployeeNote { get; set; } = "";
    public string AnalysisFinding { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public DateTime AnalysisAt { get; set; }
}
public class CustomerCommentViewModel
{
    public int? SharedNoticeId { get; set; }
    public string AuthorId { get; set; } = "";
    public string Body { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
