using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "OnTab")]
internal static class ServerListTabPatch
{
    [HarmonyPostfix]
    private static void AfterTab(ServerListGui __instance)
    {
        ServerAliasesPlugin.UpdateServerListTab(__instance);
    }
}