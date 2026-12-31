# v0.6 调用契约

以下为源码定位简写。未写类型的成员属于 FishRoom。`内部` 指 internal 或 private，不能据此推断为跨程序集 API。partial 共用私有状态。文件位置见[模块表](MODULES.md)。

## 输入与界面

- `Pointer(Vector2 screen,bool pressed)`、`Release(Vector2 screen,bool cancel=false)` 使用屏幕坐标。PetHud.Click 返回是否消费，HUD 内转换纵坐标。`Tap(Vector2 pixel)` 用相机像素。桌面有超采样，不能直接混用。
- `PetHud.Draw()` 读 Life、Board、Waiting、MessageEnd 等。房间内部 `Say(string s,float seconds=2.6f)` 写 Message 和时限并调用 Speak，聊天打开时直接返回。聊天通知走 ChatNotice 与 BeginQuestion / FailQuestion / EndQuestion。没有统一通知队列。
- `PetHud.Dismiss(Panel next=Panel.Closed,Action then=null)` 为内部异步收起入口，取消请求和语音。Rise 推进至结束后执行回调。直接 Close 不提供相同过渡。

## 对话到角色

1. `Configure(string value)` 返回格式检查结果并取消旧请求。Connected 只表示已填，不能证明 Key 可用。`SendChat(string text,Texture2D photo=null)` 先检查输入和本地记忆命令。Checking 阻断联网，测试应走模拟回复。
2. `PetDialogue.Payload` 组装状态、活动、记忆和问题。Ask 协程提交请求。CancelChat 中止，恢复时核对 pendingChat 身份和面板。`PetDialogue.AnswerText` 返回成功标记和 out Intent、line。认真模式保留正文。闲聊识别可选动作前缀，也兼容 TryParse 的旧 JSON 路径。未知前缀不会作为代码执行。
3. 内部 `AcceptChat(prompt,intent,line,photo)` 保存对话和缩略图，结束等待，应用本地关键词与 SVG 规则。Smile → Hello，Sulk → Huffy，Shy → Bashful，Surprise → Gasp，Comfort → Pat。Draw、Play、Jump、Dance、Spin 经 WhenSpoken 或直接 Dismiss 后回房间执行。默认分支 Talking。聊天点击 GlassTap 直接写记忆、演出和配音。

## 游戏与演出

| 入口 | 数据与后续 |
|---|---|
| `BeginRound()` → bool，`PlaceMark(int cell)` | Noughts 棋格 0–8。Place 拒绝非法落子。Done 后 Result 为宠物胜 1、负 -1、平 0。未结束时 0 也可能出现。BoardTick 驱动 Choose。终局 Life.Round → Save → Perform |
| `StartStarGame()` | 电脑活动使用字符串 Game。合作入口看 PlayingTogether 和 Stars。结束调用 Life.Finish("Game", won)，合作成功还调用 Unlock。和棋局的连胜统计不同 |
| `Perform(Show id,bool interrupt=false)` | 设置舞曲并启动 ShowClock.Start。Enter 是 Action<Beat> 事件，Cue 触发 Sound、Say 和动画。Tick 返回完成的 Show 或 None。中断恢复范围见[演出专项](../Performance.md) |
| `RequestDance()` | 手动舞蹈入口。MoodDance 管音乐与采样校时，StagePlayer 应用姿态，GestureRig 补骨骼 |

## 声音与存储

- 内部 `Speak(string line)` 返回合成秒数，跳过时为 0。`Caption(string line)` 按当前原字符串引用取可见部分。`FinishVoice(bool complete=true)` 默认执行 WhenSpoken，传 false 丢弃后续动作。VocalPose 给 Expression 提供口型。Sound(Chime) 与 EchoShell.Toggle / Stop 各走独立音源。
- `PetLife.Load(string path,long now)` 使用 UTC 秒，Save(path) 返回 bool，外层 Save 更新 SaveError。`Feed(bool sweet)` 房间入口处理动作和保存。`PetLife.Feed(bool dessert)` 只结算数据并返回是否成功。
- `ChatMemory.Add(q,a,photo,local)` 追加到 recent 和本机 JSONL，local 轮不发送。Remove(index) 同步重写聊天文件并清理缩略图，无参数清空。Edit(note,index,local,pinned,source) 新增或按索引替换，note 为 null 时删除，默认索引 -1 清空。notes 现为只读 Note 列表。Configure(persona,share,history,activity) 保留原文。修改或删除笔记、删除棋局时更新 epoch，Eligible 排除旧轮。失败读 Warning。Select(query,deep,remote) 返回筛选文本。语音参数由 SaveVoice 写 PlayerPrefs。

## 旧描述校正与建议

[演出专项](../Performance.md) 中“没有音频对口型”和“短文本”不覆盖当前全部路径。现有拟声走采样驱动，表情仍有非拟声回退。回答长度和解析取决于模式。旧 JSON 的过滤测试不能代表整条网络路径。

**建议，尚无统一接口** 先约定胜负视角、终局唯一性和中途退出语义，再统一结算与演出映射。其次明确聊天动作、语音中止、面板关闭的完成顺序，以及用户提示与存档失败的通知方式。不要在业务分支自行假设事件总线。

## 聊天和棋局存档

- ChatMemory.Export(notebook) 分别导出笔记或聊天。Preview(json) 校验并去重，Merge(backup,allowContext) 合并。备份不包含棋局。Digest 按问题匹配更早的用户轮次，再取对应问答节选。
- FishRoom.Save() 返回本次保存结果，检查模式仅在内存模拟成功。GomokuMatch.Tick 在 FinishGomoku 和保存成功后调用 ChatMemory.Record。TakeOpening 控制开场回忆，ForgetGame 删除记忆，不回写玩法数据。

## 精力结算

`PetLife.Advance(long now, bool offline=false)` 默认按前台状态推进。读取已有存档、暂停后回到前台时传入 offline。进入暂停前先按在线状态保存，暂停期间的再次保存按离线结算。同一时间戳只推进一次。

## 六款游戏与房间经历

- `PlayKind` 数值同时用作存档类型、卡片顺序和纪念品位序。0 至 5 依次为五子、井字、星星、钢琴、画猜、叠塔。只在末尾扩展。旧版 v2 未写 kind 的结果按五子棋加载。
- 终局构造 `ChatMemory.MatchRecord`。五子棋保留 `PetEvent<GomokuSnapshot>` 消费入口，其他游戏由 `FishRoom.RecordPlay` 提交。各玩法负责完成状态，记忆层按 id 去重和校验。先落宠物状态，保存成功后才写本机记忆。两份文件分别保存，单份失败不会回滚另一份。无逐帧记忆调用。
- `ChatMemory.TakeOpening(now,kind)` 默认查五子棋，传 null 查询最新一局。只使用近 30 天的未用新终局，24 小时全局冷却。关记录或回忆时停用。闲时邀请还需 `Life.inviteGames`。查询通过 `IsGameQuery`、`GameAnswer` 和 local 对话完成。删除终局不变更聊天 epoch。
- `Pages(life)` 按日期合并聊天、日常、终局与当前画作。结构化游戏结果和画作只用于本机展示，不传入 `Leaf.Material`。每类游戏展示当天最近一局，计数含全部可用局。书签存日期。存档兼容做法详见 [Data](Modules/Data_STATUS.md)。
- `PuddingStack` 接收 `Start(hard)`、`Tick(dt)`、`Drop()` 和 `Pause(value)`。规则不依赖 Unity。展示层 `StackView` 在 Result 时提交。退出未结算局没有奖励，失焦暂停。
- `PinArt` 仅由用户选择当前轮画作后调用。`Harbor.Decorate` 只预览，`SaveRoom` 保存并在失败时恢复存档字段。离开编辑页统一恢复至已保存布置。

## 多对话与 AI 记忆

ChatMemory.OpenTopic(id) 切换，传 null 新建。DeleteTopic(id) 按来源撤回条目。recent 仅代表当前对话。[MemoryFacts](../BigFatFish/Assets/MemoryFacts.cs) 的 Pending(id,force) 返回含轮次、版本及游标的 Batch。内部接口 PetDialogue.RecapRequest(memory,batch) 与 ReadRecap(json,memory,batch) 配对，ApplyAI 按原对话与游标提交增量。ForgetFact(index) 单条撤回。FishRoom.RecapNow 按对话串行调度。

## 2026-12-19 毛玻璃导航与分日日记

[FishDiary](../BigFatFish/Assets/FishDiary.cs) 扩展 PetLife.RememberDay、ChatMemory.Pages / Written / WriteLeaf、PetDialogue.DiaryRequest、FishRoom.WriteDiary 和 PetHud 翻页。WriteLeaf 接受 quote、events、mood 组成的 JSON，核验材料并在本机组句。每次请求固定目标日期，以 Revision 拒绝过期回写。日记不调用 AcceptChat。
