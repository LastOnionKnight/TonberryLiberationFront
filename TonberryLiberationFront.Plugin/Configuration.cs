using Dalamud.Configuration;
using System;
using System.Numerics;

namespace TonberryLiberationFront.Plugin;

/// <summary>
/// Persistent plugin configuration. Loaded once at startup, saved by the
/// settings window whenever the user changes a control.
/// </summary>
[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 3;

    // ── Master toggle ────────────────────────────────────────────────────────
    public bool Enabled { get; set; } = true;
    public bool HideInPvp { get; set; } = true;
    public bool HideInCutscene { get; set; } = true;
    public bool HideVanillaPartyList { get; set; } = true;
    public bool ShowDedicatedPlayerOrb { get; set; } = true;
    public bool ShowSelfInPartyList { get; set; } = false;
    public bool LockPosition { get; set; } = false;
    public bool LockPlayerBar { get; set; } = false;
    public bool EditMode { get; set; } = false;
    public bool UseGhostHp { get; set; } = true;
    public bool ShowCastBar { get; set; } = true;
    public bool ShowFrostedCards { get; set; } = true;
    public bool FadeOutOfRange { get; set; } = true;

    // ── Position + sizing ────────────────────────────────────────────────────
    public Vector2 Position { get; set; } = new(80, 240);
    public Vector2 PlayerBarPosition { get; set; } = new(600, 700);
    public int RowWidth { get; set; } = 320;
    public int RowHeight { get; set; } = 48;
    public int RowGap { get; set; } = 10;
    public float UiScale { get; set; } = 1.0f;

    // ── Accent + colors ──────────────────────────────────────────────────────
    public string AccentPreset { get; set; } = "ember";
    /// <summary>Accent color (Onion Knight ember default).</summary>
    public Vector4 Accent { get; set; } = new(0.84f, 0.48f, 0.24f, 1.00f);

    public Vector4 ColorBg     { get; set; } = new(0.08f, 0.13f, 0.20f, 0.60f);
    public Vector4 ColorBorder { get; set; } = new(0.20f, 0.32f, 0.48f, 0.45f);

    public Vector4 ColorHpGreen   { get; set; } = new(0.44f, 0.75f, 0.17f, 1.00f);
    public Vector4 ColorHpYellow  { get; set; } = new(0.89f, 0.77f, 0.42f, 1.00f);
    public Vector4 ColorHpRed     { get; set; } = new(0.82f, 0.38f, 0.38f, 1.00f);
    public Vector4 ColorMp        { get; set; } = new(0.16f, 0.45f, 0.78f, 1.00f);

    public Vector4 ColorRoleTank   { get; set; } = new(0.35f, 0.65f, 1.00f, 1.00f);
    public Vector4 ColorRoleHealer { get; set; } = new(0.35f, 0.85f, 0.50f, 1.00f);
    public Vector4 ColorRoleDps    { get; set; } = new(0.95f, 0.45f, 0.45f, 1.00f);

    // ── Toggles ──────────────────────────────────────────────────────────────
    public bool UseKhCurl       { get; set; } = true;
    public bool ShowMpBar       { get; set; } = true;
    public bool ShowLevel       { get; set; } = true;
    public bool ShowHpPercent   { get; set; } = true;
    public bool ShowCompanionTimer { get; set; } = true;
    public Vector4 ColorCompanionTimer { get; set; } = new(0.96f, 0.76f, 0.22f, 1.00f);
    public bool HighlightTarget { get; set; } = true;
    public bool PortraitColorByRole { get; set; } = true;
    public bool UseDalamudFontForName { get; set; } = false;

    // ── HP thresholds ────────────────────────────────────────────────────────
    public float HpYellowAt { get; set; } = 0.60f;
    public float HpRedAt    { get; set; } = 0.30f;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);

    public static Configuration Load()
    {
        var cfg = Plugin.PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (cfg.Version < 3)
        {
            cfg.AccentPreset = "ember";
            cfg.UseKhCurl = true;
            cfg.HideVanillaPartyList = true;
            cfg.ShowDedicatedPlayerOrb = true;
            cfg.UseGhostHp = true;
            cfg.ShowCastBar = true;
            cfg.ShowFrostedCards = true;
            cfg.FadeOutOfRange = true;
            cfg.Version = 3;
            cfg.Save();
        }
        return cfg;
    }
}
