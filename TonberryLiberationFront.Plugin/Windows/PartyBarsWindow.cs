using Dalamud.Game.ClientState.Party;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace TonberryLiberationFront.Plugin.Windows;

public class PartyBarsWindow : HudWidgetWindow
{
    private readonly KhRenderer renderer = new();
    private List<KhRosterEntry> currentRoster = new();

    public PartyBarsWindow() : base("KH Party Bars##overlay", "party")
    {
    }

    public override bool DrawConditions()
    {
        if (!base.DrawConditions()) return false;
        if (Plugin.Config.EditMode) return true;

        var party = Plugin.PartyList;
        if (party.Length == 0)
        {
            if (Plugin.Config.ShowSelfInPartyList || !Plugin.Config.ShowDedicatedPlayerOrb)
                return true;

            return KhRosterEntry.FromCompanion() != null;
        }

        return true;
    }

    protected override void PreDrawWidget()
    {
        currentRoster = BuildRoster();

        var scale = Plugin.Config.UiScale;
        var rowH    = Plugin.Config.RowHeight;
        var rowGap  = Plugin.Config.RowGap;
        var count   = Math.Max(1, currentRoster.Count);
        var width   = (Plugin.Config.RowWidth + 36f) * scale;
        var height  = (count * rowH + (count - 1) * rowGap + 24f) * scale;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(200, 60) * scale,
            MaximumSize = new Vector2(1000, 1200) * scale,
        };

        if (Plugin.Config.LockPosition && !Plugin.Config.EditMode)
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

        ImGuiHelpers.ForceNextWindowMainViewport();
        ImGui.SetNextWindowSize(new Vector2(width, height), ImGuiCond.Always);

        if (WindowManager.ForceReposition > 0)
            ImGui.SetNextWindowPos(Plugin.Config.Position, ImGuiCond.Always);
        else
            ImGui.SetNextWindowPos(Plugin.Config.Position, ImGuiCond.FirstUseEver);
    }

    public override void PostDraw()
    {
        base.PostDraw();
    }

    protected override void DrawWidget()
    {
        if (!Plugin.Config.LockPosition || Plugin.Config.EditMode)
            Plugin.Config.Position = ImGui.GetWindowPos();

        if (currentRoster.Count == 0 && !Plugin.Config.EditMode) return;
        renderer.DrawRoster(currentRoster, OnActivateRow, OnContextMenu);
    }

    private unsafe void OnContextMenu(KhRosterEntry entry)
    {
        if (entry.EntityId == 0) return;
        var agent = FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentContext.Instance();
        if (agent == null) return;
        agent->TargetObjectId = entry.EntityId;
        agent->OpenContextMenu(true, true);
        ImGui.CloseCurrentPopup();
    }

    private static void OnActivateRow(KhRosterEntry entry)
    {
        if (entry.EntityId == 0) return;
        var obj = entry.GameObject ?? Plugin.Objects.SearchByEntityId(entry.EntityId);
        if (obj is not null)
            Plugin.Targets.Target = obj;
    }

    private static List<KhRosterEntry> BuildRoster()
    {
        var roster = new List<KhRosterEntry>(8);
        var party  = Plugin.PartyList;
        var me     = Plugin.Objects.LocalPlayer;

        // EditMode Preview Mockup if not in a real party
        if (Plugin.Config.EditMode && party.Length == 0)
        {
            roster.Add(new KhRosterEntry { Name = me?.Name.TextValue ?? "Refia Rakkiri", JobAbbr = "PLD", Level = 100, Role = KhRole.Tank, Hp = 142000, HpMax = 142000, Mp = 10000, MpMax = 10000, IsLocal = true });
            roster.Add(new KhRosterEntry { Name = "Alphinaud Leveilleur", JobAbbr = "SGE", Level = 100, Role = KhRole.Healer, Hp = 98000, HpMax = 110000, Mp = 8400, MpMax = 10000, ShieldPercentage = 25 });
            roster.Add(new KhRosterEntry { Name = "Estinien Varlineau", JobAbbr = "DRG", Level = 100, Role = KhRole.Dps, Hp = 125000, HpMax = 125000, Mp = 10000, MpMax = 10000 });
            roster.Add(new KhRosterEntry { Name = "Y'shtola Rhul", JobAbbr = "BLM", Level = 100, Role = KhRole.Dps, Hp = 62000, HpMax = 105000, Mp = 10000, MpMax = 10000, IsCasting = true, CastActionName = "Flare", CastProgress = 0.65f });
            return roster;
        }

        // Solo state
        if (party.Length == 0)
        {
            if (me is not null && (Plugin.Config.ShowSelfInPartyList || !Plugin.Config.ShowDedicatedPlayerOrb))
            {
                roster.Add(KhRosterEntry.FromLocalPlayer(me, isTarget: false));
            }

            var companion = KhRosterEntry.FromCompanion();
            if (companion is not null)
            {
                roster.Add(companion);
            }

            return roster;
        }

        // In a party
        bool includeSelf = Plugin.Config.ShowSelfInPartyList || !Plugin.Config.ShowDedicatedPlayerOrb;
        foreach (var member in party)
        {
            bool isMe = me is not null && member.EntityId == me.EntityId;
            if (isMe && !includeSelf) continue;

            roster.Add(KhRosterEntry.FromPartyMember(member, isLocal: isMe));
        }

        var compInParty = KhRosterEntry.FromCompanion();
        if (compInParty is not null)
        {
            roster.Add(compInParty);
        }

        return roster;
    }
}
