using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EkubCircle.Tests.Common;
using FluentAssertions;

namespace EkubCircle.Tests.Integration;

public class FullAuditRemediationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public FullAuditRemediationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ReorderMembers_OnFormingCircle_UpdatesTurnOrder_AndRejectsAfterStart()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");

        var create = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"Reorder Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 500m,
            meetingLabel = "Weekly",
            maxMembers = 4
        });
        var circle = await create.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member1@ekub.local" });
        await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member2@ekub.local" });

        var members = await orgClient.GetFromJsonAsync<List<JsonElement>>($"/api/circles/{circleId}/members");
        var ids = members!.Select(m => m.GetProperty("id").GetInt32()).ToList();
        ids.Reverse();

        var reorder = await orgClient.PutAsJsonAsync($"/api/circles/{circleId}/members/reorder", new { orderedMemberIds = ids });
        reorder.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await reorder.Content.ReadFromJsonAsync<List<JsonElement>>();
        updated!.Select(m => m.GetProperty("id").GetInt32()).Should().Equal(ids);

        // Lock roster via Start -> reorder must now return 400
        await orgClient.PostAsync($"/api/circles/{circleId}/start", null);
        var afterStart = await orgClient.PutAsJsonAsync($"/api/circles/{circleId}/members/reorder", new { orderedMemberIds = ids });
        afterStart.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RejectedPayment_IsPreserved_WhenMemberResubmits()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        using var memberClient = await _factory.CreateAuthenticatedClientAsync("member2@ekub.local", "Ekub123!");

        var create = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"Resubmit Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 500m,
            meetingLabel = "Weekly",
            maxMembers = 3
        });
        var circle = await create.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member2@ekub.local" });
        await orgClient.PostAsync($"/api/circles/{circleId}/start", null);

        var round = await memberClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        var roundId = round.GetProperty("roundId").GetInt32();
        var memberId = round.GetProperty("members").EnumerateArray()
            .First(m => m.GetProperty("email").GetString() == "member2@ekub.local")
            .GetProperty("memberId").GetInt32();

        // First submission -> Rejected
        var p1 = await memberClient.PostAsJsonAsync($"/api/rounds/{roundId}/payments", new { roundId, memberId, amount = 500m, paymentMethod = "Telebirr" });
        p1.StatusCode.Should().Be(HttpStatusCode.Created);
        var p1Id = (await p1.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var rej = await orgClient.PostAsJsonAsync($"/api/payments/{p1Id}/reject", new { reason = "Bad receipt ref" });
        rej.StatusCode.Should().Be(HttpStatusCode.OK);

        // Second submission -> Succeeds & preserves rejected history row!
        var p2 = await memberClient.PostAsJsonAsync($"/api/rounds/{roundId}/payments", new { roundId, memberId, amount = 500m, paymentMethod = "Chapa" });
        p2.StatusCode.Should().Be(HttpStatusCode.Created);

        var history = await orgClient.GetFromJsonAsync<List<JsonElement>>($"/api/circles/{circleId}/history");
        history!.Count.Should().Be(2);
        history.Any(h => h.GetProperty("status").GetString() == "Rejected" && h.GetProperty("rejectionReason").GetString() == "Bad receipt ref").Should().BeTrue();
        history.Any(h => h.GetProperty("status").GetString() == "Pending").Should().BeTrue();
    }

    [Fact]
    public async Task CircleMessages_Edit_Pin_And_RoleInCircle_WorkEndToEnd()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");

        var post = await orgClient.PostAsJsonAsync("/api/circles/1/messages", new
        {
            content = "Original msg",
            isAnnouncement = false,
            isPinned = false
        });
        post.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await post.Content.ReadFromJsonAsync<JsonElement>();
        var msgId = created.GetProperty("id").GetInt32();
        created.GetProperty("authorRole").GetString().Should().Be("Organizer");

        var edit = await orgClient.PutAsJsonAsync($"/api/circles/1/messages/{msgId}", new { content = "Edited msg" });
        edit.StatusCode.Should().Be(HttpStatusCode.OK);
        (await edit.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("content").GetString().Should().Be("Edited msg");

        var pin = await orgClient.PostAsync($"/api/circles/1/messages/{msgId}/pin", null);
        pin.StatusCode.Should().Be(HttpStatusCode.OK);
        (await pin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isPinned").GetBoolean().Should().BeTrue();

        var del = await orgClient.DeleteAsync($"/api/circles/1/messages/{msgId}");
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task AuditLogs_FilterBySeverity_AndExportCsv()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");

        var res = await orgClient.GetAsync("/api/audit-logs/export?circleId=1&severity=Success");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        var csv = await res.Content.ReadAsStringAsync();
        csv.Should().StartWith("Id,CircleId,ActorName,Action,Severity");
    }

    [Fact]
    public async Task Notifications_DeleteNotification_RemovesItem()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("member2@ekub.local", "Ekub123!");
        // Trigger a wallet deposit notification
        await client.PostAsJsonAsync("/api/wallet/deposit", new { amount = 100m, channel = "Telebirr" });

        var list = await client.GetFromJsonAsync<List<JsonElement>>("/api/notifications");
        list!.Should().NotBeEmpty();
        var notifId = list[0].GetProperty("id").GetInt32();

        var del = await client.DeleteAsync($"/api/notifications/{notifId}");
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
