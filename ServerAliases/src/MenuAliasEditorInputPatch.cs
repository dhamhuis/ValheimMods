using HarmonyLib;

namespace ServerAliases;

[HarmonyPatch(typeof(Menu), "Update")]
internal static class MenuAliasEditorInputPatch
{
    [HarmonyPrefix]
    private static bool BeforeUpdate()
    {
        return !ServerAliasesPlugin.ShouldSuppressMenuUpdate;
    }
}