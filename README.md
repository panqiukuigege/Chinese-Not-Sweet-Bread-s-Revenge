# 馒头的复仇

> 放了十天的馒头,回来复仇了!

一款 Windows 平台的 2D 横版动作小游戏。你扮演被馒头记恨的吃货,与一只放了十天的脆脆馒头展开对决。

![主菜单](https://via.placeholder.com/1280x720?text=Mantou+Revenge)

## 游戏玩法

### 主菜单
启动游戏后进入主菜单,可选择 4 种难度:

| 难度 | 馒头生命 | 脆脆小兵 | 霉菌团 | 特点 |
|------|---------|---------|--------|------|
| 简单 | 800 | 2 | 2 | 适合初尝馒头 |
| 中等 | 1600 | 3 | 3 | 馒头开始认真了 |
| 困难 | 3000 | 4 | 4 | 霉菌更多,伤害更高 |
| 极限 | 6000 | 5 | 5 | 这才是放了十天的馒头 |

### 馒头的技能
1. **召唤脆脆小兵** —— 召唤一群脆脆的小兵围攻玩家
2. **释放霉菌** —— 喷出霉菌团,落地形成毒区,持续伤害
3. **馒头从天而降** —— 高高跃起砸向玩家(先有红色预警圈,注意躲避!)

### 玩家的技能
| 技能 | 默认按键 | 效果 |
|------|---------|------|
| 普攻:把馒头摔地上 | `J` | 造成 40 点伤害,近距离小兵一起遭殃 |
| 小技能:喷消毒剂 | `K` | 造成 30 点伤害,消灭小兵和空中的霉菌,清除毒区 |
| 大技能:吃一口 | `L` | 造成 150 点伤害并回复生命,同时发出感叹:「有股淡淡的细菌味,还有股鸡肉味」 |

移动:`A` / `D`;跳跃:`Space`。

### 胜负
- **胜利**:馒头血条归零 → 「你战胜了馒头!」
- **失败**:玩家生命归零 → 「你个菜鸡,这都打不过」

胜负画面下均可选择 **返回主菜单** 或 **退出游戏**。

## 操作

| 按键 | 功能 |
|------|------|
| `Esc` | 暂停游戏 / 打开菜单 |
| `↑` `↓` `←` `→` / `W` `A` `S` `D` | 菜单导航 / 移动 |
| `Enter` / `Space` | 确认 |
| 鼠标 | 点击菜单按钮 |

暂停菜单包含:**返回游戏**、**键位绑定**(自定义 6 个动作按键)、**返回主菜单**、**退出游戏**。游戏窗口失焦时自动暂停。

## 配置文件

仅支持 Windows。配置文件与日志保存在:

```
%APPDATA%\MiniEggyStudio\Mantou\
├── config.json          # 键位 / 音效开关 / 上次难度
└── log_*.log            # 调试日志(-debug 模式)
```

## 调试模式

启动时附加 `-debug` 参数:

```
馒头的复仇.exe -debug
```

调试模式会额外打开一个黑色控制台窗口,实时输出日志,并将完整日志写入配置文件目录。

附加 `-autotest`(需配合 `-debug`)可运行内置自动化测试脚本,自动走完「主菜单 → 战斗 → 暂停/键位 → 胜利 → 失败」全流程,并将 9 张截图保存到 `%APPDATA%\MiniEggyStudio\Mantou\screenshots\`。

## 从源码构建

仅支持 Windows。需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)(或更高版本)。

```powershell
# Debug 构建(输出到 bin\Debug\net8.0-windows\)
dotnet build -c Debug

# 发布单文件自包含 exe(输出到 publish\,62MB,无需安装 .NET 即可运行)
dotnet publish -c Release -r win-x64 --self-contained `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o publish
```

> 注:发布目录中除 exe 外还有 5 个 WPF/WinForms 原生 DLL(D3DCompiler_47_cor3.dll 等),这是 .NET 单文件发布的正常产物,须与 exe 放在同一目录。

## 项目结构

```
MantouRevenge/
├── Program.cs           # 入口:参数解析、控制台、日志初始化
├── GameForm.cs          # 窗体:状态机、输入处理、自动测试脚本
├── Renderer.cs          # 全部 GDI+ 矢量绘制(无外部图片素材)
├── GameWorld.cs         # 战斗逻辑:伤害、技能、AI、物理
├── Entities.cs          # 实体与常量定义
├── Config.cs            # 配置文件读写、键位绑定
├── InputState.cs        # 按键状态封装
├── UI.cs                # 按钮与各界面布局
├── Sound.cs             # 系统提示音音效
├── Log.cs               # 文件/控制台日志
├── ConsoleHelper.cs     # 附加/分配控制台窗口
├── icon.ico             # 程序图标(由 gen_icon.py 生成)
├── gen_icon.py          # 图标生成脚本(需要 Pillow)
└── MantouRevenge.csproj
```

游戏画面全部由 GDI+ 矢量绘制,零外部素材、零 NuGet 依赖。

## 许可

[MIT License](LICENSE) —— 开源,可自由使用、修改、分发。

© 2025 MiniEggyStudio
