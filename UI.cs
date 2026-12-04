using System.Drawing;
using System.Drawing.Drawing2D;

namespace MantouRevenge;

internal class UIButton
{
    public RectangleF Rect;
    public string Text = "";
    public string? Sub;
    public Action? OnClick;
    public Color Accent = Color.FromArgb(255, 190, 90);
    public bool Card; // 主菜单难度卡片(特殊绘制)
}

internal static class Palette
{
    public static readonly Color MantouTop = Color.FromArgb(255, 248, 225);
    public static readonly Color MantouBottom = Color.FromArgb(217, 154, 61);
    public static readonly Color MantouRim = Color.FromArgb(185, 122, 42);
    public static readonly Color Crack = Color.FromArgb(169, 112, 40);
    public static readonly Color Mold = Color.FromArgb(96, 158, 74);
    public static readonly Color MoldDark = Color.FromArgb(58, 110, 48);
    public static readonly Color Skin = Color.FromArgb(255, 217, 176);
    public static readonly Color Hoodie = Color.FromArgb(63, 127, 217);
    public static readonly Color HoodieDark = Color.FromArgb(42, 94, 168);
    public static readonly Color Hair = Color.FromArgb(74, 55, 40);
    public static readonly Color Gold = Color.FromArgb(255, 200, 90);
    public static readonly Color PanelBg = Color.FromArgb(245, 43, 35, 32);
    public static readonly Color PanelBorder = Color.FromArgb(255, 190, 90);
}

internal static class UI
{
    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static List<UIButton> BuildMainMenu(Action<int> selectDiff, Action keybind, Action exit)
    {
        var list = new List<UIButton>();
        for (int i = 0; i < Difficulties.All.Count; i++)
        {
            var d = Difficulties.All[i];
            int idx = i;
            list.Add(new UIButton
            {
                Rect = new RectangleF(70 + i * 300, 300, 240, 280),
                Text = d.Name,
                Sub = d.Desc,
                Accent = d.Theme,
                Card = true,
                OnClick = () => selectDiff(idx),
            });
        }
        list.Add(new UIButton
        {
            Rect = new RectangleF(460, 628, 160, 44),
            Text = "键位绑定",
            OnClick = keybind,
        });
        list.Add(new UIButton
        {
            Rect = new RectangleF(660, 628, 160, 44),
            Text = "退出游戏",
            OnClick = exit,
            Accent = Color.FromArgb(130, 70, 45),
        });
        return list;
    }

    public static List<UIButton> BuildPause(Action resume, Action keybind, Action mainMenu, Action exit)
    {
        return new List<UIButton>
        {
            new() { Rect = new RectangleF(440, 212, 400, 54), Text = "返回游戏", OnClick = resume },
            new() { Rect = new RectangleF(440, 284, 400, 54), Text = "键位绑定", OnClick = keybind },
            new() { Rect = new RectangleF(440, 356, 400, 54), Text = "返回主菜单", OnClick = mainMenu },
            new()
            {
                Rect = new RectangleF(440, 428, 400, 54), Text = "退出游戏", OnClick = exit,
                Accent = Color.FromArgb(130, 70, 45),
            },
        };
    }

    public static List<UIButton> BuildKeybind(Action<string> rebind, Action back)
    {
        var list = new List<UIButton>();
        foreach (var a in ConfigManager.ActionOrder)
        {
            var action = a;
            list.Add(new UIButton
            {
                Rect = new RectangleF(340, 166 + list.Count * 58, 600, 48),
                Text = ConfigManager.ActionNames[action],
                OnClick = () => rebind(action),
                Accent = Color.FromArgb(90, 80, 74),
            });
        }
        list.Add(new UIButton
        {
            Rect = new RectangleF(540, 588, 200, 44),
            Text = "返回",
            OnClick = back,
            Accent = Color.FromArgb(130, 70, 45),
        });
        return list;
    }

    public static List<UIButton> BuildEnd(Action mainMenu, Action exit)
    {
        return new List<UIButton>
        {
            new() { Rect = new RectangleF(400, 468, 220, 56), Text = "返回主菜单", OnClick = mainMenu },
            new()
            {
                Rect = new RectangleF(660, 468, 220, 56), Text = "退出游戏", OnClick = exit,
                Accent = Color.FromArgb(130, 70, 45),
            },
        };
    }

    public static UIButton? HitTest(List<UIButton> buttons, PointF p)
    {
        foreach (var b in buttons)
            if (b.Rect.Contains(p)) return b;
        return null;
    }

    public static void DrawButtons(Graphics g, List<UIButton> buttons, int sel, PointF mouse, Font f)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i].Card) continue;
            DrawButton(g, buttons[i], i == sel, mouse, f);
        }
    }

    public static void DrawButton(Graphics g, UIButton b, bool selected, PointF mouse, Font f)
    {
        bool hover = b.Rect.Contains(mouse);
        using var path = RoundedRect(b.Rect, 12);
        Color fill = selected
            ? Color.FromArgb(255, 92, 70, 52)
            : hover
                ? Color.FromArgb(255, 66, 52, 44)
                : Color.FromArgb(255, 48, 40, 36);
        using (var fb = new SolidBrush(fill))
            g.FillPath(fb, path);
        if (selected)
        {
            using var glow = new Pen(Color.FromArgb(70, Palette.Gold), 8);
            g.DrawPath(glow, path);
        }
        using (var pen = new Pen(selected ? Palette.Gold : b.Accent, selected ? 4 : 2))
            g.DrawPath(pen, path);
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var tb = new SolidBrush(Color.FromArgb(255, 235, 220));
        g.DrawString(b.Text, f, tb, b.Rect, sf);
    }
}
