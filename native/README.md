# Luna 1.0 Beta 3 · Windows x64

此目录对应 v1.0.0-beta.3。安装程序见 [GitHub Releases](https://github.com/thsuki3/LunaIME/releases/tag/v1.0.0-beta.3)。

在 Windows x64 上安装 Visual Studio 的 C++ 桌面开发工作负载和 Windows SDK。在本目录运行 build.cmd 可生成原生设置程序和托盘。完整输入方案及词典在 profile 目录，文件校验值见 payload.sha256。

完整打包还需 PowerShell、Python 3、默认位置的 Weasel 0.17.4（用于引擎测试）和下列构建输入。

- 将 [Weasel 官方安装包](https://github.com/rime/weasel/releases/download/0.17.4/weasel-0.17.4.0-installer.exe) 保存为 tools/WeaselSetupOfficial.exe。[对应源码及子模块](https://github.com/rime/weasel/tree/0.17.4)。
- 将 [NSIS 3.11](https://downloads.sourceforge.net/project/nsis/NSIS%203/3.11/nsis-3.11.zip) 保存为 tools/nsis.zip，解压到 tools，使编译器位于 tools/nsis-3.11/makensis.exe。
- 在本目录运行 .\package.ps1 完成校验、构建、测试和打包。安装包在 release 目录。

词典已随源码提供，正常构建无需运行 expand.py。若要重新生成增量，取 profile/luna_local.dict.yaml 的前 15810548 字节为 tools/beta1.dict.yaml，另备 [扩展词库](https://github.com/iDvel/rime-ice/blob/main/cn_dicts/ext.dict.yaml) 和 [行政区划](https://github.com/airyland/china-area-data/blob/master/data.json) 到 tools/ext.yaml 与 tools/areas2.json，快照须匹配脚本中的 SHA-256。请参阅[第三方来源及许可](licenses/NOTICE.txt)。
