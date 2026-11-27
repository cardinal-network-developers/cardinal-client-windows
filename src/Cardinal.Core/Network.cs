using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// The network this computer is on, as the service says it (`network`, D76).
/// The service says when to ask "Is this your network?"; the window only asks.
/// </summary>
/// <param name="Known">The computer can tell which network it is on.</param>
/// <param name="Router">Its router's hardware address.</param>
/// <param name="Name">What the person calls it.</param>
/// <param name="Ask">Ask "Is this your network?", quietly.</param>
/// <param name="Routers">This computer asks routers at all.</param>
public sealed record Network(
    bool Known = false,
    string? Router = null,
    string? Name = null,
    bool Answered = false,
    bool Mine = false,
    bool Ask = false,
    bool Routers = false)
{
    /// <summary>The network, as `status` and `router` say it, typed.</summary>
    public static Network From(Records.Network n) => new(n.Known, n.Router, n.Name, n.Answered ?? false, n.Mine, n.Ask, n.Routers);

    public static Network From(JsonNode? n) => n is not JsonObject o
        ? new Network()
        : new Network(
            o["known"]?.GetValue<bool>() ?? false,
            o["router"]?.GetValue<string>(),
            o["name"]?.GetValue<string>(),
            o["answered"]?.GetValue<bool>() ?? false,
            o["mine"]?.GetValue<bool>() ?? false,
            o["ask"]?.GetValue<bool>() ?? false,
            o["routers"]?.GetValue<bool>() ?? false);

    /// <summary>What settings say of the network this computer is on.</summary>
    public string Line
    {
        get
        {
            if (!Known)
            {
                return "This computer cannot tell which network it is on, so it never asks a router."; // glossary:technical (Settings › Network)
            }
            var which = Name?.Trim() is { Length: > 0 } n ? n : "The network this computer is on";
            return Mine ? $"{which} is yours."
                : Answered ? $"{which} is not yours."
                : $"{which}: you have not said whether it is yours.";
        }
    }

    /// <summary>Under it, where there is a router to name.</summary>
    public string RouterLine => Router is { Length: > 0 } r ? $"Its router: {r}" : ""; // glossary:technical
}

/// <summary>
/// Whether this person's devices ask routers, as the service says it
/// (`router`): the account's switch for all of them, and this computer's.
/// </summary>
/// <param name="On">This computer asks: both switches on.</param>
public sealed record Routers(bool On = false, bool ThisDevice = false, bool Everywhere = false)
{
    /// <summary>As `status` says it, typed.</summary>
    public static Routers From(Records.Router r) => new(r.On, r.ThisDevice, r.Everywhere);

    /// <summary>As `router` answers, typed.</summary>
    public static Routers From(Records.RouterReply r) => new(r.On, r.ThisDevice, r.Everywhere);

    public static Routers From(JsonNode? r) => r is not JsonObject o
        ? new Routers()
        : new Routers(
            o["on"]?.GetValue<bool>() ?? false,
            o["this_device"]?.GetValue<bool>() ?? false,
            o["everywhere"]?.GetValue<bool>() ?? false);
}

public static class ReadMarkers
{
    /// <summary>
    /// Whether others see what this person has read, from `read-markers`
    /// (`{on}`), or from `status` (`read_markers`); null where the service
    /// cannot say, and nothing is shown.
    /// </summary>
    public static bool? From(JsonNode? on) =>
        on is JsonValue v && v.TryGetValue<bool>(out var b) ? b : null;
}
