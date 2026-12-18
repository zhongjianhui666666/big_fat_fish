# Game · 小游戏

**当前**　2026-12-18，codex/game 基于 9f0eb91 完成离线五子棋。小游戏菜单首行进入，捉星星与井字棋保留原点击位置。

- **已完成**　井字棋、单人和合作电脑活动、连败反馈与解锁。五子棋支持 15×15 自由规则、长连、三档本地 AI、交换先手、按住预览松手落子、悔棋、暂停、重开和终局高亮。
- **在做**　无。此次已协调 FishRoom、PetHud、PetLife 最小接入。后续公共改动仍须按[协作规则](../AI_DEVELOPMENT_RULES.md)分配。
- **未实现**　其他活动共用事件适配、模型自动旁白、跨局结构化经历库、进程退出后恢复棋局。
- **依赖与协作**　核心、数据、演出、界面。保留 [Noughts](../../BigFatFish/Assets/Noughts.cs) 的 BeginRound、PlaceMark 以及 StartStarGame 和聊天 [play] 语义，参见[调用契约](../INTERFACES.md)。
- **已知问题**　井字棋须联合 Done 判断 Result。三种游戏结算策略仍独立。尚未实测 Android 触摸、后台恢复及低端机搜索耗时。
- **下一步建议**　主窗口与 AI 窗口确认事件消费和长期记忆边界，再将适配推广至其他活动。

## 五子棋接入

- [Gomoku](../../BigFatFish/Assets/Gomoku.cs) 按行编号 0–224，宠物为 +1，访客为 -1，先手执黑。落子规则只处理合法性和连线。[GomokuAI](../../BigFatFish/Assets/GomokuAI.cs) 在副本上筛选候选并分帧评估。困难档最多考察三手，按搜索耗时限制预算，不保证最优。
- [GomokuView](../../BigFatFish/Assets/GomokuView.cs) 是 PetHud 专属绘制与输入分部。FishRoom.OpenGomoku 准备房间，Update 仅在对应面板推进 Five.Tick。应用暂停后需手动继续。返回、重开或更改设置会放弃未完局，不计胜负。
- [GomokuSession](../../BigFatFish/Assets/GomokuSession.cs) 独立控制回合。通过 Play、Tick、Undo、Pause、Abort 操作，调用方只读 Board。悔棋撤销玩家最后一手和已有应手，保留宠物开局。思考中悔棋丢弃旧搜索。
- 可在开始前设置 FishRoom.Five.Observer（IPetEventSink<GomokuSnapshot>）。Report 同步接收已确认的 PetEvent，消费方只做轻量处理，禁止重入。sessionId 和 sequence 标识局与顺序，utcSeconds 为发生时间。Latest 是最近事件，Current 提供当前计时。End 包含末手、手数、先手、难度、用时、防守数和宠物视角结果。Aborted 单独区分。观察端异常在 ReportError 留存并停止本局后续投递。
- [GomokuMatch](../../BigFatFish/Assets/GomokuMatch.cs) 按事件复用 Perform。正常终局一次调用 PetLife.FinishGomoku 和 Save。按棋类每局消耗 4 精力，更新 games、wins、心情和手账，保留井字棋 streak 与原有解锁条件。未新增存档字段。当天活动沿用 Today，未写入 ChatMemory 或发起联网。

## 此次验证

使用独立副本 build/gomoku-check、Unity 2022.3.62f3c1 及普通 Windows 构建。最终 15 个脚本与 meta 文件和受测副本逐个比对哈希一致。日志和截图均为本机忽略文件。

| 检查 | 结果 |
|---|---|
| Unity -batchmode -executeMethod [GomokuCheck.Run](../../BigFatFish/Assets/Editor/GomokuCheck.cs) -quit | 退出 0，失败 0。连线、边界、满盘、三档 AI、取消、悔棋、事件顺序、终局与统计。build/gomoku-final-rules.log |
| Unity Play Mode 临时场景检查，-petCheck 隔离存档 | 检查菜单、设置、棋盘和终局截图。第 12 手宠物斜向获胜，返回后仍只计 1 局。build/five-full.log，build/probe1.png、probe2.png、probe7.png。此后收紧终局事件为一条并补充 Current，专项已重跑 |
| Unity -batchmode -executeMethod Prototype.Windows -quit | 退出 0，build/gomoku-windows.log。普通预览位于 build/build/Windows-0.5 |
| BigFatFish.exe -batchmode -petCheck，另一次追加 -stageCheck | 两次退出 0，失败均为 0。覆盖捉星星入口、井字棋和演出。build/gomoku-pet.log、gomoku-stage.log。隐藏窗口截图黑屏，外观采用上方 Play Mode 结果 |
| Unity -batchmode -executeMethod RoomCheck.Run | 退出 1。数据、棋盘和节拍检查通过。RoomCheck.cs 第 150 行 Independent smile and happy eyes 失败，未改动的 9f0eb91 同条件复现。后续断言未执行，交演出与集成窗口跟进。build/gomoku-room.log、baseline-room.log |
