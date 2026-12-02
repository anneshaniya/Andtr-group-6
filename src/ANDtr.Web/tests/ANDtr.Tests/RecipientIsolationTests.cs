using System.Net;
using ANDtr.Web.Services;
using Microsoft.Extensions.DependencyInjection;
namespace ANDtr.Tests;
public class RecipientIsolationTests
{
    [Fact]
    public async Task TwoCustomersSeeOnlyTheirOwnFindingsEvenWithForgedCustomerId()
    {
        using var app=new TestApp();await app.SeedAsync();
        using var scope=app.Services.CreateScope();
        var reviews=scope.ServiceProvider.GetRequiredService<ReviewService>();
        var review=await reviews.CreateAsync("employee",new(){Title="Other recipient private review"});
        await reviews.AddAsync(review.Id,"employee",[1]);
        var otherId=(await scope.ServiceProvider.GetRequiredService<SharingService>().ShareAsync("employee",new(){
            ReviewId=review.Id,CustomerId="other-customer",SelectedIds=[review.Notices[0].Id]}))!.Value;
        using var first=app.Browser();await app.LoginAsync(first,"customer");
        var html=await first.GetStringAsync("/Customer/Dashboard?customerId=other-customer");
        Assert.Contains("HTTP review",html);Assert.DoesNotContain("Other recipient private review",html);
        Assert.Equal(HttpStatusCode.NotFound,(await first.GetAsync($"/Customer/Details/{otherId}?customerId=other-customer")).StatusCode);
        using var second=app.Browser();await app.LoginAsync(second,"other-customer");
        html=await second.GetStringAsync("/Customer/SharedFindings?customerId=customer");
        Assert.Contains("Other recipient private review",html);Assert.DoesNotContain("HTTP review",html);
        Assert.Equal(HttpStatusCode.NotFound,(await second.GetAsync($"/Customer/Details/{app.FindingId}?customerId=customer")).StatusCode);
        var token=await TestApp.TokenAsync(second,"/Customer/Dashboard");
        var response=await second.PostAsync($"/Customer/Comment/{app.FindingId}",new FormUrlEncodedContent(new Dictionary<string,string>{
            ["Body"]="Forged recipient comment",["CustomerId"]="customer",["__RequestVerificationToken"]=token}));
        Assert.Equal(HttpStatusCode.NotFound,response.StatusCode);
    }
}
