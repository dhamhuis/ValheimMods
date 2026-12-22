using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "OnAddServerClose")]
internal static class ServerListAliasDialogClosePatch
{
    [HarmonyPostfix]
    private static void AfterAddServerClose(ServerListGui __instance)
    {
        ServerAliasesPlugin.HandleAddServerPanelClosed(__instance);
    }
}