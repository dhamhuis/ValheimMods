using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "OnAddServer")]
internal static class ServerListAliasDialogSubmitPatch
{
    [HarmonyPrefix]
    private static bool BeforeAddServer(ServerListGui __instance)
    {
        return ServerAliasesPlugin.ShouldRunAddServer(__instance);
    }
}