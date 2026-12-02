using System.Net;
using ANDtr.Web.Data;
using ANDtr.Web.Models;
using ANDtr.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ANDtr.Tests;

public class FeedbackTests
{
    [Fact]
    public async Task OpeningNoticeHighlightsAndMarksOnlyVisibleCustomerComments()
    {
        using var app = new TestApp();
        await app.SeedAsync();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var first = await db.SharedNotices.SingleAsync();
        var notice = new Notice { Reference = "SECOND", Title = "Second notice", Description = "Example",
            Manufacturer = new() { Name = "Second maker" }, EquipmentType = new() { Name = "Monitor" } };
        db.Notices.Add(notice);
        await db.SaveChangesAsync();
        var reviews = scope.ServiceProvider.GetRequiredService<ReviewService>();
        await reviews.AddAsync(app.ReviewId, "employee", [notice.Id]);
        var second = new SharedNotice { SharedFindingId = app.FindingId, AuthorName = "employee",
            ReviewNoticeId = await db.ReviewNotices.Where(r => r.NoticeId == notice.Id).Select(r => r.Id).SingleAsync() };
        db.SharedNotices.Add(second);
        await db.SaveChangesAsync();

        var customers = scope.ServiceProvider.GetRequiredService<CustomerService>();
        Assert.True(await customers.CommentAsync(app.FindingId, "customer", "New customer feedback", second.Id));
        Assert.True(await customers.CommentAsync(app.FindingId, "customer", "Legacy finding feedback"));
        var sharing = scope.ServiceProvider.GetRequiredService<SharingService>();
        Assert.True(await sharing.ReplyAsync(app.FindingId, "employee", "Employee reply", second.Id));

        var firstPath = $"/Feedback/Index/{app.FindingId}?noticeId={first.Id}";
        var secondPath = $"/Feedback/Index/{app.FindingId}?noticeId={second.Id}";
        using var foreignEmployee = app.Browser();
        await app.LoginAsync(foreignEmployee, "other-employee");
        Assert.Equal(HttpStatusCode.NotFound, (await foreignEmployee.GetAsync(secondPath)).StatusCode);
        Assert.All(await db.Comments.AsNoTracking().ToListAsync(), c => Assert.Null(c.ReadAt));

        using var employee = app.Browser();
        await app.LoginAsync(employee, "employee");
        var overview = await employee.GetStringAsync(firstPath);
        Assert.Contains("feedback-new\">New</span>", overview);
        Assert.Contains("feedback-new\">Unread</span>", overview);
        Assert.DoesNotContain("New customer feedback", overview);
        Assert.Null(await db.Comments.Where(c => c.SharedNoticeId == second.Id && c.AuthorId == "customer")
            .Select(c => c.ReadAt).SingleAsync());

        var opened = await employee.GetStringAsync(secondPath);
        Assert.Contains("feedback-unread", opened);
        Assert.Contains("feedback-new\">Unread</span>", opened);
        Assert.DoesNotContain("feedback-new\">New</span>", opened);
        Assert.Contains("Employee reply", opened);
        var comments = await db.Comments.AsNoTracking().ToListAsync();
        Assert.All(comments.Where(c => c.AuthorId == "customer"), c => Assert.NotNull(c.ReadAt));
        Assert.Null(Assert.Single(comments, c => c.AuthorId == "employee").ReadAt);

        var reopened = await employee.GetStringAsync(secondPath);
        Assert.DoesNotContain("feedback-new", reopened);
        Assert.DoesNotContain("feedback-unread", reopened);
        Assert.Equal(comments.OrderBy(c => c.Id).Select(c => c.ReadAt),
            await db.Comments.OrderBy(c => c.Id).Select(c => c.ReadAt).ToListAsync());
    }
}
