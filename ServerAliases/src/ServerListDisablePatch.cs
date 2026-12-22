using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "OnDisable")]
internal static class ServerListDisablePatch
{
    [HarmonyPostfix]
    private static void AfterDisable(ServerListGui __instance)
    {
        ServerAliasesPlugin.SetServerListVisible(__instance, false);
    }
}