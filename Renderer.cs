using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace MantouRevenge;

/// <summary>全部 GDI+ 矢量绘制:背景、实体、HUD 与各界面。</summary>
internal static class Renderer
{
    private static readonly Random Rng = new();

    public static readonly Font FTitle = NewFont(78, FontStyle.Bold);
    public static readonly Font FBig = NewFont(42, FontStyle.Bold);
    public static readonly Font FMid = NewFont(21, FontStyle.Bold);
    public static readonly Font FSmall = NewFont(15, FontStyle.Regular);
    public static readonly Font FTiny = NewFont(11, FontStyle.Regular);
    public static readonly Font FKey = NewFont(16, FontStyle.Bold);

    private static Font NewFont(float size, FontStyle style)
    {
        try { return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Pixel); }
        catch { return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Pixel); }
    }

    // ================= 总入口 =================

    public static void Draw(GameForm f, Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.Clear(Color.FromArgb(20, 18, 24));

        switch (f.State)
        {
            case GameState.MainMenu:
                DrawBackground(g, null);
                DrawMainMenu(f, g);
                if (f.Page == PausePage.Keybind)
                {
                    // 主菜单键位绑定:菜单暗化 + 面板
                    using (var overlay = new SolidBrush(Color.FromArgb(170, 8, 6, 10)))
                        g.FillRectangle(overlay, 0, 0, GameConst.ScreenW, GameConst.ScreenH);
                    var panel = new RectangleF(300, 130, 680, 470);
                    using (var path = UI.RoundedRect(panel, 24))
                    {
                        using var fill = new SolidBrush(Color.FromArgb(235, 44, 38, 44));
                        g.FillPath(fill, path);
                        using var pen = new Pen(Palette.Gold, 3);
                        g.DrawPath(pen, path);
                    }
                    DrawKeybindPage(f, g);
                }
                break;
            case GameState.Playing:
            case GameState.Paused:
            case GameState.Win:
            case GameState.Lose:
                if (f.World == null) break;
                DrawWorld(f, g);
                if (f.State == GameState.Paused) DrawPause(f, g);
                else if (f.State == GameState.Win) DrawEnd(f, g, true);
                else if (f.State == GameState.Lose) DrawEnd(f, g, false);
                break;
        }
    }

    // ================= 背景 =================

    private static void DrawBackground(Graphics g, Color? theme)
    {
        var sky = new Rectangle(0, 0, GameConst.ScreenW, (int)GameConst.GroundY);
        using (var brush = new LinearGradientBrush(sky, Color.FromArgb(120, 190, 240), Color.FromArgb(235, 248, 255), 90f))
            g.FillRectangle(brush, sky);

        if (theme.HasValue)
            using (var tint = new SolidBrush(Color.FromArgb(16, theme.Value)))
                g.FillRectangle(tint, sky);

        // 太阳
        using (var sun = new SolidBrush(Color.FromArgb(255, 236, 160)))
            g.FillEllipse(sun, 1080, 70, 90, 90);
        using (var sunGlow = new Pen(Color.FromArgb(90, 255, 236, 160), 14))
            g.DrawEllipse(sunGlow, 1066, 56, 118, 118);

        DrawCloud(g, 140, 120, 1.0f);
        DrawCloud(g, 560, 70, 0.7f);
        DrawCloud(g, 880, 170, 0.55f);

        // 地面
        var ground = new Rectangle(0, (int)GameConst.GroundY, GameConst.ScreenW, GameConst.ScreenH - (int)GameConst.GroundY);
        using (var brush = new LinearGradientBrush(ground, Color.FromArgb(204, 172, 128), Color.FromArgb(160, 128, 88), 90f))
            g.FillRectangle(brush, ground);
        using (var grass = new SolidBrush(Color.FromArgb(112, 168, 74)))
            g.FillRectangle(grass, 0, GameConst.GroundY - 4, GameConst.ScreenW, 10);

        // 地面纹理
        using (var pen = new Pen(Color.FromArgb(45, 130, 100, 66), 3))
        {
            g.DrawLine(pen, 60, 596, 210, 604);
            g.DrawLine(pen, 480, 650, 700, 642);
            g.DrawLine(pen, 900, 588, 1120, 596);
        }
        using (var dirt = new SolidBrush(Color.FromArgb(40, 140, 104, 70)))
        {
            g.FillEllipse(dirt, 320, 620, 90, 16);
            g.FillEllipse(dirt, 760, 668, 120, 18);
            g.FillEllipse(dirt, 1040, 614, 70, 14);
        }
    }

    private static void DrawCloud(Graphics g, float x, float y, float s)
    {
        using var brush = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
        g.FillEllipse(brush, x, y, 130 * s, 44 * s);
        g.FillEllipse(brush, x + 30 * s, y - 22 * s, 90 * s, 40 * s);
        g.FillEllipse(brush, x + 70 * s, y - 6 * s, 80 * s, 32 * s);
    }

    // ================= 战斗世界 =================

    private static void DrawWorld(GameForm f, Graphics g)
    {
        var w = f.World!;
        DrawBackground(g, w.Difficulty.Theme);

        var state = g.Save();
        if (w.Shake > 0.3f)
            g.TranslateTransform((float)(Rng.NextDouble() * 2 - 1) * w.Shake,
                                 (float)(Rng.NextDouble() * 2 - 1) * w.Shake);

        foreach (var p in w.Puddles) DrawPuddle(g, w, p);
        foreach (var fl in w.Falling) DrawFalling(g, w, fl);
        foreach (var m in w.Minions) DrawMinion(g, w, m);
        foreach (var h in w.Pickups) DrawPickup(g, w, h);
        if (!w.Boss.Dead) DrawBoss(g, w);
        DrawPlayer(g, w);
        foreach (var bl in w.Blobs) DrawMoldBlob(g, bl);
        foreach (var s in w.Sprays) DrawSprayWave(g, w, s);
        foreach (var p in w.Particles) DrawParticle(g, p);
        foreach (var t in w.Texts) DrawFloatText(g, t);
        if (w.Bubble != null) DrawBubble(g, w.Bubble);

        g.Restore(state);
        DrawHud(g, w);
    }

    // ================= Boss:馒头之神Boss =================

    private static void DrawBoss(Graphics g, GameWorld w)
    {
        var b = w.Boss;
        float lift = b.Bounce;
        float cx = b.X, baseY = b.Y - lift;
        float hw = 110, hh = 150;

        // 前摇指示
        switch (b.Action)
        {
            case BossAction.TelegraphSummon:
                float phase = (float)(w.Time * 3) % 1f;
                for (int i = 0; i < 3; i++)
                {
                    float r = 60 + ((phase + i / 3f) % 1f) * 90;
                    using var ring = new Pen(Color.FromArgb((int)(160 * (1 - ((phase + i / 3f) % 1f))), Palette.Mold), 5);
                    g.DrawEllipse(ring, cx - hw - r, baseY - hh - 20 - r, (hw + r) * 2, hh + r + 20);
                }
                DrawFloatAbove(g, "!", cx, baseY - hh - 62, Color.FromArgb(150, 230, 120), FBig);
                break;
            case BossAction.TelegraphMold:
                for (int i = 0; i < 3; i++)
                {
                    float t = (w.Time * 1.6f + i * 0.33f) % 1f;
                    float yy = baseY - hh - 20 - t * 90;
                    using var sp = new SolidBrush(Color.FromArgb((int)(220 * (1 - t)), Palette.Mold));
                    g.FillEllipse(sp, cx - 70 + i * 70, yy, 16, 16);
                }
                break;
            case BossAction.TelegraphFall:
                float bob = (float)Math.Sin(w.Time * 10) * 6;
                DrawFloatAbove(g, "!!", cx, baseY - hh - 66 + bob, Color.FromArgb(255, 110, 90), FBig);
                break;
        }

        var bun = new GraphicsPath();
        // 馒头主体:上穹顶 + 大底盘
        bun.AddEllipse(cx - hw, baseY - hh - 30, hw * 2, 150);
        bun.AddEllipse(cx - hw * 0.8f, baseY - hh - 78, hw * 1.6f, 130);

        Color topC = b.Stun > 0 ? Color.FromArgb(255, 226, 200) : Palette.MantouTop;
        using (var brush = new LinearGradientBrush(
                   new RectangleF(cx - hw, baseY - hh - 78, hw * 2, 150), topC, Palette.MantouBottom, 90f))
            g.FillPath(brush, bun);
        using (var rim = new Pen(Palette.MantouRim, 4))
            g.DrawPath(rim, bun);

        // 顶上的褶子
        using (var crease = new Pen(Color.FromArgb(150, Palette.Crack), 3))
        {
            g.DrawArc(crease, cx - 34, baseY - hh - 96, 68, 60, 200, 140);
            g.DrawArc(crease, cx - 18, baseY - hh - 106, 36, 40, 210, 120);
        }

        // 裂纹(血量越低越碎)
        float hpRatio = (float)b.Hp / b.MaxHp;
        using (var crack = new Pen(Palette.Crack, 3))
        {
            if (hpRatio < 0.66f)
            {
                g.DrawLine(crack, cx - 62, baseY - hh + 40, cx - 34, baseY - hh + 66);
                g.DrawLine(crack, cx - 34, baseY - hh + 66, cx - 52, baseY - hh + 96);
            }
            if (hpRatio < 0.33f)
            {
                g.DrawLine(crack, cx + 44, baseY - hh + 30, cx + 70, baseY - hh + 58);
                g.DrawLine(crack, cx + 70, baseY - hh + 58, cx + 52, baseY - hh + 88);
                g.DrawLine(crack, cx + 70, baseY - hh + 58, cx + 90, baseY - hh + 76);
            }
        }

        DrawBossFace(g, w, cx, baseY - hh + 6);

        // 受击白闪
        if (b.HitFlash > 0)
            using (var flash = new SolidBrush(Color.FromArgb(140, 255, 255, 255)))
                g.FillPath(flash, bun);

        // 眩晕星星
        if (b.Stun > 0)
        {
            float a = w.Time * 5;
            for (int i = 0; i < 3; i++)
            {
                float ang = a + i * 2.09f;
                float sx = cx + (float)Math.Cos(ang) * 55;
                float sy = baseY - hh - 118 + (float)Math.Sin(ang) * 16;
                DrawStar(g, sx, sy, 9, Color.FromArgb(255, 230, 90));
            }
        }

        DrawHealthBar(g, cx - 130, baseY - hh - 70, 260, 16, b.Hp, b.MaxHp,
            Color.FromArgb(232, 90, 76), Color.FromArgb(40, 30, 28), "馒头之神Boss", FTiny);
    }

    private static void DrawBossFace(Graphics g, GameWorld w, float cx, float eyeY)
    {
        var b = w.Boss;
        float eyeDX = 34;
        using var white = new SolidBrush(Color.White);
        g.FillEllipse(white, cx - eyeDX - 12, eyeY - 12, 26, 26);
        g.FillEllipse(white, cx + eyeDX - 14, eyeY - 12, 26, 26);

        using var pupil = new SolidBrush(Color.FromArgb(60, 42, 30));
        if (b.Stun > 0)
        {
            // 晕圈眼
            using var pen = new Pen(Color.FromArgb(60, 42, 30), 3);
            g.DrawLine(pen, cx - eyeDX - 11, eyeY - 9, cx - eyeDX - 3, eyeY - 1);
            g.DrawLine(pen, cx - eyeDX - 3, eyeY - 9, cx - eyeDX - 11, eyeY - 1);
            g.DrawLine(pen, cx + eyeDX - 13, eyeY - 9, cx + eyeDX - 5, eyeY - 1);
            g.DrawLine(pen, cx + eyeDX - 5, eyeY - 9, cx + eyeDX - 13, eyeY - 1);
        }
        else
        {
            float look = b.Action == BossAction.TelegraphFall ? -4 : 0;
            g.FillEllipse(pupil, cx - eyeDX - 8, eyeY - 8 + look, 11, 11);
            g.FillEllipse(pupil, cx + eyeDX - 10, eyeY - 8 + look, 11, 11);
            // 怒气眉
            using var brow = new Pen(Color.FromArgb(96, 62, 34), 4);
            g.DrawLine(brow, cx - eyeDX - 14, eyeY - 20, cx - eyeDX + 8, eyeY - 16);
            g.DrawLine(brow, cx + eyeDX - 8, eyeY - 16, cx + eyeDX + 14, eyeY - 20);
        }

        // 大嘴(龇牙)
        using var mouth = new SolidBrush(Color.FromArgb(120, 58, 34));
        g.FillEllipse(mouth, cx - 26, eyeY + 22, 52, 20);
        using var tooth = new SolidBrush(Color.White);
        g.FillRectangle(tooth, cx - 18, eyeY + 22, 9, 9);
        g.FillRectangle(tooth, cx + 9, eyeY + 22, 9, 9);
    }

    private static void DrawFloatAbove(Graphics g, string text, float cx, float y, Color c, Font f)
    {
        using var brush = new SolidBrush(c);
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(text, f, brush, new RectangleF(cx - 80, y, 160, 44), sf);
    }

    private static void DrawStar(Graphics g, float cx, float cy, float r, Color c)
    {
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = -MathF.PI / 2 + i * MathF.PI / 5;
            float rr = i % 2 == 0 ? r : r * 0.45f;
            pts[i] = new PointF(cx + MathF.Cos(ang) * rr, cy + MathF.Sin(ang) * rr);
        }
        using var brush = new SolidBrush(c);
        g.FillPolygon(brush, pts);
    }

    // ================= 小兵/霉菌/毒区/天降 =================

    private static void DrawMinion(Graphics g, GameWorld w, Minion m)
    {
        float pop = Math.Min(1, m.SpawnT / 0.3f);
        float hop = (float)Math.Abs(Math.Sin(m.HopT * 8)) * 10;
        float ww = 30 * pop, hh = 44 * pop;
        float baseY = m.Y - hop;

        using (var brush = new SolidBrush(Palette.MantouBottom))
            g.FillEllipse(brush, m.X - ww, baseY - hh, ww * 2, hh * 1.4f);
        using (var brush = new SolidBrush(Palette.MantouTop))
            g.FillEllipse(brush, m.X - ww * 0.72f, baseY - hh * 1.35f, ww * 1.44f, hh);
        using (var rim = new Pen(Palette.MantouRim, 2))
            g.DrawEllipse(rim, m.X - ww, baseY - hh, ww * 2, hh * 1.4f);

        // 小脸
        using var eye = new SolidBrush(Color.FromArgb(60, 42, 30));
        g.FillEllipse(eye, m.X - 10, baseY - hh * 0.95f, 6, 7);
        g.FillEllipse(eye, m.X + 4, baseY - hh * 0.95f, 6, 7);
        using (var mouth = new Pen(Color.FromArgb(60, 42, 30), 2))
            g.DrawArc(mouth, m.X - 8, baseY - hh * 0.82f, 16, 10, 0, 180);

        if (m.HitFlash > 0)
            using (var flash = new SolidBrush(Color.FromArgb(140, 255, 255, 255)))
                g.FillEllipse(flash, m.X - ww, baseY - hh, ww * 2, hh * 1.4f);

        // 名称与血条
        DrawFloatAbove(g, "脆脆馒头小兵", m.X, baseY - 92, Color.FromArgb(235, 220, 190), FTiny);
        DrawHealthBar(g, m.X - 20, baseY - 66, 40, 5, m.Hp, m.MaxHp,
            Color.FromArgb(232, 90, 76), Color.FromArgb(40, 30, 28), null, null);
    }

    private static void DrawPickup(Graphics g, GameWorld w, HealPickup h)
    {
        if (h.Life < 2f && (int)(h.Life * 6) % 2 == 0) return; // 消失前闪烁
        float bob = (float)Math.Sin(w.Time * 4) * 4;
        float cx = h.X, gy = h.Y + bob;

        // 地面光环
        using (var glow = new SolidBrush(Color.FromArgb(70, 140, 240, 160)))
            g.FillEllipse(glow, cx - 20, gy - 10, 40, 12);

        // 细菌(胶囊状菌体 + 菌毛)
        using (var dark = new Pen(Color.FromArgb(52, 130, 82), 2))
            g.DrawEllipse(dark, cx - 15, gy - 32, 30, 22);
        using (var body = new SolidBrush(Color.FromArgb(110, 200, 130)))
            g.FillEllipse(body, cx - 13, gy - 30, 26, 18);
        using (var spot = new SolidBrush(Color.FromArgb(46, 96, 60)))
        {
            g.FillEllipse(spot, cx - 4, gy - 26, 4, 4);
            g.FillEllipse(spot, cx + 5, gy - 21, 3, 3);
        }
        using (var cilia = new Pen(Color.FromArgb(60, 140, 90), 2))
        {
            g.DrawLine(cilia, cx - 13, gy - 27, cx - 20, gy - 30);
            g.DrawLine(cilia, cx - 14, gy - 21, cx - 21, gy - 22);
            g.DrawLine(cilia, cx - 13, gy - 15, cx - 20, gy - 14);
            g.DrawLine(cilia, cx + 13, gy - 27, cx + 20, gy - 30);
            g.DrawLine(cilia, cx + 14, gy - 21, cx + 21, gy - 22);
            g.DrawLine(cilia, cx + 13, gy - 15, cx + 20, gy - 14);
        }

        DrawFloatAbove(g, "细菌", cx, gy - 52, Color.FromArgb(255, 220, 170), FTiny);
    }

    private static void DrawMoldBlob(Graphics g, MoldBlob bl)
    {
        using var dark = new SolidBrush(Palette.MoldDark);
        g.FillEllipse(dark, bl.X - 13, bl.Y - 11, 26, 24);
        using var brush = new SolidBrush(Palette.Mold);
        g.FillEllipse(brush, bl.X - 11, bl.Y - 13, 22, 22);
        using var spot = new SolidBrush(Color.FromArgb(120, 210, 240, 130));
        g.FillEllipse(spot, bl.X - 3, bl.Y - 6, 7, 7);
        g.FillEllipse(spot, bl.X + 3, bl.Y + 3, 4, 4);
    }

    private static void DrawPuddle(Graphics g, GameWorld w, Puddle p)
    {
        float fade = Math.Min(1, p.Life / 1.5f);
        using var brush = new SolidBrush(Color.FromArgb((int)(150 * fade), Palette.Mold));
        g.FillEllipse(brush, p.X - 72, GameConst.GroundY - 8, 144, 22);
        using var dark = new SolidBrush(Color.FromArgb((int)(170 * fade), Palette.MoldDark));
        g.FillEllipse(dark, p.X - 56, GameConst.GroundY - 5, 112, 14);

        for (int i = 0; i < 2; i++)
        {
            float t = (w.Time * 0.7f + i * 0.5f) % 1f;
            float bx = p.X - 40 + i * 80;
            float by = GameConst.GroundY - 6 - t * 26;
            using var bub = new SolidBrush(Color.FromArgb((int)(130 * fade), 190, 240, 160));
            g.FillEllipse(bub, bx, by, 6, 6);
        }
    }

    private static void DrawFalling(Graphics g, GameWorld w, FallingMantou f)
    {
        if (!f.Landed)
        {
            // 预警红圈
            float pulse = 0.55f + 0.45f * (float)Math.Sin(w.Time * 12);
            using var warn = new Pen(Color.FromArgb((int)(200 * pulse), 240, 70, 60), 5);
            g.DrawEllipse(warn, f.X - 175, GameConst.GroundY - 40, 350, 80);
            using var fill = new SolidBrush(Color.FromArgb(40, 240, 70, 60));
            g.FillEllipse(fill, f.X - 170, GameConst.GroundY - 36, 340, 72);
            DrawFloatAbove(g, "!", f.X, GameConst.GroundY - 96, Color.FromArgb(240, 70, 60), FMid);

            if (f.Warn > 0) return; // 还在预警,不画本体
        }

        float baseY = f.Landed ? GameConst.GroundY - 6 : f.Y;
        float hw = 100, hh = 150;
        // 大馒头
        using (var brush = new LinearGradientBrush(
                   new RectangleF(f.X - hw, baseY - hh, hw * 2, hh + 30), Palette.MantouTop, Palette.MantouBottom, 90f))
            g.FillEllipse(brush, f.X - hw, baseY - hh, hw * 2, hh + 20);
        using (var rim = new Pen(Palette.MantouRim, 4))
            g.DrawEllipse(rim, f.X - hw, baseY - hh, hw * 2, hh + 20);
        // 怒脸
        using (var eye = new SolidBrush(Color.White))
        {
            g.FillEllipse(eye, f.X - 42, baseY - hh + 34, 24, 24);
            g.FillEllipse(eye, f.X + 18, baseY - hh + 34, 24, 24);
        }
        using (var pupil = new SolidBrush(Color.FromArgb(60, 42, 30)))
        {
            g.FillEllipse(pupil, f.X - 36, baseY - hh + 40, 10, 10);
            g.FillEllipse(pupil, f.X + 24, baseY - hh + 40, 10, 10);
        }
        using (var brow = new Pen(Color.FromArgb(96, 62, 34), 4))
        {
            g.DrawLine(brow, f.X - 44, baseY - hh + 24, f.X - 20, baseY - hh + 28);
            g.DrawLine(brow, f.X + 20, baseY - hh + 28, f.X + 44, baseY - hh + 24);
        }

        if (f.Landed)
        {
            // 地面裂纹
            using var crack = new Pen(Color.FromArgb(160, 96, 66, 40), 3);
            g.DrawLine(crack, f.X - 140, GameConst.GroundY + 10, f.X - 60, GameConst.GroundY + 26);
            g.DrawLine(crack, f.X + 60, GameConst.GroundY + 14, f.X + 150, GameConst.GroundY + 6);
            g.DrawLine(crack, f.X - 20, GameConst.GroundY + 20, f.X + 20, GameConst.GroundY + 30);
        }
    }

    private static void DrawSprayWave(Graphics g, GameWorld w, SprayWave s)
    {
        float alpha = Math.Min(1, 1.2f - s.Life * 0.6f);
        var rect = new RectangleF(s.X - s.W / 2, s.Y - s.H / 2, s.W, s.H);
        using var brush = new SolidBrush(Color.FromArgb((int)(90 * alpha), 150, 210, 255));
        using (var path = UI.RoundedRect(rect, 18))
            g.FillPath(brush, path);
        using var core = new SolidBrush(Color.FromArgb((int)(150 * alpha), 220, 240, 255));
        g.FillEllipse(core, s.X - 22, s.Y - 30, 44, 60);
        using var pen = new Pen(Color.FromArgb((int)(160 * alpha), 130, 200, 255), 3);
        g.DrawPath(pen, UI.RoundedRect(rect, 18));
    }

    // ================= 玩家 =================

    private static void DrawPlayer(Graphics g, GameWorld w)
    {
        var p = w.Player;
        int alpha = p.Invuln > 0 && (int)(w.Time * 30) % 2 == 0 ? 80 : 255;

        var state = g.Save();
        g.TranslateTransform(p.X, p.Y);
        if (!p.FacingRight) g.ScaleTransform(-1, 1);
        if (p.Dead) g.RotateTransform(90);

        if (p.Dead)
        {
            // 躺倒
            using var body = new SolidBrush(Color.FromArgb(alpha, Palette.Hoodie));
            g.FillEllipse(body, -44, -12, 88, 24);
            using var head = new SolidBrush(Color.FromArgb(alpha, Palette.Skin));
            g.FillEllipse(head, 30, -18, 30, 30);
            g.Restore(state);
            return;
        }

        float hop = p.OnGround ? 0 : 10;
        float walk = p.OnGround ? (float)Math.Sin(p.WalkPhase) : 0;
        bool tintRed = p.HurtAnim > 0;

        Color hoodie = tintRed ? Color.FromArgb(alpha, 220, 90, 70) : Color.FromArgb(alpha, Palette.Hoodie);
        Color hoodieDark = tintRed ? Color.FromArgb(alpha, 170, 60, 46) : Color.FromArgb(alpha, Palette.HoodieDark);
        Color skin = tintRed ? Color.FromArgb(alpha, 240, 170, 150) : Color.FromArgb(alpha, Palette.Skin);

        // 腿
        using (var leg = new Pen(Color.FromArgb(alpha, 52, 58, 74), 8))
        {
            leg.StartCap = LineCap.Round;
            leg.EndCap = LineCap.Round;
            g.DrawLine(leg, -7, -50, -7 + walk * 14, -2 - hop);
            g.DrawLine(leg, 7, -50, 7 - walk * 14, -2 - hop);
        }

        // 后手臂
        using (var arm = new Pen(Color.FromArgb(alpha, hoodieDark), 7))
        {
            arm.StartCap = LineCap.Round;
            arm.EndCap = LineCap.Round;
            g.DrawLine(arm, -14, -88, -20 - walk * 8, -64);
        }

        // 身体(卫衣)
        using (var bodyPath = UI.RoundedRect(new RectangleF(-21, -98, 42, 52), 12))
        {
            using var body = new SolidBrush(hoodie);
            g.FillPath(body, bodyPath);
            using var bodyDark = new Pen(hoodieDark, 2);
            g.DrawPath(bodyDark, bodyPath);
        }

        // 兜帽
        using (var hood = new SolidBrush(hoodieDark))
        {
            g.FillEllipse(hood, -17, -124, 34, 30);
            g.FillPie(hood, -17, -124, 34, 30, 180, 180);
        }

        // 头
        using (var head = new SolidBrush(skin))
            g.FillEllipse(head, -14, -122, 28, 27);
        using (var hair = new SolidBrush(Color.FromArgb(alpha, Palette.Hair)))
            g.FillPie(hair, -14, -124, 28, 18, 180, 180);
        using (var eye = new SolidBrush(Color.FromArgb(alpha, 40, 34, 30)))
            g.FillEllipse(eye, 2, -113, 5, 6);
        using (var mouth = new Pen(Color.FromArgb(alpha, 90, 56, 44), 2))
            g.DrawArc(mouth, 4, -107, 10, 6, 0, 180);

        // 前手臂 + 武器
        if (p.AttackAnim > 0) DrawAttackArm(g, p, alpha, hoodieDark);
        else if (p.SkillAnim > 0) DrawSkillArm(g, p, alpha, hoodieDark);
        else if (p.UltAnim > 0) DrawUltArm(g, p, alpha, hoodieDark);
        else DrawIdleArm(g, alpha, hoodieDark, walk);

        g.Restore(state);
    }

    private static void DrawIdleArm(Graphics g, int alpha, Color armColor, float walk)
    {
        using var arm = new Pen(Color.FromArgb(alpha, armColor), 7);
        arm.StartCap = LineCap.Round;
        arm.EndCap = LineCap.Round;
        g.DrawLine(arm, 14, -88, 18 + walk * 6, -62);
        using var hand = new SolidBrush(Color.FromArgb(alpha, Palette.Skin));
        g.FillEllipse(hand, 13 + walk * 6, -64, 10, 10);
    }

    private static void DrawAttackArm(Graphics g, PlayerState p, int alpha, Color armColor)
    {
        // 摔打:抡起小馒头砸下去
        float phase = 1 - p.AttackAnim / 0.22f;
        float ang = MathF.PI * 1.25f - phase * MathF.PI * 1.05f; // 从后上方抡到前下方
        float hx = 16 + MathF.Cos(ang) * 38;
        float hy = -88 + MathF.Sin(ang) * 38;
        using var arm = new Pen(Color.FromArgb(alpha, armColor), 7);
        arm.StartCap = LineCap.Round;
        arm.EndCap = LineCap.Round;
        g.DrawLine(arm, 14, -88, hx, hy);
        // 手里的小馒头
        float bunX = hx + MathF.Cos(ang) * 12;
        float bunY = hy + MathF.Sin(ang) * 12;
        using var bunTop = new SolidBrush(Color.FromArgb(alpha, Palette.MantouTop));
        g.FillEllipse(bunTop, bunX - 10, bunY - 10, 20, 20);
        using var bunRim = new Pen(Color.FromArgb(alpha, Palette.MantouRim), 2);
        g.DrawEllipse(bunRim, bunX - 10, bunY - 10, 20, 20);
    }

    private static void DrawSkillArm(Graphics g, PlayerState p, int alpha, Color armColor)
    {
        using var arm = new Pen(Color.FromArgb(alpha, armColor), 7);
        arm.StartCap = LineCap.Round;
        arm.EndCap = LineCap.Round;
        g.DrawLine(arm, 14, -88, 40, -80);
        // 喷瓶
        using var bottle = new SolidBrush(Color.FromArgb(alpha, 70, 160, 220));
        g.FillRectangle(bottle, 36, -96, 26, 18);
        using var nozzle = new SolidBrush(Color.FromArgb(alpha, 200, 210, 220));
        g.FillRectangle(nozzle, 60, -92, 10, 8);
        using var hand = new SolidBrush(Color.FromArgb(alpha, Palette.Skin));
        g.FillEllipse(hand, 34, -88, 10, 10);
    }

    private static void DrawUltArm(Graphics g, PlayerState p, int alpha, Color armColor)
    {
        // 大快朵颐:扑上去张嘴
        float phase = 1 - p.UltAnim / 0.5f;
        float lunge = (float)Math.Sin(phase * MathF.PI) * 16;
        using var arm = new Pen(Color.FromArgb(alpha, armColor), 7);
        arm.StartCap = LineCap.Round;
        arm.EndCap = LineCap.Round;
        g.DrawLine(arm, 14, -88, 34 + lunge, -70);
        // 大嘴
        using var mouth = new SolidBrush(Color.FromArgb(alpha, 130, 40, 44));
        g.FillEllipse(mouth, 10 + lunge, -104, 22, 16);
        using var tooth = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255));
        g.FillRectangle(tooth, 13 + lunge, -103, 6, 6);
        g.FillRectangle(tooth, 22 + lunge, -103, 6, 6);
    }

    // ================= 粒子/文字/气泡 =================

    private static void DrawParticle(Graphics g, Particle p)
    {
        float alpha = Math.Clamp(p.Life / p.MaxLife, 0, 1);
        int a = (int)(255 * alpha);
        using var brush = new SolidBrush(Color.FromArgb(a, p.Color));
        switch (p.Type)
        {
            case 0: // 馒头渣:旋转小方块
                var state = g.Save();
                g.TranslateTransform(p.X, p.Y);
                g.RotateTransform(p.Rot);
                g.FillRectangle(brush, -p.Size / 2, -p.Size / 2, p.Size, p.Size * 0.7f);
                g.Restore(state);
                break;
            default:
                g.FillEllipse(brush, p.X - p.Size / 2, p.Y - p.Size / 2, p.Size, p.Size);
                break;
        }
    }

    private static void DrawFloatText(Graphics g, FloatText t)
    {
        float alpha = Math.Clamp(t.Life / t.MaxLife, 0, 1);
        var font = t.Big ? FMid : FSmall;
        using var brush = new SolidBrush(Color.FromArgb((int)(255 * alpha), t.Color));
        using var outline = new SolidBrush(Color.FromArgb((int)(255 * alpha), 40, 30, 26));
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        var rect = new RectangleF(t.X - 90, t.Y - 14, 180, 28);
        var shadow = new RectangleF(rect.X + 2, rect.Y + 2, rect.Width, rect.Height);
        g.DrawString(t.Text, font, outline, shadow, sf);
        g.DrawString(t.Text, font, brush, rect, sf);
    }

    private static void DrawBubble(Graphics g, SpeechBubble b)
    {
        float alpha = Math.Clamp(b.Life / Math.Min(0.6f, b.Life + 0.5f), 0, 1);
        var size = g.MeasureString(b.Text, FSmall);
        float w = size.Width + 36, h = 40;
        var rect = new RectangleF(b.X - w / 2, b.Y - h / 2, w, h);
        using (var path = UI.RoundedRect(rect, 16))
        {
            using var fill = new SolidBrush(Color.FromArgb((int)(235 * alpha), 255, 252, 240));
            g.FillPath(fill, path);
            using var pen = new Pen(Color.FromArgb((int)(220 * alpha), Palette.MantouRim), 2);
            g.DrawPath(pen, path);
        }
        // 尾巴
        var tail = new PointF[]
        {
            new(b.X - 12, rect.Bottom - 2),
            new(b.X + 12, rect.Bottom - 2),
            new(b.X, rect.Bottom + 12),
        };
        using var tailBrush = new SolidBrush(Color.FromArgb((int)(235 * alpha), 255, 252, 240));
        g.FillPolygon(tailBrush, tail);
        using var text = new SolidBrush(Color.FromArgb((int)(255 * alpha), 92, 60, 34));
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(b.Text, FSmall, text, rect, sf);
    }

    // ================= HUD =================

    private static void DrawHud(Graphics g, GameWorld w)
    {
        var p = w.Player;

        // 玩家血条
        DrawHealthBar(g, 26, GameConst.ScreenH - 58, 250, 20, p.Hp, p.MaxHp,
            Color.FromArgb(90, 200, 120), Color.FromArgb(30, 26, 24), "玩家", FTiny);

        // 技能冷却图标
        DrawSkillIcon(g, 640, GameConst.ScreenH - 66, "摔打", ConfigManager.GetKey(ConfigManager.Attack),
            p.AttackCd / GameWorld.AttackCdTime, Color.FromArgb(255, 180, 80));
        DrawSkillIcon(g, 714, GameConst.ScreenH - 66, "消毒剂", ConfigManager.GetKey(ConfigManager.Skill),
            p.SkillCd / GameWorld.SkillCdTime, Color.FromArgb(90, 190, 255));
        DrawSkillIcon(g, 788, GameConst.ScreenH - 66, "吃一口", ConfigManager.GetKey(ConfigManager.Ultimate),
            p.UltCd / GameWorld.UltimateCdTime, Color.FromArgb(190, 120, 255));

        // 操作提示
        using var hint = new SolidBrush(Color.FromArgb(170, 255, 255, 255));
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(
            $"{ConfigManager.KeyLabel(ConfigManager.GetKey(ConfigManager.Attack))} 摔打 · " +
            $"{ConfigManager.KeyLabel(ConfigManager.GetKey(ConfigManager.Skill))} 消毒剂 · " +
            $"{ConfigManager.KeyLabel(ConfigManager.GetKey(ConfigManager.Ultimate))} 吃一口 · ESC 暂停",
            FTiny, hint, new RectangleF(860, GameConst.ScreenH - 52, 400, 20), sf);

        // 难度角标
        var chip = new RectangleF(GameConst.ScreenW - 150, 14, 136, 30);
        using (var path = UI.RoundedRect(chip, 15))
        {
            using var fill = new SolidBrush(Color.FromArgb(200, 40, 34, 40));
            g.FillPath(fill, path);
            using var pen = new Pen(w.Difficulty.Theme, 2);
            g.DrawPath(pen, path);
        }
        using (var text = new SolidBrush(w.Difficulty.Theme))
            g.DrawString($"难度:{w.Difficulty.Name}", FTiny, text, chip,
                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });

        // 战斗计时
        using var time = new SolidBrush(Color.FromArgb(190, 255, 255, 255));
        g.DrawString($"{w.Time:0.0}s", FMid, time, new RectangleF(0, 10, 200, 36),
            new StringFormat { Alignment = StringAlignment.Center });
    }

    private static void DrawHealthBar(Graphics g, float x, float y, float w, float h,
        int hp, int maxHp, Color fillColor, Color bgColor, string? label, Font? font)
    {
        using (var bg = new SolidBrush(bgColor))
        using (var path = UI.RoundedRect(new RectangleF(x, y, w, h), h / 2))
            g.FillPath(bg, path);
        float ratio = maxHp > 0 ? Math.Clamp((float)hp / maxHp, 0, 1) : 0;
        if (ratio > 0)
        {
            using var fill = new SolidBrush(fillColor);
            if (h < 8)
            {
                // 小血条(小兵)不用内缩,否则抗锯齿会把颜色全抹掉
                g.FillRectangle(fill, x, y, w * ratio, h);
            }
            else
            {
                using (var path = UI.RoundedRect(new RectangleF(x + 2, y + 2, (w - 4) * ratio, h - 4), (h - 4) / 2))
                    g.FillPath(fill, path);
            }
        }
        using (var border = new Pen(Color.FromArgb(200, 255, 240, 220), 2))
        using (var path2 = UI.RoundedRect(new RectangleF(x, y, w, h), h / 2))
            g.DrawPath(border, path2);
        if (!string.IsNullOrEmpty(label) && font != null)
        {
            using var text = new SolidBrush(Color.White);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString($"{label} {hp}/{maxHp}", font, text, new RectangleF(x, y - 2, w, h), sf);
        }
    }

    private static void DrawSkillIcon(Graphics g, float x, float y, string name, Keys key,
        float cdRatio, Color accent)
    {
        var rect = new RectangleF(x, y, 62, 48);
        using (var path = UI.RoundedRect(rect, 10))
        {
            using var fill = new SolidBrush(Color.FromArgb(220, 44, 40, 46));
            g.FillPath(fill, path);
            using var pen = new Pen(accent, 2);
            g.DrawPath(pen, path);
        }
        // 冷却遮罩
        if (cdRatio > 0)
        {
            using var shade = new SolidBrush(Color.FromArgb(150, 10, 10, 14));
            g.FillRectangle(shade, rect.X + 2, rect.Y + 2, rect.Width - 4, (rect.Height - 4) * cdRatio);
        }
        using var nameBrush = new SolidBrush(accent);
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(name, FKey, nameBrush, new RectangleF(x, y + 2, 62, 26), sf);
        using var keyBrush = new SolidBrush(Color.FromArgb(230, 240, 240));
        g.DrawString(ConfigManager.KeyLabel(key), FTiny, keyBrush, new RectangleF(x, y + 26, 62, 20), sf);
        if (cdRatio > 0)
        {
            using var cdText = new SolidBrush(Color.White);
            g.DrawString($"{cdRatio * (name == "摔打" ? GameWorld.AttackCdTime : name == "消毒剂" ? GameWorld.SkillCdTime : GameWorld.UltimateCdTime):0.0}",
                FTiny, cdText, new RectangleF(x, y + 14, 62, 20), sf);
        }
    }

    // ================= 主菜单 =================

    private static void DrawMainMenu(GameForm f, Graphics g)
    {
        // 标题
        DrawShadowText(g, "馒头的复仇", FTitle, Color.FromArgb(120, 72, 34),
            new RectangleF(0, 60, GameConst.ScreenW, 100), 4);
        DrawShadowText(g, "放了十天的馒头,回来复仇了", FMid, Color.FromArgb(255, 240, 210),
            new RectangleF(0, 190, GameConst.ScreenW, 40), 2);

        for (int i = 0; i < f.Buttons.Count; i++)
        {
            var b = f.Buttons[i];
            if (!b.Card) continue;
            var d = Difficulties.All[i];
            bool sel = i == f.Sel;
            bool hover = b.Rect.Contains(f.MousePos);

            var rect = sel ? new RectangleF(b.Rect.X, b.Rect.Y - 8, b.Rect.Width, b.Rect.Height) : b.Rect;
            using (var path = UI.RoundedRect(rect, 20))
            {
                using var fill = new SolidBrush(sel ? Color.FromArgb(255, 72, 56, 48) : Color.FromArgb(245, 46, 38, 34));
                g.FillPath(fill, path);
                using var pen = new Pen(sel ? Palette.Gold : d.Theme, sel ? 5 : 3);
                g.DrawPath(pen, path);
                if (sel)
                {
                    using var glow = new Pen(Color.FromArgb(70, Palette.Gold), 10);
                    g.DrawPath(glow, path);
                }
            }

            var sf = new StringFormat { Alignment = StringAlignment.Center };
            using (var name = new SolidBrush(d.Theme))
                g.DrawString(d.Name, FBig, name, new RectangleF(rect.X, rect.Y + 26, rect.Width, 50), sf);
            using (var desc = new SolidBrush(Color.FromArgb(255, 235, 220)))
                g.DrawString(d.Desc, FMid, desc, new RectangleF(rect.X, rect.Y + 92, rect.Width, 30), sf);

            using var stat = new SolidBrush(Color.FromArgb(210, 220, 214));
            g.DrawString($"馒头生命 {d.BossHp}", FSmall, stat, new RectangleF(rect.X, rect.Y + 146, rect.Width, 24), sf);
            g.DrawString($"小兵 ×{d.MinionCount}  霉菌 ×{d.MoldCount}", FSmall, stat, new RectangleF(rect.X, rect.Y + 176, rect.Width, 24), sf);
            g.DrawString($"天降伤害 {d.FallDamage}  碰撞 {d.ContactDamage}", FSmall, stat, new RectangleF(rect.X, rect.Y + 206, rect.Width, 24), sf);
        }

        // 底部按钮(键位绑定 / 退出游戏)
        if (f.Buttons.Count > 0 && f.Buttons[0].Card)
            UI.DrawButtons(g, f.Buttons, f.Sel, f.MousePos, FMid);

        using var foot = new SolidBrush(Color.FromArgb(200, 255, 250, 240));
        var fsf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString("鼠标 / 方向键 选择 · 回车确认 · 战斗中 ESC 暂停", FSmall, foot,
            new RectangleF(0, 690, GameConst.ScreenW, 22), fsf);
        g.DrawString("v1.2.0 · MiniEggyStudio", FTiny, foot,
            new RectangleF(GameConst.ScreenW - 230, GameConst.ScreenH - 24, 220, 18),
            new StringFormat { Alignment = StringAlignment.Far });
    }

    // ================= 暂停菜单 =================

    private static void DrawPause(GameForm f, Graphics g)
    {
        float fade = Math.Clamp(f.TimeVis / 0.3f, 0, 1);
        using (var overlay = new SolidBrush(Color.FromArgb((int)(170 * fade), 8, 6, 10)))
            g.FillRectangle(overlay, 0, 0, GameConst.ScreenW, GameConst.ScreenH);

        var panel = new RectangleF(300, 130, 680, 470);
        using (var path = UI.RoundedRect(panel, 24))
        {
            using var fill = new SolidBrush(Color.FromArgb((int)(235 * fade), 44, 38, 44));
            g.FillPath(fill, path);
            using var pen = new Pen(Palette.Gold, 3);
            g.DrawPath(pen, path);
        }

        if (f.Page == PausePage.Keybind)
            DrawKeybindPage(f, g);
        else
        {
            DrawShadowText(g, "游戏暂停", FBig, Color.FromArgb(255, 235, 220),
                new RectangleF(panel.X, panel.Y + 18, panel.Width, 60), 3);
            UI.DrawButtons(g, f.Buttons, f.Sel, f.MousePos, FMid);
            using var hint = new SolidBrush(Color.FromArgb(190, 220, 210, 200));
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("ESC 继续游戏", FSmall, hint, new RectangleF(panel.X, panel.Bottom - 38, panel.Width, 24), sf);
        }
    }

    private static void DrawKeybindPage(GameForm f, Graphics g)
    {
        var panel = new RectangleF(300, 130, 680, 470);
        DrawShadowText(g, "键位绑定", FBig, Color.FromArgb(255, 235, 220),
            new RectangleF(panel.X, panel.Y + 10, panel.Width, 54), 3);

        for (int i = 0; i < ConfigManager.ActionOrder.Length; i++)
        {
            string action = ConfigManager.ActionOrder[i];
            var rect = f.Buttons[i].Rect;
            bool capturing = f.Capturing == action;
            bool hover = rect.Contains(f.MousePos);

            using (var path = UI.RoundedRect(rect, 10))
            {
                using var fill = new SolidBrush(capturing ? Color.FromArgb(255, 96, 74, 54) :
                    hover ? Color.FromArgb(255, 62, 54, 48) : Color.FromArgb(255, 50, 44, 40));
                g.FillPath(fill, path);
                using var pen = new Pen(capturing ? Palette.Gold : Color.FromArgb(110, 96, 84), capturing ? 4 : 2);
                g.DrawPath(pen, path);
            }

            using var name = new SolidBrush(Color.FromArgb(235, 228, 218));
            g.DrawString(ConfigManager.ActionNames[action], FSmall, name,
                new RectangleF(rect.X + 20, rect.Y, 200, rect.Height),
                new StringFormat { LineAlignment = StringAlignment.Center });

            var keyText = capturing ? "请按新按键…" : ConfigManager.KeyLabel(ConfigManager.GetKey(action));
            using var keyBrush = new SolidBrush(capturing ? Palette.Gold : Color.FromArgb(255, 200, 120));
            g.DrawString(keyText, FKey, keyBrush,
                new RectangleF(rect.Right - 220, rect.Y, 200, rect.Height),
                new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center });
        }

        // 返回按钮(最后一项)
        UI.DrawButton(g, f.Buttons[^1], f.Sel == f.Buttons.Count - 1, f.MousePos, FMid);

        if (!string.IsNullOrEmpty(f.RebindMsg) && f.RebindMsgT > 0)
        {
            using var msg = new SolidBrush(Color.FromArgb(255, 130, 100));
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(f.RebindMsg, FSmall, msg, new RectangleF(panel.X, 512, panel.Width, 24), sf);
        }
        else
        {
            using var hint = new SolidBrush(Color.FromArgb(190, 220, 210, 200));
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("点击一行后按下新按键完成绑定 · ESC 返回", FSmall, hint,
                new RectangleF(panel.X, 512, panel.Width, 24), sf);
        }
    }

    // ================= 胜负画面 =================

    private static void DrawEnd(GameForm f, Graphics g, bool win)
    {
        float fade = Math.Clamp(f.TimeVis / 0.45f, 0, 1);
        using (var overlay = new SolidBrush(Color.FromArgb((int)(120 * fade), 8, 6, 10)))
            g.FillRectangle(overlay, 0, 0, GameConst.ScreenW, GameConst.ScreenH);

        float rise = (1 - fade) * 40;
        string title = win ? "你战胜了馒头!" : "你个菜鸡,这都打不过";
        string sub = win ? "馒头终于被消灭,厨房恢复了和平" : "馒头看着你,露出了失望的眼神";
        Color titleColor = win ? Palette.Gold : Color.FromArgb(255, 110, 90);

        using (var brush = new SolidBrush(Color.FromArgb((int)(255 * fade), titleColor)))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(title, FBig, brush, new RectangleF(0, 210 + rise, GameConst.ScreenW, 70), sf);
        }
        using (var subBrush = new SolidBrush(Color.FromArgb((int)(230 * fade), 235, 228, 218)))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(sub, FSmall, subBrush, new RectangleF(0, 300 + rise, GameConst.ScreenW, 30), sf);
        }
        if (f.World != null)
        {
            using var time = new SolidBrush(Color.FromArgb((int)(200 * fade), 210, 200, 190));
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString($"难度 {f.World.Difficulty.Name} · 用时 {f.World.Time:0.0} 秒", FSmall, time,
                new RectangleF(0, 348 + rise, GameConst.ScreenW, 26), sf);
        }
        UI.DrawButtons(g, f.Buttons, f.Sel, f.MousePos, FMid);
    }

    // ================= 工具 =================

    private static void DrawShadowText(Graphics g, string text, Font font, Color color,
        RectangleF rect, float shadowOffset)
    {
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        var shadow = new RectangleF(rect.X + shadowOffset, rect.Y + shadowOffset, rect.Width, rect.Height);
        using (var shadowBrush = new SolidBrush(Color.FromArgb(160, 20, 14, 10)))
            g.DrawString(text, font, shadowBrush, shadow, sf);
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, rect, sf);
    }
}
