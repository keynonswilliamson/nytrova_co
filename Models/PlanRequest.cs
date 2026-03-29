namespace Nytrova.Models;

public class PlanRequest
{
    public int Id { get; set; }
    public int PlanId { get; set; }
    public Plan? Plan { get; set; }
    public string RequestingUserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public PlanRequestStatus Status { get; set; } = PlanRequestStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Utc when the host accepted/declined or the requester withdrew (null while pending).</summary>
    public DateTime? RespondedAt { get; set; }
}
