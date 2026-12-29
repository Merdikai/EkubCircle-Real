namespace EkubCircle.Application.DTOs.Circles;

public class CreateCircleRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "Community";
    public bool IsPublic { get; set; } = true;
    public decimal ContributionAmount { get; set; }
    public string MeetingLabel { get; set; } = "Weekly";
    public int MaxMembers { get; set; } = 10;
    public int GracePeriodHours { get; set; } = 24;
    public decimal LateFeePercent { get; set; } = 0m;
    public decimal OrganizerFeePercent { get; set; } = 0m;
    public string? MeetingLocation { get; set; }
    public string? Rules { get; set; }
}

public class UpdateCircleRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "Community";
    public bool IsPublic { get; set; } = true;
    public decimal ContributionAmount { get; set; }
    public string MeetingLabel { get; set; } = "Weekly";
    public int MaxMembers { get; set; } = 10;
    public int GracePeriodHours { get; set; } = 24;
    public decimal LateFeePercent { get; set; } = 0m;
    public decimal OrganizerFeePercent { get; set; } = 0m;
    public string? MeetingLocation { get; set; }
    public string? Rules { get; set; }
}

public class JoinByInviteCodeRequestDto
{
    public string InviteCode { get; set; } = string.Empty;
}

public class AddMemberRequestDto
{
    public string Email { get; set; } = string.Empty;
}

public class CircleMemberDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int MemberOrder { get; set; }
    public string RoleInCircle { get; set; } = string.Empty;
    public bool HasReceived { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class CircleDto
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
    public string MeetingLabel { get; set; } = string.Empty;
    public int MaxMembers { get; set; } = 10;
    public string Status { get; set; } = string.Empty;
    public int CreatedByUserId { get; set; }
    public string CreatedByUserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? PausedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int MemberCount { get; set; }
    public int TotalRounds { get; set; }
    public int CurrentRoundNumber { get; set; }
    public decimal TotalSaved { get; set; }
    public DateTime? NextDueDate { get; set; }
    public int? NextContributionDays { get; set; }
    public bool IsCurrentUserMember { get; set; }
    public bool HasPendingJoinRequest { get; set; }
    public decimal TargetAmount => ContributionAmount * (MemberCount > 0 ? MemberCount : MaxMembers);
}

public class CircleDetailDto : CircleDto
{
    public List<CircleMemberDto> Members { get; set; } = new();
}

public class CircleSummaryDto
{
    public int CircleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal ContributionAmount { get; set; }
    public string MeetingLabel { get; set; } = string.Empty;
    public int TotalMembers { get; set; }
    public int TotalRounds { get; set; }
    public int CompletedRoundsCount { get; set; }
    public decimal TotalPotDisbursed { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<CircleSummaryRoundDto> Rounds { get; set; } = new();
    public List<CircleSummaryMemberDto> Members { get; set; } = new();
}

public class CircleSummaryRoundDto
{
    public int RoundNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ReceiverName { get; set; } = string.Empty;
    public decimal PotAmount { get; set; }
    public DateTime? PaidOutAt { get; set; }
}

public class CircleSummaryMemberDto
{
    public int MemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int MemberOrder { get; set; }
    public bool HasReceived { get; set; }
    public int TotalContributionsPaid { get; set; }
}
