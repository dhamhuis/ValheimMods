using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListGui), "Update")]
internal static class ServerListEditorInputPatch
{
    [HarmonyPrefix]
    private static bool BeforeUpdate()
    {
        return !ServerAliasesPlugin.IsEditorOpen;
    }
}