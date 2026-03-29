using Nytrova.Data;
using Nytrova.Models;
using Microsoft.EntityFrameworkCore;

namespace Nytrova.Services;

public class PlanRequestService(ApplicationDbContext db) : IPlanRequestService
{
    public async Task<PlanRequestEligibility> GetEligibilityAsync(
        string? viewerUserId,
        Plan plan,
        CancellationToken cancellationToken = default)
    {
        var cap = Capacity.Clamp(plan.MaxParticipants);
        var acceptedCount = await db.PlanRequests.AsNoTracking()
            .CountAsync(r => r.PlanId == plan.Id && r.Status == PlanRequestStatus.Accepted, cancellationToken);

        if (string.IsNullOrEmpty(viewerUserId))
        {
            return new PlanRequestEligibility(false, false, false, acceptedCount, cap, null);
        }

        var isOwner = plan.OwnerUserId == viewerUserId;
        var pendingRequestId = await db.PlanRequests.AsNoTracking()
            .Where(r => r.PlanId == plan.Id && r.RequestingUserId == viewerUserId && r.Status == PlanRequestStatus.Pending)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var alreadyRequested = pendingRequestId.HasValue;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var hasRoom = acceptedCount < cap;
        var canRequest = !isOwner
                         && !alreadyRequested
                         && plan.Status == PlanStatus.Active
                         && plan.PlanDate >= today
                         && hasRoom;

        return new PlanRequestEligibility(isOwner, alreadyRequested, canRequest, acceptedCount, cap, pendingRequestId);
    }

    public async Task<SubmitPlanRequestResult> SubmitRequestAsync(
        string requestingUserId,
        int planId,
        string message,
        CancellationToken cancellationToken = default)
    {
        var trimmed = message.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return SubmitPlanRequestResult.Fail("Please add a short message.");
        }

        if (trimmed.Length > 900)
        {
            return SubmitPlanRequestResult.Fail("Please keep your message a bit shorter.");
        }

        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);
        if (plan is null || plan.Status != PlanStatus.Active)
        {
            return SubmitPlanRequestResult.Fail("This plan is no longer available.");
        }

        var cap = Capacity.Clamp(plan.MaxParticipants);
        var acceptedCount = await db.PlanRequests.CountAsync(
            r => r.PlanId == planId && r.Status == PlanRequestStatus.Accepted,
            cancellationToken);
        if (acceptedCount >= cap)
        {
            return SubmitPlanRequestResult.Fail("This plan is full.");
        }

        if (plan.OwnerUserId == requestingUserId)
        {
            return SubmitPlanRequestResult.Fail("You can’t request your own plan.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (plan.PlanDate < today)
        {
            return SubmitPlanRequestResult.Fail("This plan’s date has passed.");
        }

        var duplicate = await db.PlanRequests.AnyAsync(
            r => r.PlanId == planId
                 && r.RequestingUserId == requestingUserId
                 && (r.Status == PlanRequestStatus.Pending || r.Status == PlanRequestStatus.Accepted),
            cancellationToken);

        if (duplicate)
        {
            return SubmitPlanRequestResult.Fail("You’ve already sent a request for this plan.");
        }

        db.PlanRequests.Add(new PlanRequest
        {
            PlanId = planId,
            RequestingUserId = requestingUserId,
            Message = trimmed,
            Status = PlanRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        return SubmitPlanRequestResult.Success();
    }

    public async Task<ReviewPlanRequestResult> ReviewRequestAsync(
        string hostUserId,
        int planRequestId,
        PlanRequestStatus decision,
        CancellationToken cancellationToken = default)
    {
        if (decision != PlanRequestStatus.Accepted && decision != PlanRequestStatus.Declined)
        {
            return ReviewPlanRequestResult.Fail("Invalid action.");
        }

        var req = await db.PlanRequests
            .Include(r => r.Plan)
            .FirstOrDefaultAsync(r => r.Id == planRequestId, cancellationToken);

        if (req?.Plan is null)
        {
            return ReviewPlanRequestResult.Fail("Request not found.");
        }

        if (req.Plan.OwnerUserId != hostUserId)
        {
            return ReviewPlanRequestResult.Fail("You can’t update this request.");
        }

        if (req.Status != PlanRequestStatus.Pending)
        {
            return ReviewPlanRequestResult.Fail("This request was already handled.");
        }

        if (req.Plan.Status != PlanStatus.Active && decision == PlanRequestStatus.Accepted)
        {
            return ReviewPlanRequestResult.Fail("This plan is closed.");
        }

        var cap = Capacity.Clamp(req.Plan.MaxParticipants);
        var acceptedBefore = await db.PlanRequests.CountAsync(
            r => r.PlanId == req.PlanId && r.Status == PlanRequestStatus.Accepted,
            cancellationToken);

        if (decision == PlanRequestStatus.Accepted && acceptedBefore >= cap)
        {
            return ReviewPlanRequestResult.Fail("This plan is already full.");
        }

        var responded = DateTime.UtcNow;
        req.Status = decision;
        req.RespondedAt = responded;

        if (decision == PlanRequestStatus.Accepted)
        {
            var acceptedAfter = acceptedBefore + 1;
            if (acceptedAfter >= cap)
            {
                req.Plan!.Status = PlanStatus.Deactivated;

                var others = await db.PlanRequests
                    .Where(r => r.PlanId == req.PlanId && r.Id != req.Id && r.Status == PlanRequestStatus.Pending)
                    .ToListAsync(cancellationToken);

                foreach (var o in others)
                {
                    o.Status = PlanRequestStatus.Declined;
                    o.RespondedAt = responded;
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return ReviewPlanRequestResult.Success();
    }

    public async Task<WithdrawPlanRequestResult> WithdrawRequestAsync(
        int planRequestId,
        string requestingUserId,
        CancellationToken cancellationToken = default)
    {
        var req = await db.PlanRequests.FirstOrDefaultAsync(r => r.Id == planRequestId, cancellationToken);
        if (req is null)
        {
            return WithdrawPlanRequestResult.Fail("Request not found.");
        }

        if (req.RequestingUserId != requestingUserId)
        {
            return WithdrawPlanRequestResult.Fail("You can’t withdraw this request.");
        }

        if (req.Status != PlanRequestStatus.Pending)
        {
            return WithdrawPlanRequestResult.Fail("This request can’t be withdrawn.");
        }

        req.Status = PlanRequestStatus.Withdrawn;
        req.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return WithdrawPlanRequestResult.Success();
    }

    private static class Capacity
    {
        public static int Clamp(int maxParticipants) => Math.Max(1, maxParticipants);
    }
}

