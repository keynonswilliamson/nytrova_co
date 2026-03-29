using Nytrova.Models;

namespace Nytrova.Services;

/// <param name="AcceptedJoinCount">Accepted joiners for this plan (excludes host).</param>
/// <param name="MaxJoinSlots">Same as plan.MaxParticipants (clamped to at least 1).</param>
public record PlanRequestEligibility(
    bool IsOwner,
    bool AlreadyRequested,
    bool CanRequest,
    int AcceptedJoinCount,
    int MaxJoinSlots,
    int? PendingRequestId);

public record SubmitPlanRequestResult(bool Ok, string? ErrorMessage)
{
    public static SubmitPlanRequestResult Success() => new(true, null);

    public static SubmitPlanRequestResult Fail(string message) => new(false, message);
}

public record ReviewPlanRequestResult(bool Ok, string? ErrorMessage)
{
    public static ReviewPlanRequestResult Success() => new(true, null);

    public static ReviewPlanRequestResult Fail(string message) => new(false, message);
}

public record WithdrawPlanRequestResult(bool Ok, string? ErrorMessage)
{
    public static WithdrawPlanRequestResult Success() => new(true, null);

    public static WithdrawPlanRequestResult Fail(string message) => new(false, message);
}

public interface IPlanRequestService
{
    /// <summary>UI state for the request button on a plan detail (assumes plan is non-null and visible).</summary>
    Task<PlanRequestEligibility> GetEligibilityAsync(string? viewerUserId, Plan plan, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates: active plan, not host, not duplicate, plan date not in the past, message rules.
    /// </summary>
    Task<SubmitPlanRequestResult> SubmitRequestAsync(
        string requestingUserId,
        int planId,
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Host-only. Accept or decline. When accept fills capacity (one-on-one or group), the plan deactivates and other pending requests are declined.
    /// </summary>
    Task<ReviewPlanRequestResult> ReviewRequestAsync(
        string hostUserId,
        int planRequestId,
        PlanRequestStatus decision,
        CancellationToken cancellationToken = default);

    /// <summary>Requester-only. Pending requests only; sets status to Withdrawn.</summary>
    Task<WithdrawPlanRequestResult> WithdrawRequestAsync(
        int planRequestId,
        string requestingUserId,
        CancellationToken cancellationToken = default);
}
