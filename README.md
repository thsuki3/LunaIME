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

## 产品的定位与简介：

<img width="532" height="144" alt="QQ_2026-12-14_08-17-04" src="https://github.com/user-attachments/assets/4db030d4-0023-45ca-b92b-748881f6178c" />

目的是平替微软自带的拼音，使用的效果几乎一致，但在此基础上增添了更符合中国宝宝体质的词库，一些自动更正的功能

所有数据都只会留在你的电脑里

轻量运行，后台专用内存实测约 27 MB，支持本地离线输入，无需额外安装 .NET 运行环境。

测试环境为 Windows x64，Luna 1.0 Beta 3，实际占用随使用情况变化

能满足你对轻量，简洁，离线，隐私，以及自定义的需求


<details>
<summary>使用实例</summary>
  
<img width="363" height="73" alt="image" src="https://github.com/user-attachments/assets/680d1d51-4b8c-426e-b7bb-3c85535c8d46" />
（使用时）
<img width="628" height="425" alt="image" src="https://github.com/user-attachments/assets/33def2a0-ccbe-439e-befc-aa010416593b" />
（设置）
<img width="558" height="325" alt="image" src="https://github.com/user-attachments/assets/6692481d-6b74-4067-8f8e-1ceca3a56da1" />
（键盘布局）

</details>

## 安装与使用

请从本仓库的 [Releases](https://github.com/thsuki3/LunaIME/releases) 下载安装包

1. 下载文件解压后运行 `LunaSetup.exe`
2. 安装包内含小狼毫（Weasel 0.17.4）。首次安装这个系统组件时，Windows 会请求管理员权限。无需另装 .NET 或 Python。
3. 按 `Win + 空格`，选择「Luna」或「小狼毫」。轻按 `Shift` 切换中英文。
(PS:若觉得微软拼音碍事，可以用以下流程删除：
windows设置->时间和语言->语言和地区->简体中文<img width="1218" height="168" alt="image" src="https://github.com/user-attachments/assets/2ed4461e-0219-40af-bf0f-e5d7ac8d4979" />
     找到语言选项
   <img width="1239" height="196" alt="image" src="https://github.com/user-attachments/assets/c690674b-b816-4426-8b97-c760b4f439f2" />
     在此处先添加键盘->luna
     然后就可以删掉微软拼音了

点击任务栏通知区域的月牙，可以设置开机自启动、切换繁体输入、重新部署或打开用户目录。

> **已经在用小狼毫？** 请先备份原用户目录，通常位于 `%APPDATA%\Rime`。Luna 会复用 0.17.4，将当前账户切换到独立的用户目录。遇到版本或配置冲突时，请保留原文件。

<details>
<summary>从旧版更新，或卸载 Luna</summary>

更新：先在设置关闭开机自启动，再关闭托盘，然后重新打开新版安装包即可
删除：分两步
     1,先在windows设置->应用->安装的项目->删除luna
     2,windows设置->时间和语言->语言和地区->简体中文<img width="1218" height="168" alt="image" src="https://github.com/user-attachments/assets/2ed4461e-0219-40af-bf0f-e5d7ac8d4979" />
     找到语言选项
     <img width="1214" height="286" alt="image" src="https://github.com/user-attachments/assets/7226f857-9311-4963-91ca-17f073284020" />
     在此处即可删除（若此处已经只剩luna，需要先添加其他键盘，再删除）

</details>

## 版本说明

目前还处于测试版，本着一切从简的原则，未来大概也不会加入特别多的内容。
如果您遇到了什么问题，请联系 q437486554@outlook.com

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

## 开源协议

Luna 采用 GNU General Public License v3.0 开源协议。

你可以自由地使用、学习、修改和分发 Luna，也可以基于 Luna 开发属于自己的输入法。

如果你分发基于 Luna 的衍生作品，请遵守 GPL-3.0 协议，保留相关版权声明，并提供对应的源代码。

本项目使用的第三方组件、词库及其他资源遵循各自的开源许可，详见 第三方许可声明。

希望每个人都能拥有一款真正属于自己的输入法。
