namespace MantouRevenge;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        bool debug = args.Any(a => a.Equals("-debug", StringComparison.OrdinalIgnoreCase));
        bool autotest = debug && args.Any(a => a.Equals("-autotest", StringComparison.OrdinalIgnoreCase));

        ConfigManager.Init();
        if (debug) ConsoleHelper.EnsureConsole();
        Log.Init(debug, ConfigManager.Dir);
        Log.Info($"「馒头的复仇」v1.0.0 启动 (debug={debug}, autotest={autotest})");
        Log.Info($"配置目录: {ConfigManager.Dir}");

        SoundFx.Enabled = ConfigManager.Config.SoundEnabled;

        try
        {
            Application.Run(new GameForm(debug, autotest));
        }
        catch (Exception ex)
        {
            Log.Error("未处理异常: " + ex);
            MessageBox.Show("游戏发生错误:\n" + ex.Message, "馒头的复仇",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Log.Info("程序退出");
            Log.Close();
        }
    }
}
