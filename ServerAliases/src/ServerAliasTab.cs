using System.Collections;

namespace ServerAliases;

internal static class ServerAliasTab
{
    internal static bool TryIsEditable(IList serverLists, int currentList, out bool editable)
    {
        editable = false;

        if (serverLists == null || currentList < 0 || currentList >= serverLists.Count || serverLists[currentList] == null)
        {
            return false;
        }

        editable = !(serverLists[currentList] is CommunityServerList);

        return true;
    }
}