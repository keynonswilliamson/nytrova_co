namespace Nytrova.Models;

public enum PlanRequestStatus
{
    Pending = 0,
    Accepted = 1,
    Declined = 2,

    /// <summary>Requester cancelled before a host decision (reserved for future flow).</summary>
    Withdrawn = 3
}
