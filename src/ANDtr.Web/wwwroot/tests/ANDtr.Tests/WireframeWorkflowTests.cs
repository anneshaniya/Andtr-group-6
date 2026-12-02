using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using ANDtr.Web.Models;
using ANDtr.Web.Services;
using ANDtr.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Tests;
public class WireframeWorkflowTests
{
    [Fact] public async Task WorkspaceSavesGroupsAndPrioritiesAndRejectsForeignRows()
    {
        await using var s = await Scenario.CreateAsync();
        var review = await s.Reviews.CreateAsync("employee", new() { Title = "Grouping review" });
        await s.Reviews.AddAsync(review.Id, "employee", [1,2]);
        var row = review.Notices[0];
        Assert.True(await s.Reviews.SaveWorkspaceAsync(review.Id, "employee", new() { Title = "Renamed review", Rows = [new() { Id = row.Id, GroupName = "Battery group", Priority = Priority.High }] }));
        s.Db.ChangeTracker.Clear(); var saved = await s.Reviews.GetAsync(review.Id, "employee");
        Assert.Equal("Battery group", saved!.Notices.Single(n=>n.Id==row.Id).GroupName);
        Assert.Equal(Priority.High, saved.Notices.Single(n=>n.Id==row.Id).Priority);
        Assert.False(await s.Reviews.SaveWorkspaceAsync(review.Id, "employee", new() { Title = "Tampered", Rows = [new() { Id = 999, GroupName = "Foreign", Priority = Priority.Low }] }));
        Assert.Equal("Renamed review", (await s.Reviews.GetAsync(review.Id, "employee"))!.Title);
        Assert.False(await s.Reviews.RemoveAsync(row.Id,"other-employee"));
        Assert.True(await s.Reviews.RemoveAsync(row.Id,"employee"));
        Assert.Single((await s.Reviews.GetAsync(review.Id,"employee"))!.Notices);
    }
    [Fact] public async Task SharesRespectPerNoticeCommentChoicesAndConversationMembership()
    {
        await using var s = await Scenario.CreateAsync(); var review = await s.Reviews.CreateAsync("employee",new(){Title="Share choices"});
        await s.Reviews.AddAsync(review.Id,"employee",[1,2]);
        foreach(var row in review.Notices) await s.Reviews.SaveAnalysisAsync(row.Id,"employee",new(){EmployeeNote="Private comment",AnalysisFinding="Private analysis"});
        var ids = review.Notices.Select(n=>n.Id).ToArray();
        var first = (await s.Sharing.ShareAsync("employee",new(){ReviewId=review.Id,CustomerId="customer",SelectedIds=ids,IncludeAllComments=false,CommentIds=[ids[0]]}))!.Value;
        var second = (await s.Sharing.ShareAsync("employee",new(){ReviewId=review.Id,CustomerId="other-customer",SelectedIds=[ids[1]]}))!.Value;
        var f = await s.Customers.GetAsync(first,"customer");
        Assert.Equal("Private comment",f!.Notices[0].EmployeeNote);Assert.Equal("",f.Notices[1].EmployeeNote);Assert.Equal("",f.Notices[1].AnalysisFinding);
        var foreign = (await s.Customers.GetAsync(second,"other-customer"))!.Notices.Single();
        Assert.False(await s.Customers.CommentAsync(first,"customer","Cross-finding",foreign.Id));
        Assert.False(await s.Sharing.ReplyAsync(first,"employee","Cross-finding",foreign.Id));
        Assert.True(await s.Customers.CommentAsync(first,"customer","Question",f.Notices[0].Id));
        Assert.True(await s.Sharing.ReplyAsync(first,"employee","Reply",f.Notices[0].Id));
        var detail=await s.Customers.GetAsync(first,"customer");
        Assert.All(detail!.Comments,c=>Assert.Equal(f.Notices[0].Id,c.SharedNoticeId));
        Assert.False(await s.Reviews.RemoveAsync(ids[0],"employee"));
        Assert.True(await s.Sharing.RevokeAsync(first,"employee"));
        Assert.True(await s.Reviews.RemoveAsync(ids[0],"employee"));
    }
    [Fact] public async Task FilterTableSupportsMultipleSeverityAndEquipmentChoices()
    {
        await using var s=await Scenario.CreateAsync();
        Assert.Equal(2,(await s.Search.SearchAsync(new(){Severities=[Severity.High,Severity.Critical],EquipmentTypeIds=[1,2]})).Total);
        Assert.Single((await s.Search.SearchAsync(new(){Severities=[Severity.High],EquipmentTypeIds=[1,2]})).Results);
    }
    [Fact] public async Task ReportsAreRealDocumentsAndRespectSelectedComments()
    {
        await using var s=await Scenario.CreateAsync();var review=await s.Reviews.CreateAsync("employee",new(){Title="Report (test)"});
        await s.Reviews.AddAsync(review.Id,"employee",[1,2]);
        await s.Reviews.SaveAnalysisAsync(review.Notices[0].Id,"employee",new(){EmployeeNote="Included comment"});
        await s.Reviews.SaveAnalysisAsync(review.Notices[1].Id,"employee",new(){EmployeeNote="EXCLUDED COMMENT"});
        var lines=ReportDocumentService.Lines(review,review.Notices,false,[review.Notices[0].Id]);
        Assert.Contains(lines,line=>line.Contains("Included comment"));Assert.DoesNotContain(lines,line=>line.Contains("EXCLUDED COMMENT"));
        var pdf=ReportDocumentService.Pdf(lines.Concat(Enumerable.Repeat("Additional page (test) text",120)));
        Assert.StartsWith("%PDF-1.4",Encoding.ASCII.GetString(pdf));
        using var stream=new MemoryStream(ReportDocumentService.Word(lines.Concat(["Unicode: தமிழ் සිංහල < & >"])));
        using var zip=new ZipArchive(stream);Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
        using var xmlStream=zip.GetEntry("word/document.xml")!.Open();var document=XDocument.Load(xmlStream);
        Assert.Contains("தமிழ் සිංහල < & >",document.Root!.Value);
        var evidence=Environment.GetEnvironmentVariable("ANDTR_REPORT_EVIDENCE_DIRECTORY");
        if(evidence is not null){Directory.CreateDirectory(evidence);await File.WriteAllBytesAsync(Path.Combine(evidence,"report-sample.pdf"),pdf);await File.WriteAllBytesAsync(Path.Combine(evidence,"report-sample.docx"),ReportDocumentService.Word(lines));}
    }
}
