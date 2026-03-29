namespace Nytrova.Models.UI;

public sealed record PlanCardBadge(string Text, string Kind = "default");

public sealed record PlanCardViewModel
{
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? VibeLine { get; init; }

    public string? Location { get; init; }
    public string? DateTimeLabel { get; init; }
    public string? HostName { get; init; }

    public int? ParticipantsJoined { get; init; }
    public int? MaxParticipants { get; init; }
    public int? SpotsLeft { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
    public IReadOnlyList<PlanCardBadge>? Badges { get; init; }

    public string? ImageUrl { get; init; }
    public string ImageAlt { get; init; } = "Plan preview";

    public string? StatusLabel { get; init; }

    public string CtaLabel { get; init; } = "View plan";
    public string CtaHref { get; init; } = "#";
}
