# Party Chat Bubbles

A [ChaosGate](https://github.com/dotChaosGate/ChaosGate) plugin for .hack//Epitaph. Party chat (/p) pops up in a speech bubble over the speaker's head, the same way area chat (/a) does. World chat and tells stay in the chat log.

It only changes what you see. The speaker has to be on your screen, and chat has to be on.

It can be turned on or off in the plugin's settings, or in the game under **AddOns** with [AddOns Menu](https://github.com/Iziksquirel/AddOnsMenu).

## How it works

The game makes a speech bubble only for messages on channel 0 (Area). The plugin finds that check by signature and changes two bytes of it in memory with `GameMemory.PatchCode`, so channel 1 (Party) passes too:

| | Original | Patched |
|---|---|---|
| `cmp byte ptr [rdi+0A0h], imm8` | 0 | 1 |
| branch to the bubble code | `je` (0F 84) | `jbe` (0F 86) |

The branch is changed first and the number second, one byte at a time, so the check is valid at every step. The game then draws its own bubble.

- Turning the plugin off restores both bytes. No game files are changed.
- It reads no chat text, sends nothing, and automates nothing. It only shows messages the game already puts in your chat log.
- Made for client 0.1.825a as updated on December 31, 2026. If a game update moves or changes the check, the signature does not match, the plugin does nothing and says so in its settings.

## Build

With the .NET 8 SDK, against a ChaosGate checkout or an install:

```
dotnet build PartyBubbles -c Release -p:ChaosGateRepo=<full path to a ChaosGate checkout>
dotnet build PartyBubbles -c Release -p:ChaosGateFramework=<ChaosGate install>\framework
```

## License

[MIT](LICENSE)
