# Game · 小游戏

**当前**　2026-12-18，codex/game 在 5c93390 的五子棋基础上，将游戏选择和两款棋的对局接入聊天毛玻璃。上排为五子棋、井字棋，下排为捉星星。

- **已完成**　井字棋、单人和合作电脑活动、连败反馈与解锁。五子棋支持 15×15 自由规则、长连、三档本地 AI、交换先手、按住预览松手落子、悔棋、暂停、重开和终局高亮。
- **在做**　无。本轮已协调 PetHud、FishRoom、GlassChat、ChatFrost、ChatRim、PetInteraction 及 DesktopPreview 游戏测试。后续公共改动仍须按[协作规则](../AI_DEVELOPMENT_RULES.md)分配。
- **未实现**　其他活动共用事件适配、模型自动旁白、其他游戏的结构化经历、进程退出后恢复棋局。
- **依赖与协作**　核心、数据、演出、界面。保留 [Noughts](../../BigFatFish/Assets/Noughts.cs) 的 BeginRound、PlaceMark 以及 StartStarGame 和聊天 [play] 语义，参见[调用契约](../INTERFACES.md)。
- **已知问题**　井字棋须联合 Done 判断 Result。三种游戏结算策略仍独立。尚未实测 Android 触摸、后台恢复及低端机搜索耗时。
- **下一步建议**　主窗口与 AI 窗口确认事件消费和长期记忆边界，再将适配推广至其他活动。

## 游戏卡片与语音

- [GameCards](../../BigFatFish/Assets/GameCards.cs) 与 GlassChat 共用聊天面板。OnGlass 包含 Chat、Games、Gomoku、Board。首次进入调用 EnterChat，横滑或点击相邻底栏只移动内容，保留毛玻璃、头像、面板高度和聊天草稿。聊天请求未完成时切到游戏会取消该次请求并还原问题，切回可重新提交。
- 气泡区左滑进入游戏，卡片区右滑回聊天。横向移动超过面板宽度的 15% 后松手换页。拖动上沿继续控制面板高度，竖向滚动或取消手势不启动游戏。同一张卡片按下并松手后，棋类直接复用玻璃、头像和镜头。捉星星通过 Dismiss 收起面板再到电脑前。
- 两款棋共用 [棋盘布局](../../BigFatFish/Assets/GomokuView.cs) 和底栏。棋盘区域禁用横滑切页，顶部返回游戏卡片。离开对局会结束未完局，放弃不计胜负。五子棋过程台词经 Say → Speak 与 Caption 共用现有语音、口型及采样时钟，关闭对局清理本句。终局台词仍由演出节拍触发。棋局中暂时不应用聊天认真模式的静音，保留用户原有的认真模式选择和全局语音设置。游戏不会额外写聊天记录或发起网络请求。
- Windows 新增 -petCheck -gameCheck，覆盖两种切换方式、取消手势、毛玻璃与头像复用、五子棋开场配音和静音字幕。既有 -stageCheck 和 -petCheck 通过卡片中心和完整按下、松开流程选择井字棋及捉星星。

### 本轮验证（基于 5c93390）

- 独立工程 build/gomoku-check。Unity -batchmode -executeMethod GomokuCheck.Run -quit 和 Prototype.Windows 均退出 0。见 build/boards-rules.log、boards-build.log。12 个变更脚本及 meta 与受测副本的文件哈希一致。
- 普通 Windows 预览 -batchmode -petCheck，单独追加 -gameCheck、-stageCheck、-chatCheck、-voiceCheck 及不追加参数共五次，均退出 0、失败 0。日志 build/boards-{game,stage,chat,voice,pet}.log。新增的游戏专项通过 16 项，包括两种棋局的玻璃复用与 AI 应手。隐藏批处理可能跳过渲染，游戏专项在纹理缺失时主动渲染一帧。
- 临时 Play Mode 场景检查使用 -petCheck 隔离存档。竖屏核对聊天、横滑中间态、卡片、五子棋设置、开局字幕、暂停、继续、五连、返回与井字棋应手。手账局数由 0 增至 1。见 build/boards-scenes.log、build/final2.png 至 final16.png。短窗口检查见 build/glass-board-view.log（之后把字幕移入标题栏避免遮脸）。未做 Android 真机或联网测试。

## 五子棋接入

- [Gomoku](../../BigFatFish/Assets/Gomoku.cs) 按行编号 0–224，宠物为 +1，访客为 -1，先手执黑。落子规则只处理合法性和连线。[GomokuAI](../../BigFatFish/Assets/GomokuAI.cs) 在副本上筛选候选并分帧评估。困难档最多考察三手，按搜索耗时限制预算，不保证最优。
- [GomokuView](../../BigFatFish/Assets/GomokuView.cs) 是 PetHud 专属绘制与输入分部。FishRoom.OpenGomoku 创建对局适配器，Update 在对应玻璃页推进 Five.Tick 或 BoardTick，再由 GlassPose 推进演出。应用暂停后需手动继续。返回、重开或更改设置会放弃未完局，不计胜负。
- [GomokuSession](../../BigFatFish/Assets/GomokuSession.cs) 独立控制回合。通过 Play、Tick、Undo、Pause、Abort 操作，调用方只读 Board。悔棋撤销玩家最后一手和已有应手，保留宠物开局。思考中悔棋丢弃旧搜索。
- 可在开始前设置 FishRoom.Five.Observer（IPetEventSink<GomokuSnapshot>）。Report 同步接收已确认的 PetEvent，消费方只做轻量处理，禁止重入。sessionId 和 sequence 标识局与顺序，utcSeconds 为发生时间。Latest 是最近事件，Current 提供当前计时。End 包含末手、手数、先手、难度、用时、防守数和宠物视角结果。Aborted 单独区分。观察端异常在 ReportError 留存并停止本局后续投递。
- [GomokuMatch](../../BigFatFish/Assets/GomokuMatch.cs) 按事件复用 Perform。正常终局一次调用 PetLife.FinishGomoku 和 Save。按棋类每局消耗 4 精力，更新 games、wins、心情和手账，保留井字棋 streak 与原有解锁条件。未新增存档字段。后续已接入 ChatMemory。终局记忆最多 128 局，开场只取最近 30 天内未提过的新局，间隔至少 24 小时。Today 排除五子棋手账文本。未发起联网。

## 五子棋首版验证（5c93390）

使用独立副本 build/gomoku-check、Unity 2022.3.62f3c1 及普通 Windows 构建。最终 15 个脚本与 meta 文件和受测副本逐个比对哈希一致。日志和截图均为本机忽略文件。

| 检查 | 结果 |
|---|---|
| Unity -batchmode -executeMethod [GomokuCheck.Run](../../BigFatFish/Assets/Editor/GomokuCheck.cs) -quit | 退出 0，失败 0。连线、边界、满盘、三档 AI、取消、悔棋、事件顺序、终局与统计。build/gomoku-final-rules.log |
| Unity Play Mode 临时场景检查，-petCheck 隔离存档 | 检查菜单、设置、棋盘和终局截图。第 12 手宠物斜向获胜，返回后仍只计 1 局。build/five-full.log，build/probe1.png、probe2.png、probe7.png。此后收紧终局事件为一条并补充 Current，专项已重跑 |
| Unity -batchmode -executeMethod Prototype.Windows -quit | 退出 0，build/gomoku-windows.log。普通预览位于 build/build/Windows-0.5 |
| BigFatFish.exe -batchmode -petCheck，另一次追加 -stageCheck | 两次退出 0，失败均为 0。覆盖捉星星入口、井字棋和演出。build/gomoku-pet.log、gomoku-stage.log。隐藏窗口截图黑屏，外观采用上方 Play Mode 结果 |
| Unity -batchmode -executeMethod RoomCheck.Run | 退出 1。数据、棋盘和节拍检查通过。RoomCheck.cs 第 150 行 Independent smile and happy eyes 失败，未改动的 9f0eb91 同条件复现。后续断言未执行，交演出与集成窗口跟进。build/gomoku-room.log、baseline-room.log |
