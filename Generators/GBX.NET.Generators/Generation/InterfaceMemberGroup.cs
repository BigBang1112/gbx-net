namespace GBX.NET.Generators.Generation;

// Declares a member once for every interface of a node that shares it. A member
// projecting a child node becomes generic, so each game closes the group
// with its own child interface. A group has no base interface, as every extra
// path between interfaces slows down trimming.
internal sealed class InterfaceMemberGroup(GameNodeModel node, string[] games, List<GameMember> members)
{
    public string Name { get; private set; } = "";
    public string[] Games { get; } = games;
    public List<GameMember> Members { get; } = members;
    public List<GameNodeModel> Children { get; } = [];

    public string Parameters => Children.Count == 0 ? "" : "<" + string.Join(", ", Children.Select(static (_, i) => "T" + i)) + ">";
    public string Contract(string game) => "global::" + node.InterfaceNamespace + "." + Name +
        (Children.Count == 0 ? "" : "<" + string.Join(", ", Children.Select(c => c.Interface(game))) + ">");

    public static List<InterfaceMemberGroup> Create(GameNodeModel node, GameVersionModel model)
    {
        var groups = new Dictionary<string, InterfaceMemberGroup>(StringComparer.Ordinal);
        var parent = model.Parent(node);
        foreach (var member in node.Members)
        {
            // Without a base, a group cannot hide a declaration of the common
            // interface, which would make the member ambiguous.
            if (node.Games.Any(game => model.InheritsCommonMember(node, game, member.Name))) continue;
            var games = node.Views.Where(game => (game.Length == 0 ? IsSharedWithCommon(node, member, model) : member.Games.Contains(game)) &&
                model.OwnsProjection(node, game, member) &&
                // A game-specific base node contract can introduce another
                // declaration with this name. Keep the unifying declaration on
                // the derived game interface in that case.
                !(parent is not null && (game.Length == 0 || parent.Games.Contains(game)) && parent.MemberFor(game, member.Name) is not null)).ToArray();
            foreach (var matching in games.GroupBy(game =>
            {
                var type = model.Project(member, game);
                if (type == member.Type) return type;
                return type.Replace(model.Child(member).Interface(game), "TChild");
            }, StringComparer.Ordinal))
            {
                var shared = matching.ToArray();
                if (shared.Length < 2) continue;
                var key = string.Join("|", shared);
                if (!groups.TryGetValue(key, out var group)) groups.Add(key, group = new InterfaceMemberGroup(node, shared, []));
                group.Members.Add(member);
                if (model.Project(member, shared[0]) != member.Type)
                {
                    var child = model.Child(member);
                    if (!group.Children.Contains(child)) group.Children.Add(child);
                }
            }
        }
        var result = groups.OrderBy(static p => p.Key, StringComparer.Ordinal).Select(static p => p.Value).ToList();
        for (var i = 0; i < result.Count; i++) result[i].Name = node.InterfaceName + "Members" + (i + 1);
        return result;
    }

    // A projection of the common view returns null for a missing node instead of
    // throwing, so only the game views share one.
    private static bool IsSharedWithCommon(GameNodeModel node, GameMember member, GameVersionModel model)
        => !model.InheritsCommon(node) && node.IsCommon(member.Name) && model.Project(member, "") == member.Type &&
            node.Games.All(game => model.Project(member, game) == member.Type);
}
