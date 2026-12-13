<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/thsuki3/LunaIME/main/logo/luna-white.svg">
    <img src="https://raw.githubusercontent.com/thsuki3/LunaIME/main/logo/luna-black.svg" alt="Luna 月牙" width="72">
  </picture>
</p>

<h1 align="center">Luna 输入法</h1>

<p align="center">一款基于 Rime 的 Windows 中文全拼输入法。</p>

<p align="center">
  <a href="https://github.com/thsuki3/LunaIME/releases/download/v1.0.0-beta.3/LunaIME-1.0.0-beta.3-Windows-x64.zip"><strong>下载 Beta 3 · Windows x64</strong></a>
  &nbsp; · &nbsp;
  <a href="https://github.com/thsuki3/LunaIME/releases/tag/v1.0.0-beta.3">更新说明与校验值</a>
</p>

我想做一款装好就能用、平时尽量少打扰人的输入法。Luna 把常用设置收进任务栏的一枚月牙里。打字时，光标旁只留下一行候选词。

## 试试这样打

| 输入 | 看看候选栏 |
| --- | --- |
| `tin` | 少打一个 `g`，也能找到「挺」 |
| `yiduluanhui` | 已读乱回 |
| `shenzhenbeizhan` | 深圳北站 |
| `babailifenhuixiazhi` | 八百里分麾下炙 |
| `shengqi` | 空格选「生气」，按 `5` 选 😡 |

全拼转换、拼写纠错、候选排序和 Emoji 联想都在本机完成，日常打字无需联网。个人词库会影响候选顺序。

## 安装与使用

支持 **Windows 10 / 11 x64**。Beta 3 尚未签名，请从本仓库的 [Releases](https://github.com/thsuki3/LunaIME/releases) 下载安装包，并核对同页的 `SHA256SUMS.txt`。

1. 下载文件名以 `Windows-x64.zip` 结尾的附件，解压后运行 `LunaSetup.exe`。GitHub 自动生成的 `Source code` 压缩包仅供开发使用。
2. 安装包内含小狼毫（Weasel 0.17.4）。首次安装这个系统组件时，Windows 会请求管理员权限。无需另装 .NET 或 Python。
3. 按 `Win + 空格`，选择「Luna」或「小狼毫」。轻按 `Shift` 切换中英文。

点击任务栏通知区域的月牙，可以设置开机自启动、切换繁体输入、重新部署或打开用户目录。

> **已经在用小狼毫？** 请先备份原用户目录，通常位于 `%APPDATA%\Rime`。Luna 会复用 0.17.4，将当前账户切换到独立的用户目录。遇到版本或配置冲突时，请保留原文件。

<details>
<summary>从旧版升级，或卸载 Luna</summary>

从 Beta 1 或 Beta 2 升级时，请先关闭设置、退出托盘，在 Windows 的「已安装的应用」中卸载旧版 Luna。保留小狼毫和个人目录，再安装新版。

卸载 Luna 时，程序会尝试恢复原来的 Rime 目录指向。系统共用的小狼毫和个人词库会保留。Luna 的用户目录位于 `%APPDATA%\LunaNativeBeta\Profile`。

</details>

## 反馈与开发

遇到缺词或候选排序问题，欢迎[提交 Issue](https://github.com/thsuki3/LunaIME/issues)。写下**输入的拼音、想打的词、实际出现的候选**就很有帮助。请勿上传个人词库或完整输入记录。

Beta 3 的原生 C++ 程序、输入方案和打包脚本在 [native/](https://github.com/thsuki3/LunaIME/tree/main/native)。请从[原生版构建说明](https://github.com/thsuki3/LunaIME/blob/main/native/README.md)开始。仓库根目录的 `src/` 和 `build.ps1` 保留了早期 0.3.10 版本。

## 鸣谢

Luna 的第一行候选词，背后有许多人写过的代码、标过的读音和整理过的词条。感谢以下项目的作者、维护者和每一位贡献者。

### 输入引擎与方案

- 感谢 **佛振（Gong Chen / lotem）和 Rime 社区**。[中州韵输入法引擎](https://github.com/rime/librime) 负责把拼音转为候选词，[小狼毫](https://github.com/rime/weasel/tree/0.17.4) 让 Luna 能在 Windows 应用里工作。
- 感谢 **Gong Chen、Patrick 和 Android Pinyin IME 的贡献者**。Luna 的全拼方案改编自 [rime-pinyin-simp](https://github.com/rime/rime-pinyin-simp)，基础词典源自 Android Pinyin IME，默认配置和符号规则沿用了 [rime-prelude](https://github.com/rime/rime-prelude) 的成果。
- 感谢 **lotem 和相关贡献者**。Luna 使用 [Octagram](https://github.com/lotem/librime-octagram) 和[八股文简体语言模型](https://github.com/lotem/rime-octagram-data/tree/hans)，结合上下文对候选词排序。
- 感谢 **hchunhui 和 [librime-lua](https://github.com/hchunhui/librime-lua) 的贡献者**，让 Luna 可以用 Lua 在候选栏里加入 Emoji。感谢 **BYVoid 和 [OpenCC](https://github.com/BYVoid/OpenCC) 的贡献者**提供简繁转换能力。

### 词库与语料

| 项目 | 作者与贡献者 | Luna 用到的内容 |
| --- | --- | --- |
| [雾凇拼音](https://github.com/iDvel/rime-ice) | iDvel 与社区贡献者 | 从基础词库和扩展词库中筛选、合并日常用语与现代词汇 |
| [中华古诗词数据库](https://github.com/chinese-poetry/chinese-poetry) | JackeyGao 与项目贡献者 | 古诗词语料，让熟悉的诗句可以连着打出来 |
| [chinese-xinhua](https://github.com/pwxcoo/chinese-xinhua) | PWXCOO 与项目贡献者 | 成语数据 |
| [china-area-data](https://github.com/airyland/china-area-data) | Airyland 与项目贡献者 | 省、市、区县等地名数据 |

感谢 [NSIS](https://nsis.sourceforge.io/) 项目提供 Windows 安装包制作工具。

也谢谢第一批愿意把 Luna 装到自己电脑上的朋友。你们发来的安装截图、打不出的词和用起来不顺手的地方，让我知道下一版该从哪里改起。

## 许可

第三方代码、词库和模型各自遵循原项目的许可。详见[第三方来源说明](https://github.com/thsuki3/LunaIME/blob/main/native/licenses/NOTICE.txt)和[许可文件与作者名单](https://github.com/thsuki3/LunaIME/tree/main/native/licenses)。
