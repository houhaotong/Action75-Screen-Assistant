# Action75 键盘屏助手

一款非官方的 Windows 桌面工具，用于给 Action75 键盘屏切换 Wallpaper Engine 壁纸、叠加按键动画和显示大写锁定状态。

## 下载与使用

从 [GitHub Releases](https://github.com/houhaotong/Action75-Screen-Assistant/releases/latest) 下载文件名以 `win-x64.zip` 结尾的压缩包，解压后运行 `Action75 键盘屏助手.exe`。首次启动前，请先连接键盘屏并启动 Wallpaper Engine。

![按键特效页面](docs/effects.jpg)

在「设置」页或托盘右键菜单中勾选「开机自启」，登录 Windows 后助手会自动在托盘运行。双击托盘图标打开窗口，取消勾选即可关闭自启。移动程序后请在新位置重新勾选。

## 功能

- **我的壁纸** 读取本机已下载的工坊、默认和自制壁纸。可按名称、工坊编号或类型搜索，支持场景、视频和网页项目。
- **收藏壁纸** 点击卡片右上角的星标添加或移除。收藏只记录项目路径，取消收藏不会删除文件。
- **按键特效** 提供 6 款动态效果，支持试放与键位校准。
- **状态指示** 提供 8 款 Caps Lock 光效。点击卡片试亮 3 秒，不改变实际大小写状态。
- **小屏音量** 默认静音，可拖动音量滑块。音量通过 Wallpaper Engine 的显示器属性设置下发。
- **连接检测** 未识别到 Action75 USB 键盘时暂停操作和特效，重新接入后自动恢复。

![状态指示页面](docs/indicators.jpg)

### 双屏设置

主屏和 Action75 键盘屏使用扩展模式时，以下三个选项默认开启。可以在「设置」页或托盘右键菜单中分别开关，助手会记住选择。

- **主屏断开保护** 双屏变为仅剩 Action75 时，尝试最小化原主屏上的普通窗口。双屏恢复约两秒后，按原分辨率恢复位置、大小和最大化状态。仅在内存中记录，助手需在关屏前运行。已最小化的窗口、部分游戏和管理员窗口可能不受保护。主屏分辨率改变时仅尝试还原窗口，不套用原坐标。
- **鼠标防越界** 将鼠标限制在主屏。需要操作小屏时，取消勾选即可。
- **隐藏副屏任务栏** 隐藏键盘屏上的任务栏和开始按钮，保留主屏任务栏。

收起到托盘后设置继续生效。正常退出助手后，鼠标限制解除，助手隐藏的任务栏和开始按钮恢复显示。

## 运行条件

- 64 位 Windows 10 或 11，.NET Framework 4.8。使用 Windows 桌面版工具链。
- Action75 USB 键盘（VID_1CA6、PID_1A0B）及 1920 × 720 键盘屏（HIV1230）。
- 使用 Windows 扩展显示模式。目前仅支持一块主屏加一块键盘屏，键盘屏需对应 Wallpaper Engine 的 Monitor1。
- 切换壁纸需要自行安装并启动 Steam 版 Wallpaper Engine。仓库不含播放器、工坊壁纸或音乐。

## 从源码运行

在项目根目录打开 PowerShell，执行以下命令。

```powershell
.\build.ps1
& '.\bin\Action75 键盘屏助手.exe'
```

构建使用 .NET Framework 自带的 x64 C# 编译器，无需下载 NuGet 包。再次编译前，请从系统托盘完全退出助手。窗口右上角的关闭按钮只会隐藏窗口。

建议先启动 Wallpaper Engine，再打开助手。助手优先读取 ACTION75_ENGINE_DIR 环境变量，然后尝试定位正在运行的 wallpaper64.exe 和 Steam 默认安装位置。如果自动检测失败，可在启动前指定安装目录。

```powershell
$env:ACTION75_ENGINE_DIR = 'E:\SteamLibrary\steamapps\common\wallpaper_engine'
& '.\bin\Action75 键盘屏助手.exe'
```

首次使用时，打开「我的壁纸」选择一张已下载的壁纸。需要添加其他库时点击「选择目录」，选择工坊的 431960 目录或包含 project.json 的项目目录。新下载的项目可以通过「刷新」载入。

## 数据与限制

偏好、音量、收藏和校准数据保存在 %LOCALAPPDATA%\FloatDesk。公开版不会写入 Wallpaper Engine 的项目文件夹。早期版本保存在 IceCurrent 的特效设置不会自动迁移。

按键动画在本机轮询 Windows 虚拟键状态。程序不记录输入内容，不向网络发送按键数据。设备检测用于确认键盘已连接，无法区分同时接入的多把键盘所产生的按键事件。退出后，已交给 Wallpaper Engine 播放的壁纸仍会继续运行。

程序使用 [Wallpaper Engine 命令行控制](https://help.wallpaperengine.io/en/functionality/cli.html) 和本机配置文件识别显示器。若检测失败，请检查屏幕编号、分辨率与扩展模式。请避免同时运行会覆盖小屏的其他程序。

## 源码

| 文件 | 用途 |
| --- | --- |
| src/protection.cs | 主屏断开时的窗口记录、最小化和恢复 |
| src/app.cs | 窗口、托盘、显示器检查与壁纸控制 |
| src/library.cs | 壁纸索引、搜索、缩略图和收藏 |
| src/effects.cs | 设备检测、按键动画、指示灯与校准 |
| src/ui.xaml | WPF 界面 |

## 开源许可

本项目采用 [Apache License 2.0](LICENSE)。本项目由社区独立开发，与键盘厂商及 Wallpaper Engine 无官方关联。
