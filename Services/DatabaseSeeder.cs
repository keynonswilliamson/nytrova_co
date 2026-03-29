using Nytrova.Data;
using Nytrova.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Nytrova.Services;

public class DatabaseSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    ILogger<DatabaseSeeder> logger)
{
    private const string AdminEmail = "admin@nytrova.local";
    private const string DemoPassword = "Nytrova1!";

    public async Task SeedAsync()
    {
        await EnsureRolesAsync();
        await EnsureAdminAsync();
        await RollForwardStaleDemoPlansAsync();

        var requestMessagePool = new[]
        {
            "Hey — this looks fun. I’d love to join if you’re still open.",
            "I’m nearby and free around that time. Happy to meet in public and keep it respectful.",
            "This sounds like my kind of vibe — easygoing and public. I’m in.",
            "Love the plan. If you’re up for it, I can meet a few minutes early at the entrance.",
            "I’m free tonight and this feels like a great low-pressure meetup. Would love to join.",
            "This looks like a solid plan — I’m punctual and down for a public meetup.",
            "Hey! I’m into this vibe. If you’re still taking requests, I’d love to come.",
            "I’m free around then and nearby — happy to keep it simple and friendly."
        };

        var demoUsers = new (string Email, string First, string City, string State, string Bio, string Photo, int Age, string Interests, string Vibe)[]
        {
            ("mia@demo.local", "Mia", "Austin", "TX", "Foodie who loves sushi nights and easy conversation.", "https://images.unsplash.com/photo-1494790108377-be9c29b29330?w=400&h=400&fit=crop", 31, "Cooking, live music, art walks", "Classy"),
            ("jordan@demo.local", "Jordan", "Denver", "CO", "Outdoorsy by day, downtown drinks by night.", "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400&h=400&fit=crop", 34, "Hiking, coffee, indie films", "Relaxed"),
            ("sam@demo.local", "Sam", "Chicago", "IL", "I like plans that feel spontaneous but still thoughtful.", "https://images.unsplash.com/photo-1438761681033-6461ffad8d80?w=400&h=400&fit=crop", 29, "Jazz, bookstores, dessert spots", "Playful"),
            ("alex@demo.local", "Alex", "Seattle", "WA", "Coffee-first, conversation-forward, low pressure.", "https://images.unsplash.com/photo-1472099645785-5658abf4ff4e?w=400&h=400&fit=crop", 32, "Reading, rainy walks, pour-over", "Casual"),
            ("riley@demo.local", "Riley", "Portland", "OR", "Movie nights, popcorn debates, and a walk after.", "https://images.unsplash.com/photo-1544005313-94ddf0286df2?w=400&h=400&fit=crop", 27, "Film, trivia, bakeries", "Social"),
            ("casey@demo.local", "Casey", "Nashville", "TN", "Live music, good vibes, and respectful energy.", "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?w=400&h=400&fit=crop", 30, "Songwriting, patios, dancing", "Romantic"),
            ("taylor@demo.local", "Taylor", "Boston", "MA", "Nice dinner, good conversation, no pressure.", "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400&h=400&fit=crop", 35, "Museums, wine, harbor walks", "Classy"),
            ("drew@demo.local", "Drew", "San Diego", "CA", "Beach walks, tacos, and golden hour.", "https://images.unsplash.com/photo-1506794778202-cad84cf45f1d?w=400&h=400&fit=crop", 28, "Surfing, tacos, sunsets", "Relaxed"),
            ("quinn@demo.local", "Quinn", "Atlanta", "GA", "I’m into intentional meetups—clear plans, kind people.", "https://images.unsplash.com/photo-1524504388940-b1c1722653e1?w=400&h=400&fit=crop", 32, "Comedy, brunch, city lights", "Social"),
            ("sky@demo.local", "Sky", "Phoenix", "AZ", "Easy evenings: coffee, conversation, maybe dessert.", "https://images.unsplash.com/photo-1531746020798-e6953c6e8e04?w=400&h=400&fit=crop", 26, "Yoga, iced coffee, stargazing", "Casual"),
            ("reese@demo.local", "Reese", "Minneapolis", "MN", "Winter walks, warm drinks, cozy corners.", "https://images.unsplash.com/photo-1487412720507-e7ab37603c6f?w=400&h=400&fit=crop", 33, "Skating, cocoa, indie bookshops", "Romantic"),
            ("jamie@demo.local", "Jamie", "Philadelphia", "PA", "Downtown energy: lights, bites, and easy laughs.", "https://images.unsplash.com/photo-1517841905240-472988babdf9?w=400&h=400&fit=crop", 30, "History tours, cocktails, photography", "Playful")
        };

        var itinerary = new MockItineraryService();
        var userIds = new List<string>();

        foreach (var d in demoUsers)
        {
            var user = await userManager.FindByEmailAsync(d.Email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = d.Email, Email = d.Email, EmailConfirmed = true };
                var created = await userManager.CreateAsync(user, DemoPassword);
                if (!created.Succeeded)
                {
                    logger.LogWarning("Could not create demo user {Email}: {Errors}", d.Email,
                        string.Join("; ", created.Errors.Select(e => e.Description)));
                    continue;
                }

                await userManager.AddToRoleAsync(user, "User");
            }

            user.FirstName = d.First;
            user.City = d.City;
            user.State = d.State;
            user.Bio = d.Bio;
            user.Interests = d.Interests;
            user.Vibe = d.Vibe;
            user.Age = d.Age;
            user.PhotoUrl = d.Photo;
            user.ProfileComplete = ProfileCompletionHelper.IsLaunchReady(user);
            await userManager.UpdateAsync(user);

            userIds.Add(user.Id);
        }

        // If a tester already created a plan, we still want demo users to exist.
        // Only skip *plan* seeding when we already have enough rows to browse.
        var existingPlanCount = await db.Plans.CountAsync();
        if (existingPlanCount >= 12)
        {
            logger.LogInformation("Plans already present ({PlanCount}); skipping demo plan seed.", existingPlanCount);
            return;
        }

        if (userIds.Count == 0)
        {
            logger.LogWarning("No demo users available; skipping demo plan seed.");
            return;
        }

        var cities = new[]
        {
            ("Austin", "TX"), ("Nashville", "TN"), ("Portland", "OR"), ("Seattle", "WA"),
            ("Boston", "MA"), ("Denver", "CO"), ("San Diego", "CA"), ("Chicago", "IL"),
            ("Philadelphia", "PA"), ("Minneapolis", "MN"), ("Atlanta", "GA"), ("Phoenix", "AZ")
        };

        var venueTypes = new[] { "Dinner", "Upscale", "Drinks", "Movie", "Coffee", "Casual", "Outdoor" };
        var vibes = new[] { "Casual", "Classy", "Relaxed", "Playful", "Romantic", "Social" };
        var budgets = new[] { "$", "$$", "$–$$", "$$–$$$", "$$$" };
        var lookingFor = new[]
        {
            "Kind, respectful energy",
            "One easygoing person",
            "Someone upbeat and friendly",
            "A good conversationalist",
            "Low-pressure company",
            "A fun + respectful vibe",
            "Someone who likes a clear plan",
            "A simple public meetup"
        };

        var titleStems = new[]
        {
            "Sushi around", "Rooftop drinks at", "Coffee and conversation", "Movie + dessert",
            "Patio dinner", "Tacos and a walk", "Jazz set + nightcap", "Gallery then bites",
            "Casual dinner", "Golden hour drinks", "Bookstore wander", "Late dessert run"
        };

        var descStems = new[]
        {
            "Public meetup only—easy pace, good conversation, and a warm vibe.",
            "Low pressure and respectful. Happy to keep it simple and end early if needed.",
            "Thinking something easy and public with room to talk and see if we click.",
            "Friendly, intentional plan—no rushing, just good energy.",
            "Clear plan, kind energy, and an easy exit if it’s not a match."
        };

        var idx = 0;
        var targetPlanCount = 18;
        var toCreate = Math.Max(0, targetPlanCount - existingPlanCount);
        for (var i = 0; i < toCreate; i++)
        {
            var uid = userIds[idx % userIds.Count];
            idx++;

            var (city, state) = cities[Random.Shared.Next(cities.Length)];
            var venue = venueTypes[Random.Shared.Next(venueTypes.Length)];
            var vibe = vibes[Random.Shared.Next(vibes.Length)];
            var budget = budgets[Random.Shared.Next(budgets.Length)];
            var group = Random.Shared.NextDouble() < 0.35;
            var cap = group ? Random.Shared.Next(3, 9) : 1;
            var hour = Random.Shared.Next(17, 22); // 5pm–9pm
            var minute = Random.Shared.NextDouble() < 0.5 ? 0 : 30;
            var time = new TimeOnly(hour, minute);
            var title = $"{titleStems[Random.Shared.Next(titleStems.Length)]} {time:h:mm}";
            var desc = descStems[Random.Shared.Next(descStems.Length)];
            var look = lookingFor[Random.Shared.Next(lookingFor.Length)];

            var gen = itinerary.Generate(time, budget, venue, vibe, city);
            var plan = new Plan
            {
                OwnerUserId = uid,
                Title = title,
                Description = desc,
                City = city,
                State = state,
                PlanDate = Today(),
                Time = time,
                Budget = budget,
                VenueType = venue,
                Vibe = vibe,
                LookingFor = look,
                IsGroupOpen = group,
                MaxParticipants = cap,
                PreferencesNotes = "Demo seed plan",
                SuggestedPlanSummary = gen.Summary,
                EstimatedCost = gen.EstimatedCost,
                Status = PlanStatus.Active,
                CreatedAt = DateTime.UtcNow.AddHours(-Random.Shared.Next(1, 48))
            };
            db.Plans.Add(plan);
            await db.SaveChangesAsync();

            var order = 1;
            foreach (var step in gen.Steps)
            {
                step.PlanId = plan.Id;
                step.SortOrder = order++;
                db.MockItinerarySteps.Add(step);
            }

            await db.SaveChangesAsync();
        }

        var activePlans = await db.Plans.AsNoTracking()
            .Where(x => x.Status == PlanStatus.Active)
            .OrderBy(x => x.Id)
            .Take(10)
            .ToListAsync();
        var requesters = await db.Users.AsNoTracking().Select(x => x.Id).Distinct().ToListAsync();
        if (activePlans.Count >= 2 && requesters.Count >= 2)
        {
            var p0 = activePlans[0];
            var r0 = requesters.First(u => u != p0.OwnerUserId);
            db.PlanRequests.Add(new PlanRequest
            {
                PlanId = p0.Id,
                RequestingUserId = r0,
                Message = requestMessagePool[Random.Shared.Next(requestMessagePool.Length)],
                Status = PlanRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddHours(-2)
            });

            var p1 = activePlans[1];
            var r1 = requesters.First(u => u != p1.OwnerUserId && u != r0);
            db.PlanRequests.Add(new PlanRequest
            {
                PlanId = p1.Id,
                RequestingUserId = r1,
                Message = requestMessagePool[Random.Shared.Next(requestMessagePool.Length)],
                Status = PlanRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddHours(-5)
            });
            await db.SaveChangesAsync();
        }

        if (activePlans.Count >= 5 && requesters.Count >= 8)
        {
            var p2 = activePlans[2];
            var p3 = activePlans[3];
            var p4 = activePlans[4];
            var rq = requesters.ToList();
            var rA = rq.First(u => u != p2.OwnerUserId);
            var rB = rq.First(u => u != p3.OwnerUserId && u != rA);
            var rC = rq.First(u => u != p4.OwnerUserId && u != rA && u != rB);

            db.PlanRequests.Add(new PlanRequest
            {
                PlanId = p2.Id,
                RequestingUserId = rA,
                Message = requestMessagePool[Random.Shared.Next(requestMessagePool.Length)],
                Status = PlanRequestStatus.Accepted,
                CreatedAt = DateTime.UtcNow.AddHours(-18),
                RespondedAt = DateTime.UtcNow.AddHours(-17)
            });
            db.PlanRequests.Add(new PlanRequest
            {
                PlanId = p3.Id,
                RequestingUserId = rB,
                Message = requestMessagePool[Random.Shared.Next(requestMessagePool.Length)],
                Status = PlanRequestStatus.Declined,
                CreatedAt = DateTime.UtcNow.AddHours(-30),
                RespondedAt = DateTime.UtcNow.AddHours(-29)
            });
            db.PlanRequests.Add(new PlanRequest
            {
                PlanId = p4.Id,
                RequestingUserId = rC,
                Message = requestMessagePool[Random.Shared.Next(requestMessagePool.Length)],
                Status = PlanRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            });
            await db.SaveChangesAsync();
        }

        logger.LogInformation("Nytrova demo seed completed ({PlanCount} plans).", await db.Plans.CountAsync());
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>
    /// Browse only shows plans with PlanDate &gt;= today. Demo rows are tagged so we can bump their date on each startup.
    /// </summary>
    private async Task RollForwardStaleDemoPlansAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var affected = await db.Plans
            .Where(p => p.Status == PlanStatus.Active
                        && p.PlanDate < today
                        && p.PreferencesNotes != null
                        && p.PreferencesNotes.StartsWith("Demo seed"))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.PlanDate, today));

        if (affected > 0)
        {
            logger.LogInformation("Rolled {Count} demo plan(s) forward to {Today}.", affected, today);
        }
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var role in new[] { "User", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private async Task EnsureAdminAsync()
    {
        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = AdminEmail, Email = AdminEmail, EmailConfirmed = true };
            await userManager.CreateAsync(admin, DemoPassword);
            await userManager.AddToRoleAsync(admin, "Admin");
            await userManager.AddToRoleAsync(admin, "User");
        }

        if (string.IsNullOrWhiteSpace(admin.FirstName))
        {
            admin.FirstName = "Avery";
            admin.City = "San Francisco";
            admin.State = "CA";
            admin.Bio = "Nytrova team admin—here to keep the community kind and intentional.";
            admin.Interests = "Community, design, weekend hikes";
            admin.Vibe = "Warm";
            admin.Age = 36;
            admin.PhotoUrl = "https://images.unsplash.com/photo-1522071820081-009f0129c71c?w=400&h=400&fit=crop";
            admin.ProfileComplete = ProfileCompletionHelper.IsLaunchReady(admin);
            await userManager.UpdateAsync(admin);
        }
    }
}


