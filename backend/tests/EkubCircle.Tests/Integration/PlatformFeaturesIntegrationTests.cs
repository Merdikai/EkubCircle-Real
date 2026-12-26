using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EkubCircle.Tests.Common;
using FluentAssertions;

namespace EkubCircle.Tests.Integration;

public class PlatformFeaturesIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public PlatformFeaturesIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Wallet_DepositAndWithdraw_UpdatesBalanceAndHistory()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("member2@ekub.local", "Ekub123!");

        var initial = await client.GetFromJsonAsync<JsonElement>("/api/wallet");
        var initialBalance = initial.GetProperty("balance").GetDecimal();

        var depositRes = await client.PostAsJsonAsync("/api/wallet/deposit", new { amount = 1500m, channel = "Telebirr", notes = "Test top-up" });
        depositRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var withdrawRes = await client.PostAsJsonAsync("/api/wallet/withdraw", new { amount = 500m, channel = "Chapa", notes = "Test cashout" });
        withdrawRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var after = await client.GetFromJsonAsync<JsonElement>("/api/wallet");
        after.GetProperty("balance").GetDecimal().Should().Be(initialBalance + 1000m);
        after.GetProperty("transactions").GetArrayLength().Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task DiscoverCircles_WhenAuthenticated_ReturnsPublicFormingCircles()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("member3@ekub.local", "Ekub123!");
        var res = await client.GetAsync("/api/circles/discover");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var list = await res.Content.ReadFromJsonAsync<List<JsonElement>>();
        list.Should().NotBeNull();
        list!.Should().NotBeEmpty();
        list.All(c => c.GetProperty("status").GetString() == "Forming").Should().BeTrue();
    }

    [Fact]
    public async Task AnalyticsOverview_WhenAuthenticated_ReturnsMetricsAndBreakdowns()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        var res = await client.GetAsync("/api/analytics/overview");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var data = await res.Content.ReadFromJsonAsync<JsonElement>();
        data.GetProperty("totalCircles").GetInt32().Should().BeGreaterThanOrEqualTo(1);
        data.TryGetProperty("onTimePaymentRate", out _).Should().BeTrue();
        data.TryGetProperty("monthlyVolume", out var mv).Should().BeTrue();
        mv.GetArrayLength().Should().Be(4);
    }

    [Fact]
    public async Task CircleMessages_PostAndGet_PersistsAnnouncement()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        var postRes = await client.PostAsJsonAsync("/api/circles/1/messages", new
        {
            content = "Integration test circle announcement!",
            isAnnouncement = true,
            isPinned = false
        });
        postRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var getRes = await client.GetAsync("/api/circles/1/messages");
        getRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await getRes.Content.ReadFromJsonAsync<List<JsonElement>>();
        list!.Any(m => m.GetProperty("content").GetString() == "Integration test circle announcement!").Should().BeTrue();
    }

    [Fact]
    public async Task AuditLogs_ForMemberCircle_ReturnsEntries()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        var res = await client.GetAsync("/api/circles/1/audit-logs");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var logs = await res.Content.ReadFromJsonAsync<List<JsonElement>>();
        logs.Should().NotBeNull();
        logs!.Count.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task Notifications_MarkAllRead_ClearsUnreadNotifications()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        var res = await client.PutAsync("/api/notifications/read-all", null);
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var unread = await client.GetFromJsonAsync<List<JsonElement>>("/api/notifications?unreadOnly=true");
        unread!.Should().BeEmpty();
    }

    [Fact]
    public async Task PaymentsExport_ReturnsCsvFile()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        var res = await client.GetAsync("/api/payments/export?circleId=1");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        var csv = await res.Content.ReadAsStringAsync();
        csv.Should().StartWith("Id,RoundNumber,MemberName");
    }

    [Fact]
    public async Task Profile_Update_ReturnsUpdatedFields()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("member4@ekub.local", "Ekub123!");
        var res = await client.PutAsJsonAsync("/api/profile", new
        {
            fullName = "Selam Fikre",
            phoneNumber = "+251911555555",
            bio = "Updated architect bio",
            preferredLanguage = "am"
        });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var user = await res.Content.ReadFromJsonAsync<JsonElement>();
        user.GetProperty("bio").GetString().Should().Be("Updated architect bio");
        user.GetProperty("preferredLanguage").GetString().Should().Be("am");
    }
}
