using System.Drawing;

namespace MantouRevenge;

public enum GameState { MainMenu, Playing, Paused, Win, Lose }

public enum PausePage { Menu, Keybind }

/// <summary>Boss 正在做的动作(用于渲染与逻辑)。</summary>
public enum BossAction { None, TelegraphSummon, TelegraphMold, TelegraphFall }

/// <summary>难度定义。</summary>
public class DifficultyInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Desc { get; init; }
    public required int BossHp { get; init; }
    public required int MinionCount { get; init; }
    public required int MinionHp { get; init; }
    public required int MinionDmg { get; init; }
    public required int MoldCount { get; init; }
    public required int MoldDps { get; init; }
    public required int FallDamage { get; init; }
    public required int ContactDamage { get; init; }
    public required float MinionSpeed { get; init; }
    public required float SummonCd { get; init; }
    public required float MoldCd { get; init; }
    public required float FallCd { get; init; }
    public required Color Theme { get; init; }
    public required string ThemeName { get; init; }
}

public static class Difficulties
{
    public static readonly List<DifficultyInfo> All = new()
    {
        new DifficultyInfo
        {
            Id = "easy", Name = "简单", Desc = "它还有点软",
            BossHp = 800, MinionCount = 2, MinionHp = 40, MinionDmg = 8,
            MoldCount = 2, MoldDps = 8, FallDamage = 18, ContactDamage = 8,
            MinionSpeed = 70, SummonCd = 11, MoldCd = 9, FallCd = 14,
            Theme = Color.FromArgb(76, 175, 80), ThemeName = "嫩绿",
        },
        new DifficultyInfo
        {
            Id = "medium", Name = "中等", Desc = "已经硬了",
            BossHp = 1600, MinionCount = 3, MinionHp = 60, MinionDmg = 10,
            MoldCount = 3, MoldDps = 12, FallDamage = 26, ContactDamage = 12,
            MinionSpeed = 85, SummonCd = 9, MoldCd = 7.5f, FallCd = 12,
            Theme = Color.FromArgb(33, 150, 243), ThemeName = "硬蓝",
        },
        new DifficultyInfo
        {
            Id = "hard", Name = "困难", Desc = "脆得掉渣",
            BossHp = 3000, MinionCount = 4, MinionHp = 85, MinionDmg = 13,
            MoldCount = 4, MoldDps = 16, FallDamage = 36, ContactDamage = 16,
            MinionSpeed = 100, SummonCd = 7.5f, MoldCd = 6, FallCd = 10,
            Theme = Color.FromArgb(255, 152, 0), ThemeName = "焦橙",
        },
        new DifficultyInfo
        {
            Id = "extreme", Name = "极限", Desc = "霉菌之王",
            BossHp = 6000, MinionCount = 5, MinionHp = 110, MinionDmg = 16,
            MoldCount = 5, MoldDps = 22, FallDamage = 48, ContactDamage = 20,
            MinionSpeed = 115, SummonCd = 6, MoldCd = 5, FallCd = 8.5f,
            Theme = Color.FromArgb(156, 39, 176), ThemeName = "霉紫",
        },
    };

    public static DifficultyInfo? Find(string id) => All.FirstOrDefault(d => d.Id == id);
}

public class PlayerState
{
    public float X = 200, Y = GameConst.GroundY;
    public float Vx, Vy;
    public bool OnGround = true;
    public bool FacingRight = true;
    public int Hp = 100, MaxHp = 100;
    public float AttackCd, SkillCd, UltCd;
    public float AttackAnim, SkillAnim, UltAnim, HurtAnim;
    public float Invuln;
    public float WalkPhase;
    public bool Dead;
}

public class BossState
{
    public int Hp = 1000, MaxHp = 1000;
    public float X = 950, Y = GameConst.GroundY;
    public float Bounce;         // 被摔打时的弹跳
    public float HitFlash;       // 受击白闪
    public float Stun;           // 眩晕(大技能)
    public float SummonCd = 3.0f, MoldCd = 4.5f, FallCd = 7.0f;
    public BossAction Action = BossAction.None;
    public float Telegraph;      // 前摇剩余
    public float FallTargetX;
    public float AnimT;
    public bool Dead;
}

public class Minion
{
    public float X, Y = GameConst.GroundY;
    public float Vx;
    public float HopT;
    public int Hp;
    public int MaxHp;
    public float HitFlash;
    public bool Dead;
    public float SpawnT;
}

public class HealPickup
{
    public float X, Y;
    public float Life = 8f, MaxLife = 8f;
    public int Heal = 20; // 一个细菌回血量
}

public class MoldBlob
{
    public float X, Y, Vx, Vy;
    public bool Dead;
}

public class Puddle
{
    public float X;
    public float Life = 6, MaxLife = 6;
}

public class FallingMantou
{
    public float X;
    public float Y = -999;
    public float Vy;
    public float Warn = 1.15f;   // 预警剩余(先显示红圈,再落下)
    public bool Landed;
    public float LandT;
}

public class SprayWave
{
    public float X, Y;
    public float W = 90, H = 110;
    public float Vx = 700;
    public float Life;
    public bool HitBoss;
}

public class Particle
{
    public float X, Y, Vx, Vy, Life, MaxLife, Size, Rot, RotSpeed;
    public Color Color;
    public int Type; // 0=渣渣 1=尘土 2=蒸汽 3=孢子 4=喷雾 5=治愈
}

public class FloatText
{
    public float X, Y, Life, MaxLife = 1.0f;
    public string Text = "";
    public Color Color = Color.White;
    public bool Big;
}

public class SpeechBubble
{
    public float X, Y;
    public float Life, MaxLife = 3.2f;
    public string Text = "";
}

public static class GameConst
{
    public const int ScreenW = 1280;
    public const int ScreenH = 720;
    public const float GroundY = 560;
}
