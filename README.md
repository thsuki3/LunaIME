# LunaIME
🌙Luna输入法！一款基于 Rime 的轻量级 Windows 中文输入法。

## 核心源码 · 0.3.10

本次公开的是 Windows 客户端、托盘程序、Rime 全拼方案和词库构建逻辑。仓库暂未提供安装包、Rime 运行库、完整词库和语言模型，编译产物还不能直接作为系统输入法使用。

- **输入方案**　见 [全拼配置](src/luna_local.schema.yaml) 和 [候选窗配置](src/weasel.custom.yaml)。
- **本地 Emoji 联想**　见 [luna_emoji.lua](src/luna_emoji.lua)，例如输入 shengqi 时可在第五候选位选择 😡。
- **词频与纠错**　见 [优先词表](src/luna_priority.txt)、[词库构建脚本](src/lexicon.py) 和 [客户端纠错逻辑](src/Corrections.cs)。词库脚本需要另备数据源。
- **桌面与托盘**　客户端使用 C# 和 WPF，月牙托盘使用 C++。图标源文件在 [logo](logo/)。

## 编译核心程序

在 Windows x64 上安装 .NET 8 SDK 和 Visual Studio 2022 的「使用 C++ 的桌面开发」工作负载（含 Windows SDK）。在仓库根目录运行以下 PowerShell 命令。

~~~powershell
.\build.ps1
~~~

脚本生成图标、编译客户端与托盘，并检查托盘资源。输出目录为 dist-v0310/。该步骤不会注册系统输入法。

## 致谢与许可

Luna 的全拼方案修改自 [rime-pinyin-simp](https://github.com/rime/rime-pinyin-simp)，保留了上游的 [作者名单](licenses/rime-pinyin-simp-AUTHORS) 和 [Apache 2.0 许可](licenses/rime-pinyin-simp-LICENSE)。该许可适用于相应上游内容，Luna 自有代码的许可尚未指定。

感谢 [librime](https://github.com/rime/librime)、[小狼毫](https://github.com/rime/weasel)、[librime-lua](https://github.com/hchunhui/librime-lua)、[rime-prelude](https://github.com/rime/rime-prelude)、[雾凇拼音](https://github.com/iDvel/rime-ice)、[Octagram](https://github.com/lotem/rime-octagram-data) 和 [OpenCC](https://github.com/BYVoid/OpenCC)。
