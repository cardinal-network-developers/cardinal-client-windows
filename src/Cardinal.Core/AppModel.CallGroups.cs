using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>
/// Calls with several people (D92 to D94): a group call made in a group made
/// for the call, listed under Calls; its ringing screen; Add people and Ring
/// on a call; Keep this group; Make admin. The words are in CallGroups.
/// </summary>
public sealed partial class AppModel
{
    /// <summary>What `hello` said of the interface: groups made for a call, and ringing some of a group, from 3 on.</summary>
    public int Api { get => api; private set { if (api != value) { api = value; Redraw(nameof(Api)); Redraw(nameof(CallGroupsHere)); } } }
    private int api;

    /// <summary>Whether the service has groups made for a call: New group call, Add people and the rest are offered only then.</summary>
    public bool CallGroupsHere => Api >= CallGroups.Api;

    /// <summary>Under Calls: the groups made for a call, and those offered, the most recent call first.</summary>
    public ObservableCollection<CallRow> Calls { get; } = [];

    /// <summary>Who is in each group made for a call, and each offered, by its id, as `group-members` last said.</summary>
    private Dictionary<string, List<Member>> callMembers = [];

    /// <summary>Who is in the group whose call is under way, and its id.</summary>
    private (string Group, List<Member> Members)? callGroup;

    // While a group call rings: that it is one and who else is in it, who
    // looks after it, whether answering joins it, and the always-on device's
    // question where it must be asked (its answers in place of Answer).
    public string RingWith { get => ringWith; private set => Set(ref ringWith, value); }
    private string ringWith = "";
    public string RingLookedAfter { get => ringLookedAfter; private set => Set(ref ringLookedAfter, value); }
    private string ringLookedAfter = "";
    public string RingJoins { get => ringJoins; private set => Set(ref ringJoins, value); }
    private string ringJoins = "";
    public string RingAsk { get => ringAsk; private set => Set(ref ringAsk, value); }
    private string ringAsk = "";
    /// <summary>The ring asks about the always-on device: Answer and share it, Answer without sharing it, in place of Answer.</summary>
    public bool RingAsks { get => ringAsks; private set { Set(ref ringAsks, value); Redraw(nameof(ShowsAnswer)); } }
    private bool ringAsks;
    /// <summary>The ring shown joins a group only offered (`joins`): answering says so, with `join`.</summary>
    public bool CallJoins { get; private set; }
    /// <summary>Plain Answer: while it rings, where nothing is to be asked first.</summary>
    public bool ShowsAnswer => CallState == "ringing" && !RingAsks;

    /// <summary>Add people, on a live call: between two, the call becomes a group call; in a group, they are added and rung.</summary>
    public bool AddPeopleShown { get => addShown; private set => Set(ref addShown, value); }
    private bool addShown;
    /// <summary>Whether this person may add: between two always; in a group its owner and admins.</summary>
    public bool AddPeopleEnabled { get => addEnabled; private set => Set(ref addEnabled, value); }
    private bool addEnabled;
    /// <summary>Where this person may not add: who may. Empty otherwise.</summary>
    public string AddWhy { get => addWhy; private set => Set(ref addWhy, value); }
    private string addWhy = "";
    /// <summary>On a live group call, who is in the group: on the call, or Ring beside a contact who is not.</summary>
    public ObservableCollection<CallPerson> CallPeople { get; } = [];

    /// <summary>The group whose call is under way, by id; null between two.</summary>
    public string? CallGroupId { get; private set; }
    /// <summary>Between two, whom the call is with, by id.</summary>
    public string? CallWith { get; private set; }
    /// <summary>The call's group, as it is shown, for the sheets of Add people.</summary>
    private string callShown = "";

    private async Task<List<Member>?> MembersOfAsync(string group)
    {
        try
        {
            var reply = await service.AskAsync(Request.Make("group-members", ("group", Interface.Id(group))));
            return reply["members"]?.AsArray().Select(m => Member.From(m!)).ToList();
        }
        catch (ServiceError)
        {
            // An offer that has not opened yet: who is in it cannot be said.
            return null;
        }
    }

    /// <summary>
    /// Each group made for a call, and each offered, is shown by its people as
    /// this person names them, not by the name it was made with, which stays in
    /// `Stored` (D92; clients.md). Who is in each is kept, to find the one that
    /// holds just the people wanted. The rows under Calls, in order.
    /// </summary>
    private async Task<List<CallRow>> NameCallGroupsAsync(List<Group> groups, List<JsonNode> offers)
    {
        var members = new Dictionary<string, List<Member>>();
        var now = DateTime.Now;
        var rows = new List<CallRow>();
        if (!CallGroupsHere)
        {
            callMembers = members;
            return rows;
        }
        for (var i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            if (!g.ForCall)
            {
                continue;
            }
            var shown = g.Name;
            if (await MembersOfAsync(g.Id) is { } ms)
            {
                members[g.Id] = ms;
                shown = CallGroups.Shown(CallGroups.OthersIn(ms)) ?? g.Name;
            }
            groups[i] = g = g with { Stored = g.Name, Name = shown };
            rows.Add(CallGroups.RowOf(g, now));
        }
        foreach (var o in offers.Where(o => Guardians.True(o["for_call"])))
        {
            var id = Guardians.Str(o["group"]);
            var shown = Guardians.Str(o["name"]);
            if (await MembersOfAsync(id) is { } ms)
            {
                members[id] = ms;
                shown = CallGroups.Shown(CallGroups.OthersIn(ms)) ?? shown;
            }
            rows.Add(CallGroups.RowOf(o, shown));
        }
        callMembers = members;
        return CallGroups.Listed(rows);
    }

    private void NoGroupCall()
    {
        callGroup = null;
        CallGroupId = null;
        CallWith = null;
        CallJoins = false;
        RingWith = RingLookedAfter = RingJoins = RingAsk = "";
        RingAsks = false;
        AddPeopleShown = false;
        AddPeopleEnabled = false;
        AddWhy = "";
        CallPeople.Clear();
    }

    /// <summary>
    /// The call's heading: in a group's ring, who is calling where the service
    /// says, else the group as it is shown; otherwise its name.
    /// </summary>
    private string CallHeading(JsonNode call, string state) =>
        state == "ringing" && call["group"] != null && CallGroups.Caller(call) is { } caller
            ? caller
            : Guardians.Str(call["name"]);

    /// <summary>
    /// What a call in a group says and offers beyond a call between two: its
    /// ring's lines while it rings; Add people while it is live, for whoever
    /// may add to the group, and who is in it with Ring. Between two, Add people.
    /// </summary>
    private async Task DrawGroupCallAsync(JsonNode call, string state)
    {
        var group = Guardians.StrOrNull(call["group"]);
        CallGroupId = group;
        CallWith = group == null ? Guardians.StrOrNull(call["who"]) : null;
        List<Member> members = [];
        if (group != null)
        {
            // Joined or only offered, as it is listed under Calls.
            if (Calls.FirstOrDefault(r => r.Id == group) is { } row)
            {
                call["name"] = row.Name;
            }
            members = callMembers.TryGetValue(group, out var known) ? known
                : callGroup is { } cg && cg.Group == group && state == "live" ? cg.Members
                : await MembersOfAsync(group) ?? [];
            callGroup = (group, members);
            callShown = Guardians.Str(call["name"]);
        }
        else
        {
            callGroup = null;
        }
        var ringing = group != null && state == "ringing";
        var ring = ringing ? CallGroups.RingOf(call, members) : null;
        RingWith = ring?.With ?? "";
        RingLookedAfter = ring?.Admins ?? "";
        RingJoins = ring?.Joins ?? "";
        RingAsk = ring?.Ask ?? "";
        CallJoins = ringing && Guardians.True(call["joins"]);
        RingAsks = ringing && CallGroups.RingAsks(call);
        Redraw(nameof(ShowsAnswer));
        // Add people, while it is live, for whoever may add to the group.
        var live = state == "live" && CallGroupsHere;
        var mine = members.FirstOrDefault(m => m.You && !m.Left)?.Role ?? "";
        var may = group == null || CallGroups.MayAddPeople(mine);
        AddPeopleShown = live;
        AddPeopleEnabled = live && may;
        var admins = Guardians.Each(call["admins"]).Select(m => Guardians.StrOrNull(m?["name"])).OfType<string>().ToList();
        AddWhy = live && !may ? CallGroups.WhoAddsLine(admins) : "";
        ReplaceInPlace(CallPeople, live && group != null ? CallGroups.People(members, call) : []);
    }

    /// <summary>The groups made for a call this person is in, with who is in each, as last listed.</summary>
    private List<(Group, IReadOnlyList<Member>)> CallGroupsKnown() =>
        Groups.Where(g => g.ForCall && callMembers.ContainsKey(g.Id))
            .Select(g => (g, (IReadOnlyList<Member>)callMembers[g.Id])).ToList();

    /// <summary>Contacts who can be called, for New group call and Add people: the trusted ones, by what this person calls them.</summary>
    public List<(string Name, string Id, string Category)> Callable(IEnumerable<string>? leaveOut = null)
    {
        var not = leaveOut?.ToHashSet() ?? [];
        return People.Where(p => p.Trusted && !not.Contains(p.Id))
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(p => (p.Name, p.Id, "People")).ToList();
    }

    /// <summary>
    /// New group call: calls <paramref name="people"/> and this person
    /// together (D92), in the group made for a call whose people are exactly
    /// they, or in a new one, named by the names they suggest for themselves,
    /// this person's own first, never by what this person calls them. With
    /// <paramref name="endFirst"/>, the call under way ends before the group is rung.
    /// </summary>
    public async Task StartGroupCallAsync(IReadOnlyList<string> people, bool endFirst = false)
    {
        if (people.Count == 0)
        {
            return;
        }
        var group = CallGroups.Find(CallGroupsKnown(), people);
        if (group == null)
        {
            var (me, error) = await TryAsync(Request.Make("me"));
            if (error != null)
            {
                Note = error;
                return;
            }
            var names = new List<string> { Guardians.StrOrNull(me?["name"]) is { Length: > 0 } n ? n : "Someone" };
            names.AddRange(people.Select(id => People.FirstOrDefault(p => p.Id == id) is { } p ? CallGroups.SuggestedName(p) : "Someone"));
            var ids = new JsonArray(people.Select(p => (JsonNode?)JsonValue.Create(Interface.Id(p))).ToArray());
            var (made, refused) = await TryAsync(Request.Make("group-create", ("name", CallGroups.Name(names)),
                ("people", ids), ("for_call", true)));
            if (refused != null)
            {
                Note = refused;
                await RefreshAsync();
                return;
            }
            group = Guardians.Str(made?["group"]);
        }
        if (endFirst && !await Do(() => service.AskAsync(Request.Make("call-end"))))
        {
            return;
        }
        CallAside = false;
        await Do(() => service.AskAsync(Request.Make("call-start", ("group", Interface.Id(group)))));
        await RefreshAsync();
    }

    /// <summary>The person a call between two is with.</summary>
    public Person? CallOther => CallWith is { } w ? People.FirstOrDefault(p => p.Id == w) : null;

    /// <summary>The call's group, as it is shown.</summary>
    public string CallShown => callShown;

    /// <summary>Contacts who are not in the group whose call is under way, to add to it.</summary>
    public List<(string Name, string Id, string Category)> AddableToCall()
    {
        var inside = callGroup?.Members.Where(m => !m.Left && !m.TakenOut).Select(m => m.Id) ?? [];
        return Callable(CallWith is { } w ? [w] : inside);
    }

    /// <summary>Between two: on yes, everyone is rung in the group made for the call of all of them; this call ends.</summary>
    public Task WidenCallAsync(IReadOnlyList<string> added) =>
        CallWith is { } w ? StartGroupCallAsync([w, .. added], endFirst: true) : Task.CompletedTask;

    /// <summary>In a group call: adds them to the group, then rings them alone into its call (D94).</summary>
    public async Task AddToGroupCallAsync(IReadOnlyList<string> people)
    {
        if (CallGroupId is not { } g || people.Count == 0)
        {
            return;
        }
        var ids = new JsonArray(people.Select(p => (JsonNode?)JsonValue.Create(Interface.Id(p))).ToArray());
        if (!await Do(() => service.AskAsync(Request.Make("group-add", ("group", Interface.Id(g)), ("people", ids)))))
        {
            return;
        }
        var again = new JsonArray(people.Select(p => (JsonNode?)JsonValue.Create(Interface.Id(p))).ToArray());
        await Do(() => service.AskAsync(Request.Make("call-start", ("group", Interface.Id(g)), ("ring", again))));
        await RefreshAsync();
    }

    /// <summary>Ring, beside someone in the group who is not on its call: rings them alone into it (D94).</summary>
    public async Task RingAsync(CallPerson who)
    {
        if (CallGroupId is not { } g)
        {
            return;
        }
        await Do(() => service.AskAsync(Request.Make("call-start", ("group", Interface.Id(g)),
            ("ring", new JsonArray(JsonValue.Create(Interface.Id(who.Id)))))));
        await RefreshAsync();
    }

    /// <summary>Call, on a row under Calls: calls that group again.</summary>
    public async Task CallAgainAsync(CallRow row)
    {
        if (row.Group is not { Open: true } g)
        {
            return;
        }
        CallAside = false;
        await Do(() => service.AskAsync(Request.Make("call-start", ("group", Interface.Id(g.Id)))));
        await RefreshAsync();
    }

    /// <summary>Keep this group: for the owner and admins of a group made for a call, still open.</summary>
    public bool CanKeep => CallGroupsHere && Current is Group { ForCall: true, Admin: true, Open: true };

    /// <summary>
    /// Keep this group, asked first: with the name given (the one it was made
    /// with, to start with), it becomes an ordinary group for everyone, for
    /// good (D92), and is listed with groups.
    /// </summary>
    public async Task KeepAsync(string typed)
    {
        if (Current is not Group { ForCall: true } g)
        {
            return;
        }
        var name = typed.Trim().Length > 0 ? typed.Trim() : g.Stored ?? g.Name;
        if (await Do(() => service.AskAsync(Request.Make("group-set", ("group", Interface.Id(g.Id)), ("name", name),
                ("for_call", false)))))
        {
            Note = CallGroups.KeptLine(name);
        }
        await RefreshAsync();
    }

    /// <summary>Make admin, asked first: gives a member the role (`group-role` admin).</summary>
    public async Task MakeAdminAsync(Member m)
    {
        if (Current is not Group g)
        {
            return;
        }
        if (await Do(() => service.AskAsync(Request.Make("group-role", ("group", Interface.Id(g.Id)), ("who", m.Called),
                ("role", "admin")))))
        {
            Note = Succession.RoleChangedLine(m.Name, "admin", g.Name);
        }
        await RefreshAsync();
    }

    /// <summary>
    /// Before leaving a group made for a call that holds messages or files:
    /// that they go with it, on this person's devices. Empty otherwise.
    /// </summary>
    public string LeaveNote { get => leaveNote; private set => Set(ref leaveNote, value); }
    private string leaveNote = "";

    private async Task NoteLeavingAsync(Group g)
    {
        if (!g.ForCall)
        {
            LeaveNote = "";
            return;
        }
        var files = false;
        try
        {
            var usage = HistoryCost.All([await service.AskAsync(Request.Make("space-usage"))]);
            files = usage.Any(u => u.Space == g.Id && u.Live > 0);
        }
        catch (ServiceError)
        {
        }
        LeaveNote = CallGroups.LeavingLine(g.Said, files) ?? "";
    }
}
