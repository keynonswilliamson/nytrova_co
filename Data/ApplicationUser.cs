using Microsoft.AspNetCore.Identity;

namespace Nytrova.Data;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string Vibe { get; set; } = string.Empty;
    public string Interests { get; set; } = string.Empty;
    public int? Age { get; set; }
    public bool ProfileComplete { get; set; }
    public string? PhotoUrl { get; set; }
}
