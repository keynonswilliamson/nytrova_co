namespace Nytrova.Models;

public class Plan
{
    public int Id { get; set; }

    /// <summary>Identity user id of the host who created the plan.</summary>
    public string OwnerUserId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;

    /// <summary>Calendar day the plan is for (browse filters on &quot;today&quot; use this).</summary>
    public DateOnly PlanDate { get; set; }

    public TimeOnly Time { get; set; }
    public string Budget { get; set; } = string.Empty;
    public string VenueType { get; set; } = string.Empty;
    public string Vibe { get; set; } = string.Empty;
    public string LookingFor { get; set; } = string.Empty;
    public bool IsGroupOpen { get; set; }

    /// <summary>
    /// Maximum number of accepted joiners (not counting the host).
    /// One-on-one plans use 1; group plans use 2 or more. When this many people are accepted, the plan closes automatically.
    /// </summary>
    public int MaxParticipants { get; set; } = 1;

    public string? PreferencesNotes { get; set; }
    public string SuggestedPlanSummary { get; set; } = string.Empty;
    public string EstimatedCost { get; set; } = string.Empty;
    public PlanStatus Status { get; set; } = PlanStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MockItineraryStep> ItinerarySteps { get; set; } = new List<MockItineraryStep>();
    public ICollection<PlanRequest> PlanRequests { get; set; } = new List<PlanRequest>();
}
