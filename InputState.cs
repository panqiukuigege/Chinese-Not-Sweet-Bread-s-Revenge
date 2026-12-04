namespace MantouRevenge;

/// <summary>键盘输入状态:按键按住集合 + 本帧刚按下集合,并按配置解析动作。</summary>
internal class InputState
{
    private readonly HashSet<Keys> _down = new();
    private readonly HashSet<Keys> _just = new();

    /// <summary>每帧开始调用,清空"本帧刚按下"集合。</summary>
    public void BeginFrame() => _just.Clear();

    public void KeyDown(Keys k)
    {
        if (!_down.Contains(k)) _just.Add(k);
        _down.Add(k);
    }

    public void KeyUp(Keys k) => _down.Remove(k);

    public void Reset()
    {
        _down.Clear();
        _just.Clear();
    }

    public bool Pressed(string action) => _just.Contains(ConfigManager.GetKey(action));
    public bool Held(string action) => _down.Contains(ConfigManager.GetKey(action));
    public bool IsDown(Keys k) => _down.Contains(k);
}
