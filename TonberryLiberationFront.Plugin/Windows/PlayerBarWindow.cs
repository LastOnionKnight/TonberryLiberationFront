using Dalamud.Interface.Windowing;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace TonberryLiberationFront.Plugin.Windows;

public class PlayerBarWindow : HudWidgetWindow
{
    private readonly KhRenderer renderer = new();

    public PlayerBarWindow() : base("KH Player Bar##player", "player-frame")
    {
    }

    public override bool DrawConditions()
    {
        if (!base.DrawConditions()) return false;
        if (!Plugin.Config.ShowDedicatedPlayerOrb && !Plugin.Config.EditMode) return false;
        return true;
    }

    protected override void PreDrawWidget()
    {
        float scale = Plugin.Config.UiScale;
        Vector2 baseSize = new Vector2(240, 240) * scale;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = baseSize,
            MaximumSize = baseSize,
        };

        if (Plugin.Config.LockPlayerBar && !Plugin.Config.EditMode)
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

        ImGuiHelpers.ForceNextWindowMainViewport();
        ImGui.SetNextWindowSize(baseSize, ImGuiCond.Always);

        if (WindowManager.ForceReposition > 0)
            ImGui.SetNextWindowPos(Plugin.Config.PlayerBarPosition, ImGuiCond.Always);
        else
            ImGui.SetNextWindowPos(Plugin.Config.PlayerBarPosition, ImGuiCond.FirstUseEver);
    }

    public override void PostDraw()
    {
        base.PostDraw();
    }

    protected override void DrawWidget()
    {
        if (!Plugin.Config.LockPlayerBar || Plugin.Config.EditMode)
            Plugin.Config.PlayerBarPosition = ImGui.GetWindowPos();

        var me = Plugin.Objects.LocalPlayer;
        if (me is null && !Plugin.Config.EditMode) return;

        var entry = me != null 
            ? KhRosterEntry.FromLocalPlayer(me, isTarget: false)
            : new KhRosterEntry { Name = "Refia Rakkiri", JobAbbr = "PLD", Level = 100, Role = KhRole.Tank, Hp = 142000, HpMax = 142000, Mp = 10000, MpMax = 10000, IsLocal = true };
        
        var pos = ImGui.GetCursorScreenPos();
        float scale = Plugin.Config.UiScale;
        renderer.DrawPlayerFrame(pos, entry, scale);

        if (!Plugin.Config.EditMode && entry.EntityId != 0)
        {
            ImGui.SetCursorScreenPos(pos);
            ImGui.InvisibleButton($"##khplayer", new Vector2(240, 240) * scale, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
            
            if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
                OnActivateSelf(entry);
                
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.RectOnly))
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                
            if (ImGui.BeginPopupContextItem($"##khparty_context_{entry.EntityId}"))
            {
                OnContextMenu(entry);
                ImGui.EndPopup();
            }
        }
    }

    private static void OnActivateSelf(KhRosterEntry entry)
    {
        var obj = entry.GameObject ?? Plugin.Objects.SearchByEntityId(entry.EntityId);
        if (obj is not null)
            Plugin.Targets.Target = obj;
    }

    private unsafe void OnContextMenu(KhRosterEntry entry)
    {
        var agent = FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentContext.Instance();
        if (agent == null) return;
        agent->TargetObjectId = entry.EntityId;
        agent->OpenContextMenu(true, true);
        ImGui.CloseCurrentPopup();
    }
}
