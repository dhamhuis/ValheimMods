using System;
using ValheimMods.Testing;

namespace ServerAliases.Tests;

internal static class ServerAliasLabelTests
{
    internal static void Run(TestRunner runner)
    {
        runner.Run(RestoresOriginalNameAfterRemovingAlias);
        runner.Run(PreservesNewNativeNameAndReusedRows);
    }

    private static void RestoresOriginalNameAfterRemovingAlias(Action<bool, string> check)
    {
        var label = new ServerAliasLabel();

        check(label.Update("Filtered server name", "Home", false) == "Home", "Alias was not applied.");
        check(label.Update("Home", "New Home", true) == "New Home", "Alias was not updated.");
        check(
            label.Update("New Home", null, true) == "Filtered server name",
            "Removing an alias did not restore the game's original rendered name.");
    }

    private static void PreservesNewNativeNameAndReusedRows(Action<bool, string> check)
    {
        var label = new ServerAliasLabel();
        label.Update("First", "Alias", false);
        check(label.Update("Updated native", "Alias", true) == "Alias", "Alias was lost after a native label update.");
        check(label.Update("Alias", null, true) == "Updated native", "The updated native name was not restored.");
        label.Update("First", "Alias", false);
        check(label.Update("Second", null, false) == "Second", "A recycled row restored the previous server's name.");
        label.Update("First", "Alias", false);
        check(label.Update("Native change", null, true) == "Native change", "A newer native label was overwritten.");
        label.Update("First", "Alias", false);
        check(label.Update("Second", "Other Alias", false) == "Other Alias", "A recycled row did not display its new alias.");
        check(label.Update("Other Alias", null, true) == "Second", "Removing a recycled row's alias restored the wrong server.");
    }
}