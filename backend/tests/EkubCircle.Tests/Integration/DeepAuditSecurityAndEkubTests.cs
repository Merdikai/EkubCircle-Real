using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EkubCircle.Tests.Common;
using FluentAssertions;

namespace EkubCircle.Tests.Integration;

public class DeepAuditSecurityAndEkubTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public DeepAuditSecurityAndEkubTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PublicRegistration_WithAdminRole_DowngradesToMember()
    {
        var client = _factory.CreateClient();
        var email = $"escalate_{Guid.NewGuid().ToString()[..6]}@test.local";

        var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Test User",
            email,
            password = "StrongPassword123!",
            role = "Admin"
        });

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("user").GetProperty("role").GetString().Should().Be("Member");
    }

    [Fact]
    public async Task NonMember_CannotRead_OtherCirclePayments_OrJoinRequests()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        using var outsiderClient = await _factory.CreateAuthenticatedClientAsync("member4@ekub.local", "Ekub123!");

        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"Private Audit Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 500m,
            meetingLabel = "Weekly",
            isPublic = false,
            maxMembers = 5
        });
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        var histRes = await outsiderClient.GetAsync($"/api/circles/{circleId}/history");
        histRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var exportRes = await outsiderClient.GetAsync($"/api/payments/export?circleId={circleId}");
        exportRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var jrRes = await outsiderClient.GetAsync($"/api/join-requests/circle/{circleId}");
        jrRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Self-request to private circle must also be rejected
        var selfJoinRes = await outsiderClient.PostAsJsonAsync("/api/join-requests", new
        {
            circleId,
            message = "Sneaking in"
        });
        selfJoinRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task InviteCode_AllowsJoiningPrivateCircle_AndOrganizerCanPauseResume()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        using var joinerClient = await _factory.CreateAuthenticatedClientAsync("member4@ekub.local", "Ekub123!");

        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"InviteCode Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 400m,
            meetingLabel = "Weekly",
            isPublic = false,
            maxMembers = 4,
            organizerFeePercent = 2m
        });
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();
        var inviteCode = circle.GetProperty("inviteCode").GetString();
        inviteCode.Should().StartWith("EK-");

        var joinRes = await joinerClient.PostAsJsonAsync("/api/circles/join-by-code", new { inviteCode });
        joinRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var startRes = await orgClient.PostAsync($"/api/circles/{circleId}/start", null);
        startRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var pauseRes = await orgClient.PostAsync($"/api/circles/{circleId}/pause", null);
        pauseRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var paused = await pauseRes.Content.ReadFromJsonAsync<JsonElement>();
        paused.GetProperty("status").GetString().Should().Be("Paused");

        var resumeRes = await orgClient.PostAsync($"/api/circles/{circleId}/resume", null);
        resumeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var resumed = await resumeRes.Content.ReadFromJsonAsync<JsonElement>();
        resumed.GetProperty("status").GetString().Should().Be("Active");
    }

    [Fact]
    public async Task ExternalSelfPayment_StartsPending_ThenOrganizerVerifies_AndRejectsReDraw()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        using var memberClient = await _factory.CreateAuthenticatedClientAsync("member2@ekub.local", "Ekub123!");

        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"VerifyPay Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 500m,
            meetingLabel = "Weekly",
            maxMembers = 3,
            organizerFeePercent = 5m
        });
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member2@ekub.local" });
        await orgClient.PostAsync($"/api/circles/{circleId}/start", null);

        var currentRound = await memberClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        var roundId = currentRound.GetProperty("roundId").GetInt32();
        var memberEntry = currentRound.GetProperty("members").EnumerateArray()
            .First(m => m.GetProperty("email").GetString() == "member2@ekub.local");
        var memberId = memberEntry.GetProperty("memberId").GetInt32();

        // Organizer cannot debit another member's Wallet
        var illegalDebit = await orgClient.PostAsJsonAsync($"/api/rounds/{roundId}/payments", new
        {
            roundId,
            memberId,
            amount = 500m,
            paymentMethod = "Wallet"
        });
        illegalDebit.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Member self-pays via Telebirr -> Pending until verified
        var selfPay = await memberClient.PostAsJsonAsync($"/api/rounds/{roundId}/payments", new
        {
            roundId,
            memberId,
            amount = 500m,
            paymentMethod = "Telebirr",
            notes = "Sent via Telebirr #123"
        });
        selfPay.StatusCode.Should().Be(HttpStatusCode.Created);
        var payment = await selfPay.Content.ReadFromJsonAsync<JsonElement>();
        var paymentId = payment.GetProperty("id").GetInt32();
        payment.GetProperty("status").GetString().Should().Be("Pending");

        // Pot must still be 0 before verification
        var roundBeforeVerify = await orgClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        roundBeforeVerify.GetProperty("currentPotAmount").GetDecimal().Should().Be(0m);

        // Organizer verifies payment
        var verifyRes = await orgClient.PostAsync($"/api/payments/{paymentId}/verify", null);
        verifyRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var verified = await verifyRes.Content.ReadFromJsonAsync<JsonElement>();
        verified.GetProperty("status").GetString().Should().Be("Paid");

        // Pot now reflects verified payment
        var roundAfterVerify = await orgClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        roundAfterVerify.GetProperty("currentPotAmount").GetDecimal().Should().Be(500m);

        // Draw once succeeds; second draw must be blocked!
        var draw1 = await orgClient.PostAsync($"/api/rounds/{roundId}/draw", null);
        draw1.StatusCode.Should().Be(HttpStatusCode.OK);

        var draw2 = await orgClient.PostAsync($"/api/rounds/{roundId}/draw", null);
        draw2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CircleCancel_RefundsOpenRoundContributions_ToMemberWallet()
    {
        using var orgClient = await _factory.CreateAuthenticatedClientAsync("organizer@ekub.local", "Ekub123!");
        using var memberClient = await _factory.CreateAuthenticatedClientAsync("member3@ekub.local", "Ekub123!");

        var createRes = await orgClient.PostAsJsonAsync("/api/circles", new
        {
            name = $"CancelRefund Ekub {Guid.NewGuid().ToString()[..6]}",
            contributionAmount = 300m,
            meetingLabel = "Weekly",
            maxMembers = 3
        });
        var circle = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var circleId = circle.GetProperty("id").GetInt32();

        await orgClient.PostAsJsonAsync($"/api/circles/{circleId}/members", new { email = "member3@ekub.local" });
        await orgClient.PostAsync($"/api/circles/{circleId}/start", null);

        var round = await memberClient.GetFromJsonAsync<JsonElement>($"/api/circles/{circleId}/rounds/current");
        var roundId = round.GetProperty("roundId").GetInt32();
        var memberId = round.GetProperty("members").EnumerateArray()
            .First(m => m.GetProperty("email").GetString() == "member3@ekub.local")
            .GetProperty("memberId").GetInt32();

        var walletBefore = (await memberClient.GetFromJsonAsync<JsonElement>("/api/wallet")).GetProperty("balance").GetDecimal();

        var pay = await memberClient.PostAsJsonAsync($"/api/rounds/{roundId}/payments", new
        {
            roundId,
            memberId,
            amount = 300m,
            paymentMethod = "Wallet"
        });
        pay.StatusCode.Should().Be(HttpStatusCode.Created);

        var cancel = await orgClient.PostAsync($"/api/circles/{circleId}/cancel", null);
        cancel.StatusCode.Should().Be(HttpStatusCode.OK);

        var walletAfter = (await memberClient.GetFromJsonAsync<JsonElement>("/api/wallet")).GetProperty("balance").GetDecimal();
        walletAfter.Should().Be(walletBefore);
    }

    [Fact]
    public async Task ProfileUpdate_RejectsJavascriptAvatarUrl()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync("member1@ekub.local", "Ekub123!");
        var res = await client.PutAsJsonAsync("/api/profile", new
        {
            fullName = "Hana Girma",
            avatarUrl = "javascript:alert(1)"
        });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
