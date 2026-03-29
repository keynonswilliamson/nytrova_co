using Nytrova.Models;

namespace Nytrova.Services;

public enum PlanAudienceFilter
{
    Any = 0,
    OneOnOne = 1,
    Group = 2
}

public record PlanBrowseFilter(
    string? City,
    string? State,
    DateOnly? PlanDate,
    PlanAudienceFilter Audience,
    bool OnlyNotRequested,
    bool OnlyOpen,
    string Sort)
{
    public static PlanBrowseFilter Default => new(null, null, null, PlanAudienceFilter.Any, false, false, "soonest");
}

public record PlanMutationResult(bool Ok, string? ErrorMessage)
{
    public static PlanMutationResult Success() => new(true, null);

    public static PlanMutationResult Fail(string message) => new(false, message);
}

/// <summary>Editable plan fields (same core shape as create flow).</summary>
public record PlanUpdateInput(
    string Title,
    string Description,
    string City,
    string State,
    DateOnly PlanDate,
    TimeOnly Time,
    string Budget,
    string VenueType,
    string Vibe,
    string LookingFor,
    bool IsGroupOpen,
    int MaxParticipants,
    string? PreferencesNotes);

public record PlanBrowseItem(
    int Id,
    string HostFirstName,
    string City,
    string State,
    DateOnly PlanDate,
    TimeOnly Time,
    string Budget,
    string Vibe,
    string VenueType,
    string Title,
    string Description,
    string LookingFor,
    bool IsGroupOpen,
    int MaxParticipants,
    int AcceptedJoinCount,
    int PendingRequestCount,
    bool IsOwner,
    bool HasRequested,
    bool IsAcceptedForViewer,
    DateTime CreatedAtUtc,
    string? HostPhotoUrl);

public interface IPlanService
{
    /// <summary>Returns the plan only if it is currently active (not deactivated).</summary>
    Task<Plan?> GetActivePlanByIdAsync(int planId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plan detail visibility: active plans (respecting past-date rule), or a deactivated plan only for the host.
    /// </summary>
    Task<Plan?> GetPlanForDetailsAsync(int planId, string? viewerUserId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>Loads a plan for editing when the user is the owner (any status).</summary>
    Task<Plan?> GetPlanForOwnerAsync(int planId, string ownerUserId, CancellationToken cancellationToken = default);

    Task<PlanMutationResult> UpdatePlanAsync(int planId, string ownerUserId, PlanUpdateInput input, CancellationToken cancellationToken = default);

    Task<PlanMutationResult> DeactivatePlanAsync(int planId, string ownerUserId, CancellationToken cancellationToken = default);

    Task<PlanMutationResult> ReactivatePlanAsync(int planId, string ownerUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Browse cards with URL-friendly filters. The result keeps only active plans and supports optional "not requested" and "open only" constraints.
    /// </summary>
    Task<IReadOnlyList<PlanBrowseItem>> BrowseAsync(
        string? viewerUserId,
        PlanBrowseFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Past-dated plans are hidden from everyone except the host (browse/detail visibility).
    /// </summary>
    bool ShouldClearPlanForViewer(Plan plan, string? viewerUserId, DateOnly today);
}
