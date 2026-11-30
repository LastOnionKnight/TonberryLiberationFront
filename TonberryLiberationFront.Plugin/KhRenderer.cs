using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace TonberryLiberationFront.Plugin;

public sealed class KhRenderer
{
    private const float OutlineThick = 1.5f;

    // EntityId -> Ghost HP fraction (smooth lag bar)
    private readonly Dictionary<uint, float> ghostHpMap = new();
    private DateTime lastFrameTime = DateTime.UtcNow;

    public void DrawPlayerFrame(Vector2 pos, KhRosterEntry m, float scale)
    {
        var dl = ImGui.GetWindowDrawList();
        var center = pos + new Vector2(120f, 120f) * scale;
        
        float rOuter = 88f * scale;
        float rArc   = 76f * scale;
        float rMp    = 66f * scale;
        float rPort  = 58f * scale;

        // Update Ghost HP for the player orb
        float dt = ImGui.GetIO().DeltaTime;
        if (m.EntityId != 0)
        {
            float currentHp = m.HpFraction;
            if (!ghostHpMap.TryGetValue(m.EntityId, out float ghost))
            {
                ghostHpMap[m.EntityId] = currentHp;
            }
            else if (currentHp < ghost)
            {
                ghostHpMap[m.EntityId] = Math.Max(currentHp, ghost - dt * 0.45f);
            }
            else
            {
                ghostHpMap[m.EntityId] = currentHp;
            }
        }
        float ghostHp = ghostHpMap.TryGetValue(m.EntityId, out var gVal) ? gVal : m.HpFraction;

        // 1. Decorative Ember Rings
        var emberColor = ImGui.GetColorU32(Plugin.Config.Accent);
        dl.AddCircle(center, rOuter, emberColor, 64, 1.5f);
        dl.AddCircle(center, rOuter + 3f * scale, ImGui.GetColorU32(new Vector4(Plugin.Config.Accent.X, Plugin.Config.Accent.Y, Plugin.Config.Accent.Z, 0.4f)), 64, 1.0f);

        // 2. Full Circular HP Track (Always 100% complete, fully-rendered continuous circle)
        var hpBg = ImGui.GetColorU32(new Vector4(0.04f, 0.06f, 0.09f, 0.90f));
        dl.AddCircle(center, rArc, hpBg, 64, 11f * scale);
        dl.AddCircle(center, rArc + 5.5f * scale, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 64, 1.0f);
        dl.AddCircle(center, rArc - 5.5f * scale, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 64, 1.0f);

        float startAngle = -MathF.PI / 2f; // Top (12 o'clock)
        float sweep = MathF.PI * 2f;       // Full 360-degree sweep

        // Ghost HP Arc (smooth trailing damage bar in amber/yellow)
        if (Plugin.Config.UseGhostHp && ghostHp > m.HpFraction)
        {
            var ghostCol = ImGui.GetColorU32(new Vector4(1.0f, 0.72f, 0.20f, 0.85f));
            if (ghostHp >= 0.999f)
            {
                dl.AddCircle(center, rArc, ghostCol, 64, 11f * scale);
            }
            else
            {
                dl.PathArcTo(center, rArc, startAngle, startAngle + sweep * ghostHp, 64);
                dl.PathStroke(ghostCol, ImDrawFlags.None, 11f * scale);
            }
        }

        // Live HP Fill Arc
        if (m.HpFraction > 0f)
        {
            var hpFill = ImGui.GetColorU32(SolidHpColor(m.HpFraction));
            if (m.HpFraction >= 0.999f)
            {
                // Full complete 360-degree continuous glowing circle
                dl.AddCircle(center, rArc, hpFill, 64, 11f * scale);
            }
            else
            {
                dl.PathArcTo(center, rArc, startAngle, startAngle + sweep * m.HpFraction, 64);
                dl.PathStroke(hpFill, ImDrawFlags.None, 11f * scale);
            }
        }

        // 3. Concentric MP Ring (Electric Blue)
        if (Plugin.Config.ShowMpBar)
        {
            var mpBg = ImGui.GetColorU32(new Vector4(0.02f, 0.05f, 0.12f, 0.85f));
            dl.AddCircle(center, rMp, mpBg, 64, 5f * scale);
            dl.AddCircle(center, rMp + 2.5f * scale, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.5f)), 64, 1.0f);
            dl.AddCircle(center, rMp - 2.5f * scale, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.5f)), 64, 1.0f);

            if (m.MpFraction > 0f)
            {
                var mpFill = ImGui.GetColorU32(Plugin.Config.ColorMp);
                if (m.MpFraction >= 0.999f)
                {
                    dl.AddCircle(center, rMp, mpFill, 64, 5f * scale);
                }
                else
                {
                    dl.PathArcTo(center, rMp, startAngle, startAngle + sweep * m.MpFraction, 64);
                    dl.PathStroke(mpFill, ImDrawFlags.None, 5f * scale);
                }
            }
        }

        // 4. Center Portrait
        string texKey;
        Vector4 glowBase;
        float pulseSpeed = 0f;

        if (m.HpFraction > 0.66f)
        {
            texKey = "portrait-combat";
            glowBase = Plugin.Config.Accent;
        }
        else if (m.HpFraction > 0.33f)
        {
            texKey = "portrait-combat-alt";
            glowBase = new Vector4(1f, 0.68f, 0.22f, 1f);
        }
        else if (m.HpFraction > 0.10f)
        {
            texKey = "portrait-danger";
            glowBase = new Vector4(1f, 0.35f, 0.24f, 1f);
            pulseSpeed = 1.6f;
        }
        else
        {
            texKey = "portrait-danger-alt";
            glowBase = new Vector4(1f, 0.16f, 0.12f, 1f);
            pulseSpeed = 0.8f;
        }

        float alphaMult = 1f;
        if (pulseSpeed > 0f)
        {
            float t = (float)ImGui.GetTime();
            float sin = MathF.Sin(t * MathF.PI * 2f / pulseSpeed);
            alphaMult = 0.7f + 0.3f * sin;
        }

        glowBase.W *= alphaMult;
        var glowU32 = ImGui.GetColorU32(glowBase);

        // Draw portrait orb background & circular glow
        dl.AddCircleFilled(center, rPort, ImGui.GetColorU32(new Vector4(0.02f, 0.03f, 0.06f, 1f)), 64);
        dl.AddCircle(center, rPort, glowU32, 64, 2.5f * scale);

        // Draw texture
        if (Plugin.Assets.Textures.TryGetValue(texKey, out var tex))
        {
            var wrap = tex.GetWrapOrDefault();
            if (wrap != null)
            {
                var pMin = center - new Vector2(rPort, rPort);
                var pMax = center + new Vector2(rPort, rPort);
                
                ImGui.PushClipRect(pMin, pMax, true);
                dl.AddImage(wrap.Handle, pMin, pMax);
                ImGui.PopClipRect();
            }
        }

        // 5. Text overlays (HP percentage pill)
        if (Plugin.Config.ShowHpPercent)
        {
            var hpTxt = $"{(int)(m.HpFraction * 100)}%";
            var hpSize = ImGui.CalcTextSize(hpTxt);
            var txtPos = center - new Vector2(hpSize.X / 2f, -30f * scale);
            
            // Subtle frosted pill backing for crystal clear legibility
            var pillPad = new Vector2(5f, 2f) * scale;
            dl.AddRectFilled(txtPos - pillPad, txtPos + hpSize + pillPad, ImGui.GetColorU32(new Vector4(0.02f, 0.03f, 0.06f, 0.80f)), 4f);
            dl.AddRect(txtPos - pillPad, txtPos + hpSize + pillPad, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.18f)), 4f);

            DrawTextWithOutline(dl, hpTxt, txtPos, ImGui.GetColorU32(new Vector4(1, 1, 1, 1)), ImGui.GetFontSize());
        }
    }

    public void DrawRoster(List<KhRosterEntry> roster, Action<KhRosterEntry>? onActivate = null, Action<KhRosterEntry>? onContextMenu = null)
    {
        var cfg   = Plugin.Config;
        var scale = cfg.UiScale;
        var w     = cfg.RowWidth * scale;
        var h     = cfg.RowHeight * scale;
        var gap   = cfg.RowGap * scale;

        // Calculate delta time for smooth ghost HP bar
        var now = DateTime.UtcNow;
        float dt = (float)(now - lastFrameTime).TotalSeconds;
        lastFrameTime = now;
        dt = Math.Clamp(dt, 0.001f, 0.1f);

        UpdateGhostHp(roster, dt);

        var origin = ImGui.GetCursorScreenPos() + new Vector2(4f, 4f);
        for (int i = 0; i < roster.Count; i++)
        {
            var rowPos = origin + new Vector2(0, i * (h + gap));
            var rowSize = new Vector2(w, h);

            DrawRow(rowPos, rowSize, roster[i], scale);

            if (!Plugin.Config.EditMode && roster[i].EntityId != 0)
            {
                ImGui.SetCursorScreenPos(rowPos);
                ImGui.InvisibleButton($"##khrow{i}", rowSize, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
                
                if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
                    onActivate?.Invoke(roster[i]);
                
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.RectOnly))
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                    
                if (onContextMenu != null)
                {
                    if (ImGui.BeginPopupContextItem($"##khparty_context_{roster[i].EntityId}"))
                    {
                        onContextMenu.Invoke(roster[i]);
                        ImGui.EndPopup();
                    }
                }
            }
        }

        if (!Plugin.Config.EditMode)
        {
            ImGui.Dummy(new Vector2(w, roster.Count * (h + gap)));
        }
    }

    private void UpdateGhostHp(List<KhRosterEntry> roster, float dt)
    {
        foreach (var m in roster)
        {
            if (m.EntityId == 0) continue;

            float currentHp = m.HpFraction;
            if (!ghostHpMap.TryGetValue(m.EntityId, out float ghost))
            {
                ghostHpMap[m.EntityId] = currentHp;
                continue;
            }

            if (currentHp < ghost)
            {
                // Smooth decay
                ghostHpMap[m.EntityId] = Math.Max(currentHp, ghost - dt * 0.45f);
            }
            else
            {
                // Snap upward when healed
                ghostHpMap[m.EntityId] = currentHp;
            }
        }
    }

    private void DrawRow(Vector2 pos, Vector2 size, KhRosterEntry m, float scale)
    {
        var dl  = ImGui.GetWindowDrawList();
        var cfg = Plugin.Config;

        bool isTarget = cfg.HighlightTarget && m.EntityId != 0 && m.EntityId == Plugin.Targets.Target?.EntityId;

        // ── 1. Frosted Glass Backing Card ─────────────────────────────────
        if (cfg.ShowFrostedCards)
        {
            var cardEnd = pos + size;
            var cardBg = cfg.ColorBg;
            var cardBorder = isTarget ? cfg.Accent : cfg.ColorBorder;

            if (m.IsOutOfRange && cfg.FadeOutOfRange)
            {
                cardBg.W *= 0.45f;
                cardBorder.W *= 0.45f;
            }

            // Rounded background
            dl.AddRectFilled(pos, cardEnd, ImGui.GetColorU32(cardBg), 8f * scale);
            dl.AddRect(pos, cardEnd, ImGui.GetColorU32(cardBorder), 8f * scale, ImDrawFlags.RoundCornersAll, isTarget ? 2f : 1f);

            // Specular top highlight line
            dl.AddLine(
                new Vector2(pos.X + 8f * scale, pos.Y + 1f),
                new Vector2(cardEnd.X - 8f * scale, pos.Y + 1f),
                ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.08f)),
                1f);
        }

        // ── 2. Portrait Geometry ──────────────────────────────────────────
        float padY = 5f * scale;
        float portraitR = (size.Y - (padY * 2f)) * 0.5f;
        var portraitC = new Vector2(pos.X + portraitR + 8f * scale, pos.Y + size.Y * 0.5f);

        DrawPortrait(dl, portraitC, portraitR, m, isTarget, scale);

        // ── 3. Bars & Labels Geometry ─────────────────────────────────────
        float contentStartX = portraitC.X + portraitR + 8f * scale;
        float contentWidth = (pos.X + size.X) - contentStartX - 10f * scale;
        if (contentWidth < 60f) contentWidth = 60f;

        // Line 1: Member Name + Level / Status
        float nameY = pos.Y + 6f * scale;
        DrawNameRow(dl, contentStartX, nameY, contentWidth, m, scale);

        // Line 2: HP Bar (+ Ghost bar + Shield overlay)
        float hpBarY = pos.Y + 23f * scale;
        float hpBarH = 10f * scale;
        var hpRect = new Vector4(contentStartX, hpBarY, contentWidth, hpBarH);
        DrawHpBar(dl, hpRect, m, scale);

        // Line 3: Cast Bar OR Companion Timer Bar OR MP Bar
        float subBarY = hpBarY + hpBarH + 3f * scale;
        float subBarH = 5f * scale;
        if (m.IsCasting && cfg.ShowCastBar)
        {
            var castRect = new Vector4(contentStartX, subBarY, contentWidth, subBarH);
            DrawCastBar(dl, castRect, m, scale);
        }
        else if (m.IsCompanion && m.CompanionTimeLeft > 0 && cfg.ShowCompanionTimer)
        {
            var timerRect = new Vector4(contentStartX, subBarY, contentWidth, subBarH);
            DrawCompanionTimerBar(dl, timerRect, m, scale);
        }
        else if (cfg.ShowMpBar)
        {
            var mpRect = new Vector4(contentStartX, subBarY, contentWidth, subBarH);
            DrawMpBar(dl, mpRect, m);
        }
    }

    private void DrawPortrait(ImDrawListPtr dl, Vector2 c, float r, KhRosterEntry m, bool isTarget, float scale)
    {
        var cfg = Plugin.Config;

        // Dark circle background
        dl.AddCircleFilled(c, r, ImGui.GetColorU32(new Vector4(0.04f, 0.06f, 0.09f, 1.0f)), 32);

        // Role Ring Border
        var ringCol = m.IsDead ? new Vector4(0.9f, 0.2f, 0.2f, 1f) : (m.IsLocal ? cfg.Accent : RoleColor(m.Role));
        dl.AddCircle(c, r, ImGui.GetColorU32(ringCol), 32, isTarget ? 3f * scale : 2f * scale);

        if (isTarget)
        {
            // Glowing pulsing halo on targeted party member
            dl.AddCircle(c, r + 3f * scale, ImGui.GetColorU32(new Vector4(cfg.Accent.X, cfg.Accent.Y, cfg.Accent.Z, 0.5f)), 32, 1.5f);
        }

        // Job Abbreviation / KO Text
        if (m.IsDead)
        {
            var koTxt = "KO";
            var koSize = ImGui.CalcTextSize(koTxt);
            dl.AddText(c - koSize * 0.5f, ImGui.GetColorU32(new Vector4(1f, 0.3f, 0.3f, 1f)), koTxt);
        }
        else
        {
            var label = m.JobAbbr.Length > 3 ? m.JobAbbr[..3] : m.JobAbbr;
            var txtSize = ImGui.CalcTextSize(label) * 0.82f;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.82f, c - txtSize * 0.5f, ImGui.GetColorU32(new Vector4(1, 1, 1, 0.95f)), label);
        }
    }

    private void DrawNameRow(ImDrawListPtr dl, float startX, float y, float width, KhRosterEntry m, float scale)
    {
        var cfg = Plugin.Config;
        var nameCol = m.IsDead 
            ? new Vector4(0.7f, 0.7f, 0.7f, 0.7f) 
            : (m.IsOutOfRange && cfg.FadeOutOfRange ? new Vector4(0.8f, 0.8f, 0.8f, 0.6f) : new Vector4(0.95f, 0.97f, 1.0f, 1.0f));

        // Name text
        dl.AddText(new Vector2(startX, y), ImGui.GetColorU32(nameCol), m.Name);

        float rightX = startX + width;
        var font = ImGui.GetFont();
        float fontSize = ImGui.GetFontSize() * 0.75f;

        // Level pill on the right
        if (cfg.ShowLevel && !m.IsDead)
        {
            string lvlTxt = $"Lv{m.Level}";
            var lvlSize = ImGui.CalcTextSize(lvlTxt) * 0.75f;
            float lvlX = rightX - lvlSize.X - 2f;
            dl.AddText(font, fontSize, new Vector2(lvlX, y + 1f), ImGui.GetColorU32(new Vector4(0.6f, 0.7f, 0.85f, 0.8f)), lvlTxt);
            rightX = lvlX - 6f * scale;
        }

        // Companion Summon Timer Pill (e.g. "29m" or "28:45" in Warm Chocobo Gold)
        if (m.IsCompanion && m.CompanionTimeLeft > 0 && cfg.ShowCompanionTimer)
        {
            string timerTxt = m.FormattedCompanionTime;
            if (!string.IsNullOrEmpty(timerTxt))
            {
                var timerSize = ImGui.CalcTextSize(timerTxt) * 0.75f;
                float timerX = rightX - timerSize.X - 2f;
                var timerCol = ImGui.GetColorU32(cfg.ColorCompanionTimer);
                dl.AddText(font, fontSize, new Vector2(timerX, y + 1f), timerCol, timerTxt);
            }
        }
    }

    private void DrawHpBar(ImDrawListPtr dl, Vector4 rect, KhRosterEntry m, float scale)
    {
        var cfg = Plugin.Config;
        var bg = ImGui.GetColorU32(new Vector4(0.04f, 0.06f, 0.10f, 0.90f));
        var border = ImGui.GetColorU32(new Vector4(0.18f, 0.28f, 0.40f, 0.50f));

        var min = new Vector2(rect.X, rect.Y);
        var max = new Vector2(rect.X + rect.Z, rect.Y + rect.W);

        // Background track
        dl.AddRectFilled(min, max, bg, 3f * scale);
        dl.AddRect(min, max, border, 3f * scale);

        float frac = Math.Clamp(m.HpFraction, 0f, 1f);

        // 1. Ghost Lag Bar (Damage animation)
        if (cfg.UseGhostHp && ghostHpMap.TryGetValue(m.EntityId, out float ghost) && ghost > frac)
        {
            float ghostW = rect.Z * Math.Clamp(ghost, 0f, 1f);
            var ghostMax = new Vector2(rect.X + ghostW, rect.Y + rect.W);
            var ghostCol = ImGui.GetColorU32(new Vector4(0.95f, 0.85f, 0.40f, 0.75f));
            dl.AddRectFilled(min, ghostMax, ghostCol, 3f * scale);
        }

        // 2. Active HP Bar Fill
        if (frac > 0f)
        {
            float fillW = rect.Z * frac;
            var fillMax = new Vector2(rect.X + fillW, rect.Y + rect.W);
            var fillCol = ImGui.GetColorU32(SolidHpColor(frac));
            dl.AddRectFilled(min, fillMax, fillCol, 3f * scale);
        }

        // 3. Shield Energy Overlay (Golden overlay on top of health)
        if (m.ShieldPercentage > 0 && !m.IsDead)
        {
            float shieldRatio = Math.Min(1f, m.ShieldPercentage / 100f);
            float shieldW = rect.Z * shieldRatio;
            var shieldMin = new Vector2(rect.X + (rect.Z * frac) - 2f, rect.Y);
            var shieldMax = new Vector2(Math.Min(rect.X + rect.Z, shieldMin.X + shieldW), rect.Y + rect.W);
            var shieldCol = ImGui.GetColorU32(new Vector4(0.95f, 0.82f, 0.25f, 0.65f));
            dl.AddRectFilled(shieldMin, shieldMax, shieldCol, 3f * scale);
            dl.AddRect(shieldMin, shieldMax, ImGui.GetColorU32(new Vector4(1f, 0.9f, 0.4f, 0.9f)), 3f * scale);
        }

        // HP Percentage readout
        if (cfg.ShowHpPercent)
        {
            string hpTxt = m.IsDead ? "DEAD" : $"{(int)(frac * 100)}%";
            var txtSize = ImGui.CalcTextSize(hpTxt) * 0.70f;
            var txtPos = new Vector2(max.X - txtSize.X - 4f, min.Y + (rect.W - txtSize.Y) * 0.5f);
            DrawTextWithOutline(dl, hpTxt, txtPos, ImGui.GetColorU32(new Vector4(1, 1, 1, 0.9f)), ImGui.GetFontSize() * 0.70f);
        }
    }

    private void DrawCastBar(ImDrawListPtr dl, Vector4 rect, KhRosterEntry m, float scale)
    {
        var min = new Vector2(rect.X, rect.Y);
        var max = new Vector2(rect.X + rect.Z, rect.Y + rect.W);

        // Background
        dl.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(0.05f, 0.05f, 0.08f, 0.85f)), 2f * scale);

        // Fill
        float prog = Math.Clamp(m.CastProgress, 0f, 1f);
        if (prog > 0f)
        {
            var fillMax = new Vector2(min.X + (rect.Z * prog), max.Y);
            var castCol = ImGui.GetColorU32(new Vector4(0.98f, 0.65f, 0.22f, 0.95f));
            dl.AddRectFilled(min, fillMax, castCol, 2f * scale);
        }

        // Spell Name text
        if (!string.IsNullOrEmpty(m.CastActionName))
        {
            var font = ImGui.GetFont();
            float fs = ImGui.GetFontSize() * 0.62f;
            dl.AddText(font, fs, new Vector2(min.X + 2f, min.Y - 1f), ImGui.GetColorU32(new Vector4(1, 1, 1, 0.85f)), m.CastActionName);
        }
    }

    private void DrawMpBar(ImDrawListPtr dl, Vector4 rect, KhRosterEntry m)
    {
        var cfg = Plugin.Config;
        var min = new Vector2(rect.X, rect.Y);
        var max = new Vector2(rect.X + rect.Z, rect.Y + rect.W);

        // Background
        dl.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(0.04f, 0.06f, 0.10f, 0.80f)), 2f);

        // Fill
        float frac = Math.Clamp(m.MpFraction, 0f, 1f);
        if (frac > 0f)
        {
            var fillMax = new Vector2(min.X + (rect.Z * frac), max.Y);
            var mpCol = cfg.ColorMp;
            dl.AddRectFilled(min, fillMax, ImGui.GetColorU32(mpCol), 2f);
        }
    }

    private void DrawCompanionTimerBar(ImDrawListPtr dl, Vector4 rect, KhRosterEntry m, float scale)
    {
        var cfg = Plugin.Config;
        var min = new Vector2(rect.X, rect.Y);
        var max = new Vector2(rect.X + rect.Z, rect.Y + rect.W);

        // Background track (dark amber)
        dl.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(0.12f, 0.08f, 0.02f, 0.85f)), 2f * scale);
        dl.AddRect(min, max, ImGui.GetColorU32(new Vector4(0.35f, 0.25f, 0.08f, 0.50f)), 2f * scale);

        // Fill - remaining timer fraction (out of 1800s / 30m, or 3600s / 60m if fed twice)
        float maxTime = m.CompanionTimeLeft > 1800f ? 3600f : 1800f;
        float frac = Math.Clamp(m.CompanionTimeLeft / maxTime, 0f, 1f);
        if (frac > 0f)
        {
            var fillMax = new Vector2(min.X + (rect.Z * frac), max.Y);
            dl.AddRectFilled(min, fillMax, ImGui.GetColorU32(cfg.ColorCompanionTimer), 2f * scale);
        }
    }

    private void DrawTextWithOutline(ImDrawListPtr dl, string text, Vector2 pos, uint color, float fontSize)
    {
        var outlineCol = ImGui.GetColorU32(new Vector4(0, 0, 0, 0.85f));
        var font = ImGui.GetFont();
        dl.AddText(font, fontSize, pos + new Vector2(-1, 0), outlineCol, text);
        dl.AddText(font, fontSize, pos + new Vector2(1, 0), outlineCol, text);
        dl.AddText(font, fontSize, pos + new Vector2(0, -1), outlineCol, text);
        dl.AddText(font, fontSize, pos + new Vector2(0, 1), outlineCol, text);
        dl.AddText(font, fontSize, pos, color, text);
    }

    private Vector4 RoleColor(KhRole role)
    {
        var cfg = Plugin.Config;
        return role switch
        {
            KhRole.Tank   => cfg.ColorRoleTank,
            KhRole.Healer => cfg.ColorRoleHealer,
            KhRole.Dps    => cfg.ColorRoleDps,
            _             => cfg.Accent,
        };
    }

    private Vector4 SolidHpColor(float frac)
    {
        var cfg = Plugin.Config;
        if (frac > cfg.HpYellowAt)      return cfg.ColorHpGreen;
        else if (frac > cfg.HpRedAt)    return cfg.ColorHpYellow;
        else                            return cfg.ColorHpRed;
    }
}
