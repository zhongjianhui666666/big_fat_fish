# BigFatFish v0.6 开发入口

离线优先的 3D 虚拟宠物。用户在卧室照顾、触摸大肥鱼，观察自主行为、布置小窝、翻阅日记，也可以一起玩六款小游戏。DeepSeek 增强对话和当天回顾。没有密钥也能完成照顾、游戏和演出。

**新窗口** 读完本页 → [协作规则](AI_DEVELOPMENT_RULES.md) → 下表选一份状态页，再按任务读源码。基线为 2026-12-18 核查的 `8bbce2b`，新提交以当前分支为准。

| 任务 | 状态页 | 第一个定位点 |
|---|---|---|
| 生命周期、活动、输入分派 | [核心](Modules/Core_STATUS.md) | FishRoom.Update |
| 卧室、几何、材质 | [房间](Modules/Room_STATUS.md) | Harbor 构造函数 |
| 触摸反应、动作、表情、舞蹈 | [演出](Modules/Performance_STATUS.md) | PetShows.For |
| 联网、意图、上下文 | [AI](Modules/AI_STATUS.md) | FishRoom.SendChat |
| 棋类、星星、音游、画猜、叠塔 | [游戏](Modules/Game_STATUS.md) | PetHud.LaunchGame / GameMemories |
| 拟声、音效、录音 | [音频](Modules/Audio_STATUS.md) | FishRoom.Speak |
| 菜单、聊天、选图 | [界面](Modules/UI_STATUS.md) | PetHud.Click / Draw |
| 数值、存档、记忆 | [数据](Modules/Data_STATUS.md) | PetLife.Advance |
| 导入、测试台、打包 | [工具](Modules/Tooling_STATUS.md) | Prototype / DesktopPreview |

## 打开项目

仓库根目录包含本文档目录、`Tools/`、忽略的本机输出 `build/` 及 Unity 工程 [BigFatFish](../BigFatFish/)。使用 [2022.3.62f3c1](../BigFatFish/ProjectSettings/ProjectVersion.txt)，打开 [Room.unity](../BigFatFish/Assets/Room.unity)，竖屏 Play。C#、内置渲染管线、自定义 Shader、Animator、BlendShape、IMGUI。Windows 预览，Android ARM64 / IL2CPP 构建。

- `BigFatFish/Assets/` 根部放运行时脚本，`Editor/` 放编辑器工具，`Plugins/Android/` 放选图桥接。`Art/` 和 `Resources/Harbor/` 放着色器、图标等，`StreamingAssets/` 随包带许可。
- 新工作树没有 `Assets/Private/`。缺 `Private/Resources/Fish.prefab` 时 Setup 会报错并禁用组件。先看[使用与重建](../README.md)，不要为了读代码执行重建。
- 环境、操作与构建命令查 [README](../README.md)，动作设计查 [Performance](../Performance.md)。[V1 规划](../BigFatFish-V1-Plan.md) 只作目标参考。
- 查文件归属用[模块表](MODULES.md)，跨系统用[架构](ARCHITECTURE.md)和[接口](INTERFACES.md)，写代码前看[规范](CODING_STANDARDS.md)，查历史用[变更记录](CHANGELOG.md)。
- 涉及记忆、聊天与游戏结算联动时查[长期记忆方案](MEMORY_DESIGN.md)，内含源码调研和验收场景入口。实际进度见数据状态页。

状态页中「历史通过」只表示本机旧日志有对应结果。日志未绑定提交，未重新跑过的行为不能据此认定当前通过。v0.6 的实测范围见[小游戏状态](Modules/Game_STATUS.md)。
