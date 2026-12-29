using System.Text.Json.Serialization;

namespace EkubCircle.Domain.Entities;

public class CircleMessage
{
    public int Id { get; set; }
    public int CircleId { get; set; }
    public int AuthorUserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsAnnouncement { get; set; } = false;
    public bool IsPinned { get; set; } = false;
    public DateTime? PinnedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public Circle? Circle { get; set; }

    public User? AuthorUser { get; set; }
}
