# Running a Host With No Player

A dedicated host is the game's host program running a match with no window and no player of its own. It suits a computer that stays on, such as a home server, where friends join by address and the match goes on when any one of them leaves. This guide is for people who are comfortable in a terminal. If you only want to host a match from your own game, use Host multiplayer on the title screen instead. The [How to play guide](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md) says how.

This file is in every download as `DEDICATED-HOST.md`, so its links are full web addresses.

## What the Host Is

The host program is `AgentWars.Host`. Every download already holds it, with its own copy of the .NET runtime, so you install nothing else. It finds the map packs in the download's `data/generated` folder by itself, so you don't need to name them.

It waits in a lobby for players, who join from their game with Join multiplayer. The first connected player who holds a human seat is in control: they start the match and answer for a player who dropped. Nobody can change the options or see a key from a client.

## Where the Program Is

Open a terminal in the folder you unpacked, the one that holds `README.md` and `dedicated-host.json`.

| Download | Path to the host program |
|---|---|
| Windows | `data_AgentWars.Godot_windows_x86_64\AgentWars.Host.exe` |
| Linux | `data_AgentWars.Godot_linuxbsd_x86_64/AgentWars.Host` |
| macOS | `Agent Wars.app/Contents/Resources/data_AgentWars.Godot_macos_arm64/AgentWars.Host` on Apple Silicon, or the `data_AgentWars.Godot_macos_x86_64` folder beside it on an Intel Mac |

The macOS build has been exported but never run, because no Mac was available to test it. Treat its steps below as untested.

## A First Run

`dedicated-host.json` is a sample settings file. It hosts Western Europe with two human seats and two AI seats that scripted commanders play, and it listens on this computer only, so nobody else can reach it yet.

On Windows, in PowerShell:

```powershell
.\data_AgentWars.Godot_windows_x86_64\AgentWars.Host.exe dedicated --settings .\dedicated-host.json
```

On Linux:

```sh
./data_AgentWars.Godot_linuxbsd_x86_64/AgentWars.Host dedicated --settings ./dedicated-host.json
```

On macOS, with the quarantine steps below done first:

```sh
"./Agent Wars.app/Contents/Resources/data_AgentWars.Godot_macos_arm64/AgentWars.Host" dedicated --settings ./dedicated-host.json
```

The program prints the path of its log file and then `Listening on port 47800`. To join it from the same computer, start the game, choose Join multiplayer, type your name and the address `127.0.0.1`, and take a seat. The player who joined first is in control and starts the match. When a human seat is still empty, the lobby asks them to confirm, and the match then starts without that seat, as long as two sides are left.

## The Settings File

The file holds the port, whether the host listens on this computer or on the network, the map, the seats and the match options. Each option has the name, values and default of the matching command line option of the host program without the dashes. The [Dedicated Hosts](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/multiplayer-v1.md#dedicated-hosts) section of the multiplayer document lists every setting.

A few notes:

- The file is JSON, at most 256 KiB. A bad file is refused with the place in it, such as `seats[2].home`, and exit code 2.
- A file needs at least one human seat, because somebody has to start the match.
- Keys and passwords never go in the file. A file that holds a name with `key`, `secret`, `password` or `token` is refused.

## Keys and the Password

Three environment variables carry the secrets, and the program reads nothing else:

| Variable | What it is for |
|---|---|
| `AGENT_WARS_OPENROUTER_KEY` | The model service key, needed only when a seat names a `model` |
| `AGENT_WARS_STAND_IN_KEY` | The key of the stand-in commander, needed only with `standIn` |
| `AGENT_WARS_MATCH_PASSWORD` | The password that players type to join |

Set them in the same terminal before you start the host. In PowerShell:

```powershell
$env:AGENT_WARS_MATCH_PASSWORD = "a long password that you use nowhere else"
```

In a Linux or macOS shell:

```sh
export AGENT_WARS_MATCH_PASSWORD="a long password that you use nowhere else"
```

Type it at the prompt of your own terminal and don't put it in a script that you share. The game never logs or saves a key or a password.

## Letting Others In

The sample listens on this computer only. To let other computers join, set `"listen": "network"` in your copy of the file, and set a password first. A host that listens on the network with no password prints a warning, because anyone who can reach the port could join.

Then do what any game server needs:

- Allow the program through the firewall on its port, 47800 unless the file says another. On Windows, the first start may ask. On Linux, open the TCP port in your firewall tool.
- For friends outside your own network, forward that TCP port on your router to this computer, and give them your public address. The game has no relay and no matchmaking.
- Give your friends the address, the port and the password. In their game they choose Join multiplayer and type them. Everyone needs the same version of the game.

A player who drops keeps their seat, and comes back with Rejoin on the join screen.

## Where the Log and the Match Files Go

The program writes a log file named `host-<UTC time>-<process id>.log` and a match file after every turn. Use `--logs <folder>` and `--matches <folder>` to choose the folders. Without them, the files go under the local application data folder, in `AgentWars/logs` and `AgentWars/matches`:

| System | The local application data folder |
|---|---|
| Windows | `%LOCALAPPDATA%` |
| Linux | `$XDG_DATA_HOME`, or `~/.local/share` when it isn't set |
| macOS | `~/Library/Application Support` (untested) |

The newest five log files stay. To play a saved match on, start the host with `--load <match file>`. The match file then fixes the map, the seats and the options, so the settings file may hold only `port`, `listen`, `turns` and `standIn`.

## Stopping It and the Exit Codes

Stop the host with Ctrl+C, a stop signal or by closing its terminal. It says goodbye, finishes the match file and exits within a few seconds. A later `--load` plays on.

| Exit code | Meaning |
|---|---|
| 0 | The match ended, or the match file was already finished |
| 1 | The host was stopped, a fault ended the match, or the port was in use |
| 2 | The command line or the settings file was bad |

## macOS Notes

These steps are untested, because the build was never run on a Mac. The download isn't signed by a publisher, so macOS quarantines it. Remove the quarantine mark from the whole unpacked folder before the first start, in a terminal:

```sh
xattr -dr com.apple.quarantine <the unpacked folder>
```

That also stops macOS from running the app from a temporary copy that can't see the `data` folder next to it. The app carries an ad-hoc signature that Godot made. If the host program inside it still won't start, sign it the same way on your Mac:

```sh
codesign --force --sign - "<path to AgentWars.Host>"
```

If either step fails, please [report it](https://github.com/michael-kitchin/agent-wars-godot/issues) with the exact message.
