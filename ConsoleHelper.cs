using System.Runtime.InteropServices;
using System.Text;

namespace MantouRevenge;

/// <summary>
/// -debug 模式下给 WinExe 程序分配(或附加)一个控制台黑窗口。
/// </summary>
internal static class ConsoleHelper
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(uint dwProcessId);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleTitleW(string lpConsoleTitle);

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleOutputCP(uint wCodePageID);

    private const uint ATTACH_PARENT_PROCESS = 0xFFFFFFFF;
    private static bool _done;

    /// <summary>确保存在一个控制台窗口(调试黑窗口)。</summary>
    public static void EnsureConsole()
    {
        if (_done) return;
        _done = true;

        // 从 cmd / PowerShell 启动时,继承父进程控制台;否则新开一个黑窗口
        if (GetConsoleWindow() == IntPtr.Zero)
        {
            if (!AttachConsole(ATTACH_PARENT_PROCESS))
                AllocConsole();
        }

        try { SetConsoleOutputCP(65001); } catch { /* 忽略 */ }
        try { SetConsoleTitleW("馒头的复仇 - 调试控制台"); } catch { /* 忽略 */ }

        try
        {
            var stdout = Console.OpenStandardOutput();
            var writer = new StreamWriter(stdout, new UTF8Encoding(false)) { AutoFlush = true };
            Console.SetOut(writer);
            Console.SetError(writer);
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch { /* 忽略 */ }
    }
}
