using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.SetServerToJoin))]
internal static class FejdStartupServerSelectionPatch
{
    [HarmonyPostfix]
    private static void AfterSetServerToJoin(ServerJoinData serverData)
    {
        ServerAliasesPlugin.SetSelectedServer(serverData);
    }
}