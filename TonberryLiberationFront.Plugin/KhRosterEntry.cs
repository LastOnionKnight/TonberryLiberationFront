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

    // Companion info
    public bool IsCompanion { get; init; } = false;
    public float CompanionTimeLeft { get; init; } = 0f;

    public string FormattedCompanionTime
    {
        get
        {
            if (CompanionTimeLeft <= 0) return string.Empty;
            int totalSec = (int)CompanionTimeLeft;
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            if (mins >= 60)
            {
                int hours = mins / 60;
                int remMins = mins % 60;
                return $"{hours}h{remMins}m";
            }
            if (mins >= 10)
                return $"{mins}m";
            return $"{mins}:{secs:D2}";
        }
    }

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

    public static unsafe KhRosterEntry? FromCompanion()
    {
        try
        {
            var uiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
            if (uiState == null) return null;

            var comp = uiState->Buddy.CompanionInfo.Companion;
            if (comp == null || uiState->Buddy.CompanionInfo.TimeLeft <= 0 || comp->EntityId == 0 || comp->MaxHealth == 0)
                return null;

            string name = uiState->Buddy.CompanionInfo.NameString;
            if (string.IsNullOrWhiteSpace(name)) name = "Chocobo";

            byte rank = uiState->Buddy.CompanionInfo.Rank;
            var levels = uiState->Buddy.CompanionInfo.Levels;
            KhRole role = KhRole.Other;
            string jobAbbr = "CHO";
            if (levels[0] > levels[1] && levels[0] > levels[2]) { role = KhRole.Tank; }
            else if (levels[2] > levels[0] && levels[2] > levels[1]) { role = KhRole.Healer; }
            else if (levels[1] > 0) { role = KhRole.Dps; }

            var gameObj = Plugin.Objects.SearchByEntityId(comp->EntityId);
            bool isCasting = false;
            string castName = string.Empty;
            float castProg = 0f;
            byte shield = 0;

            if (gameObj is IBattleChara bc && bc.IsCasting)
            {
                isCasting = true;
                castProg = bc.TotalCastTime > 0 ? Math.Clamp(bc.CurrentCastTime / bc.TotalCastTime, 0f, 1f) : 0f;
                castName = ResolveActionName(bc.CastActionId);
            }
            if (gameObj is ICharacter c)
            {
                shield = (byte)c.ShieldPercentage;
            }

            float timeLeft = uiState->Buddy.CompanionInfo.TimeLeft;

            return new KhRosterEntry
            {
                Name = name,
                JobAbbr = jobAbbr,
                Level = rank > 0 ? rank : (byte)10,
                Role = role,
                Hp = comp->CurrentHealth,
                HpMax = comp->MaxHealth,
                Mp = 10000,
                MpMax = 10000,
                IsLocal = false,
                IsTarget = false,
                IsCompanion = true,
                CompanionTimeLeft = timeLeft,
                GameObject = gameObj,
                EntityId = comp->EntityId,
                ShieldPercentage = shield,
                IsCasting = isCasting,
                CastActionName = castName,
                CastProgress = castProg,
                IsOutOfRange = gameObj == null,
            };
        }
        catch
        {
            return null;
        }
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
