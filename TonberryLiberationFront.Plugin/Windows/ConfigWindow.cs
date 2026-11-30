using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace TonberryLiberationFront.Plugin.Windows;

public class ConfigWindow : Window
{
    public ConfigWindow() : base("KH Party Bars - Settings", ImGuiWindowFlags.AlwaysAutoResize)
    {
        IsOpen = false;
        Size = new Vector2(460, 0);
        Flags = WindowChrome.Flags(Plugin.GlassworkHost.Look, ImGuiWindowFlags.AlwaysAutoResize);
    }

    public override void PreDraw()
    {
        WindowChrome.Push(Plugin.GlassworkHost.Look);
    }

    public override void PostDraw()
    {
        WindowChrome.Pop(Plugin.GlassworkHost.Look);
    }

    public override void Draw()
    {
        WindowChrome.DrawBody(Plugin.GlassworkHost.Look);

        var cfg = Plugin.Config;
        bool dirty = false;

        bool enabled = cfg.Enabled;
        if (ImGui.Checkbox("Enabled##master", ref enabled)) { cfg.Enabled = enabled; dirty = true; }
        ImGui.SameLine();
        if (ImGui.Button("Reset to defaults"))
        {
            var fresh = new Configuration();
            cfg.Accent    = fresh.Accent;
            cfg.RowWidth  = fresh.RowWidth;
            cfg.RowHeight = fresh.RowHeight;
            cfg.RowGap    = fresh.RowGap;
            cfg.UiScale   = fresh.UiScale;
            cfg.HideVanillaPartyList = true;
            cfg.ShowDedicatedPlayerOrb = true;
            cfg.ShowSelfInPartyList = false;
            cfg.ShowFrostedCards = true;
            cfg.UseGhostHp = true;
            cfg.ShowCastBar = true;
            dirty = true;
        }

        ImGui.Separator();

        if (ImGui.CollapsingHeader("Display & HUD Integration", ImGuiTreeNodeFlags.DefaultOpen))
        {
            bool hideVanilla = cfg.HideVanillaPartyList;
            if (ImGui.Checkbox("Hide vanilla FFXIV party list", ref hideVanilla)) 
            { 
                cfg.HideVanillaPartyList = hideVanilla; 
                Plugin.UpdateVanillaPartyListVisibility(); 
                dirty = true; 
            }

            bool playerOrb = cfg.ShowDedicatedPlayerOrb;
            if (ImGui.Checkbox("Show dedicated circular Player Orb", ref playerOrb)) { cfg.ShowDedicatedPlayerOrb = playerOrb; dirty = true; }

            bool selfInParty = cfg.ShowSelfInPartyList;
            if (ImGui.Checkbox("Include self in Party List", ref selfInParty)) { cfg.ShowSelfInPartyList = selfInParty; dirty = true; }

            bool frosted = cfg.ShowFrostedCards;
            if (ImGui.Checkbox("Frosted glass card backdrops", ref frosted)) { cfg.ShowFrostedCards = frosted; dirty = true; }

            bool ghostHp = cfg.UseGhostHp;
            if (ImGui.Checkbox("Smooth Ghost HP lag bar (damage animation)", ref ghostHp)) { cfg.UseGhostHp = ghostHp; dirty = true; }

            bool castBars = cfg.ShowCastBar;
            if (ImGui.Checkbox("Show party cast bars", ref castBars)) { cfg.ShowCastBar = castBars; dirty = true; }

            bool fadeRange = cfg.FadeOutOfRange;
            if (ImGui.Checkbox("Fade out-of-range members (50% opacity)", ref fadeRange)) { cfg.FadeOutOfRange = fadeRange; dirty = true; }
        }

        if (ImGui.CollapsingHeader("Layout & Scaling", ImGuiTreeNodeFlags.DefaultOpen))
        {
            int w = cfg.RowWidth, h = cfg.RowHeight, g = cfg.RowGap;
            if (ImGui.SliderInt("Row width",  ref w, 220, 600)) { cfg.RowWidth = w;  dirty = true; }
            if (ImGui.SliderInt("Row height", ref h, 36,  80))  { cfg.RowHeight = h; dirty = true; }
            if (ImGui.SliderInt("Row gap",    ref g, 0,   24))  { cfg.RowGap = g;    dirty = true; }
            float s = cfg.UiScale;
            if (ImGui.SliderFloat("UI scale", ref s, 0.6f, 2.0f, "%.2fx")) { cfg.UiScale = s; dirty = true; }

            bool lockPos = cfg.LockPosition;
            if (ImGui.Checkbox("Lock party bars position", ref lockPos)) { cfg.LockPosition = lockPos; dirty = true; }
            
            bool edit = cfg.EditMode;
            if (ImGui.Checkbox("Move / Layout mode (preview bars)", ref edit)) { cfg.EditMode = edit; dirty = true; }
            if (cfg.EditMode)
            {
                ImGui.TextColored(new Vector4(0.9f, 0.8f, 0.3f, 1f), "Drag bars on-screen to position them. Uncheck when done.");
            }

            ImGui.Spacing();
            if (ImGui.Button("Bring bars on-screen")) 
            { 
                cfg.Position = new Vector2(80, 240); 
                cfg.PlayerBarPosition = new Vector2(200, 320); 
                WindowManager.ForceReposition = 2; 
                dirty = true; 
            }
        }

        if (ImGui.CollapsingHeader("Colors & Theme"))
        {
            var accent = cfg.Accent;
            if (ImGui.ColorEdit4("Accent (ember)", ref accent, ImGuiColorEditFlags.NoInputs)) { cfg.Accent = accent; dirty = true; }
            var mp = cfg.ColorMp;
            if (ImGui.ColorEdit4("MP bar", ref mp, ImGuiColorEditFlags.NoInputs)) { cfg.ColorMp = mp; dirty = true; }
            var hpG = cfg.ColorHpGreen;
            if (ImGui.ColorEdit4("HP - high", ref hpG, ImGuiColorEditFlags.NoInputs)) { cfg.ColorHpGreen = hpG; dirty = true; }
            var hpY = cfg.ColorHpYellow;
            if (ImGui.ColorEdit4("HP - mid",  ref hpY, ImGuiColorEditFlags.NoInputs)) { cfg.ColorHpYellow = hpY; dirty = true; }
            var hpR = cfg.ColorHpRed;
            if (ImGui.ColorEdit4("HP - low",  ref hpR, ImGuiColorEditFlags.NoInputs)) { cfg.ColorHpRed = hpR; dirty = true; }

            var rT = cfg.ColorRoleTank;
            if (ImGui.ColorEdit4("Role: tank",   ref rT, ImGuiColorEditFlags.NoInputs)) { cfg.ColorRoleTank   = rT; dirty = true; }
            var rH = cfg.ColorRoleHealer;
            if (ImGui.ColorEdit4("Role: healer", ref rH, ImGuiColorEditFlags.NoInputs)) { cfg.ColorRoleHealer = rH; dirty = true; }
            var rD = cfg.ColorRoleDps;
            if (ImGui.ColorEdit4("Role: dps",    ref rD, ImGuiColorEditFlags.NoInputs)) { cfg.ColorRoleDps    = rD; dirty = true; }
        }

        if (ImGui.CollapsingHeader("Toggles"))
        {
            bool v0 = cfg.ShowMpBar;       if (ImGui.Checkbox("Show MP bar", ref v0)) { cfg.ShowMpBar = v0; dirty = true; }
            bool v2 = cfg.ShowLevel;       if (ImGui.Checkbox("Show level", ref v2)) { cfg.ShowLevel = v2; dirty = true; }
            bool v3 = cfg.ShowHpPercent;   if (ImGui.Checkbox("Show HP %", ref v3)) { cfg.ShowHpPercent = v3; dirty = true; }
            bool v4 = cfg.ShowCompanionTimer; if (ImGui.Checkbox("Show Chocobo Companion summon timer", ref v4)) { cfg.ShowCompanionTimer = v4; dirty = true; }
            bool v7 = cfg.HighlightTarget; if (ImGui.Checkbox("Highlight targeted member", ref v7)) { cfg.HighlightTarget = v7; dirty = true; }
        }

        if (dirty) cfg.Save();
    }

    public new void Toggle() => IsOpen = !IsOpen;
}
