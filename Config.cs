using System.Text.Json;

namespace MantouRevenge;

/// <summary>应用配置(键位绑定等),保存于 %APPDATA%\MiniEggyStudio\Mantou\config.json</summary>
public class AppConfig
{
    public Dictionary<string, string> KeyBindings { get; set; } = new();
    public bool SoundEnabled { get; set; } = true;
    public string LastDifficulty { get; set; } = "中等";
}

/// <summary>配置管理:读取/写入配置文件,键位解析与校验。</summary>
internal static class ConfigManager
{
    public const string MoveLeft = "MoveLeft";
    public const string MoveRight = "MoveRight";
    public const string Jump = "Jump";
    public const string Attack = "Attack";
    public const string Skill = "Skill";
    public const string Ultimate = "Ultimate";

    public static readonly string[] ActionOrder = { MoveLeft, MoveRight, Jump, Attack, Skill, Ultimate };

    public static readonly Dictionary<string, string> ActionNames = new()
    {
        [MoveLeft] = "向左移动",
        [MoveRight] = "向右移动",
        [Jump] = "跳跃",
        [Attack] = "普攻·摔打",
        [Skill] = "小技能·消毒剂",
        [Ultimate] = "大技能·吃一口",
    };

    private static readonly Dictionary<string, Keys> Defaults = new()
    {
        [MoveLeft] = Keys.A,
        [MoveRight] = Keys.D,
        [Jump] = Keys.Space,
        [Attack] = Keys.J,
        [Skill] = Keys.K,
        [Ultimate] = Keys.L,
    };

    public static string Dir { get; private set; } = "";
    public static string FilePath { get; private set; } = "";
    public static AppConfig Config { get; private set; } = new();
    public static string? LastError { get; private set; }

    public static void Init()
    {
        try
        {
            Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MiniEggyStudio", "Mantou");
            Directory.CreateDirectory(Dir);
            FilePath = Path.Combine(Dir, "config.json");
            Load();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            Config = new AppConfig();
        }
    }

    private static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json);
                if (cfg != null)
                {
                    Config = cfg;
                    Config.KeyBindings ??= new Dictionary<string, string>();
                    Config.LastDifficulty = string.IsNullOrWhiteSpace(Config.LastDifficulty) ? "中等" : Config.LastDifficulty;
                    Save(); // 规范化(补全缺失的键位)
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            LastError = $"读取配置文件失败,使用默认配置: {ex.Message}";
        }
        Config = new AppConfig();
        foreach (var kv in Defaults)
            Config.KeyBindings[kv.Key] = kv.Value.ToString();
        Config.LastDifficulty = "中等";
        Save();
    }

    public static void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    /// <summary>读取某动作绑定的按键(配置缺失时回退默认)。</summary>
    public static Keys GetKey(string action)
    {
        if (Config.KeyBindings.TryGetValue(action, out var s) &&
            Enum.TryParse<Keys>(s, out var k) && k != Keys.None)
            return k;
        return Defaults.TryGetValue(action, out var d) ? d : Keys.None;
    }

    /// <summary>校验并写入新键位。返回错误信息,null 表示成功。</summary>
    public static string? SetKey(string action, Keys key)
    {
        if (key == Keys.Escape) return "Esc 为暂停菜单保留键,不能绑定";
        if (!IsBindable(key)) return "该按键不支持绑定";
        foreach (var other in ActionOrder)
        {
            if (other == action) continue;
            if (GetKey(other) == key)
                return $"该按键已被「{ActionNames[other]}」占用";
        }
        Config.KeyBindings[action] = key.ToString();
        Save();
        return null;
    }

    public static bool IsBindable(Keys k)
    {
        return (k >= Keys.A && k <= Keys.Z) ||
               (k >= Keys.D0 && k <= Keys.D9) ||
               k == Keys.Space ||
               k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down ||
               (k >= Keys.F1 && k <= Keys.F12);
    }

    /// <summary>按键显示名(A→A,Space→空格,Left→←...)</summary>
    public static string KeyLabel(Keys k)
    {
        return k switch
        {
            Keys.Space => "空格",
            Keys.Left => "←",
            Keys.Right => "→",
            Keys.Up => "↑",
            Keys.Down => "↓",
            >= Keys.D0 and <= Keys.D9 => ((int)(k - Keys.D0)).ToString(),
            >= Keys.F1 and <= Keys.F12 => k.ToString(),
            >= Keys.A and <= Keys.Z => k.ToString(),
            _ => k.ToString(),
        };
    }
}
