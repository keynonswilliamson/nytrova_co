using Nytrova.Data;
using Nytrova.Models;
using Microsoft.EntityFrameworkCore;

namespace Nytrova.Services;

public class PlanService(ApplicationDbContext db, MockItineraryService itinerary) : IPlanService
{
    public Task<Plan?> GetActivePlanByIdAsync(int planId, CancellationToken cancellationToken = default) =>
        db.Plans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId && p.Status == PlanStatus.Active, cancellationToken);

    public async Task<Plan?> GetPlanForDetailsAsync(int planId, string? viewerUserId, DateOnly today, CancellationToken cancellationToken = default)
    {
        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);
        if (plan is null)
        {
            return null;
        }

        if (ShouldClearPlanForViewer(plan, viewerUserId, today))
        {
            return null;
        }

        if (plan.Status == PlanStatus.Deactivated && plan.OwnerUserId != (viewerUserId ?? ""))
        {
            return null;
        }

        return plan;
    }

    public Task<Plan?> GetPlanForOwnerAsync(int planId, string ownerUserId, CancellationToken cancellationToken = default) =>
        db.Plans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId && p.OwnerUserId == ownerUserId, cancellationToken);

    public async Task<PlanMutationResult> UpdatePlanAsync(
        int planId,
        string ownerUserId,
        PlanUpdateInput input,
        CancellationToken cancellationToken = default)
    {
        var title = input.Title.Trim();
        var description = input.Description.Trim();
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
        {
            return PlanMutationResult.Fail("Please add a title and description.");
        }

        var city = input.City.Trim();
        var state = input.State.Trim();
        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(state))
        {
            return PlanMutationResult.Fail("City and state are required.");
        }

        if (string.IsNullOrWhiteSpace(input.Budget) || string.IsNullOrWhiteSpace(input.VenueType) || string.IsNullOrWhiteSpace(input.Vibe))
        {
            return PlanMutationResult.Fail("Please select budget, venue type, and vibe.");
        }

        var lookingFor = input.LookingFor.Trim();
        if (string.IsNullOrWhiteSpace(lookingFor))
        {
            return PlanMutationResult.Fail("Please share what you’re looking for.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (input.PlanDate < today)
        {
            return PlanMutationResult.Fail("Plan date can’t be in the past.");
        }

        var isGroup = input.IsGroupOpen;
        var maxJoiners = isGroup ? Math.Clamp(input.MaxParticipants, 2, 20) : 1;
        if (isGroup && (input.MaxParticipants < 2 || input.MaxParticipants > 20))
        {
            return PlanMutationResult.Fail("Group size must be between 2 and 20 joiners.");
        }

        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);
        if (plan is null)
        {
            return PlanMutationResult.Fail("Plan not found.");
        }

        if (plan.OwnerUserId != ownerUserId)
        {
            return PlanMutationResult.Fail("You can’t edit this plan.");
        }

        var accepted = await db.PlanRequests.CountAsync(
            r => r.PlanId == planId && r.Status == PlanRequestStatus.Accepted,
            cancellationToken);
        if (accepted > maxJoiners)
        {
            return PlanMutationResult.Fail(
                $"This plan already has {accepted} accepted joiner(s). Increase capacity or keep the current format.");
        }

        plan.Title = title;
        plan.Description = description;
        plan.City = city;
        plan.State = state;
        plan.PlanDate = input.PlanDate;
        plan.Time = input.Time;
        plan.Budget = input.Budget;
        plan.VenueType = input.VenueType;
        plan.Vibe = input.Vibe;
        plan.LookingFor = lookingFor;
        plan.IsGroupOpen = isGroup;
        plan.MaxParticipants = maxJoiners;
        plan.PreferencesNotes = string.IsNullOrWhiteSpace(input.PreferencesNotes) ? null : input.PreferencesNotes.Trim();

        var gen = itinerary.Generate(plan.Time, plan.Budget, plan.VenueType, plan.Vibe, plan.City);
        plan.SuggestedPlanSummary = gen.Summary;
        plan.EstimatedCost = gen.EstimatedCost;

        var oldSteps = await db.MockItinerarySteps.Where(s => s.PlanId == planId).ToListAsync(cancellationToken);
        db.MockItinerarySteps.RemoveRange(oldSteps);

        var order = 1;
        foreach (var step in gen.Steps)
        {
            step.PlanId = plan.Id;
            step.SortOrder = order++;
            db.MockItinerarySteps.Add(step);
        }

        await db.SaveChangesAsync(cancellationToken);
        return PlanMutationResult.Success();
    }

    public async Task<PlanMutationResult> DeactivatePlanAsync(int planId, string ownerUserId, CancellationToken cancellationToken = default)
    {
        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);
        if (plan is null)
        {
            return PlanMutationResult.Fail("Plan not found.");
        }

        if (plan.OwnerUserId != ownerUserId)
        {
            return PlanMutationResult.Fail("You can’t manage this plan.");
        }

        if (plan.Status != PlanStatus.Active)
        {
            return PlanMutationResult.Fail("This plan is already paused.");
        }

        plan.Status = PlanStatus.Deactivated;
        await db.SaveChangesAsync(cancellationToken);
        return PlanMutationResult.Success();
    }

    public async Task<PlanMutationResult> ReactivatePlanAsync(int planId, string ownerUserId, CancellationToken cancellationToken = default)
    {
        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);
        if (plan is null)
        {
            return PlanMutationResult.Fail("Plan not found.");
        }

        if (plan.OwnerUserId != ownerUserId)
        {
            return PlanMutationResult.Fail("You can’t manage this plan.");
        }

        if (plan.Status != PlanStatus.Deactivated)
        {
            return PlanMutationResult.Fail("This plan is already live.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (plan.PlanDate < today)
        {
            return PlanMutationResult.Fail("This plan’s date has passed—post a new plan instead.");
        }

        var cap = Math.Max(1, plan.MaxParticipants);
        var accepted = await db.PlanRequests.CountAsync(
            r => r.PlanId == planId && r.Status == PlanRequestStatus.Accepted,
            cancellationToken);
        if (accepted >= cap)
        {
            return PlanMutationResult.Fail("This plan is full. Free a spot before going live again.");
        }

        plan.Status = PlanStatus.Active;
        await db.SaveChangesAsync(cancellationToken);
        return PlanMutationResult.Success();
    }

    public async Task<IReadOnlyList<PlanBrowseItem>> BrowseAsync(
        string? viewerUserId,
        PlanBrowseFilter filter,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var sort = (filter.Sort ?? "soonest").Trim().ToLowerInvariant();

        var plans = db.Plans.AsNoTracking()
            .Where(p => p.Status == PlanStatus.Active)
            .Where(p => filter.PlanDate.HasValue ? p.PlanDate == filter.PlanDate.Value : p.PlanDate >= today);

        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim();
            plans = plans.Where(p => p.City.Contains(city));
        }

        if (!string.IsNullOrWhiteSpace(filter.State))
        {
            var state = filter.State.Trim();
            plans = plans.Where(p => p.State.Contains(state));
        }

        plans = filter.Audience switch
        {
            PlanAudienceFilter.OneOnOne => plans.Where(p => !p.IsGroupOpen),
            PlanAudienceFilter.Group => plans.Where(p => p.IsGroupOpen),
            _ => plans
        };

        if (filter.OnlyNotRequested && !string.IsNullOrEmpty(viewerUserId))
        {
            plans = plans.Where(p => !db.PlanRequests
                .Any(r => r.PlanId == p.Id
                          && r.RequestingUserId == viewerUserId
                          && (r.Status == PlanRequestStatus.Pending || r.Status == PlanRequestStatus.Accepted)));
        }

        var orderedPlans = sort switch
        {
            "newest" => plans
                .OrderByDescending(p => p.CreatedAt)
                .ThenBy(p => p.PlanDate)
                .ThenBy(p => p.Time),
            _ => plans
                .OrderBy(p => p.PlanDate)
                .ThenBy(p => p.Time)
        };

        var rawPlans = await orderedPlans
            .Take(120)
            .Select(p => new
            {
                p.Id,
                p.OwnerUserId,
                p.City,
                p.State,
                p.PlanDate,
                p.Time,
                p.Budget,
                p.Vibe,
                p.VenueType,
                p.Title,
                p.Description,
                p.LookingFor,
                p.IsGroupOpen,
                p.MaxParticipants,
                p.CreatedAt
            })
            .ToListAsync(cancellationToken);

        if (rawPlans.Count == 0)
        {
            return Array.Empty<PlanBrowseItem>();
        }

        var planIds = rawPlans.Select(p => p.Id).ToList();
        var ownerIds = rawPlans.Select(p => p.OwnerUserId).Distinct().ToList();

        var acceptedByPlan = await db.PlanRequests.AsNoTracking()
            .Where(r => planIds.Contains(r.PlanId) && r.Status == PlanRequestStatus.Accepted)
            .GroupBy(r => r.PlanId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        var pendingByPlan = await db.PlanRequests.AsNoTracking()
            .Where(r => planIds.Contains(r.PlanId) && r.Status == PlanRequestStatus.Pending)
            .GroupBy(r => r.PlanId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        var hosts = await db.Users.AsNoTracking()
            .Where(u => ownerIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.PhotoUrl })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        HashSet<int> requestedPlanIds = new();
        HashSet<int> acceptedPlanIds = new();
        if (!string.IsNullOrEmpty(viewerUserId))
        {
            var viewerReqs = await db.PlanRequests.AsNoTracking()
                .Where(r => r.RequestingUserId == viewerUserId && planIds.Contains(r.PlanId))
                .Select(r => new { r.PlanId, r.Status })
                .ToListAsync(cancellationToken);

            requestedPlanIds = viewerReqs
                .Where(x => x.Status == PlanRequestStatus.Pending)
                .Select(x => x.PlanId)
                .ToHashSet();
            acceptedPlanIds = viewerReqs
                .Where(x => x.Status == PlanRequestStatus.Accepted)
                .Select(x => x.PlanId)
                .ToHashSet();
        }

        var result = rawPlans
            .Select(p =>
            {
                var cap = Math.Max(1, p.MaxParticipants);
                var accepted = acceptedByPlan.GetValueOrDefault(p.Id);
                var pending = pendingByPlan.GetValueOrDefault(p.Id);
                var isOwner = !string.IsNullOrEmpty(viewerUserId) && p.OwnerUserId == viewerUserId;
                var hasRequested = requestedPlanIds.Contains(p.Id);
                var isAcceptedForViewer = acceptedPlanIds.Contains(p.Id);
                if (filter.OnlyOpen && accepted >= cap)
                {
                    return null;
                }

                var host = hosts.GetValueOrDefault(p.OwnerUserId);
                var hostFirstName = host is not null && !string.IsNullOrWhiteSpace(host.FirstName)
                    ? host.FirstName
                    : "Friend";

                return new PlanBrowseItem(
                    p.Id,
                    hostFirstName,
                    p.City,
                    p.State,
                    p.PlanDate,
                    p.Time,
                    p.Budget,
                    p.Vibe,
                    p.VenueType,
                    p.Title,
                    p.Description,
                    p.LookingFor,
                    p.IsGroupOpen,
                    cap,
                    accepted,
                    pending,
                    isOwner,
                    hasRequested,
                    isAcceptedForViewer,
                    p.CreatedAt,
                    host?.PhotoUrl);
            })
            .Where(x => x is not null)
            .Select(x => x!)
            .Take(60)
            .ToList();

        return result;
    }

    public bool ShouldClearPlanForViewer(Plan plan, string? viewerUserId, DateOnly today) =>
        plan.PlanDate < today && plan.OwnerUserId != (viewerUserId ?? "");
}
