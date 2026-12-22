using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "OnEnable")]
internal static class ServerListEnablePatch
{
    [HarmonyPostfix]
    private static void AfterEnable(ServerListGui __instance)
    {
        ServerAliasesPlugin.SetServerListVisible(__instance, true);
    }
}