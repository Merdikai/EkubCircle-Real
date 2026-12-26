using System.Text.Json.Serialization;

namespace EkubCircle.Domain.Entities;

public class AuditLog
{
    public int Id { get; set; }
    public int? CircleId { get; set; }
    public int? ActorUserId { get; set; }
    public string ActorName { get; set; } = "System";
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Severity { get; set; } = "Info"; // Info, Success, Warning, Security
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public Circle? Circle { get; set; }

    [JsonIgnore]
    public User? ActorUser { get; set; }
}
