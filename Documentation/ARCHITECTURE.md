# 运行架构

## 现状

[Room.unity](../BigFatFish/Assets/Room.unity) 中的 Harbor Room 挂载 FishRoom。按职责划分的 [9 个模块](MODULES.md) 共用对象和编译环境。项目源码未见自定义 asmdef。FishRoom 分布在 12 个文件，PetHud 分布在 7 个文件，两类在 ChatRim 和 AnimationDesk 还共用文件。不同文件中的 private 成员可以被同一 partial 类型直接访问。

| 层次（阅读视角） | 对象与职责 |
|---|---|
| 启动与协调 | FishRoom.Start → Setup 创建数据、Harbor、相机，加载 Fish 并绑定骨骼和演出。随后初始化试用凭据、EchoShell、PetHud，Windows 独立程序连接 DesktopPreview |
| 规则与状态 | PetLife 管养成，ChatMemory 管对话，Noughts 管棋盘，ShowClock 管节拍。游戏与对话适配逻辑仍在 FishRoom 的分部中 |
| 表现与输入 | PetHud 绘制与命中，Harbor 持有场景物件。Animator 基础片段叠加程序姿态、表情和音频 |
| 边界 | UnityWebRequest 访问 DeepSeek，文件与 PlayerPrefs 存状态，原生选图、麦克风和 Editor 构建各有独立入口 |

## 一帧与三条路径

1. Update 先处理暂停、VoiceTick 和测试台分支。常规路径恢复上一帧偏移、适配相机、结算生命数据和定时保存。鼠标或首个触点进入 Pointer / Release，HUD 先消费按下。
2. 聊天时 GlassPose 自行推进 StageTick 并提前返回。普通路径中参考姿势或合作捉星星浏览菜单会提前返回，之后才有 BoardTick、StageTick 和活动计时。新增每帧逻辑先判断需要在哪些分支运行。
3. 常规动作经 PoseStage 叠加。LateUpdate 处理骨骼、手势、眨眼和 Expression。无配音的跺脚有独占分支。OnGUI 由 HUD 或测试台绘制，不能用绘制次数当时钟。

- **离线照顾** 输入 → Feed → PetLife.Feed 改状态、追加手账 → Play / Say → Save。离线时间由 Advance 用 UTC 秒结算，界面显示本地时间。
- **游戏事件** PlaceMark → Noughts.Place → 终局 Round、Save、Perform。捉星星走 FishRoom 的 Game 活动，另调 Finish。两条路径没有统一胜负事件。
- **聊天** 输入与可选图片 → 本地记忆命令或 Ask 协程 → AnswerText → AcceptChat → 更新记忆、语音、表情或收起面板再动作。字幕读取播放采样，HTTP 仍整包返回。

## 风险与演进建议（均未实施）

首要风险是同一个 FishRoom 同时写活动、演出、相机和 HUD 状态。不同窗口即便没有行冲突，也可能重复计时或覆盖动作。先记录[现有调用契约](INTERFACES.md)，用测试固定提前返回、动作打断和结算次数。再选择一个小边界试拆，优先统一两种小游戏的终局语义。后续才考虑把对话意图映射与 HUD 收起回调分开。无需先引入全局事件总线。
