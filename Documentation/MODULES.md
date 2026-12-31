# 模块与文件分配

8 个运行时职责域和 1 个工程工具域。按主维护责任归类，实际调用跨域。脚本相对 [BigFatFish/Assets](../BigFatFish/Assets/)，省略 .cs。粗体为公共核心或集成点。点击模块进入进度页。

|模块|主维护脚本|职责|现有入口或成员|依赖或协作者|可独立切片|风险|
|---|---|---|---|---|---|---|
|**[公共核心](Modules/Core_STATUS.md)**|FishRoom、PetInteraction、HomeRoutine|主循环、输入、活动切换|Pointer、Release、Feed|房间、数据、界面、演出、音频、游戏|仅经协调的单一交互分支|极高，帧顺序|
|[房间与渲染](Modules/Room_STATUS.md)|Harbor、CabinMesh、RoomDecor|生成房间与道具，提供位置|Harbor 构造、Home、Bed、Desk、Group|核心、资源、演出|不改锚点的装饰几何|中，命中与材质|
|[演出](Modules/Performance_STATUS.md)|PetShows、StagePlayer、FacePerformance、GestureRig、MoodDance|时间轴、姿态、表情、舞蹈|Perform、ShowClock.Enter、RequestDance|核心、房间、音频、数据|已分配的单组节拍或独立面部调整|高，骨骼与节拍共享|
|[对话与意图](Modules/AI_STATUS.md)|PetDialogue|请求、解析、动作映射|SendChat、CancelChat、PetDialogue.AnswerText|数据、界面、演出、音频、游戏|协议解析与模拟输入|高，联网和动作时序|
|[小游戏](Modules/Game_STATUS.md)|GameCards、Noughts、GomokuMatch、RagStage、SketchMatch、PuddingStack、StackView|六款游戏的规则与展示，捉星星活动在核心|LaunchGame、BeginRound、PlaceMark、StartStarGame、StackTick|核心、数据、演出、界面|游戏规则与本地策略|高，结算与退局|
|[语音与音频](Modules/Audio_STATUS.md)|FishSpeech、FishVoice、EchoShell|合成、字幕时钟、学舌|Speak、Caption、FinishVoice、EchoShell.Toggle|核心、演出、界面、数据|FishSpeech 波形算法|中，时钟与资源释放|
|**[公共界面](Modules/UI_STATUS.md)**|PetHud、GlassChat、ChatPage、ChatMath、ChatSketch、ChatPhoto、ChatFrost、ChatRim、VoicePanel、DecorView、DiaryStickers|菜单、聊天、排版、选图、头像|Click、Draw、Dismiss、ScrollChat|核心、AI、数据、音频、游戏、演出|独立数学排版或静态图形解析|极高，命中和导航共用|
|**[公共数据](Modules/Data_STATUS.md)**|PetLife、ChatMemory、GameMemories、FishDiary|生命数值、结算、手账、记忆文件|Advance、Round、Finish、Load、Save、Edit|核心提供时钟和路径，AI 与界面读写|纯数据边界测试|极高，存档兼容|
|**[构建与验收](Modules/Tooling_STATUS.md)**|DesktopPreview、AnimationDesk、Editor/Prototype、Editor/FishImport、Editor/FishExpressions、Editor/FaceStudy、Editor/ExplicitPermissions、Editor/RoomCheck、Editor/KeepsakeCheck、KeepsakeChecks|导入、构建、测试台与自动检查|Prototype.Windows、Build、Friends、RoomCheck.Run|全部运行模块、私有资产、工具链|专用测试样例或离线工具|极高，重建与输出覆盖|

## 容易跨界的文件

- Core 主持 FishRoom.cs，含捉星星和家具命中。PetInteraction.cs 还负责触摸选演出。Game 不单独改主循环。
- Room 维护 `Art/`、`Resources/Harbor/` 中的房间图形与生成脚本 [harbor-art.cjs](../Tools/harbor-art.cjs)。FishToon 与角色材质、Frost 与聊天、底栏图标与 UI 联动，先分配具体文件。
- Performance 持有 StagePlayer 的提示音和 MoodDance 的配乐时钟。Audio 持有语音、回声及 `StreamingAssets/bibibobo-LICENSE.txt`。VoicePanel 归 UI。
- UI 同时协调 [PhotoPicker.java](../BigFatFish/Assets/Plugins/Android/PhotoPicker.java) 和 ChatPhoto。Data 持有 ChatMemory，AI 决定随请求发送哪些内容。
- Tooling 持有 [export_fish.py](../Tools/export_fish.py)，与 Editor/FishImport 的帧范围配套。AnimationDesk、DesktopPreview 即使位于运行时目录，也由集成窗口协调。

[架构](ARCHITECTURE.md) · [接口](INTERFACES.md) · [协作](AI_DEVELOPMENT_RULES.md)
