using HarmonyLib;
using UnityEngine.UI;

namespace ServerAliases;

[HarmonyPatch(typeof(Button), "Press")]
internal static class AliasEditorButtonPressPatch
{
    [HarmonyPrefix]
    private static bool BeforePress(Button __instance)
    {
        if (!ServerAliasesPlugin.IsEditorOpen)
        {
            return true;
        }

        return ServerAliasesPlugin.IsAliasDialogButton(__instance);
    }
}