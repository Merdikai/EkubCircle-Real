namespace EkubCircle.Domain.Enums;

public static class CircleStatus
{
    public const string Draft = "Draft";
    public const string Forming = "Forming";
    public const string Active = "Active";
    public const string Paused = "Paused";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class CircleFrequency
{
    public const string Weekly = "Weekly";
    public const string Monthly = "Monthly";
}

public static class CircleRole
{
    public const string Organizer = "Organizer";
    public const string Member = "Member";
}

public static class RoundStatus
{
    public const string Pending = "Pending";
    public const string Open = "Open";
    public const string Drawn = "Drawn";
    public const string Closed = "Closed";
    public const string PaidOut = "PaidOut";
}

public static class PaymentType
{
    public const string Normal = "Normal";
    public const string Extra = "Extra";
    public const string Contribution = "Normal";
    public const string Payout = "Payout";
}

public static class PaymentStatus
{
    public const string Pending = "Pending";
    public const string Paid = "Paid";
    public const string Failed = "Failed";
    public const string Rejected = "Rejected";
}

public static class JoinRequestStatus
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
}

public static class WalletTransactionType
{
    public const string Deposit = "Deposit";
    public const string Withdrawal = "Withdrawal";
    public const string Contribution = "Contribution";
    public const string Payout = "Payout";
    public const string Refund = "Refund";
    public const string Fee = "Fee";
}

public static class AuditSeverity
{
    public const string Info = "Info";
    public const string Success = "Success";
    public const string Warning = "Warning";
    public const string Security = "Security";
}

public static class CircleCategory
{
    public const string Community = "Community";
    public const string Tech = "Tech";
    public const string Business = "Business";
    public const string Family = "Family";
    public const string Diaspora = "Diaspora";
    public const string Emergency = "Emergency";
}

public static class UserRole
{
    public const string Member = "Member";
    public const string Organizer = "Organizer";
    public const string Admin = "Admin";
    public const string User = "User";

    public static string NormalizePublicRegistrationRole(string? role)
    {
        // Public self-registration can never escalate to Admin.
        if (string.IsNullOrWhiteSpace(role)) return Member;
        var r = role.Trim().ToLowerInvariant();
        if (r is "organizer" or "organizers") return Organizer;
        return Member;
    }

    public static string NormalizeRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return Member;
        var r = role.Trim().ToLowerInvariant();
        if (r is "admin" or "administrator") return Admin;
        if (r is "organizer" or "organizers") return Organizer;
        if (r is "member" or "members" or "user" or "users") return Member;
        return Member;
    }
}

