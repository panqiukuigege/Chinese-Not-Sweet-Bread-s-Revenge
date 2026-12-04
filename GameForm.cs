using System.Diagnostics;
using System.Drawing.Imaging;

namespace MantouRevenge;

/// <summary>
/// 主窗体:状态机(主菜单/战斗/暂停/胜负)+ 键位捕获 + -autotest 自动测试脚本。
/// </summary>
internal class GameForm : Form
{
    // 渲染与测试契约字段
    internal GameState State = GameState.MainMenu;
    internal GameWorld? World;
    internal List<UIButton> Buttons = new();
    internal int Sel;
    internal PointF MousePos;
    internal PausePage Page = PausePage.Menu;
    internal string? Capturing;
    internal string RebindMsg = "";
    internal float RebindMsgT;
    internal float TimeVis;

    private readonly InputState _input = new();
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _sw = Stopwatch.StartNew();
    private double _lastTicks;
    private readonly bool _debug;
    private readonly bool _autotest;
    private List<(float t, Action a)> _script = new();
    private int _atIdx;
    private float _atClock;

    public GameForm(bool debug, bool autotest)
    {
        _debug = debug;
        _autotest = autotest;

        Text = _debug ? "馒头的复仇 [调试模式]" : "馒头的复仇";
        ClientSize = new Size(GameConst.ScreenW, GameConst.ScreenH);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        KeyPreview = true;

        try
        {
            using var ico = GetType().Assembly.GetManifestResourceStream("icon.ico");
            if (ico != null) Icon = new Icon(ico);
        }
        catch (Exception ex) { Log.Warn("加载图标失败: " + ex.Message); }

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);

        EnterMainMenu();
        BuildAutotestScript();

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    // ================= 界面切换 =================

    private void EnterMainMenu()
    {
        State = GameState.MainMenu;
        World = null;
        Page = PausePage.Menu;
        Capturing = null;
        Sel = 0;
        TimeVis = 0;
        Buttons = UI.BuildMainMenu(StartGame, OpenKeybindMenu, CloseApp);
        _input.Reset();
        Log.Info("进入主菜单");
    }

    private void OpenKeybindMenu()
    {
        Page = PausePage.Keybind;
        Sel = 0;
        Capturing = null;
        RebindMsg = "";
        Buttons = UI.BuildKeybind(StartCapture, EnterMainMenu);
        Log.Info("打开主菜单键位绑定");
    }

    private void StartGame(int idx)
    {
        var d = Difficulties.All[idx];
        ConfigManager.Config.LastDifficulty = d.Name;
        ConfigManager.Save();
        World = new GameWorld(d, _autotest);
        _input.Reset();
        State = GameState.Playing;
        TimeVis = 0;
        Sel = 0;
        Log.Info($"开始游戏:难度「{d.Name}」");
    }

    private void PauseGame()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Page = PausePage.Menu;
        Sel = 0;
        TimeVis = 0;
        Capturing = null;
        RebindMsg = "";
        BuildPauseButtons();
        _input.Reset();
        Log.Info("游戏暂停");
    }

    private void BuildPauseButtons()
    {
        Buttons = UI.BuildPause(ResumeGame,
            () =>
            {
                Page = PausePage.Keybind;
                Sel = 0;
                Buttons = UI.BuildKeybind(StartCapture,
                    () => { Page = PausePage.Menu; Sel = 0; BuildPauseButtons(); });
            },
            EnterMainMenu, CloseApp);
    }

    private void ResumeGame()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        TimeVis = 0;
        Capturing = null;
        _input.Reset();
        Log.Info("继续游戏");
    }

    private void StartCapture(string action)
    {
        Capturing = action;
        RebindMsg = "";
        Log.Info($"等待新键位绑定「{ConfigManager.ActionNames[action]}」…");
    }

    private void CloseApp()
    {
        Log.Info("用户选择退出游戏");
        Close();
    }

    // ================= 输入处理 =================

    private void HandleKey(Keys k)
    {
        if (Capturing != null)
        {
            HandleCaptureKey(k);
            return;
        }
        if (k == Keys.Escape)
        {
            HandleEsc();
            return;
        }

        switch (State)
        {
            case GameState.MainMenu:
                if (k is Keys.Left or Keys.Up) { Sel = (Sel - 1 + Buttons.Count) % Buttons.Count; }
                else if (k is Keys.Right or Keys.Down) { Sel = (Sel + 1) % Buttons.Count; }
                else if (k is Keys.Enter or Keys.Space) ActivateSel();
                break;

            case GameState.Paused:
                if (Page == PausePage.Menu)
                {
                    if (k is Keys.Up) Sel = (Sel - 1 + Buttons.Count) % Buttons.Count;
                    else if (k is Keys.Down) Sel = (Sel + 1) % Buttons.Count;
                    else if (k is Keys.Enter or Keys.Space) ActivateSel();
                }
                else // Keybind 页
                {
                    if (k is Keys.Up) Sel = (Sel - 1 + Buttons.Count) % Buttons.Count;
                    else if (k is Keys.Down) Sel = (Sel + 1) % Buttons.Count;
                    else if (k is Keys.Enter or Keys.Space)
                    {
                        if (Sel == Buttons.Count - 1) Buttons[^1].OnClick?.Invoke();
                        else if (Sel >= 0 && Sel < ConfigManager.ActionOrder.Length)
                            StartCapture(ConfigManager.ActionOrder[Sel]);
                    }
                }
                break;

            case GameState.Win:
            case GameState.Lose:
                if (k is Keys.Left or Keys.Right)
                    Sel = (Sel + 1) % Buttons.Count;
                else if (k is Keys.Enter or Keys.Space) ActivateSel();
                break;

            case GameState.Playing:
                break; // 战斗键由 GameWorld 通过 InputState 处理
        }
    }

    private void HandleCaptureKey(Keys k)
    {
        if (k == Keys.Escape)
        {
            Capturing = null;
            RebindMsg = "";
            Log.Info("取消键位绑定");
            return;
        }
        var action = Capturing!;
        var err = ConfigManager.SetKey(action, k);
        if (err != null)
        {
            RebindMsg = err;
            RebindMsgT = 3f;
            Log.Warn($"键位绑定失败: {err}");
        }
        else
        {
            Capturing = null;
            RebindMsg = $"「{ConfigManager.ActionNames[action]}」已绑定为 {ConfigManager.KeyLabel(k)}";
            RebindMsgT = 2f;
            Log.Info($"键位绑定成功:{ConfigManager.ActionNames[action]} → {k}");
        }
    }

    private void HandleEsc()
    {
        switch (State)
        {
            case GameState.Playing:
                PauseGame();
                break;
            case GameState.Paused:
                if (Page == PausePage.Keybind)
                {
                    Page = PausePage.Menu;
                    Sel = 0;
                    BuildPauseButtons();
                }
                else ResumeGame();
                break;
            case GameState.MainMenu:
                if (Page == PausePage.Keybind) EnterMainMenu();
                break;
            case GameState.Win:
            case GameState.Lose:
                break;
        }
    }

    private void ActivateSel()
    {
        if (Sel >= 0 && Sel < Buttons.Count)
        {
            Log.Info($"激活按钮[{Sel}]「{Buttons[Sel].Text}」");
            Buttons[Sel].OnClick?.Invoke();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter or Keys.Space)
            e.SuppressKeyPress = true; // 避免菜单导航时发出系统提示音
        if (_autotest) return; // 自动测试期间屏蔽真实输入,仅接受脚本合成按键
        _input.KeyDown(e.KeyCode);
        HandleKey(e.KeyCode);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (_autotest) return;
        _input.KeyUp(e.KeyCode);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_autotest) return;
        MousePos = e.Location;
        if (State == GameState.Playing) return;
        var hit = UI.HitTest(Buttons, e.Location);
        if (hit != null) Sel = Buttons.IndexOf(hit);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_autotest || State == GameState.Playing) return;
        var hit = UI.HitTest(Buttons, e.Location);
        if (hit != null)
        {
            Sel = Buttons.IndexOf(hit);
            Log.Info($"点击按钮「{hit.Text}」");
            hit.OnClick?.Invoke();
        }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (State == GameState.Playing && !_autotest)
            PauseGame(); // 切出窗口自动暂停
    }

    // ================= 主循环 =================

    private void OnTick(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        var now = _sw.Elapsed.TotalSeconds;
        float dt = Math.Clamp((float)(now - _lastTicks), 0.001f, 0.05f);
        _lastTicks = now;

        TimeVis += dt;
        if (RebindMsgT > 0) RebindMsgT -= dt;

        if (_autotest) RunAutotest(dt);

        if (State == GameState.Playing && World != null)
        {
            World.Update(dt, _input);
            CheckEnd();
            _input.BeginFrame();
        }

        Invalidate();
    }

    private void CheckEnd()
    {
        if (World == null) return;
        if (World.BossDead)
        {
            State = GameState.Win;
            TimeVis = 0;
            Sel = 0;
            Buttons = UI.BuildEnd(EnterMainMenu, CloseApp);
            Log.Info("进入胜利画面");
        }
        else if (World.PlayerDead)
        {
            State = GameState.Lose;
            TimeVis = 0;
            Sel = 0;
            Buttons = UI.BuildEnd(EnterMainMenu, CloseApp);
            Log.Info("进入失败画面");
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Renderer.Draw(this, e.Graphics);
    }

    // ================= 自动测试(-debug -autotest) =================

    private void BuildAutotestScript()
    {
        if (!_autotest) return;
        Keys atk = ConfigManager.GetKey(ConfigManager.Attack);
        Keys skill = ConfigManager.GetKey(ConfigManager.Skill);
        Keys ult = ConfigManager.GetKey(ConfigManager.Ultimate);
        _script = new List<(float, Action)>
        {
            // --- 主菜单 + 主菜单键位绑定页 ---
            (0.6f, () => Shot("01_mainmenu")),
            (0.75f, () => { for (int i = 0; i < 4; i++) SynthKey(Keys.Right); }), // 选中「键位绑定」
            (0.9f, () => SynthKey(Keys.Enter)),                    // 进入主菜单键位页
            (1.2f, () => Shot("01b_keybind_menu")),
            (1.5f, () => SynthKey(Keys.Escape)),                   // 返回主菜单
            (1.8f, () => SynthKey(Keys.Enter)),                    // 选中「简单」开始
            // --- 战斗 ---
            (3.8f, () => World!.DebugTeleportNearBoss()),
            (3.9f, () => SynthKey(atk)),                           // 普攻摔打
            (4.2f, () => World!.DebugForceSkill("summon")),        // 召唤小兵(先召唤再消毒,避免喷雾误杀小兵)
            (4.5f, () => Shot("02_combat")),
            (4.8f, () => SynthKey(skill)),                         // 喷消毒剂
            (5.1f, () => World!.DebugForceSkill("mold")),          // 释放霉菌
            (5.4f, () => Shot("03_mold")),
            (6.0f, () => World!.DebugSpawnPickup(150)),            // 放置细菌(供截图验证,玩家踩不到)
            (6.4f, () => World!.DebugSetPlayerHp(100)),            // 防意外死亡
            (7.2f, () => World!.DebugTeleportNearBoss()),
            (7.5f, () => SynthKey(ult)),                           // 大技能:吃一口
            (7.8f, () => Shot("04_ultimate")),
            (8.0f, () => World!.DebugSetPlayerX(250)),              // 大技能后瞬移远点,验证台词气泡跟随玩家
            (8.3f, () => Shot("04b_bubble_follow")),
            (9.3f, () => World!.DebugForceSkill("fall")),          // 馒头之神Boss从天而降
            (10.0f, () => World!.DebugSetPlayerHp(60)),            // 先扣血,让细菌回血有实际效果
            (10.2f, () => World!.DebugSpawnPickup(World!.Player.X)), // 放玩家脚下,验证回血机制
            (10.4f, () => World!.DebugSetPlayerHp(100)),
            (10.8f, () => Shot("05_falling")),
            // --- 暂停菜单 + 键位绑定页 ---
            (10.9f, () => SynthKey(Keys.Escape)),                  // 打开暂停菜单
            (11.1f, () => Shot("06_pause")),
            (11.4f, () => SynthKey(Keys.Down)),                    // 选中「键位绑定」
            (11.6f, () => SynthKey(Keys.Enter)),
            (11.9f, () => Shot("07_keybind")),
            (12.2f, () => SynthKey(Keys.Escape)),                  // 返回暂停菜单
            (12.5f, () => SynthKey(Keys.Escape)),                  // 继续游戏
            // --- 胜利 ---
            (12.9f, () => World!.DebugSetBossHp(40)),
            (13.0f, () => World!.DebugTeleportNearBoss()),
            (13.2f, () => SynthKey(atk)),                          // 一击必杀(40伤)
            (14.3f, () => SynthKey(atk)),                          // 备份普攻,防上一击miss
            (14.4f, () => Shot("08_win")),
            (15.2f, () => SynthKey(Keys.Enter)),                   // 返回主菜单
            // --- 失败(极限难度) ---
            (15.6f, () => SynthKey(Keys.Right)),
            (15.8f, () => SynthKey(Keys.Right)),
            (16.0f, () => SynthKey(Keys.Right)),                   // 选中「极限」
            (16.3f, () => SynthKey(Keys.Enter)),                   // 开始
            (16.6f, () => World!.DebugSetPlayerHp(10)),
            (16.9f, () => World!.DebugForceSkill("fall")),         // 天降击杀玩家
            (19.2f, () => Shot("09_lose")),
            (19.4f, () => SynthKey(Keys.Right)),                   // 选中「退出游戏」
            (19.7f, () => SynthKey(Keys.Enter)),                   // 退出
        };
        Log.Info($"[AUTOTEST] 测试脚本已就绪,共 {_script.Count} 步");
    }

    private void RunAutotest(float dt)
    {
        if (!_autotest) return;
        _atClock += dt;
        while (_atIdx < _script.Count && _script[_atIdx].t <= _atClock)
        {
            var (t, a) = _script[_atIdx];
            _atIdx++;
            Log.Info($"[AUTOTEST] 执行第 {_atIdx} 步 @{t:0.0}s");
            try { a(); }
            catch (Exception ex) { Log.Error($"[AUTOTEST] 步骤失败: {ex}"); }
        }
    }

    private void SynthKey(Keys k)
    {
        _input.KeyDown(k);
        HandleKey(k);
    }

    private void Shot(string name)
    {
        try
        {
            var dir = Path.Combine(ConfigManager.Dir, "screenshots");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, name + ".png");
            using var bmp = new Bitmap(ClientSize.Width, ClientSize.Height);
            using (var g = Graphics.FromImage(bmp))
                Renderer.Draw(this, g);
            bmp.Save(path, ImageFormat.Png);
            Log.Info($"[AUTOTEST] 截图已保存: {path}");
        }
        catch (Exception ex) { Log.Error($"[AUTOTEST] 截图失败: {ex.Message}"); }
    }
}
