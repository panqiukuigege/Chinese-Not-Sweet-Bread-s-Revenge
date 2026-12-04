using System.Text;

namespace MantouRevenge;

/// <summary>
/// 调试日志:-debug 模式下同时输出到控制台黑窗口与配置目录下的 log 文件。
/// </summary>
internal static class Log
{
    private static readonly object Lock = new();
    private static bool _enabled;
    private static StreamWriter? _file;
    private static string _dir = "";
    private static bool _closed;

    public static string Dir => _dir;

    public static void Init(bool enabled, string configDir)
    {
        _enabled = enabled;
        _dir = configDir;
        if (!_enabled) return;

        try
        {
            CleanupOldLogs(configDir);
            var path = Path.Combine(configDir, $"log_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            _file = new StreamWriter(path, append: false, new UTF8Encoding(false)) { AutoFlush = true };
            _file.WriteLine($"==== 馒头的复仇 调试日志 ====");
            _file.WriteLine($"启动时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _file.WriteLine($"日志文件: {path}");
            _file.WriteLine("");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Log] 初始化日志文件失败: {ex.Message}");
            _file = null;
        }
    }

    private static void CleanupOldLogs(string dir)
    {
        try
        {
            var cutoff = DateTime.Now.AddDays(-14);
            foreach (var f in Directory.GetFiles(dir, "log_*.log"))
            {
                try
                {
                    if (File.GetLastWriteTime(f) < cutoff) File.Delete(f);
                }
                catch { /* 忽略单个文件 */ }
            }
        }
        catch { /* 忽略 */ }
    }

    public static void Info(string message) => Write("INFO ", message);
    public static void Warn(string message) => Write("WARN ", message);
    public static void Error(string message) => Write("ERROR", message);

    private static void Write(string level, string message)
    {
        if (!_enabled || _closed) return;
        lock (Lock)
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] {message}";
            try { _file?.WriteLine(line); } catch { /* 忽略 */ }
            try { Console.WriteLine(line); } catch { /* 忽略 */ }
        }
    }

    public static void Close()
    {
        lock (Lock)
        {
            if (_closed) return;
            _closed = true;
            try { _file?.Flush(); _file?.Dispose(); } catch { /* 忽略 */ }
            _file = null;
        }
    }
}
