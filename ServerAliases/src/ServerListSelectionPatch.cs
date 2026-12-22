using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "OnSelectedServer")]
internal static class ServerListSelectionPatch
{
    [HarmonyPrefix]
    private static bool BeforeSelected()
    {
        return !ServerAliasesPlugin.IsEditorOpen;
    }
}