using AddOnsMenuEntry;
using ChaosGate;

namespace PartyBubbles;

public sealed class Config
{
    public bool On { get; set; } = true;
}

// The game puts every new chat message in the log, then makes a speech bubble only for channel 0 (Area):
//   41 80 BE A0 00 00 00 00   cmp byte ptr [r14+0A0h], 0     (channel: 0 Area, 1 Party, 2 World, 3 Tell)
//   0F 84 rel32            je  <make the bubble>
// Found in client 0.1.825a at 0x1406D8360. This makes it "channel <= 1": je -> jbe, then 0 -> 1. The game itself then
// draws the bubble, so its look, place and time on screen are the Area ones. World and Tell stay log only.
// One byte per step, and every state in between behaves like the original. Both are undone when the plugin is turned off.
public sealed class Plugin : IChaosPlugin
{
    private const string Signature = "41 80 BE A0 00 00 00 00 0F 84 ?? ?? ?? ?? 49 39 DC 0F 84 ?? ?? ?? ?? 4D 89 E6 48 8B 95";
    private const int ChannelOffset = 7, JumpOffset = 9;

    private PluginContext _ctx = null!;
    private CodePatch? _jump, _channel;
    private double _next;
    private int _tries;
    private AddOnsEntry? _entry;
    private string _status = "Starting...";
    private Config _config = new();

    public bool HasSettings => true;

    public void Initialize(PluginContext context)
    {
        _ctx = context;
        _config = _ctx.LoadConfig<Config>() ?? new Config();
        _entry = new AddOnsEntry("PartyBubbles", "Party Chat Bubbles", () => [$"Party chat in bubbles\t{AddOnsEntry.OnOff(_config.On)}"], (_, _) => Switch());
        _ctx.Update += OnUpdate;
    }

    public void Dispose()
    {
        _entry?.Dispose();
        _ctx.Update -= OnUpdate;
        Release();
    }

    private void Release()
    {
        _channel?.Dispose();   // first, so "jbe" only ever sees 0 or 1
        _jump?.Dispose();
        _channel = _jump = null;
    }

    private void Switch()
    {
        _config.On = !_config.On;
        _ctx.SaveConfig(_config);
        _tries = 0;
        _next = 0;
        if (_config.On) return;
        Release();
        _status = "Off.";
    }

    private void OnUpdate()
    {
        if (!_config.On || _channel != null || _tries >= 6 || _ctx.Game.Time < _next) return;
        _next = _ctx.Game.Time + 5;
        if (!_ctx.Memory.Available) { _status = "Waiting for the game..."; return; }
        _tries++;
        var at = _ctx.Memory.Resolve("partybubbles.channel", Signature);
        if (at == 0) { Fail("This game version is different, so the addon did nothing. It needs an update."); return; }
        _jump = _ctx.Memory.PatchCode(at + JumpOffset, new byte[] { 0x84 }, new byte[] { 0x86 });
        if (_jump != null) _channel = _ctx.Memory.PatchCode(at + ChannelOffset, new byte[] { 0x00 }, new byte[] { 0x01 });
        if (_channel == null) { Release(); Fail("Could not switch party bubbles on. The game is unchanged."); return; }
        _status = "On: party chat shows in bubbles.";
        _ctx.Log.Info($"party bubbles on at 0x{at:X}");
    }

    private void Fail(string text)
    {
        if (_status != text) _ctx.Log.Info(text);
        _status = text;
        if (_tries == 6) _ctx.Notify("Party Chat Bubbles", text, NotifyKind.Error);
    }

    public void Draw() { }

    public void DrawSettings()
    {
        Ui.TextWrapped(_status);
        var on = _config.On;
        if (Ui.Checkbox("Party chat in bubbles", ref on)) Switch();
        Ui.TextWrapped("Uses the game's own bubbles, so they need chat to be on, and the speaker has to be on your screen. Turn the plugin off to go back to area chat only.");
    }
}
