using Nytrova.Models;

namespace Nytrova.Services;

public class MockItineraryService
{
    public MockItineraryResult Generate(
        TimeOnly time,
        string budget,
        string venueType,
        string vibe,
        string city)
    {
        var normalizedVenue = venueType.ToLowerInvariant();
        var normalizedVibe = vibe.ToLowerInvariant();
        var budgetHint = budget.ToLowerInvariant();

        var steps = new List<(string Title, string Description, string? TimeHint)>();
        string summary;
        string estimated;

        string OpenLine(string kind) => Pick(
            $"A {kind} night in {city} that matches your {vibe} vibe—easy pacing, good energy, and room to connect.",
            $"A {kind} plan in {city}: public, low-pressure, and built for real conversation.",
            $"Tonight in {city}, the goal is simple: good vibes, a clear plan, and a respectful meetup.");

        if (normalizedVenue.Contains("dinner") || normalizedVenue.Contains("upscale"))
        {
            summary = Pick(
                $"A refined evening in {city} with a {vibe} feel—great food, unhurried pacing, and real conversation.",
                OpenLine("dinner-forward"),
                $"A warm dinner plan in {city}: a great table, good pacing, and an easy after-dinner option if you click.");
            steps.Add((
                Pick("Arrive & settle in", "Meet & get comfortable", "Start with a hello"),
                Pick(
                    "Meet near the entrance, say hello, and pick a table that feels comfortable for conversation.",
                    "Arrive a few minutes early so the start feels calm, then choose a table that’s easy to talk at.",
                    "Quick hello, then grab a table with good lighting and low noise."),
                FormatTime(time)));
            steps.Add((
                Pick("Shared plates", "Order the fun stuff", "Chef’s picks"),
                Pick(
                    "Order something you’re excited about—shared starters work well if you both like to explore flavors.",
                    "Start with something shareable, then pick mains that match the vibe—no pressure, no rush.",
                    "Keep it simple: one shared thing, one favorite, and plenty of conversation."),
                Pick("First hour", "After you settle in", "Once you’ve ordered")));
            steps.Add((
                Pick("After-dinner stroll", "Walk it off", "Optional nightcap"),
                Pick(
                    "Walk a few blocks while the night settles—simple, low-pressure, and easy to extend or wrap up.",
                    "If it feels right, take a short walk—easy to end warmly or keep going.",
                    "Either wrap up with a quick thanks or add a short walk nearby—your call."),
                Pick("After dinner", "Later", "Optional")));
            estimated = budgetHint.Contains("high") || budgetHint.Contains("75") ? "$90–140" : "$55–95";
        }
        else if (normalizedVenue.Contains("coffee") || normalizedVenue.Contains("casual"))
        {
            summary = Pick(
                $"A relaxed {city} meetup built around easy conversation—warm lighting, cozy seating, and a gentle pace.",
                OpenLine("coffee-first"),
                $"A simple, public plan in {city}: coffee, a little wandering, and an easy exit if you’re not feeling it.");
            steps.Add((
                Pick("Coffee first", "Start with drinks", "Meet for coffee"),
                Pick(
                    "Grab drinks and find a quiet corner—keep it light and let the conversation find its rhythm.",
                    "Order something cozy, find a calm table, and keep the first ten minutes light.",
                    "Pick a spot with comfortable seating and let the conversation do the work."),
                FormatTime(time)));
            steps.Add((
                Pick("Browse nearby", "Short wander", "Stretch your legs"),
                Pick(
                    "Stroll a bookstore or a few shop windows—shared curiosity is an easy way to connect.",
                    "Take a short walk—bookstore, market, or a few blocks—whatever feels natural.",
                    "If the vibe is good, wander somewhere nearby for a change of scenery."),
                Pick("+35–55 minutes", "+45 minutes", "After coffee")));
            steps.Add((
                Pick("Sweet finish (optional)", "Dessert (optional)", "Call it or extend (optional)"),
                Pick(
                    "Split a small dessert if the moment feels right—easy to skip if you’re ready to call it a night.",
                    "If you’re both feeling it, add dessert—otherwise end with a simple “thanks for meeting.”",
                    "Optional: quick dessert or tea. Or wrap up warmly—both are wins."),
                Pick("Evening", "After the walk", "Your call")));
            estimated = "$18–40";
        }
        else if (normalizedVenue.Contains("movie"))
        {
            summary = Pick(
                "Classic movie-night energy—shared snacks, a cozy vibe, and time to talk after.",
                OpenLine("movie night"),
                "A simple plan: meet at the theater, enjoy the film, then grab dessert or tea nearby.");
            steps.Add((
                Pick("Meet at the theater", "Lobby meetup", "Meet before the trailers"),
                Pick(
                    "Arrive a few minutes early, grab seats, and settle in—no rush.",
                    "Meet in the lobby, grab snacks, and head in a bit early so it feels easy.",
                    "Quick hello, snacks if you want, then settle in."),
                FormatTime(time)));
            steps.Add((
                Pick("The main feature", "Movie time", "Lights down"),
                Pick(
                    "Enjoy the film—save the deep chat for after the credits.",
                    "Let the movie be the icebreaker—talk after.",
                    "Keep it light during the film, then chat after the credits."),
                Pick("Showtime", "During the film", "Main event")));
            steps.Add((
                Pick("Dessert nearby", "Tea or dessert", "Quick debrief"),
                Pick(
                    "Walk to a café for dessert or tea—easy, friendly, and a nice way to debrief.",
                    "Grab a quick dessert nearby if you’re both feeling it—optional, but sweet.",
                    "If it’s a yes, do dessert. If not, end warmly—either way, solid night."),
                Pick("After the movie", "After", "Optional")));
            estimated = "$35–70";
        }
        else if (normalizedVenue.Contains("drink"))
        {
            summary = Pick(
                $"A social night out in {city} with good drinks, warm lighting, and room to keep things easygoing.",
                OpenLine("drinks + conversation"),
                $"A public, upbeat plan in {city}: one good spot, a second option if you click, and a graceful exit either way.");
            steps.Add((
                Pick("First round", "Start with a drink", "Meet for a first round"),
                Pick(
                    "Pick a spot with comfortable seating—start with something simple and shareable.",
                    "Choose a place where you can actually hear each other—comfortable seating helps.",
                    "Start with something simple, keep the pace easy."),
                FormatTime(time)));
            steps.Add((
                Pick("Explore the block", "Second spot (optional)", "If the vibe is good"),
                Pick(
                    "If the vibe is right, wander to a second place with live music or a quieter patio.",
                    "Optional: second spot with a different vibe—music, patio, or something calmer.",
                    "If it’s flowing, shift to a second place. If not, wrap up respectfully."),
                Pick("+60–90 minutes", "After a bit", "Optional")));
            steps.Add((
                Pick("Graceful exit plan", "Wrap up well", "End on a high note"),
                Pick(
                    "End on a high note—swap a quick “thanks for tonight” and leave space for a next time.",
                    "Quick thanks, quick check-in: either plan a next time or end kindly.",
                    "Keep it respectful: a warm goodbye and a clear end."),
                Pick("Late evening", "End of night", "When you’re ready")));
            estimated = budgetHint.Contains("high") ? "$70–120" : "$40–85";
        }
        else if (normalizedVenue.Contains("outdoor") || normalizedVibe.Contains("playful"))
        {
            summary = Pick(
                $"Fresh air, movement, and a little spontaneity—perfect for a {vibe} night that feels intentional but light.",
                OpenLine("walk + bite"),
                $"A simple outdoor plan in {city}: meet at a landmark, walk somewhere lively, and grab a casual bite if you’re both up for it.");
            steps.Add((
                Pick("Meet at a landmark", "Easy meetup point", "Start somewhere obvious"),
                Pick(
                    "Choose an easy-to-find spot so the start feels effortless.",
                    "Pick a clear landmark so no one’s wandering around stressed.",
                    "Meet somewhere easy to spot, then start walking."),
                FormatTime(time)));
            steps.Add((
                Pick("Walk & talk", "Stroll & chat", "Easy loop"),
                Pick(
                    "Keep the route simple—parks, river paths, or a lively downtown stretch.",
                    "Choose a simple route—park loop, waterfront, or a lively block.",
                    "Keep it easy: a loop you can end whenever you want."),
                Pick("45–75 minutes", "About an hour", "Your pace")));
            steps.Add((
                Pick("Casual bite (optional)", "Tacos or ice cream (optional)", "Quick bite (optional)"),
                Pick(
                    "Grab tacos, sandwiches, or ice cream if you’re both up for it.",
                    "Optional: a casual bite to end the night on a warm note.",
                    "If it’s a yes, grab something small. If not, wrap up kindly."),
                Pick("When hungry", "After the walk", "Optional")));
            estimated = "$15–45";
        }
        else
        {
            summary = Pick(
                $"A balanced night in {city}—shared intent, warm conversation, and a plan that stays flexible.",
                OpenLine("simple meetup"),
                $"A clean, public plan in {city}: a clear start, an easy middle, and a kind ending.");
            steps.Add((
                Pick("Easy meetup", "Meet somewhere simple", "Start with a clear plan"),
                Pick(
                    "Pick a friendly spot with clear signage and a calm atmosphere.",
                    "Choose a place that’s easy to find and easy to leave—public and comfortable.",
                    "Meet somewhere obvious and calm—keep it simple."),
                FormatTime(time)));
            steps.Add((
                Pick("Main hang", "The vibe check", "Main hang"),
                Pick(
                    "Focus on conversation—keep phones away and let the night unfold naturally.",
                    "Conversation first—keep it kind, present, and low pressure.",
                    "Keep phones away, keep it light, and see if it clicks."),
                Pick("Core of the evening", "Main stretch", "After you settle in")));
            steps.Add((
                Pick("Optional encore", "One more stop (optional)", "Wrap up (optional)"),
                Pick(
                    "If you’re both feeling it, add one more stop—otherwise end warmly.",
                    "If it’s a yes, add a small second stop. If not, end kindly and clearly.",
                    "Either extend with one more place or wrap up warmly—both are good outcomes."),
                Pick("Your call", "Optional", "If you’re both into it")));
            estimated = "$30–75";
        }

        if (normalizedVibe.Contains("romantic") && steps.Count < 4)
        {
            steps.Insert(1, (
                "Set the tone",
                "Keep things respectful and unhurried—small details (lighting, seating) make a big difference.",
                "Early evening"));
        }

        var itinerarySteps = steps.Select((s, i) => new MockItineraryStep
        {
            SortOrder = i + 1,
            Title = s.Title,
            Description = s.Description,
            TimeHint = s.TimeHint
        }).ToList();

        return new MockItineraryResult(summary, estimated, itinerarySteps);
    }

    private static string FormatTime(TimeOnly t) => t.ToString("h:mm tt");

    private static string Pick(params string[] options) =>
        options.Length == 0 ? "" : options[Random.Shared.Next(0, options.Length)];
}

public record MockItineraryResult(
    string Summary,
    string EstimatedCost,
    IReadOnlyList<MockItineraryStep> Steps);
