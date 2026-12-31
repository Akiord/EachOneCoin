# 第三方与素材来源说明

根目录 [MIT 许可证](LICENSE)适用于 Eachone 贡献者有权授权的项目原创代码及 AI 生成素材，范围见 [README](README.md#项目与协作)。第三方软件、字体和素材各自遵循其许可。下表是当前仓库的排查记录，不代表已经完成全部素材的权利核验，也不替代原许可证。

## 音效和图像

感谢 [Kenney](https://kenney.nl/) 提供的素材。以下目录的本地许可证文件标明 Creative Commons Zero（CC0 1.0）：

| 素材包 | 仓库位置及原声明 |
| --- | --- |
| Emotes | [License.txt](Assets/Media/kenney_emotes-pack/License.txt) |
| Impact Sounds | [License.txt](Assets/Media/kenney_impact-sounds/License.txt) |
| Input Prompts | [License.txt](Assets/Media/kenney_input-prompts_1.5/License.txt) |
| Interface Sounds | [License.txt](Assets/Media/kenney_interface-sounds/License.txt) |
| RPG Audio | [License.txt](Assets/Media/kenney_rpg-audio/License.txt) |
| Skyboxes | [License.txt](Assets/Media/kenney_skyboxes/License.txt) |
| UI SFX | [License.txt](Assets/Media/kenney_ui-audio/License.txt) |

根据项目方说明，`Assets/Media/FBX format/` 和 `Assets/Media/Platformer/` 中的素材也来自 Kenney。上述两个目录未发现原始许可文件，具体素材包名称及对应许可仍需核实；目录中资源是否包含在成品中尚未逐项确认。

## 字体

| 字体 | 仓库位置 | 许可与核验状态 |
| --- | --- | --- |
| Source Han Sans 思源黑体 | [Assets/Media/Font/SourceHanSans/](Assets/Media/Font/SourceHanSans/) | 字体元数据标注 2.005、Adobe 版权及 SIL OFL 1.1。版权声明和许可正文见本地 [OFL.txt](Assets/Media/Font/SourceHanSans/OFL.txt)，另见 [Adobe 2.005 上游许可证](https://github.com/adobe-fonts/source-han-sans/blob/2.005R/LICENSE.txt)。 |
| Smiley Sans 得意黑 | [Assets/Media/Font/SMILEYSANS-OBLIQUE.OTF](Assets/Media/Font/SMILEYSANS-OBLIQUE.OTF) | 字体元数据标注 2.0.1、atelierAnchor 版权及 SIL OFL 1.1。版权声明和许可正文见本地 [SmileySans-OFL.txt](Assets/Media/Font/SmileySans-OFL.txt)，另见 [2.0.1 上游许可证](https://github.com/atelier-anchor/smiley-sans/blob/v2.0.1/LICENSE)。 |
| Liberation Sans | [Assets/TextMesh Pro/Fonts/](Assets/TextMesh%20Pro/Fonts/) | 参见仓库内 [LiberationSans - OFL.txt](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt)。 |

TextMeshPro 字体资源可能包含由上述字体生成的字形和纹理。使用或分发字体及其派生资源时，应遵循对应版本的字体许可和保留名称规定。

## 软件与工具

| 软件 | 仓库位置 | 许可信息 |
| --- | --- | --- |
| Mirror | [Assets/Mirror/](Assets/Mirror/) | [MIT 许可证](Assets/Mirror/LICENSE)。传输层、示例及附带组件可能有各自的许可证，请同时保留其目录内声明。 |
| ZXing | [Assets/Plugins/ZXing/](Assets/Plugins/ZXing/) | [Apache License 2.0](Assets/Plugins/ZXing/LICENSE.txt)。 |
| ParrelSync | [Assets/ParrelSync/](Assets/ParrelSync/) | 本地包清单标注 1.5.3 和 MIT。对应上游版本的版权声明和 MIT 正文见本地 [LICENSE.md](Assets/ParrelSync/LICENSE.md)及[上游 1.5.3 许可证](https://github.com/VeriorPies/ParrelSync/blob/1.5.3/LICENSE.md)。 |
| QFramework | [Assets/QFramework/](Assets/QFramework/) | 包版本文件标注 v1.0.261，源码标注 liangxiegame 版权及 MIT。上游 MIT 声明见本地 [LICENSE.txt](Assets/QFramework/LICENSE.txt)及[上游许可证](https://github.com/liangxiegame/QFramework/blob/master/LICENSE)。JsonKit 和 PackageKit 等附带组件有独立声明，应继续保留。 |
| DOTween | [Assets/Plugins/Demigiant/](Assets/Plugins/Demigiant/) | Unity 中加载的 DOTween 版本标识为 1.3.045。本地 [readme.txt](Assets/Plugins/Demigiant/DOTween/readme.txt)列出 Daniele Giardini / Demigiant 的版权和许可入口。[官方许可页面](https://dotween.demigiant.com/license.php)区分标准版与 Pro 版。根据项目方说明，项目使用免费版，未修改 DOTween 包内文件，DLL 由其自带工具生成。 |
| Locus 编辑器桥接 | [Packages/com.farlocus.locus/](Packages/com.farlocus.locus/) | 包清单标注 GPL-3.0-or-later，内含组件也有[独立许可证](Packages/com.farlocus.locus/Editor/Roslyn/licenses/)。应核对该嵌入包的分发范围与各项义务。 |
| Unity 和 Unity Package Manager 包 | [Packages/manifest.json](Packages/manifest.json)、[packages-lock.json](Packages/packages-lock.json) | Unity 编辑器、引擎及各软件包遵循各自条款。包管理器获取的依赖并不因此成为项目原创 MIT 代码。 |

## AI 生成内容

根据项目方说明，项目中部分图像和背景音乐使用了 AI 生成，部分素材由程序生成。

具体文件与工具的对应关系、账号及服务类型、生成时间、输入素材来源和当时适用条款尚未逐项登记。工具集成的插件可能由其他服务提供，需按实际调用的服务核对。程序生成的素材也需检查所用代码、字体、输入素材及依赖的授权。

各服务的权利条款和法律适用可能不同，应以具体服务和生成时适用的条款为准。AI 生成本身不自动确定素材的著作权归属或再分发许可。

发布前请整理生成记录和相关条款，确认团队有权以预期方式分发。未完成核验的素材不因根目录 MIT 许可证获得额外授权。
