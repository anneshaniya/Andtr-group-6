using System.ComponentModel.DataAnnotations;
using ANDtr.Web.Models;
namespace ANDtr.Web.ViewModels;
public class NoticeFilterViewModel : IValidatableObject
{
    [StringLength(150)] public string? Keyword { get; set; }
    public int? ManufacturerId { get; set; }
    public int? EquipmentTypeId { get; set; }
    [EnumDataType(typeof(Severity))] public Severity? Severity { get; set; }
    [DataType(DataType.Date)] public DateTime? From { get; set; }
    [DataType(DataType.Date)] public DateTime? To { get; set; }
    public string Sort { get; set; } = "newest";
    [Range(1, 100000)] public int Page { get; set; } = 1;
    public List<Notice> Results { get; set; } = [];
    public List<Manufacturer> Manufacturers { get; set; } = [];
    public List<EquipmentType> EquipmentTypes { get; set; } = [];
    public int Total { get; set; }
    [RegularExpression("^(split|table)$")] public string Layout { get; set; } = "split";
    [MaxLength(4)] public List<Severity> Severities { get; set; } = [];
    [MaxLength(100)] public List<int> EquipmentTypeIds { get; set; } = [];
    public int? SelectedId { get; set; }
    public Notice? SelectedNotice { get; set; }
    public List<Review> Reviews { get; set; } = [];
    public List<ReviewNotice> AnalysisRows { get; set; } = [];
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (From > To) yield return new("Start date must precede end date.", [nameof(From)]);
        if (Severities.Any(s => !Enum.IsDefined(s))) yield return new("Choose a valid severity.", [nameof(Severities)]);
        if (!new[] { "newest", "oldest", "severity", "manufacturer", "equipment" }.Contains(Sort))
            yield return new("Invalid sort option.", [nameof(Sort)]);
    }
}
