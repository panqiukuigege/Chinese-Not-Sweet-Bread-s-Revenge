using System.Media;

namespace MantouRevenge;

/// <summary>极简音效:使用系统提示音,可在 config.json 中关闭(SoundEnabled=false)。</summary>
internal static class SoundFx
{
    public static bool Enabled = true;

    private static void Play(SystemSound s)
    {
        if (!Enabled) return;
        try { s.Play(); } catch { /* 无声卡/静默环境,忽略 */ }
    }

    public static void Hit() => Play(SystemSounds.Asterisk);     // 普攻/小技能命中
    public static void Hurt() => Play(SystemSounds.Hand);        // 玩家受伤
    public static void Big() => Play(SystemSounds.Exclamation);  // 大技能/Boss技能
    public static void Win() => Play(SystemSounds.Exclamation);  // 胜利
    public static void Lose() => Play(SystemSounds.Hand);        // 失败
}
