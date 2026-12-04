using System.Drawing;

namespace MantouRevenge;

/// <summary>战斗世界:所有实体、伤害、Boss 技能与胜负判定。</summary>
internal class GameWorld
{
    public PlayerState Player = new();
    public BossState Boss = new();
    public DifficultyInfo Difficulty;
    public List<Minion> Minions = new();
    public List<MoldBlob> Blobs = new();
    public List<Puddle> Puddles = new();
    public List<FallingMantou> Falling = new();
    public List<HealPickup> Pickups = new();
    public List<SprayWave> Sprays = new();
    public List<Particle> Particles = new();
    public List<FloatText> Texts = new();
    public SpeechBubble? Bubble;
    public float Time;
    public float Shake;
    public bool BossDead => Boss.Dead;
    public bool PlayerDead => Player.Dead;
    public bool Autotest;

    public const int AttackDamage = 40;   // 普攻:把馒头摔地上
    public const int SkillDamage = 30;    // 小技能:喷消毒剂
    public const int UltimateDamage = 150; // 大技能:吃一口
    public const int UltimateHeal = 10;
    public const float AttackCdTime = 0.5f;
    public const float SkillCdTime = 3.0f;
    public const float UltimateCdTime = 15.0f;

    private readonly Random _rng = new();
    private float _puddleTick;

    public GameWorld(DifficultyInfo d, bool autotest)
    {
        Difficulty = d;
        Autotest = autotest;
        Boss.Hp = Boss.MaxHp = d.BossHp;
        Log.Info($"创建战斗世界 难度={d.Name} BossHP={d.BossHp} 小兵×{d.MinionCount} 霉菌×{d.MoldCount}");
    }

    public void Update(float dt, InputState input)
    {
        Time += dt;
        if (Shake > 0) Shake = Math.Max(0, Shake - dt * 40);

        UpdateParticles(dt);
        UpdateTexts(dt);
        if (Bubble != null)
        {
            Bubble.Life -= dt;
            if (Bubble.Life <= 0) Bubble = null;
            else
            {
                // 台词气泡跟随玩家移动
                Bubble.X = Player.X;
                Bubble.Y = Player.Y - 185;
            }
        }

        if (Player.Dead || Boss.Dead) return; // 胜负已定,只飘粒子

        UpdatePlayer(dt, input);
        UpdateBoss(dt);
        UpdateMinions(dt);
        UpdateBlobs(dt);
        UpdatePuddles(dt);
        UpdateFalling(dt);
        UpdateSprays(dt);
        UpdatePickups(dt);
        CheckBossContact();
    }

    // ================= 玩家 =================

    private void UpdatePlayer(float dt, InputState input)
    {
        var p = Player;
        p.AttackCd = Math.Max(0, p.AttackCd - dt);
        p.SkillCd = Math.Max(0, p.SkillCd - dt);
        p.UltCd = Math.Max(0, p.UltCd - dt);
        p.Invuln = Math.Max(0, p.Invuln - dt);
        p.AttackAnim = Math.Max(0, p.AttackAnim - dt);
        p.SkillAnim = Math.Max(0, p.SkillAnim - dt);
        p.UltAnim = Math.Max(0, p.UltAnim - dt);
        p.HurtAnim = Math.Max(0, p.HurtAnim - dt);

        // 移动
        float dir = 0;
        if (input.Held(ConfigManager.MoveLeft)) dir -= 1;
        if (input.Held(ConfigManager.MoveRight)) dir += 1;
        float target = dir * 340;
        p.Vx += (target - p.Vx) * Math.Min(1, dt * 10);
        if (dir > 0) p.FacingRight = true;
        else if (dir < 0) p.FacingRight = false;
        if (Math.Abs(p.Vx) > 30) p.WalkPhase += dt * 10;

        // 跳跃
        if (input.Pressed(ConfigManager.Jump) && p.OnGround)
        {
            p.Vy = -640;
            p.OnGround = false;
            Log.Info("玩家跳跃");
        }

        // 重力
        if (!p.OnGround)
        {
            p.Vy += 1900 * dt;
            p.Y += p.Vy * dt;
            if (p.Y >= GameConst.GroundY)
            {
                p.Y = GameConst.GroundY;
                p.Vy = 0;
                p.OnGround = true;
            }
        }

        p.X += p.Vx * dt;
        p.X = Math.Clamp(p.X, 30, GameConst.ScreenW - 30);

        // 技能输入
        if (input.Pressed(ConfigManager.Attack)) TryAttack();
        if (input.Pressed(ConfigManager.Skill)) TrySkill();
        if (input.Pressed(ConfigManager.Ultimate)) TryUltimate();
    }

    private void TryAttack()
    {
        var p = Player;
        if (p.AttackCd > 0 || p.AttackAnim > 0 || Boss.Dead) return;
        p.AttackAnim = 0.22f;
        p.AttackCd = AttackCdTime;
        float dist = Math.Abs(Boss.X - p.X);
        if (dist <= 270)
        {
            p.FacingRight = Boss.X > p.X;
            BossDamage(AttackDamage, "摔打");
            Boss.Bounce = Math.Max(Boss.Bounce, 90);
            Boss.HitFlash = 0.12f;
            SpawnCrumbs(Boss.X, Boss.Y - 60, 10);
            Shake = Math.Max(Shake, 5);
            SoundFx.Hit();
        }
        else
        {
            Log.Info("普攻挥空(离馒头之神Boss太远)");
        }

        // 摔打冲击波波及玩家身边的小兵(即使没够到 Boss 也能拍死小兵)
        foreach (var m in Minions)
        {
            if (!m.Dead && Math.Abs(m.X - p.X) < 240)
                DamageMinion(m, 40);
        }
    }

    private void TrySkill()
    {
        var p = Player;
        if (p.SkillCd > 0 || p.SkillAnim > 0) return;
        p.SkillAnim = 0.3f;
        p.SkillCd = SkillCdTime;
        // 朝向由移动决定(UpdatePlayer 中已按移动方向更新 FacingRight),消毒剂跟随玩家面朝方向
        float dir = p.FacingRight ? 1 : -1;
        Sprays.Add(new SprayWave { X = p.X + dir * 30, Y = p.Y - 60, Vx = 700 * dir });
        SpawnSpray(p.X + dir * 20, p.Y - 60, 6);
        SoundFx.Hit();
        Log.Info($"使用小技能:喷消毒剂(方向 {(p.FacingRight ? "右" : "左")})");
    }

    private void TryUltimate()
    {
        var p = Player;
        if (p.UltCd > 0 || p.UltAnim > 0 || Boss.Dead) return;
        float dist = Math.Abs(Boss.X - p.X);
        if (dist > 300)
        {
            AddText(p.X, p.Y - 140, "太远了!", Color.FromArgb(255, 200, 180), false);
            Log.Info("大技能:距离太远,未能咬到");
            return;
        }
        p.FacingRight = Boss.X > p.X;
        p.UltAnim = 0.5f;
        p.UltCd = UltimateCdTime;
        BossDamage(UltimateDamage, "大快朵颐");
        Boss.Stun = 1.6f;
        Boss.HitFlash = 0.15f;

        // 这一口的冲击把周围的小兵也崩掉了
        foreach (var m in Minions)
        {
            if (!m.Dead && Math.Abs(m.X - p.X) < 300)
                DamageMinion(m, 50);
        }

        int healed = Math.Min(UltimateHeal, p.MaxHp - p.Hp);
        if (healed > 0)
        {
            p.Hp += healed;
            AddText(p.X, p.Y - 165, $"+{healed}", Color.FromArgb(130, 255, 150), false);
            SpawnHeal(p.X, p.Y - 130, 8);
        }

        Bubble = new SpeechBubble { X = p.X, Y = p.Y - 185, Text = "有股淡淡的细菌味,还有股鸡肉味", Life = 3.2f };
        SpawnCrumbs(Boss.X, Boss.Y - 50, 26);
        Shake = Math.Max(Shake, 16);
        SoundFx.Big();
        Log.Info($"使用大技能:吃了一口!伤害{UltimateDamage},回血{healed},台词「有股淡淡的细菌味,还有股鸡肉味」");
    }

    // ================= 馒头 Boss =================

    private void UpdateBoss(float dt)
    {
        var b = Boss;
        b.AnimT += dt;
        b.HitFlash = Math.Max(0, b.HitFlash - dt);
        b.Bounce = Math.Max(0, b.Bounce - dt * 400);

        if (b.Stun > 0)
        {
            b.Stun -= dt;
            return; // 被吃了一口,晕着呢
        }

        b.SummonCd -= dt;
        b.MoldCd -= dt;
        b.FallCd -= dt;

        switch (b.Action)
        {
            case BossAction.None:
                if (b.SummonCd <= 0) StartTelegraph(BossAction.TelegraphSummon, 0.55f, "准备召唤脆脆馒头小兵");
                else if (b.MoldCd <= 0) StartTelegraph(BossAction.TelegraphMold, 0.5f, "准备释放霉菌");
                else if (b.FallCd <= 0) StartTelegraph(BossAction.TelegraphFall, 1.15f, "准备从天而降");
                break;
            case BossAction.TelegraphSummon:
                b.Telegraph -= dt;
                if (b.Telegraph <= 0) { DoSummon(); b.Action = BossAction.None; }
                break;
            case BossAction.TelegraphMold:
                b.Telegraph -= dt;
                if (b.Telegraph <= 0) { DoMold(); b.Action = BossAction.None; }
                break;
            case BossAction.TelegraphFall:
                b.Telegraph -= dt;
                if (b.Telegraph <= 0) { DoFall(); b.Action = BossAction.None; }
                break;
        }

        // 热腾腾的蒸汽
        if (_rng.NextDouble() < dt * 3)
            Particles.Add(new Particle
            {
                X = Boss.X + Rng(-50, 50), Y = Boss.Y - 190 - Boss.Bounce,
                Vx = Rng(-10, 10), Vy = Rng(-70, -40),
                Life = 1.4f, MaxLife = 1.4f, Size = Rng(6, 11),
                Color = Color.FromArgb(200, 255, 250, 240), Type = 2,
            });
    }

    private void StartTelegraph(BossAction action, float duration, string what)
    {
        Boss.Action = action;
        Boss.Telegraph = duration;
        Log.Info($"馒头之神Boss{what}(前摇 {duration:0.00}s)");
    }

    private void DoSummon()
    {
        int n = Difficulty.MinionCount;
        for (int i = 0; i < n; i++)
        {
            float side = _rng.Next(2) == 0 ? -1 : 1;
            Minions.Add(new Minion
            {
                X = Math.Clamp(Boss.X + side * Rng(200, 320), 50, 1230),
                Hp = Difficulty.MinionHp,
                MaxHp = Difficulty.MinionHp,
            });
        }
        Boss.SummonCd = Difficulty.SummonCd;
        SpawnSpores(Boss.X - 30, Boss.Y - 110, 14);
        SoundFx.Big();
        Log.Info($"馒头之神Boss召唤了{n}个脆脆馒头小兵(小兵HP {Difficulty.MinionHp})");
    }

    private void DoMold()
    {
        int n = Difficulty.MoldCount;
        float center = Math.Clamp(Player.X + Rng(-140, 140), 80, 1200);
        for (int i = 0; i < n; i++)
        {
            float tx = Math.Clamp(center + (i - (n - 1) / 2f) * 110 + Rng(-30, 30), 60, 1220);
            float sx = Boss.X - 60;
            float sy = Boss.Y - 100;
            const float T = 0.9f;
            Blobs.Add(new MoldBlob
            {
                X = sx, Y = sy,
                Vx = (tx - sx) / T,
                Vy = -700 * T, // 与重力 1400 配合的抛物线
            });
        }
        Boss.MoldCd = Difficulty.MoldCd;
        SoundFx.Big();
        Log.Info($"馒头之神Boss喷出{n}团霉菌(落地成毒区,持续伤害 {Difficulty.MoldDps}/跳)");
    }

    private void DoFall()
    {
        Boss.FallTargetX = Math.Clamp(Player.X, 150, 1130);
        Falling.Add(new FallingMantou { X = Boss.FallTargetX });
        Boss.FallCd = Difficulty.FallCd;
        SoundFx.Big();
        Log.Info($"馒头之神Boss从天而降!目标X={Boss.FallTargetX:F0}(伤害 {Difficulty.FallDamage})");
    }

    // ================= 实体更新 =================

    private void UpdateMinions(float dt)
    {
        foreach (var m in Minions)
        {
            if (m.Dead) continue;
            m.HitFlash = Math.Max(0, m.HitFlash - dt);
            m.SpawnT += dt;
            m.HopT += dt;
            float dir = Player.X > m.X ? 1 : -1;
            m.X += dir * Difficulty.MinionSpeed * dt;
            m.X = Math.Clamp(m.X, 40, 1240);
            if (Math.Abs(m.X - Player.X) < 38 && Math.Abs(m.Y - Player.Y) < 85)
            {
                PlayerDamage(Difficulty.MinionDmg, "脆脆馒头小兵");
                m.X -= dir * 70;
                m.X = Math.Clamp(m.X, 40, 1240);
            }
        }
        Minions.RemoveAll(m => m.Dead);
    }

    private void UpdateBlobs(float dt)
    {
        foreach (var bl in Blobs.ToList())
        {
            if (bl.Dead)
            {
                Blobs.Remove(bl);
                continue;
            }
            bl.Vy += 1400 * dt;
            bl.X += bl.Vx * dt;
            bl.Y += bl.Vy * dt;
            if (bl.Y >= GameConst.GroundY - 12)
            {
                Blobs.Remove(bl);
                Puddles.Add(new Puddle { X = bl.X });
                SpawnSplat(bl.X, GameConst.GroundY);
                Log.Info($"霉菌落地形成毒区 X={bl.X:F0}");
            }
        }
    }

    private void UpdatePuddles(float dt)
    {
        _puddleTick -= dt;
        foreach (var p in Puddles.ToList())
        {
            p.Life -= dt;
            if (p.Life <= 0)
            {
                Puddles.Remove(p);
                continue;
            }
            if (_puddleTick <= 0 && Player.OnGround && Math.Abs(Player.X - p.X) < 75)
            {
                PlayerDamage(Difficulty.MoldDps, "霉菌毒区");
                _puddleTick = 0.6f;
            }
        }
        if (_puddleTick < 0) _puddleTick = 0;
    }

    private void UpdateFalling(float dt)
    {
        foreach (var f in Falling.ToList())
        {
            if (f.Landed)
            {
                f.LandT -= dt;
                if (f.LandT <= 0) Falling.Remove(f);
                continue;
            }
            f.Warn -= dt;
            if (f.Warn <= 0)
            {
                if (f.Y < -200) f.Y = -260;
                f.Vy += 2400 * dt;
                f.Y += f.Vy * dt;
                if (f.Y >= GameConst.GroundY - 10)
                {
                    f.Landed = true;
                    f.LandT = 0.55f;
                    SpawnDust(f.X, GameConst.GroundY, 16);
                    Shake = Math.Max(Shake, 10);
                    if (Math.Abs(Player.X - f.X) < 175)
                        PlayerDamage(Difficulty.FallDamage, "天降馒头");
                }
            }
        }
    }

    private void UpdateSprays(float dt)
    {
        foreach (var s in Sprays.ToList())
        {
            s.Life += dt;
            s.X += s.Vx * dt;

            if (_rng.NextDouble() < 0.6)
                Particles.Add(new Particle
                {
                    X = s.X, Y = s.Y + Rng(-42, 42),
                    Vx = s.Vx * 0.35f + Rng(-30, 30), Vy = Rng(-45, 45),
                    Life = 0.35f, MaxLife = 0.35f, Size = Rng(3, 6),
                    Color = Color.FromArgb(170, 220, 255), Type = 4,
                });

            if (!s.HitBoss && !Boss.Dead &&
                Math.Abs(s.X - Boss.X) < s.W / 2 + 120 && Math.Abs(s.Y - (Boss.Y - 100)) < 130)
            {
                s.HitBoss = true;
                BossDamage(SkillDamage, "消毒剂");
                Boss.HitFlash = 0.1f;
            }

            foreach (var m in Minions)
            {
                if (!m.Dead && Math.Abs(m.X - s.X) < s.W / 2 + 30 && Math.Abs(m.Y - s.Y) < 95)
                    DamageMinion(m, 50);
            }

            foreach (var bl in Blobs.ToList())
            {
                if (!bl.Dead && Math.Abs(bl.X - s.X) < s.W / 2 + 24 && Math.Abs(bl.Y - s.Y) < 65)
                {
                    bl.Dead = true;
                    SpawnSpores(bl.X, bl.Y, 6);
                    Log.Info("消毒剂在半空消灭了一团霉菌");
                }
            }

            foreach (var p in Puddles.ToList())
            {
                if (Math.Abs(p.X - s.X) < s.W / 2 + 70)
                {
                    Puddles.Remove(p);
                    SpawnSpores(p.X, GameConst.GroundY - 6, 8);
                    Log.Info("消毒剂清除了一块毒区");
                }
            }

            if (s.Life > 1.4f || s.X < -200 || s.X > 1480) Sprays.Remove(s);
        }
    }

    private void UpdatePickups(float dt)
    {
        foreach (var h in Pickups.ToList())
        {
            h.Life -= dt;
            if (h.Life <= 0)
            {
                Pickups.Remove(h);
                continue;
            }
            if (!Player.Dead && Math.Abs(Player.X - h.X) < 40 && Math.Abs(Player.Y - h.Y) < 60)
            {
                int healed = Math.Min(h.Heal, Player.MaxHp - Player.Hp);
                Player.Hp += healed;
                Pickups.Remove(h);
                AddText(h.X, h.Y - 80, $"+{healed}", Color.FromArgb(140, 240, 160), false);
                for (int i = 0; i < 8; i++)
                    Particles.Add(new Particle
                    {
                        X = h.X + Rng(-12, 12), Y = h.Y - 20,
                        Vx = Rng(-60, 60), Vy = Rng(-150, -40),
                        Life = 0.7f, MaxLife = 0.7f, Size = Rng(3, 6),
                        Color = Color.FromArgb(140, 240, 160), Type = 5,
                    });
                SoundFx.Hit(); // 拾取音效
                Log.Info($"拾取细菌,回复{healed}点生命(剩余HP {Player.Hp}/{Player.MaxHp})");
            }
        }
    }

    private void CheckBossContact()
    {
        if (Boss.Dead || Player.Dead) return;
        if (Math.Abs(Player.X - Boss.X) < 105 && Math.Abs(Player.Y - Boss.Y) < 115)
            PlayerDamage(Difficulty.ContactDamage, "馒头之神Boss本体");
    }

    // ================= 伤害与胜负 =================

    private void BossDamage(int amount, string label)
    {
        if (Boss.Dead) return;
        Boss.Hp = Math.Max(0, Boss.Hp - amount);
        AddText(Boss.X + Rng(-24, 24), Boss.Y - 160 - Boss.Bounce,
            $"-{amount}", Color.FromArgb(255, 224, 130), amount >= 100);
        Log.Info($"对馒头之神Boss造成{amount}点伤害({label}) 剩余HP {Boss.Hp}/{Boss.MaxHp}");
        if (Boss.Hp <= 0)
        {
            Boss.Dead = true;
            foreach (var m in Minions)
            {
                if (!m.Dead)
                {
                    m.Dead = true;
                    SpawnCrumbs(m.X, m.Y - 20, 6);
                }
            }
            Minions.RemoveAll(m => m.Dead);
            foreach (var bl in Blobs) SpawnSpores(bl.X, bl.Y, 4);
            Blobs.Clear();
            SpawnCrumbs(Boss.X, Boss.Y - 80, 90);
            Shake = Math.Max(Shake, 22);
            SoundFx.Win();
            Log.Info("馒头之神Boss被击败了!玩家胜利");
        }
    }

    private void DamageMinion(Minion m, int amount)
    {
        if (m.Dead) return;
        m.Hp -= amount;
        m.HitFlash = 0.12f;
        if (m.Hp <= 0)
        {
            m.Dead = true;
            SpawnCrumbs(m.X, m.Y - 20, 8);
            if (_rng.NextDouble() < 0.55)
            {
                Pickups.Add(new HealPickup { X = m.X, Y = GameConst.GroundY });
                Log.Info("脆脆馒头小兵掉下了一个细菌");
            }
            Log.Info($"消灭了一个脆脆馒头小兵(位置 {m.X:F0})");
        }
    }

    private void PlayerDamage(int amount, string source)
    {
        var p = Player;
        if (p.Dead || p.Invuln > 0 || amount <= 0) return;
        p.Hp = Math.Max(0, p.Hp - amount);
        p.Invuln = 0.9f;
        p.HurtAnim = 0.35f;
        AddText(p.X, p.Y - 140, $"-{amount}", Color.FromArgb(255, 125, 115), false);
        float dir = p.X < Boss.X ? -1 : 1;
        p.Vx = dir * 330;
        if (p.OnGround)
        {
            p.Vy = -270;
            p.OnGround = false;
        }
        Shake = Math.Max(Shake, 5);
        SoundFx.Hurt();
        Log.Info($"玩家受到{amount}点伤害({source}) 剩余HP {p.Hp}/{p.MaxHp}");
        if (p.Hp <= 0)
        {
            p.Dead = true;
            p.HurtAnim = 1.0f;
            SoundFx.Lose();
            Log.Info("玩家阵亡,馒头之神Boss获胜");
        }
    }

    // ================= 粒子/文字工具 =================

    private void UpdateParticles(float dt)
    {
        foreach (var p in Particles.ToList())
        {
            p.Life -= dt;
            if (p.Life <= 0)
            {
                Particles.Remove(p);
                continue;
            }
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Rot += p.RotSpeed * dt;
            switch (p.Type)
            {
                case 0: p.Vy += 700 * dt; break;              // 馒头渣
                case 1: p.Vy += 200 * dt; break;              // 尘土
                case 2: p.Vy -= 55 * dt; break;               // 蒸汽
                case 3: p.Vy += 300 * dt; p.Vx *= 0.98f; break; // 孢子
                case 5: p.Vy -= 120 * dt; break;              // 治愈
            }
        }
    }

    private void UpdateTexts(float dt)
    {
        foreach (var t in Texts.ToList())
        {
            t.Life -= dt;
            t.Y -= 42 * dt;
            if (t.Life <= 0) Texts.Remove(t);
        }
    }

    private float Rng(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    private void AddText(float x, float y, string text, Color c, bool big) =>
        Texts.Add(new FloatText { X = x, Y = y, Text = text, Color = c, Big = big });

    private void SpawnCrumbs(float x, float y, int n)
    {
        for (int i = 0; i < n; i++)
            Particles.Add(new Particle
            {
                X = x + Rng(-30, 30), Y = y + Rng(-20, 20),
                Vx = Rng(-260, 260), Vy = Rng(-420, -60),
                Life = Rng(0.6f, 1.5f), MaxLife = 1.5f,
                Size = Rng(3, 7), Rot = Rng(0, 360), RotSpeed = Rng(-400, 400),
                Color = _rng.Next(2) == 0
                    ? Color.FromArgb(217, 154, 61)
                    : Color.FromArgb(190, 132, 52),
                Type = 0,
            });
    }

    private void SpawnDust(float x, float y, int n)
    {
        for (int i = 0; i < n; i++)
            Particles.Add(new Particle
            {
                X = x + Rng(-60, 60), Y = y + Rng(-10, 4),
                Vx = Rng(-180, 180), Vy = Rng(-140, -20),
                Life = Rng(0.4f, 0.9f), MaxLife = 0.9f,
                Size = Rng(5, 11), Color = Color.FromArgb(190, 200, 180, 160), Type = 1,
            });
    }

    private void SpawnSpores(float x, float y, int n)
    {
        for (int i = 0; i < n; i++)
            Particles.Add(new Particle
            {
                X = x + Rng(-12, 12), Y = y + Rng(-10, 10),
                Vx = Rng(-90, 90), Vy = Rng(-160, 30),
                Life = Rng(0.5f, 1.1f), MaxLife = 1.1f,
                Size = Rng(2, 5), Color = Color.FromArgb(96, 158, 74), Type = 3,
            });
    }

    private void SpawnSplat(float x, float y)
    {
        for (int i = 0; i < 10; i++)
            Particles.Add(new Particle
            {
                X = x + Rng(-26, 26), Y = y + Rng(-6, 0),
                Vx = Rng(-160, 160), Vy = Rng(-260, -40),
                Life = Rng(0.4f, 0.8f), MaxLife = 0.8f,
                Size = Rng(3, 7), Color = Color.FromArgb(96, 158, 74), Type = 3,
            });
    }

    private void SpawnSpray(float x, float y, int n)
    {
        for (int i = 0; i < n; i++)
            Particles.Add(new Particle
            {
                X = x, Y = y + Rng(-30, 30),
                Vx = Rng(80, 240) * (Player.FacingRight ? 1 : -1), Vy = Rng(-60, 60),
                Life = 0.3f, MaxLife = 0.3f, Size = Rng(3, 6),
                Color = Color.FromArgb(170, 220, 255), Type = 4,
            });
    }

    private void SpawnHeal(float x, float y, int n)
    {
        for (int i = 0; i < n; i++)
            Particles.Add(new Particle
            {
                X = x + Rng(-14, 14), Y = y + Rng(-10, 10),
                Vx = Rng(-30, 30), Vy = Rng(-120, -40),
                Life = Rng(0.6f, 1.2f), MaxLife = 1.2f,
                Size = Rng(4, 7), Color = Color.FromArgb(130, 255, 150), Type = 5,
            });
    }

    // ================= 自动测试钩子(仅 -autotest 生效) =================

    public void DebugForceSkill(string name)
    {
        if (!Autotest) return;
        switch (name)
        {
            case "summon": DoSummon(); break;
            case "mold": DoMold(); break;
            case "fall": DoFall(); break;
        }
    }

    public void DebugSetBossHp(int hp)
    {
        if (!Autotest) return;
        Boss.Hp = Math.Clamp(hp, 0, Boss.MaxHp);
        Log.Info($"[AUTOTEST] 设置馒头之神BossHP={Boss.Hp}");
    }

    public void DebugSetPlayerHp(int hp)
    {
        if (!Autotest) return;
        Player.Hp = Math.Clamp(hp, 0, Player.MaxHp);
        Log.Info($"[AUTOTEST] 设置玩家HP={Player.Hp}");
    }

    public void DebugTeleportNearBoss()
    {
        if (!Autotest) return;
        Player.X = Boss.X - 170;
        Player.FacingRight = true;
        Log.Info("[AUTOTEST] 玩家传送至馒头之神Boss跟前");
    }

    public void DebugSetPlayerX(float x)
    {
        if (!Autotest) return;
        Player.X = Math.Clamp(x, 40, GameConst.ScreenW - 40);
        Log.Info($"[AUTOTEST] 设置玩家X={Player.X:F0}");
    }

    public void DebugSpawnPickup(float x)
    {
        if (!Autotest) return;
        Pickups.Add(new HealPickup { X = x, Y = GameConst.GroundY });
        Log.Info($"[AUTOTEST] 放置细菌 X={x:F0}");
    }
}
