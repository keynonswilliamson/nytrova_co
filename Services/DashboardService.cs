using Nytrova.Data;
using Nytrova.Models;
using Microsoft.EntityFrameworkCore;

namespace Nytrova.Services;

public class DashboardService(IDbContextFactory<ApplicationDbContext> dbFactory) : IDashboardService
{
    public async Task<DashboardPageModel?> GetPageModelAsync(string? userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var profile = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        var header = new DashboardProfileHeader(
            profile?.FirstName,
            profile is not null && ProfileCompletionHelper.IsLaunchReady(profile),
            ProfileCompletionHelper.PercentComplete(profile));

        var today = DateOnly.FromDateTime(DateTime.Today);
        var overview = await BuildOverviewAsync(db, userId, today, cancellationToken);
        return new DashboardPageModel(header, overview);
    }

    public async Task<int> GetPendingIncomingRequestCountAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.PlanRequests.AsNoTracking()
            .Join(
                db.Plans.AsNoTracking(),
                r => r.PlanId,
                p => p.Id,
                (r, p) => new { r, p })
            .Where(x => x.p.OwnerUserId == userId && x.r.Status == PlanRequestStatus.Pending)
            .CountAsync(cancellationToken);
    }

    private static async Task<DashboardOverview> BuildOverviewAsync(
        ApplicationDbContext db,
        string userId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var activeHosted = await db.Plans.AsNoTracking()
            .Where(p => p.OwnerUserId == userId && p.Status == PlanStatus.Active && p.PlanDate >= today)
            .OrderBy(p => p.PlanDate)
            .ThenBy(p => p.Time)
            .Take(16)
            .ToListAsync(cancellationToken);

        var activeIds = activeHosted.Select(p => p.Id).ToList();
        var pendingByPlan = activeIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.PlanRequests.AsNoTracking()
                .Where(r => activeIds.Contains(r.PlanId) && r.Status == PlanRequestStatus.Pending)
                .GroupBy(r => r.PlanId)
                .Select(g => new { g.Key, Cnt = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Cnt, cancellationToken);

        var acceptedByPlan = activeIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.PlanRequests.AsNoTracking()
                .Where(r => activeIds.Contains(r.PlanId) && r.Status == PlanRequestStatus.Accepted)
                .GroupBy(r => r.PlanId)
                .Select(g => new { g.Key, Cnt = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Cnt, cancellationToken);

        var activeCards = activeHosted.Select(p =>
        {
            var cap = Math.Max(1, p.MaxParticipants);
            var acc = acceptedByPlan.GetValueOrDefault(p.Id);
            var pend = pendingByPlan.GetValueOrDefault(p.Id);
            var status = p.IsGroupOpen
                ? $"Group · {acc}/{cap} joiners · {pend} pending request(s)"
                : pend > 0
                    ? $"One-on-one · {pend} pending · first accept closes the plan"
                    : acc >= 1
                        ? "One-on-one · guest confirmed"
                        : "One-on-one · waiting for a request";

            var action = pend > 0
                ? new DashboardAction("Respond to requests", "/requests")
                : acc < cap
                    ? new DashboardAction("View plan & wait for requests", $"/tonight/{p.Id}")
                    : new DashboardAction("View plan", $"/tonight/{p.Id}");

            return new DashboardHostedActiveCard(
                p.Id,
                p.Title,
                $"{p.City}, {p.State}",
                p.PlanDate,
                p.Time,
                p.IsGroupOpen,
                cap,
                acc,
                pend,
                p.CreatedAt,
                status,
                action);
        }).ToList();

        var incomingRaw = await (
                from r in db.PlanRequests.AsNoTracking()
                join p in db.Plans.AsNoTracking() on r.PlanId equals p.Id
                where p.OwnerUserId == userId && r.Status == PlanRequestStatus.Pending
                orderby r.CreatedAt descending
                select new
                {
                    r.Id,
                    r.PlanId,
                    r.CreatedAt,
                    r.RequestingUserId,
                    p.Title,
                    p.PlanDate,
                    p.Time
                })
            .Take(20)
            .ToListAsync(cancellationToken);

        var requesterIds = incomingRaw.Select(x => x.RequestingUserId).Distinct().ToList();
        var nameByUser = requesterIds.Count == 0
            ? new Dictionary<string, string>()
            : await db.Users.AsNoTracking()
                .Where(u => requesterIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FirstName ?? "", cancellationToken);

        var incomingCards = incomingRaw.Select(x =>
        {
            var name = nameByUser.GetValueOrDefault(x.RequestingUserId);
            var display = string.IsNullOrWhiteSpace(name) ? "Member" : name;
            return new DashboardIncomingRequestCard(
                x.Id,
                x.PlanId,
                x.Title,
                x.PlanDate,
                x.Time,
                display,
                x.CreatedAt,
                "Waiting for your answer",
                new DashboardAction("Accept or decline", "/requests"));
        }).ToList();

        var outgoingRaw = await (
                from r in db.PlanRequests.AsNoTracking()
                join p in db.Plans.AsNoTracking() on r.PlanId equals p.Id
                where r.RequestingUserId == userId
                      && (r.Status == PlanRequestStatus.Pending
                          || r.Status == PlanRequestStatus.Declined
                          || r.Status == PlanRequestStatus.Withdrawn)
                orderby r.CreatedAt descending
                select new
                {
                    r.Id,
                    r.PlanId,
                    r.CreatedAt,
                    RequestStatus = r.Status,
                    p.Title,
                    p.PlanDate,
                    p.Time
                })
            .Take(20)
            .ToListAsync(cancellationToken);

        var outgoingCards = outgoingRaw.Select(x =>
        {
            var (line, action) = x.RequestStatus switch
            {
                PlanRequestStatus.Pending => (
                    "Waiting for the host",
                    new DashboardAction("View plan", $"/tonight/{x.PlanId}")),
                PlanRequestStatus.Declined => (
                    "Host declined",
                    new DashboardAction("Browse more plans", "/tonight/browse")),
                PlanRequestStatus.Withdrawn => (
                    "Withdrawn",
                    new DashboardAction("Browse tonight", "/tonight/browse")),
                _ => ("", new DashboardAction("Open requests", "/requests"))
            };

            return new DashboardOutgoingRequestCard(
                x.Id,
                x.PlanId,
                x.Title,
                x.PlanDate,
                x.Time,
                x.CreatedAt,
                x.RequestStatus,
                line,
                action);
        }).ToList();

        var myPlanIds = await db.Plans.AsNoTracking()
            .Where(p => p.OwnerUserId == userId)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var acceptedCountByHostedPlan = myPlanIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.PlanRequests.AsNoTracking()
                .Where(r => myPlanIds.Contains(r.PlanId) && r.Status == PlanRequestStatus.Accepted)
                .GroupBy(r => r.PlanId)
                .Select(g => new { g.Key, Cnt = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Cnt, cancellationToken);

        var hostedWithAcceptedIds = acceptedCountByHostedPlan
            .Where(kvp => kvp.Value > 0)
            .Select(kvp => kvp.Key)
            .ToList();

        var upcomingHostedWithGuests = hostedWithAcceptedIds.Count == 0
            ? new List<Plan>()
            : await db.Plans.AsNoTracking()
                .Where(p => p.OwnerUserId == userId
                            && p.PlanDate >= today
                            && hostedWithAcceptedIds.Contains(p.Id))
                .OrderBy(p => p.PlanDate)
                .ThenBy(p => p.Time)
                .Take(16)
                .ToListAsync(cancellationToken);

        var confirmedHostCards = upcomingHostedWithGuests.Select(p =>
        {
            var n = acceptedCountByHostedPlan[p.Id];
            var href = p.Status == PlanStatus.Active ? $"/tonight/{p.Id}" : "/requests";
            var label = p.Status == PlanStatus.Active ? "View plan" : "See request history";
            return new DashboardConfirmedCard(
                DashboardConfirmedRole.Host,
                p.Id,
                p.Title,
                p.PlanDate,
                p.Time,
                n,
                p.Status == PlanStatus.Active,
                n == 1 ? "1 guest confirmed for this date" : $"{n} guests confirmed for this date",
                new DashboardAction(label, href));
        }).ToList();

        var guestAcceptedRaw = await (
                from r in db.PlanRequests.AsNoTracking()
                join p in db.Plans.AsNoTracking() on r.PlanId equals p.Id
                where r.RequestingUserId == userId && r.Status == PlanRequestStatus.Accepted && p.PlanDate >= today
                orderby p.PlanDate, p.Time
                select new { p.Id, p.Title, p.PlanDate, p.Time, p.Status })
            .Take(16)
            .ToListAsync(cancellationToken);

        var confirmedGuestCards = guestAcceptedRaw.Select(p =>
        {
            var href = p.Status == PlanStatus.Active ? $"/tonight/{p.Id}" : "/requests";
            var label = p.Status == PlanStatus.Active ? "View plan details" : "See your requests";
            return new DashboardConfirmedCard(
                DashboardConfirmedRole.Guest,
                p.Id,
                p.Title,
                p.PlanDate,
                p.Time,
                0,
                p.Status == PlanStatus.Active,
                "You’re in — coordinate in public, at your pace",
                new DashboardAction(label, href));
        }).ToList();

        var confirmed = confirmedHostCards
            .Concat(confirmedGuestCards)
            .OrderBy(c => c.PlanDate)
            .ThenBy(c => c.Time)
            .ToList();

        var closedHosted = await db.Plans.AsNoTracking()
            .Where(p => p.OwnerUserId == userId && (p.Status == PlanStatus.Deactivated || p.PlanDate < today))
            .OrderByDescending(p => p.PlanDate)
            .ThenByDescending(p => p.Time)
            .Take(16)
            .ToListAsync(cancellationToken);

        var closedHostedCards = closedHosted.Select(p =>
        {
            var reason = p.PlanDate < today ? "Date passed" : "Plan closed to new joins";
            return new DashboardClosedCard(
                DashboardClosedKind.HostedPlan,
                p.Id,
                p.Title,
                p.PlanDate,
                p.Time,
                reason,
                new DashboardAction("Browse new plans", "/tonight/browse"));
        }).ToList();

        var closedJoinedRaw = await (
                from r in db.PlanRequests.AsNoTracking()
                join p in db.Plans.AsNoTracking() on r.PlanId equals p.Id
                where r.RequestingUserId == userId
                      && r.Status == PlanRequestStatus.Accepted
                      && p.PlanDate < today
                orderby p.PlanDate descending
                select new { p.Id, p.Title, p.PlanDate, p.Time })
            .Take(16)
            .ToListAsync(cancellationToken);

        var closedJoinedCards = closedJoinedRaw.Select(p => new DashboardClosedCard(
                DashboardClosedKind.JoinedPlan,
                p.Id,
                p.Title,
                p.PlanDate,
                p.Time,
                "Meetup date passed — thanks for meeting in public",
                new DashboardAction("Browse tonight", "/tonight/browse")))
            .ToList();

        var closed = closedHostedCards
            .Concat(closedJoinedCards)
            .OrderByDescending(c => c.PlanDate)
            .ThenByDescending(c => c.Time)
            .Take(20)
            .ToList();

        return new DashboardOverview(
            activeCards,
            incomingCards,
            outgoingCards,
            confirmed,
            closed);
    }
}

