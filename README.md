# HDT Reconnect Tool for Battlegrounds

A lightweight plugin for [Hearthstone Deck Tracker](https://github.com/HearthSim/Hearthstone-Deck-Tracker) that adds a Hearthstone-styled **RECONNECT** button to the bottom-right corner of the in-game overlay.

Pressing the button closes the established IPv4 TCP connections owned by `Hearthstone.exe`. Hearthstone detects the connection loss and starts its normal reconnect flow, which can clear queued client-side animations.

> **Warning:** reconnecting is not guaranteed to complete in time. You may miss a turn or lose the match. Use at your own risk and follow Blizzard's current rules for third-party software.

## Install the plugin in HDT

1. Download `HDT-ReconnectButton.zip` from the repository's [`dist`](./dist) directory.
2. Open Hearthstone Deck Tracker.
3. Go to **Options → Tracker → Plugins**.
4. Click **Plugins Folder**. This normally opens:

   ```text
   %AppData%\HearthstoneDeckTracker\Plugins
   ```

5. Extract the archive there. The resulting layout should be:

   ```text
   Plugins\
   └── HDT-ReconnectButton\
       └── HDT-ReconnectButton.dll
   ```

6. Close HDT completely.
7. Start **Hearthstone Deck Tracker as administrator**. Windows requires elevation to close TCP sessions owned by Hearthstone.
8. Return to **Options → Tracker → Plugins**, enable **Reconnect Button**, and restart HDT once more if requested.
9. Start Hearthstone. The **RECONNECT** button will appear in the bottom-right corner whenever the HDT overlay is visible.

If the plugin does not appear, right-click `HDT-ReconnectButton.dll`, open **Properties**, select **Unblock**, and restart HDT.

## Use

Click **RECONNECT** while Hearthstone is running. The button reports one of these states:

- `RECONNECTING` — at least one Hearthstone TCP connection was closed;
- `RUN HDT AS ADMIN` — Windows rejected the operation because HDT is not elevated;
- `NO CONNECTION` — Hearthstone is not running or no established IPv4 TCP session was found.

The plugin does not disable network adapters, add Windows Firewall rules, inject code into Hearthstone, or send data anywhere.

## Build from source

Requirements:

- Windows;
- .NET Framework 4.7.2 developer tools or Visual Studio Build Tools;
- an installed copy of Hearthstone Deck Tracker.

Pass the current HDT executable to MSBuild:

```powershell
$hdt = "$env:LOCALAPPDATA\HearthstoneDeckTracker\HearthstoneDeckTracker.exe"
msbuild .\src\HDT-ReconnectButton\HDT-ReconnectButton.csproj `
  /p:Configuration=Release `
  /p:HdtExe="$hdt"
```

HDT may store the executable under a versioned `app-*` directory. If the root path does not exist, open **Task Manager → HearthstoneDeckTracker → Open file location** and pass that executable instead.

The output DLL is written to:

```text
src\HDT-ReconnectButton\bin\Release\HDT-ReconnectButton.dll
```

Do not copy `HearthstoneDeckTracker.exe` or HDT's own dependency DLLs into the plugin folder.

## How it works

The implementation follows the same general approach used by existing open-source reconnect tools:

- the button is a WPF control attached to HDT's `Core.OverlayCanvas`;
- HDT's overlay hit-test mechanism makes the control clickable over the game window;
- `GetExtendedTcpTable` finds established IPv4 TCP rows owned by the Hearthstone process;
- `SetTcpEntry` changes those rows to `DELETE_TCB`, causing Windows to terminate them;
- Hearthstone performs its own reconnect logic.

Reference implementations studied:

- [qxplays/HDT_Reconnector](https://github.com/qxplays/HDT_Reconnector)
- [Vaiz/HsReconnectTool](https://github.com/Vaiz/HsReconnectTool)
- [novabuilt/CombatSkip](https://github.com/novabuilt/CombatSkip)

## Limitations

- Windows only;
- IPv4 TCP connections only;
- HDT must run as administrator;
- the plugin has not been tested against every HDT or Hearthstone release;
- Blizzard or HDT updates may change reconnect or overlay behavior.

## License

MIT
