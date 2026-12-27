using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EkubCircle.Tests.Common;
using FluentAssertions;

namespace EkubCircle.Tests.Integration;

public class EkubRealWorldRulesTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public EkubRealWorldRulesTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Member_CanSelfPay_FromWallet_DebitsBalanceAndUpdatesRoundPot()
    {
        using var memberClient = await _factory.CreateAuthenticatedClientAsync("member3@ekub.local", "Ekub123!");
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");

        // Create a fresh circle so other tests don't collide
        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"Wallet SelfPay Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 500m,
            meetingLabel = "Weekly",
            maxMembers = 3
        });
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member3@ekub.local" });
        var startRes = await orgClient.PostAsync($"/api/circles/{circleId}/start", null);
        startRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var started = await startRes.Content.ReadFromJsonAsync<JsonElement>();
        started.GetProperty("totalRounds").GetInt32().Should().Be(2);

        // Verify sequential member orders 1..2 and real DueDate on current round
        var currentRound = await memberClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        var roundId = currentRound.GetProperty("roundId").GetInt32();
        currentRound.GetProperty("dueDate").GetString().Should().NotBeNullOrWhiteSpace();
        var selfMember = currentRound.GetProperty("members").EnumerateArray()
            .First(m => m.GetProperty("email").GetString() == "member3@ekub.local");
        var selfMemberId = selfMember.GetProperty("memberId").GetInt32();

        var walletBefore = await memberClient.GetFromJsonAsync<JsonElement>("/api/wallet");
        var balBefore = walletBefore.GetProperty("balance").GetDecimal();

        // Member self-pays from internal Wallet!
        var payRes = await memberClient.PostAsJsonAsync($"/api/rounds/{roundId}/payments", new
        {
            roundId,
            memberId = selfMemberId,
            amount = 500m,
            paymentMethod = "Wallet"
        });
        payRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var paid = await payRes.Content.ReadFromJsonAsync<JsonElement>();
        paid.GetProperty("transactionReference").GetString().Should().StartWith("WAL-");

        var walletAfter = await memberClient.GetFromJsonAsync<JsonElement>("/api/wallet");
        walletAfter.GetProperty("balance").GetDecimal().Should().Be(balBefore - 500m);

        var updatedRound = await memberClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        updatedRound.GetProperty("currentPotAmount").GetDecimal().Should().Be(500m);
    }

    [Fact]
    public async Task AddMember_ExceedingMaxMembers_ReturnsBadRequest()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"Capped Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 1000m,
            meetingLabel = "Monthly",
            maxMembers = 2
        });
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        var add1 = await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member1@ekub.local" });
        add1.StatusCode.Should().Be(HttpStatusCode.Created);

        var add2 = await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member2@ekub.local" });
        add2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RespondJoinRequest_ByUnauthorizedUser_ReturnsForbidden()
    {
        using var requesterClient = await _factory.CreateAuthenticatedClientAsync("member4@ekub.local", "Ekub123!");
        using var bystanderClient = await _factory.CreateAuthenticatedClientAsync("member2@ekub.local", "Ekub123!");
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");

        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"AuthJoin Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 1000m,
            meetingLabel = "Weekly",
            maxMembers = 5
        });
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        var reqRes = await requesterClient.PostAsJsonAsync("/api/join-requests", new
        {
            circleId,
            message = "Please let me join!"
        });
        reqRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var jr = await reqRes.Content.ReadFromJsonAsync<JsonElement>();
        var reqId = jr.GetProperty("id").GetInt32();

        var unauthorizedAccept = await bystanderClient.PostAsync($"/api/join-requests/{reqId}/accept", null);
        unauthorizedAccept.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var organizerAccept = await orgClient.PostAsync($"/api/join-requests/{reqId}/accept", null);
        organizerAccept.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
