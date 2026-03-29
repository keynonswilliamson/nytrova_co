using Nytrova.Data;

namespace Nytrova.Services;

public static class ProfileCompletionHelper
{
    public static int PercentComplete(ApplicationUser? u)
    {
        if (u is null)
        {
            return 0;
        }

        var checks = new[]
        {
            !string.IsNullOrWhiteSpace(u.FirstName),
            !string.IsNullOrWhiteSpace(u.City),
            !string.IsNullOrWhiteSpace(u.State),
            !string.IsNullOrWhiteSpace(u.Bio) && u.Bio.Trim().Length >= 12,
            !string.IsNullOrWhiteSpace(u.Interests),
            !string.IsNullOrWhiteSpace(u.Vibe),
            u.Age is >= 18 and <= 120,
            !string.IsNullOrWhiteSpace(u.PhotoUrl)
        };

        var hit = checks.Count(x => x);
        return (int)Math.Round(100.0 * hit / checks.Length);
    }

    public static bool IsLaunchReady(ApplicationUser? u) => PercentComplete(u) >= 70;
}
