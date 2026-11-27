global using static Cardinal.Core.Tests.Ids;

namespace Cardinal.Core.Tests;

/// <summary>Ids as the tests write them.</summary>
internal static class Ids
{
    /// <summary>
    /// An id a test names: the bytes whose hex it is, or, for a name that is
    /// not hex ("a", "x"), the bytes of its text, as the readers by name read
    /// one (<see cref="Interface.IdIn"/>); nothing is none.
    /// </summary>
    public static Id I(string text) => Interface.IdIn(text);
}
