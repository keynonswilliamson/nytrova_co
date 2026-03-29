using Nytrova.Models;

namespace Nytrova.Services;

/// <summary>Primary action for a dashboard card (label + relative URL).</summary>
public record DashboardAction(string Label, string Href);

public record DashboardProfileHeader(
    string? FirstName,
    bool ProfileLaunchReady,
    int ProfileCompletionPercent);

/// <summary>Plan you host that is still live on the board (active + today or future).</summary>
public record DashboardHostedActiveCard(
    int PlanId,
    string Title,
    string CityState,
    DateOnly PlanDate,
    TimeOnly Time,
    bool IsGroupOpen,
    int MaxParticipants,
    int AcceptedJoinCount,
    int PendingIncomingCount,
    DateTime CreatedAtUtc,
    string StatusLine,
    DashboardAction PrimaryAction);

/// <summary>Someone requested to join your plan (pending).</summary>
public record DashboardIncomingRequestCard(
    int PlanRequestId,
    int PlanId,
    string PlanTitle,
    DateOnly PlanDate,
    TimeOnly Time,
    string FromDisplayName,
    DateTime CreatedAtUtc,
    string StatusLine,
    DashboardAction PrimaryAction);

/// <summary>Join request you sent (pending or declined — accepted appears under Confirmed).</summary>
public record DashboardOutgoingRequestCard(
    int PlanRequestId,
    int PlanId,
    string PlanTitle,
    DateOnly PlanDate,
    TimeOnly Time,
    DateTime CreatedAtUtc,
    PlanRequestStatus Status,
    string StatusLine,
    DashboardAction PrimaryAction);

/// <summary>Upcoming meetup you are part of (as host with accepted joiners, or as accepted guest).</summary>
public record DashboardConfirmedCard(
    DashboardConfirmedRole Role,
    int PlanId,
    string Title,
    DateOnly PlanDate,
    TimeOnly Time,
    int AcceptedGuestCount,
    bool PlanIsActive,
    string StatusLine,
    DashboardAction PrimaryAction);

public enum DashboardConfirmedRole
{
    Host,
    Guest
}

/// <summary>Hosted plan that ended or was closed, or a past join you were accepted to.</summary>
public record DashboardClosedCard(
    DashboardClosedKind Kind,
    int PlanId,
    string Title,
    DateOnly PlanDate,
    TimeOnly Time,
    string StatusLine,
    DashboardAction PrimaryAction);

public enum DashboardClosedKind
{
    HostedPlan,
    JoinedPlan
}

public record DashboardOverview(
    IReadOnlyList<DashboardHostedActiveCard> ActiveHostedPlans,
    IReadOnlyList<DashboardIncomingRequestCard> IncomingRequests,
    IReadOnlyList<DashboardOutgoingRequestCard> OutgoingRequests,
    IReadOnlyList<DashboardConfirmedCard> ConfirmedPlans,
    IReadOnlyList<DashboardClosedCard> ClosedPlans);

public record DashboardPageModel(
    DashboardProfileHeader Profile,
    DashboardOverview Overview);

public interface IDashboardService
{
    /// <summary>Loads profile header fields and all dashboard sections for the signed-in user.</summary>
    Task<DashboardPageModel?> GetPageModelAsync(string? userId, CancellationToken cancellationToken = default);

    /// <summary>Lightweight count for nav badges (pending incoming requests to the host).</summary>
    Task<int> GetPendingIncomingRequestCountAsync(string userId, CancellationToken cancellationToken = default);
}
