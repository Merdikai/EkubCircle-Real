namespace EkubCircle.Application.DTOs.Messages;

public class CircleMessageDto
{
    public int Id { get; set; }
    public int CircleId { get; set; }
    public int AuthorUserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = string.Empty;
    public string? AuthorAvatarUrl { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsAnnouncement { get; set; }
    public bool IsPinned { get; set; }
    public DateTime? PinnedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PostCircleMessageRequestDto
{
    public string Content { get; set; } = string.Empty;
    public bool IsAnnouncement { get; set; } = false;
    public bool IsPinned { get; set; } = false;
}

public class UpdateCircleMessageRequestDto
{
    public string Content { get; set; } = string.Empty;
}
