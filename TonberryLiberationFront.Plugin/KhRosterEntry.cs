using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Game.ClientState.Objects.Types;
using System;
using System.Collections.Generic;

namespace TonberryLiberationFront.Plugin;

public enum KhRole { Tank, Healer, Dps, Other }

// Plain data record consumed by the renderer.
public sealed class KhRosterEntry
{
    private static Lumina.Excel.ExcelSheet<Lumina.Excel.Sheets.Action>? actionSheet;
    private static readonly Dictionary<uint, string> actionNameCache = new();

    public string Name { get; init; } = "-";
    public string JobAbbr { get; init; } = "???";
    public byte   Level { get; init; } = 0;
    public KhRole Role { get; init; } = KhRole.Other;

    public uint Hp    { get; init; }
    public uint HpMax { get; init; } = 1;
    public uint Mp    { get; init; }
    public uint MpMax { get; init; } = 1;

    public bool IsLocal  { get; init; }
    public bool IsTarget { get; init; }
    public IGameObject? GameObject { get; init; }
    public uint EntityId { get; init; }
    public byte ShieldPercentage { get; init; } = 0;

    public bool IsDead => Hp == 0;
    public bool IsOutOfRange { get; init; } = false;

    // Casting info
    public bool IsCasting { get; init; } = false;
    public string CastActionName { get; init; } = string.Empty;
    public float CastProgress { get; init; } = 0f;

    public float HpFraction => HpMax == 0 ? 0f : (float)Hp / HpMax;
    public float MpFraction => MpMax == 0 ? 0f : (float)Mp / MpMax;

    public static KhRosterEntry FromLocalPlayer(IPlayerCharacter p, bool isTarget = false)
    {
        bool isCasting = false;
        string castName = string.Empty;
        float castProg = 0f;

        if (p is IBattleChara bc && bc.IsCasting)
        {
            isCasting = true;
            castProg = bc.TotalCastTime > 0 ? Math.Clamp(bc.CurrentCastTime / bc.TotalCastTime, 0f, 1f) : 0f;
            castName = ResolveActionName(bc.CastActionId);
        }

        return new KhRosterEntry
        {
            Name     = p.Name.TextValue,
            JobAbbr  = p.ClassJob.ValueNullable?.Abbreviation.ExtractText() ?? "???",
            Level    = (byte)p.Level,
            Role     = MapRole(p.ClassJob.ValueNullable?.Role ?? (byte)0),
            Hp       = p.CurrentHp,
            HpMax    = p.MaxHp,
            Mp       = p.CurrentMp,
            MpMax    = p.MaxMp,
            IsLocal  = true,
            IsTarget = isTarget,
            GameObject = p,
            EntityId = p.EntityId,
            ShieldPercentage = (byte)(p is ICharacter c ? c.ShieldPercentage : 0),
            IsCasting = isCasting,
            CastActionName = castName,
            CastProgress = castProg,
            IsOutOfRange = false,
        };
    }

    public static KhRosterEntry FromPartyMember(IPartyMember m, bool isLocal)
    {
        bool isCasting = false;
        string castName = string.Empty;
        float castProg = 0f;
        bool outOfRange = m.GameObject == null;

        if (m.GameObject is IBattleChara bc && bc.IsCasting)
        {
            isCasting = true;
            castProg = bc.TotalCastTime > 0 ? Math.Clamp(bc.CurrentCastTime / bc.TotalCastTime, 0f, 1f) : 0f;
            castName = ResolveActionName(bc.CastActionId);
        }

        return new KhRosterEntry
        {
            Name     = m.Name.TextValue,
            JobAbbr  = m.ClassJob.ValueNullable?.Abbreviation.ExtractText() ?? "???",
            Level    = (byte)m.Level,
            Role     = MapRole(m.ClassJob.ValueNullable?.Role ?? (byte)0),
            Hp       = (uint)m.CurrentHP,
            HpMax    = (uint)m.MaxHP,
            Mp       = (uint)m.CurrentMP,
            MpMax    = (uint)m.MaxMP,
            IsLocal  = isLocal,
            IsTarget = false,
            GameObject = m.GameObject,
            EntityId = m.EntityId,
            ShieldPercentage = (byte)(m.GameObject is ICharacter c ? c.ShieldPercentage : 0),
            IsCasting = isCasting,
            CastActionName = castName,
            CastProgress = castProg,
            IsOutOfRange = outOfRange,
        };
    }

    private static string ResolveActionName(uint actionId)
    {
        if (actionId == 0) return "Casting";
        if (actionNameCache.TryGetValue(actionId, out var cached)) return cached;

        try
        {
            actionSheet ??= Plugin.Data.GetExcelSheet<Lumina.Excel.Sheets.Action>();
            if (actionSheet != null && actionSheet.TryGetRow(actionId, out var row))
            {
                var actionName = row.Name.ExtractText();
                if (!string.IsNullOrEmpty(actionName))
                {
                    actionNameCache[actionId] = actionName;
                    return actionName;
                }
            }
        }
        catch
        {
        }

        actionNameCache[actionId] = "Casting";
        return "Casting";
    }

    // Lumina ClassJob.Role: 1 = tank, 2 = melee dps, 3 = phys ranged, 4 = healer.
    private static KhRole MapRole(byte raw) => raw switch
    {
        1 => KhRole.Tank,
        4 => KhRole.Healer,
        2 or 3 => KhRole.Dps,
        _ => KhRole.Other,
    };
}
