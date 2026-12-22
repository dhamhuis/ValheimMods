using System;
using ValheimMods.Testing;

namespace ServerAliases.Tests;

internal static class Program
{
    private static void Main()
    {
        var runner = new TestRunner();
        ServerAliasMapTests.Run(runner);
        ServerAliasLabelTests.Run(runner);
        ServerAliasTabTests.Run(runner);
        Console.WriteLine($"{runner.TestsPassed} tests and {runner.AssertionsPassed} assertions passed.");
    }
}