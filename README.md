# ECHO · 回声

> 仓库地址：https://github.com/FQM-0/culiu-Houlton-echo
> 英文原始说明已保留在 [Docs/README_original_en.md](Docs/README_original_en.md)。

## 项目简介

一个用 **Unity 6** 制作的第一人称解谜游戏。故事发生在 Meridian Annex 地下：这栋建筑只能靠残缺的录音重建自己的房间，玩家拿着录音接收器，把「档案里的旧记录」和「眼前看到的实景」逐条比对，找回三段记忆，最终排空泳池、给出口通电逃出去。

视觉基调是 Backrooms / liminal space：绿色荧光灯、磨损地毯、剥落墙皮、废弃泳池。美术参考图与实现对照记录在 [Docs/AUDIT.md](Docs/AUDIT.md)。

## 玩法与流程

| 环节 | 内容 |
| --- | --- |
| 起点 | 「Go to the radio」→ `E` 拾取接收器 |
| 核心机制 | 每处线索同时呈现旧版录音与当前实景，玩家判断差异 |
| 三类谜题 | 标识题、声音题（找出标记 `DIFFERENT` 的房间）、显示题（逐个答 Same / Different）拿到第三把钥匙 |
| 解锁 | 复制标记 `NEXT` 的形状，开启泳池区域 |
| 通关 | 泳池区第一个按钮排水、第二个按钮通电 → 水面消失，绿灯标记出口 |
| 容错 | 答错可原地重试，已完成的形状保留 |
| 存档 | 保存到 Unity persistent data path；`Continue` 回到上次校准锚点并恢复证据、分类与部分对齐状态 |

### 操作

| 按键 | 作用 |
| --- | --- |
| WASD + 鼠标 | 移动与视角 |
| E | 与聚焦物体交互 |
| F | 开关手电 |
| R | 切换接收器取样模式 |
| J | 现场手册 |
| Esc | 暂停 / 关闭当前面板 |
| Tab（行走中） | 直接面向下一个线索、测验或出口 |
| Tab + Return（菜单中） | 选中并按下按钮 |

设置项包含：30–240 FPS 拖动式帧率上限、按键重映射、字幕、灵敏度、FOV、镜头晃动、降低强度模式、低质量模式、分轨音量。

## 技术栈

| 层 | 技术 |
| --- | --- |
| 引擎 | Unity 6000.7.1f1（URP 17.7.0） |
| 语言 | C#（24 个脚本，`Assets/Echo/Scripts`） |
| 输入 | Unity Input System 6.7.0（可重映射） |
| 界面 | UI Toolkit（`EchoUI.uss` + `EchoTheme.tss`） |
| 渲染特性 | 自定义 shader（墙面污渍、接触阴影、标识字迹）、Bloom / 颗粒 / 暗角、运行时静态合批 |
| 建模 | Blender（`ArtSource/Blender/EchoReceiver.blend` + `build_receiver.py` 可复现导出） |
| 测试 | Unity Test Framework 1.9.0（EditMode + PlayMode） |
| 字体 | IM Fell English / IM Fell English SC、Alegreya Sans（均为 SIL OFL，许可证见 `Docs/`） |

## 项目架构

```
ECHO/
├── Assets/
│   ├── Echo/
│   │   ├── Scenes/          Bootstrap.unity（入口）、MainGame.unity（运行时）
│   │   ├── Scripts/         24 个 C# 脚本，按职责分 7 个子目录
│   │   ├── Resources/       FBX 模型、混音器、UI Toolkit 样式、自定义 shader、字体
│   │   ├── Editor/          EchoProject.cs（构建菜单与批处理构建入口）
│   │   └── Tests/           EditMode 3 个 + PlayMode 2 个测试集
│   └── Settings/            URP 渲染管线与质量配置
├── Packages/manifest.json   包依赖（URP / Input System / Test Framework / UGUI，版本已锁定）
├── ProjectSettings/         工程设置（场景列表、图形、质量、输入、物理等 29 个 asset）
├── ArtSource/Blender/       接收器模型的 .blend 源文件与导出脚本
├── Docs/                    8 份工程文档 + 字体许可证 + 英文原版 README
└── README.md
```

### 脚本模块

| 模块 | 文件 | 职责 |
| --- | --- | --- |
| Core | `EchoGame.cs`、`EchoBootstrap.cs` | 会话、存档检查点、焦点与页面导航，对外发 `StateChanged` 事件与 `Snapshot()` |
| World | `EchoWorld.cs`、`AnnexArchitecture.cs`、`RoomGraph.cs`、`FoldedPassages.cs`、`ClueGuide.cs`、`PoolGameplay.cs` | 按网格图生成十个房间、程序化建筑构件、非欧几里得折返通道、线索寻路、泳池交互 |
| Puzzles | `Campaign.cs` | 校验规则、证据、碎片与锚点判定 |
| Player | `EchoPlayer.cs`、`EchoInput.cs`、`EchoPostFx.cs` | 位移与相机、输入映射、后期效果 |
| Save | `SaveStore.cs` | 本地存档、设置持久化与损坏数据回退 |
| Audio | `EchoAudio.cs` | 混音与音效提示 |
| Integration | `EchoInterface.cs`、`FieldGuide.cs`、`Interactable.cs` | UI Toolkit 界面、现场手册、交互接口（`Prompt` / `Use`） |

## 关卡生成规则

- 十房间平面图 × 4 种朝向，配合种子化异常；`变体 ID + 布局版本 + 运行种子` 可完全重建同一张地图
- 房间根节点位于地板中心，`+Y` 向上、`+Z` 向前；节点为 2×2 个 4 m 单元，中心间距 8 m；净墙高 3 m；门洞 1.60 m × 2.25 m
- 四向门插座必须成对匹配，门可达性由 EditMode 测试在 256 个种子上校验
- 展品移位只在房间空置后更换展示，门插座与结构碰撞保持不变

## 运行方式

1. 安装 **Unity 6000.7.1f1**（含 URP 桌面模板与 `MacStandaloneSupport`）。
2. 在 Unity Hub 里添加本项目文件夹（即 `ECHO/` 目录）。
3. 打开 `Assets/Echo/Scenes/Bootstrap.unity`，点击 Play。`Bootstrap` 只做一件事：加载 `MainGame`。
4. 首次打开时 Unity 会联网拉取 `Packages/manifest.json` 中锁定的 URP / Input System / Test Framework 包。

> 仓库**不包含** `Library/`、`Temp/`、`Logs/`、`UserSettings/`、`Builds/`，这些都可以由编辑器重建，因此克隆后第一次打开需要等待资源导入。

## 构建

编辑器菜单提供三个入口（批处理方法名在括号中）：

| 菜单 | 方法 | 说明 |
| --- | --- | --- |
| ECHO → Build macOS standalone | `Echo.Editor.EchoProject.BuildMac` | 当前唯一产出过可运行构建的目标 |
| ECHO → Build Windows standalone | `Echo.Editor.EchoProject.BuildWindows` | 需安装 Windows Build Support 模块 |
| ECHO → Build Linux standalone | `Echo.Editor.EchoProject.BuildLinux` | 需安装 Linux Build Support 模块 |

命令行示例（macOS）：

```sh
"$unity" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod Echo.Editor.EchoProject.BuildMac
```

## 自动化测试

```sh
# 编辑模式（关卡生成、规则、存档、设置）
"$unity" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testResults /tmp/echo-editmode.xml

# 播放模式（无显卡，相机渲染用例自动跳过）
"$unity" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults /tmp/echo-playmode.xml

# 播放模式（带显卡，跑相机渲染校验）
"$unity" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults /tmp/echo-playmode-gfx.xml
```

最近一次验证结果见 [Docs/VERIFICATION.md](Docs/VERIFICATION.md)：EditMode 9 项通过、PlayMode 13 项通过，macOS 独立构建通过本地签名校验。

## 已知限制

- 仓库只有源码：**没有可直接运行的构建产物**，也没有 WebGL 版本，不能在浏览器里试玩。
- 开发机只安装了 macOS 与 WebGL 构建模块，Windows / Linux 构建入口存在但会因缺少模块而报错退出。
- 环境美术仍是风格化的程序化几何体 + 程序化材质，尚未接入写实模型与贴图（见 [Docs/AUDIT.md](Docs/AUDIT.md) 的「剩余差距」一栏）。
- 未做真人试玩测量：单局 15–30 分钟的目标时长尚未验证。

## 第三方资源与许可

| 资源 | 来源 | 许可 |
| --- | --- | --- |
| IM Fell English / IM Fell English SC | Igino Marini | SIL OFL，见 `Docs/IMFellEnglish-OFL.txt` |
| Alegreya Sans | Huerta Tipográfica | SIL OFL，见 `Docs/AlegreyaSans-OFL.txt` |
| 接收器模型 | 本项目自行建模（Blender） | 随项目 |
| URP / Input System / Test Framework | Unity 官方包 | Unity 许可 |
