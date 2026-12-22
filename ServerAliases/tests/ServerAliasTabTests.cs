using System;
using System.Collections;
using ValheimMods.Testing;

namespace ServerAliases.Tests;

internal static class ServerAliasTabTests
{
    internal static void Run(TestRunner runner)
    {
        runner.Run(RestrictsCommunityAndInvalidTabs);
    }

    private static void RestrictsCommunityAndInvalidTabs(Action<bool, string> check)
    {
        IList lists = new ArrayList { new object(), new object(), new object(), new CommunityServerList(), null };

        check(ServerAliasTab.TryIsEditable(lists, 0, out bool favorites) && favorites, "Favorites should allow editing.");
        check(ServerAliasTab.TryIsEditable(lists, 1, out bool recent) && recent, "Recent should allow editing.");
        check(ServerAliasTab.TryIsEditable(lists, 2, out bool friends) && friends, "Friends should allow editing.");
        check(ServerAliasTab.TryIsEditable(lists, 3, out bool community) && !community, "Community should not allow editing.");
        check(!ServerAliasTab.TryIsEditable(lists, -1, out _), "A negative tab index should be rejected.");
        check(!ServerAliasTab.TryIsEditable(lists, 5, out _), "An out-of-range tab index should be rejected.");
        check(!ServerAliasTab.TryIsEditable(lists, 4, out _), "A missing list should be rejected.");
        check(!ServerAliasTab.TryIsEditable(null, 0, out _), "Missing tab data should be rejected.");
    }
}