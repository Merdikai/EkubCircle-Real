using System.Text.Json.Serialization;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Domain.Entities;

public class Circle
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "Community";
    public bool IsPublic { get; set; } = true;
    public string? InviteCode { get; set; }
    public decimal ContributionAmount { get; set; }
    public int GracePeriodHours { get; set; } = 24;
    public decimal LateFeePercent { get; set; } = 0m;
    public decimal OrganizerFeePercent { get; set; } = 0m;
    public string? MeetingLocation { get; set; }
    public string? Rules { get; set; }
    public int MinMembers { get; set; } = 2;
    public string Frequency { get; set; } = CircleFrequency.Weekly;
    public string MeetingLabel { get => Frequency; set => Frequency = value; }
    public int MaxMembers { get; set; } = 10;
    public string Status { get; set; } = CircleStatus.Forming;
    public DateTime? StartDate { get; set; }
    public DateTime? StartedAt { get => StartDate; set => StartDate = value; }
    public DateTime? PausedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User? CreatedByUser { get; set; }
    public ICollection<CircleMember> Members { get; set; } = new List<CircleMember>();

    [JsonIgnore]
    public ICollection<Round> Rounds { get; set; } = new List<Round>();

    [JsonIgnore]
    public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();

    [JsonIgnore]
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    [JsonIgnore]
    public ICollection<CircleMessage> Messages { get; set; } = new List<CircleMessage>();

    public static string GenerateInviteCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(8);
        var codeChars = new char[8];
        for (int i = 0; i < 8; i++)
        {
            codeChars[i] = chars[bytes[i] % chars.Length];
        }
        return $"EK-{new string(codeChars, 0, 4)}-{new string(codeChars, 4, 4)}";
    }
}
