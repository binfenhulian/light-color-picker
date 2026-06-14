# 轻量拾色器 · LightColorPicker

> 一个为**多扩展屏**设计的极简 Windows 拾色器。专治混合缩放下取色"位置对不准"。
> A tiny Windows color picker built to be accurate across **multiple monitors with mixed DPI scaling**.

![platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6)
![framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![size](https://img.shields.io/badge/exe-~36%20KB-brightgreen)
![license](https://img.shields.io/badge/license-MIT-blue)

## 为什么做这个

市面上很多拾色器在"主屏 150% + 副屏 100%"这类**每块屏缩放不一样**的多屏环境下，取到的颜色和鼠标实际位置对不上，越往副屏偏得越多。

根因是 **DPI 感知没做对**。本工具：

- manifest 声明 **Per-Monitor V2** + 启动时再调用一次 `SetProcessDpiAwarenessContext` 双保险；
- 全程用**物理像素坐标**跨整个虚拟桌面取色。

所以无论各屏缩放比例如何，**鼠标在哪取的就是哪**，每块屏都跟手。

## 功能

- 🎯 屏幕任意位置取色，实时**放大镜**对准单个像素（中心像素带十字标记）
- 📋 取色即**自动复制**到剪贴板，格式可选 **HEX / RGB / HSL**
- 🕘 **历史记录**（最近 16 个颜色，重启保留），点历史色块可重新复制
- ⌨️ 全局快捷键 **Alt+C** 直接取色（仅取色，不唤起窗口）
- 🔔 **托盘常驻**，双击托盘图标打开色值面板
- 🚀 可选**开机自启**
- 🪶 单文件 **~36 KB**，免安装、免运行时（依赖 Win10/11 自带的 .NET Framework 4.8）

## 下载使用

到 [Releases](https://github.com/binfenhulian/light-color-picker/releases) 下载 `LightColorPicker.exe`，双击即可运行（常驻托盘，不弹主窗口）。

- **取色**：按 `Alt+C`，或托盘右键 →「取色」，或面板上的取色按钮。
  进入后移动鼠标 → **左键**确定（自动复制）→ **右键 / Esc** 取消。
- **面板**：双击托盘图标，或托盘右键 →「显示面板」。
- **复制格式**：托盘右键 →「复制格式」切 HEX / RGB / HSL。
- **开机自启 / 退出**：托盘右键菜单。

> Alt+C 偶尔会与个别软件的菜单助记键冲突。若某程序内不灵，用托盘菜单或面板取色即可。

## 从源码构建

无需安装 .NET SDK —— 直接用 **Windows 自带**的 .NET Framework 编译器：

```powershell
.\build.ps1
```

`build.ps1` 调用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 编译，
产出单文件 `LightColorPicker.exe`，并自动生成/嵌入图标（见 `generate-icon.ps1`）。
DPI 感知由 `src/app.manifest`（PerMonitorV2）+ 运行时 API 双保险。

## 项目结构

| 文件 | 职责 |
| --- | --- |
| `src/Program.cs` | 入口、单实例、DPI 初始化 |
| `src/TrayContext.cs` | 托盘、菜单、全局快捷键、流程编排 |
| `src/PickSession.cs` | 取色交互（鼠标钩子 + 放大镜 + 跨屏物理像素取色） |
| `src/MagnifierForm.cs` | 跟随鼠标的放大镜窗口 |
| `src/ColorPanelForm.cs` | 色值面板（HEX/RGB/HSL + 历史） |
| `src/ColorUtils.cs` | 颜色格式转换 |
| `src/Settings.cs` | 配置/历史持久化、开机自启 |
| `src/Native.cs` | Win32 P/Invoke |
| `src/app.manifest` | PerMonitorV2 DPI 声明 |

## License

[MIT](LICENSE) © binfenhulian
