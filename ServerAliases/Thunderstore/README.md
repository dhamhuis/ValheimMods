# ServerAliases

Give your favorite servers names you recognize at a glance. ServerAliases adds local labels to dedicated servers in Valheim's **Join Game** list without changing their connection addresses.

## Edit an alias

1. Select a dedicated server in **Join Game**.
2. Select **Edit Alias** above **Back**, or press **F2**.
3. Enter a name and select **Save**. The server address appears in the dialog title.

To remove an alias, clear the field and select **Save**. Select **Cancel** or press **Escape** to leave it unchanged. Alias editing is unavailable on the Community tab.

Aliases are stored on your computer. They do not sync with Valheim's cloud-saved server lists or change the server's advertised name. Servers without an alias keep their normal display name.

## Installation

Install with r2modman or the Thunderstore Mod Manager. Requires **BepInExPack_Valheim**, which the mod manager installs for you.

For manual installation, place `ServerAliases.dll` in `BepInEx/plugins/ServerAliases/`. The mod runs on your client; a server installation is not required.

## Configuration

The in-game editor saves aliases automatically. To configure them manually, edit `BepInEx/config/hoose.valheim.serveraliases.cfg`:

```ini
[Aliases]
Server mappings = 127.0.0.1:2456=Home Server;example.com:2456=Friends
```

Separate entries with semicolons and bracket IPv6 addresses, for example `[2001:db8::1]:2456=North Server`. Aliases cannot contain semicolons. Restart the game after editing the config manually. Change **Open editor key** under `[Editor]` to customize the F2 shortcut.

## Stack with other mods

ServerAliases can be used alongside [WorldClock](https://github.com/dhamhuis/ValheimMods/tree/main/WorldClock), [AutoRepair](https://github.com/dhamhuis/ValheimMods/tree/main/AutoRepair) and the [storage mods](https://github.com/dhamhuis/ValheimMods).

If you enjoy these mods and would ever like to support my work, [I'm on Ko-fi](https://ko-fi.com/hoose_builds). Thanks for using them!

[Project and support](https://github.com/dhamhuis/ValheimMods)