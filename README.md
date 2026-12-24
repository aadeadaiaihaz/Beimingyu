# 北溟鱼 · Beimingyu

面向 MOONDROP EDGE 2 的 Windows 耳机控制工具。

当前版本为 **Release 1.0**。作者为 **绘河-Huihe**。代码和非中文的翻译由 AI 生成。

## 功能

- 通过经典蓝牙读取设备信息、电量和设置。
- 切换关闭、通透、基础降噪、抗风噪和自适应模式。
- 读取与切换内置 EQ 预设，编辑并写入五段参数均衡器。
- 调节浅色／深色模式、主题色、背景图片、字体和启动图片／视频。
- 支持简体中文、英语、日语和韩语。保存语言设置后自动重启。
- 用户设置保存在程序目录的 UserSettings.json 中。

## 兼容情况

目标系统为 Windows 10 1809 及以上，当前发行包为 x64。
已使用 EDGE 2 固件 1.2.5 验证蓝牙状态读取、模式切换、预设切换及 PEQ 写入回读。
Windows 10 1809 尚未单独进行真机验证。非中文译文尚未经母语使用者全面校对。

固件 1.2.5 在连接 USB 时会断开蓝牙。USB 音频可由 Windows 使用，USB 独立调音与降噪控制仍待适配。
调试时请先退出手机端水月雨应用，再连接 Windows 蓝牙。设备控制指令可能与其他应用争用连接。

## 下载与使用

安装包和独立卸载工具随版本发布在本仓库的 Releases 中。
安装包默认将程序安装到 E 盘，允许选择其他非 C 盘目录。
卸载后会保留安装目录中的用户设置，便于之后重新安装。
启动视频是否能够播放取决于系统媒体组件和视频编码。

## 从源码构建

需要 Windows 和 .NET 8 SDK。

```powershell
dotnet restore Beimingyu.csproj
dotnet publish Beimingyu.csproj -c Release -o obj/InstallerPayload
```

输出为 obj/InstallerPayload/Beimingyu.exe 和初始 UserSettings.json。
源码中的 UserSettings.json 是空的默认模板，程序会为缺失的设置字段使用默认值。

构建安装包还需要 Inno Setup 6.7.4 或兼容版本，以及其简体中文、日语和韩语语言文件。
中文语言文件从 Inno Setup 项目的 Languages/Unofficial 获取，安装到编译器的 Languages/ChineseSimplified.isl。
编译器下载和语言资源见 [Inno Setup](https://jrsoftware.org/isinfo.php) 与 [语言资源](https://github.com/jrsoftware/issrc/tree/is-6_7_4/Files/Languages)。

```powershell
.\build.ps1 -CompilerPath "E:\Tools\Inno Setup 6\ISCC.exe"
```

该脚本会在 artifacts 中生成独立 EXE、默认设置、安装包和卸载工具。
artifacts、obj、bin 和本地发布目录均由 .gitignore 忽略。

## 发布方式

本仓库按正式版本手动同步源码快照。开发过程中的中间修改可能不会同步到 GitHub。

发布新版本时，更新应用与安装脚本版本，完成构建与验收后提交源码快照，再建立对应的版本标签和 GitHub Release。
将安装包与卸载工具作为 Release 附件上传。源码提交中使用默认设置模板。

## 使用声明

北溟鱼是独立第三方软件，项目方指开发、维护和发布者绘河-Huihe。
设备设置写入可能导致配置异常、设备故障或售后争议，使用前请记录原始设置。
保修及服务资格依适用法律和厂商条款确定，应用内提供完整的使用与获取声明。

项目方免费提供本程序。若有人以购买、激活、解锁或代下载为由收费，请核对来源并保存交易证据。
法律规定不得排除或限制的责任，以及用户法定权利，按适用法律处理。

## 许可与致谢

本项目采用 **PolyForm Noncommercial License 1.0.0**，详见 LICENSE。
项目公开源码并限制商业用途，请在使用、修改或分发前阅读许可原文。
第三方组件及其许可、协议研究参考见 THIRD_PARTY_NOTICES.md。

「水月雨／MOONDROP」「羽翼2／EDGE 2」「Windows」等第三方品牌、商标及相关作品的权利归各自合法权利人所有，许可范围详见 LICENSE 开头的中英文声明。
