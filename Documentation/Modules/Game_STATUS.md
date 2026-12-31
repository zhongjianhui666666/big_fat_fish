# Game · 小游戏

**当前**　2026-12-31，codex/game 基于 6d7e2cb。v0.6.0 试用包新增一款合作游戏「布丁叠叠乐」，六张游戏卡共用原毛玻璃和底栏。

- **已完成**　井字棋、单人和合作电脑活动、连败反馈与解锁。五子棋支持 15×15 自由规则、长连、三档本地 AI、交换先手、按住预览松手落子、悔棋、暂停、重开和终局高亮。
- **已完成**　四轨节奏钢琴，共 6 首。已协调公共接入、手势、口型与专项测试。后续共享改动按[协作规则](../AI_DEVELOPMENT_RULES.md)分配。
- **已完成**　已协调游戏回忆、小窝布置、自主生活、手账与普通测试包。
- **在做**　无。
- **未实现**　其他活动共用事件适配、模型自动旁白、进程退出后恢复棋局。
- **依赖与协作**　核心、数据、演出、界面。保留 [Noughts](../../BigFatFish/Assets/Noughts.cs) 的 BeginRound、PlaceMark 以及 StartStarGame 和聊天 [play] 语义，参见[调用契约](../INTERFACES.md)。
- **已知问题**　井字棋须联合 Done 判断 Result。各玩法独立判定，摘要统一保存。尚未实测 Android 触摸、后台恢复及低端机搜索耗时。
- **下一步建议**　在红米 Note 12 Turbo 上验证保留旧档升级、切后台、触摸命中与帧率。

## 2026-12-31 我们的小窝

- [PuddingStack](../../BigFatFish/Assets/PuddingStack.cs) 用每个接触面上方所有布丁的平均重心计算稳定余量。大肥鱼搜索稳定位置，并按难度带一点误差。[StackView](../../BigFatFish/Assets/StackView.cs) 负责瞄准、下坠、回弹、倒塌、镜头和演出。玩家先手，合作叠满 12 或 18 层。点按或空格操作，失焦暂停。
- [GameMemories](../../BigFatFish/Assets/GameMemories.cs) 统一六款游戏终局，查询支持本机日期、胜负、画猜、层数、曲目、成绩和连击。自动演奏、独自玩电脑、失败的联网绘图与未结算退出不写共同经历。同一谱面设置有历史成绩时，超过本机已保留最高分才会庆祝新纪录。游戏详细记录与纪念品分开存储。
- 房间、日记、邀约和本机数据的具体操作见 [README](../../README.md)，协作边界见[接口](../INTERFACES.md)。没有引入额外模型调用。API 相关回归使用模拟响应。
- Unity 2022.3.62f3c1 在 build 下独立工程执行 `KeepsakeCheck.Run` 退出 0。覆盖 30、60、120 帧共 72 组双难度叠塔，另有失稳、暂停、重复输入、v1 宠物与 v2 五子棋旧档、跨日、画作、去重、128 局上限、回忆筛选、撤回与对话隔离。一起跑过 MemoryChecks、GomokuCheck、RagCheck、SketchCheck 和 RoomCheck.CheckPet。日志 `build/keepsakes/checks4.log`。
- `RoomCheck.Run` 与 `-petCheck -executeMethod GlassFaceCheck.Run` Play Mode 通过，见 room3.log 和 face.log。曾复现开场问候的口型抢占摸头的微笑权重，Checking 下取消新档问候后原断言通过。正常玩家仍保留问候。
- Windows `Prototype.Windows` 通过。以 `-batchmode -petCheck` 分别加 `-homeCheck`、`-gameCheck`、`-chatCheck`、`-rhythmCheck`，失败数均为 0。日志在 `build/keepsakes-win/` 的 desk4、game5、chat5、piano5。并发测试须分目录，避免同时写 Home.png。编辑器 Game 视图验看过 720×828 和 564×1089 布局，竖屏图在 long*.png。
- `Prototype.Build` 构建普通 APK 成功，日志 `build/keepsakes/android2.log`。版本 0.6.0，versionCode 6，ARM64，Android 26 至目标 35。apksigner 验证 v2 通过，与本机 0.5.0-6d7e2cb 普通包签名证书一致。没有连机实测覆盖安装或性能，无合并、推送或外发。

## 你画鱼猜

- [题库与分笔画图稿](../../BigFatFish/Assets/SketchDeck.cs) 包含常见事物、成语、历史人物、数码科技、数学概念，每组 30 题，共 150 题。菜单显示勾选题数。玩家勾选后洗牌，当前题包用完再重排。每题含答案、可选别名、两句提示、绘图专用构图说明及离线图稿。玩家提示先给生活情境，再给间接线索。避免直接给称号、原诗、公式、具体作品名。SketchCheck.Run 检查提示中是否出现本题答案或别名，隐含线索难度仍需人工判断。
- 在线绘图使用 DeepSeek Flash 快画，关闭思考。模型收到构图说明，按主体、连接位置、关键细节安排笔画，不设最低笔数。构图说明不显示给玩家，也不进入猜画请求。历史人物和成语额外约束手、脚和道具连接。
- 真实 API 小样本测试（独立脚本发请求，Unity 回放）。自行车、杜甫、守株待兔、无人机、圆锥、猫各做一组前后对比，原版六张逐个统计 SVG 元素和 Unity 笔数一致。新构图下圆锥的额外线条和无人机缺桨问题在该轮消失。人物和成语加上关节约束又做两题对比，快画首个完整图形约 0.66 / 0.81 秒，低强度思考约 14.37 / 37.79 秒，高强度两次用尽 4800 个输出 token 而无图。按用户要求未保留思考选项。见本地 build/rag/SketchComparison.html，测试材料不入库。最终版 SketchCheck.Run、Windows 构建和 -gameCheck 均通过，见 build/sketch-quality-final.log、sketch-quality-build.log、sketch-quality-game.log。
- 在线与离线共用 SketchPad.Animate。按整笔弧长推进，缓入缓出，单笔的用时、速度峰值位置和抬笔停顿由本轮随机种子决定，只在收到笔画时采样。抬笔时移动笔尖，不在画布留下连线。离线图稿按总长度分配约 14 至 32 秒，流式迟到时按剩余时间加速，目标在第 52 秒前收笔。暂停不推进，玩家手绘继续直接跟手。
- 离线猜题按当前题库每帧最多准备一张参考轮廓，匹配时只比较所属分类。缓存保留归一化轮廓，不保存玩家图像。
- [回合](../../BigFatFish/Assets/SketchMatch.cs) 开局选择「我先画」或「鱼先画」，点交换后轮流作画。每轮 60 秒，剩 40、20 秒时给出提示。玩家猜题可输入文字或切换四选一。按猜中次数分别计数，重新选题库时清零。大肥鱼作画时使用 Perform 和 Say。仅在开启记录时通过 PetLife.Note 写入角色、题目和结果，不保存画布。
- 联网时大肥鱼每轮按题库类别、题目和构图说明发出一次 [DeepSeek 流式请求](https://api-docs.deepseek.com/api/create-chat-completion)，不带预绘图稿、聊天、玩家画布或历史答案。手动重试会另发一次请求并可能计费。仅离线模式使用原预绘路径。在线失败可重画或跳过，不自动切换预绘图。
- [SketchStream](../../BigFatFish/Assets/SketchStream.cs) 增量解码 UTF-8 和 SSE。每帧最多导入一个完整的自闭合 SVG 几何元素，复用 Unity Vector Graphics 提取轮廓，在 320×180 逻辑坐标内将曲线采样为画板笔画，颜色贴近本地调色板。支持 path、line、circle、ellipse、rect、polyline、polygon，不执行脚本、文字、变换或引用。限制响应字节、元素、坐标、笔数与总路径长度。首笔前不扣猜题时间，暂停时停笔停表，已开始的生成请求可继续接收，退出或换局取消。
- [画板](../../BigFatFish/Assets/SketchPad.cs) 为 480×270 调色板位图。11 色、4 档笔宽、橡皮、非递归填充、16 种可拖拽图形、清空和 12 步撤销。仅脏帧更新纹理。[界面](../../BigFatFish/Assets/SketchView.cs) 使用现有毛玻璃，暂停或结束后可重选题库。接入 GameCards、PetHud、FishRoom、GlassChat 和 DesktopPreview 的小游戏路径。
- 配有现有密钥时默认开启 [DeepSeek Flash 视觉](https://api-docs.deepseek.com/guides/vision/)，开局可关。大肥鱼猜图在第 8、28、48 秒起择机发送非空画布，单轮至多 3 次，串行异步，单次超时 9 秒。仅发送画布 PNG、题库类别、已揭晓提示与本轮此前的猜测。答案留在本地比对，不拼接对话或用户记忆。暂停、换局、退出取消未完成的猜图请求。无密钥、关闭联网或请求失败时使用本地轮廓匹配，抽象题与自由画法的识别能力有限。
- 本次测试见 build/pen-final.log。SketchCheck.Run 覆盖 150 题名称、提示、坐标、绘制时限、参考图自匹配、逐笔变速、不同随机种子、帧率一致性与迟到追加笔画。参考图自匹配仅验证模板可区分，不代表手绘识别率。Windows 构建和 -gameCheck 退出 0，失败 0 项，见 build/pen-build.log 和 build/pen-game.log。
- 早期 Unity 2022.3 独立副本 build/rag 验证。SketchCheck.Run 通过 30 题图稿、参考图自匹配、16 图形、填充撤销及请求与模拟回复检查。Play Mode 查看题库、画板、图形选单、猜题与结算。Windows 构建成功，-gameCheck 覆盖选题、两次提示、暂停、双向猜画、超时和退出，-rhythmCheck 回归通过，均失败 0 项。见 build/sketch-final.log、sketch-tall.log、sketch-build.log、sketch-game.log、sketch-rhythm.log。
- 流式专项覆盖分字节的 UTF-8、跨包曲线、闭合圆、动态追加、危险属性拒绝。Play Mode 在独立副本通过 UnityWebRequest 读取本地模拟的 8 笔 SSE，检查首笔前不耗时、逐笔绘制与结算。见 build/svg-live.log、build/rag/svgLive4.png 至 svgLive7.png。Windows 构建与 -gameCheck 退出 0，失败 0 项，见 build/svg-build.log、svg-game.log。
- 已单独实测线上绘图，尚未验证联网猜图命中率或 Android 真机触摸和输入法。游戏自动化测试仍不发送联网请求。

## 自动演奏与选曲滚动

- 选曲页支持触摸、鼠标拖动、滚轮和上下方向键。竖屏双列、矮窗单列，标题和底栏固定。拖动超过 6 个布局单位取消点选，松手后惯性滚动，到边界停止。按下和松开须在同一张可见卡片内才选曲。
- 曲目设置底部「自动演奏」默认关闭，本次运行内切歌保留。打开后点「观看演奏」，适用全部难度、速度和练习段。沿音频时钟依次触发谱面按键，保留打击音、长按、连击、组合动作、暂停与重播。忽略玩家轨道输入，隐藏分数，自动场次不记入手账。点「重新设置」可切回手动。
- RagCheck.Run 覆盖六曲 × 三档速度 × 两种曲长 × 三档难度，每组额外按 370 毫秒间隔推进自动演奏，108 组均全完美。见 build/auto-check.log。Windows 构建通过。720×828、720×1340 两种窗口的 -rhythmCheck 覆盖滑到末曲、返回、滑到顶部、切换自动和手动、暂停与结算，均失败 0 项，-gameCheck 失败 0 项。见 build/auto-build.log、auto-rhythm.log、auto-tall-rhythm.log 和 auto-game.log。Android 真机手势尚未实测。

## 四首钢琴编曲与练习段

选曲卡片用「编曲」区分游戏版与公版钢琴全谱。时长按推荐速度计算，混音另含 2.4 秒准备和 1.35 秒收尾。练习段仍取各曲开头，按乐句划分，速度可调。

| 曲目 | BPM | 编曲 | 练习段 | 乐段与键位 |
| --- | ---: | ---: | ---: | --- |
| 拨弦波尔卡 | 84 | 2:51 | 0:30 | 短奏、音阶、三声中部、再现和尾声。再现沿用主题指法 |
| 康康舞曲 | 132 | 2:12 | 0:15 | 加洛普舞曲，含过渡、G 大调与 D 大调舞步和八度收尾 |
| 野蜂飞舞 | 136 | 1:41 | 0:19 | 半音下行、回旋、间奏和上行冲刺。低难度按拍交替，高难度轮指 |
| 匈牙利舞曲第五号 | 108 | 2:20 | 0:18 | 小调长音、切分、大调短奏和小调再现 |

- 四首重新编配左右手，沿用本地 FishSpeech 跟唱，保留跨越原哼唱音域边界的连续音阶。《演艺人》《土耳其进行曲》保持原谱、键位及哼唱音域。未修改判定、公共入口和记忆。
- 在独立副本 build/rag 运行 RagCheck.Run，六曲共 108 组自动演奏通过。新增推荐速度曲长、练习边界、旋律尾部与长空窗检查。六曲混音无非有限值或超幅，四首含准备和尾音分别为 175.18、135.57、105.22、143.75 秒。见 build/full-mix.log。Windows 构建通过，-rhythmCheck 满分 100 万，-gameCheck 与音游专项均失败 0 项。见 build/full-build.log、full-rhythm.log 和 full-game.log。尚未实测 Android 和真人演奏手感。

## 双指谱面与毛玻璃表情

- 基于 b687221。RagScore.Chart 在六曲共用出口合并三押、四押中连续的轨道，连续三轨及四轨变成一个金色宽音，隔开的三押变为宽音加单音。原本的普通双押保留。任一覆盖轨道都能击中，按下轨道负责长按释放和反馈。每个宽音只计一次分数与连击，角色沿用覆盖轨道对应的演出，满宽保留跳跃。
- 若长按占用与后续双押、长按或同区落点冲突，按十六分音符网格提前收尾。长度不足三格改点按。全平台共用谱面，判定窗口和音乐未变。
- 仅在毛玻璃状态下将常驻心情与普通待机口型分开，由 FacePerformance 按 13 种心情选择嘴型、眼神和脸红。保留说话、拖拽、思考与演出优先级。改前气鼓鼓和生闷气嘟嘴与微笑合计约 186%，饥饿、犯困也有双重嘴型。通过真实头像相机输出对照图，目录 build/highrefresh/build/before 和 faces。
- RagCheck.Run 通过六曲 × 两种长度 × 三档难度 × 22 档速度的双指占用检查。108 组完整回放含 270 个宽音（27 个长按），验证左右边界判定、自动演奏、分数和跳跃。日志 build/highrefresh/two-RagCheck.Run.log。

- GlassFaceCheck.Run -petCheck（不加 -quit）13 种常驻心情及 Huffy 戳脸反应零失败，已检查头像截图。Prototype.Build 成功，ARM64 测试 APK 通过 v2 签名验证。日志 build/highrefresh/two-GlassFaceCheck.Run.log、two-Prototype.Build.log。尚未实测安卓触屏与真机画面。

## 全局高刷与安卓音游输入

- 基于 7853f6c。FishRoom 启动及回前台时更新目标帧率。安卓通过 FishDisplay 申请当前分辨率可用的最高刷新率，系统仍可限帧。移动端抗锯齿从 4× 降至 2×，ChatFrost 只复用低分辨率模糊层约 33 ms，场景与 UI 每帧绘制。
- 手动演奏期间 RagTouch 在安卓窗口回调中记录按下、松开和取消，原事件继续交给 Unity。只在内存中保存触点及时间，暂停、离开或结束时解除监听。原生接口不可用时回退 Unity 输入。按 MotionEvent 时间与读取时的 uptime 差值映射到音乐时钟，按发生顺序处理后再结算当前帧。旧帧已结算的音符不回滚。
- RagInput 按手指分别绑定轨道，重叠按下独立判定，最后一根手指抬起才松开长按。触区跟随轨道透视，保留起按轨道。谱面、原校准和判定窗口不变。音游准备页 → 校准 → 触摸诊断，可查看平滑 FPS、累计按下、取消、上次按下到读取的等待时间及每轨在按数量。暂停后清零，等待值不包含屏幕和音频延迟。
- 独立构建目录 build/highrefresh。RagCheck.Run 通过 108 组回放及新增同帧多次按下、四押、交叠长按、取消和重置测试。Java 模拟回调转发、时间换算、坐标、释放监听及同分辨率选频通过。尚未实测安卓设备的实际刷新率、发热、长时间演奏及系统手势干扰。

- Prototype.Build 成功。ARM64 安卓测试包通过 v2 签名验证，DEX 中包含 FishDisplay、RagTouch。RoomCheck.Run -recordRoom 数据及棋盘检查通过，在第 150 行表情断言停止，后续未覆盖。旧基线 7853f6c 首次通过，隔离副本仅添加诊断日志后新旧均复现，0.458 秒时 happyEyes 均为 99.61，smirk 分别为 41.34、61.44，均未达到 65。详见 build/highrefresh-baseline/diagnose.log 和 build/highrefresh-room/diagnose.log。未改演出逻辑或断言。

## 六曲谱面与判定

- 验证使用独立副本 build/rag。RagCheck.Run 通过六曲 × 三档速度（60、推荐、144）× 两种曲长 × 三档难度共 108 组回放、同轨间距、窗口重叠、原曲专项。全部混音检查通过，校准页实测 +10 ms 后进入演奏。见 build/retune-mix.log、six-ui2.log。Windows 构建、-petCheck 配合 -rhythmCheck、-gameCheck 均退出 0，失败 0。日志 build/six-build.log、six-rhythm.log 和 six-game.log。尚未真人盲测、Android 实测。

- 《演艺人》沿用原键位。另五首在 [RagPatterns](../../BigFatFish/Assets/RagPatterns.cs) 中按乐句指定指序，数字 1 至 4 分别代表 D、F、J、K。音符时间跟随实际旋律起点，简单与普通按节拍减密。留出同轨重按间隔，结合低音与旋律间歇安排和弦。《野蜂飞舞》用连续轮指，修正开头音区跳变。《拨弦波尔卡》缩短尾音，《康康舞曲》和《匈牙利舞曲》增加低音与八度层次。
- 参考 [osu!mania 判定窗口](https://github.com/ppy/osu/blob/master/osu.Game.Rulesets.Mania/Scoring/ManiaHitWindows.cs) 与 [StepMania 按键匹配](https://github.com/stepmania/stepmania/blob/5_1-new/src/Player.cpp)。本项目 PERFECT 分别为 ±65、54、46 ms，GOOD 外沿 ±145、125、105 ms。重叠时选择同轨时间最近的音符，跳过的旧键计漏。尾键允许提前量取 95 ms 与长按长度四分之一的较小值。
- 计时用音频采样位置约束帧间插值，容差 12 ms。音符匀速过线。设置页右上角校准，范围 ±200 ms、步长 10 ms。常偏晚就增加，偏早就减少，点数字归零。偏移同步作用于谱面、角色与判定，在本机保存。按键仍使用 Unity 帧轮询，低帧率与蓝牙设备需真人验证。

## 曲库与谱面

- SVG 版在 build/rag 独立副本验证。四页封面截图为 build/rag/sketch3.png 至 sketch6.png。RagCheck.Run、Prototype.Windows、Windows -batchmode -petCheck -rhythmCheck 均退出 0，困难练习段自动输入 100 万分，失败 0。见 build/sketch-check.log、sketch-windows.log、sketch-rhythm.log。Android 未实测。

- 先前布局验证使用 build/rag 独立副本。RagCheck.Run、竖屏和矮窗 Play Mode 选曲翻页与演奏检查通过，见 build/cover-test.log 和 cover-short.log。Prototype.Windows 构建成功，Windows -batchmode -petCheck 分别追加 -rhythmCheck、-gameCheck 均退出 0，失败 0，见 build/cover-windows.log、cover-rhythm.log、cover-game.log。音游专项覆盖封面载入、点击选曲、取消准备、逐级返回、重入、144 BPM 困难练习段满分。Android 尚未实测。

- [SVG 封面原稿](../../BigFatFish/Assets/Resources/Harbor/RagSketchbook.svg) 使用路径和椭圆绘制，每曲一个独立分组，右下角带小鱼落款。4×4 图集每格 256 像素，按曲库顺序从左上逐行使用前 6 格，分组 id 为 RagTrack.Id。由已安装的 Unity Vector Graphics 在导入阶段生成 1024×1024 Texture2D。新增曲目需同步分组及格子坐标，RagCheck.Run 校验贴图尺寸和分组顺序。竖屏用双列卡片，较矮窗口用单列缩略图。卡片绘制和点击使用同一个 TrackCard 矩形。曲目设置页显示当前封面。

- 点击节奏钢琴直接打开选曲菜单，点封面进入曲目设置。按返回键或点左上角可回到原滚动位置，再返回小游戏。曲库显示作者、版本、建议 BPM 和乐曲时长，时长不含准备和尾音。设置页左右箭头或键盘方向键切曲，选曲恢复该曲推荐速度，保留难度和练习偏好。每曲支持三档难度、练习段、变速、离线钢琴、FishSpeech 哼唱与结算手账。
- [RagLibrary](../../BigFatFish/Assets/RagLibrary.cs) 登记 Harbor 资源名、曲名、作者、推荐速度、终点和练习切点。选择后按需载入单曲。曲谱为按起点、声部、音高排序的文本，每行起点、声部（0 旋律、1 伴奏）、MIDI 音高、时值，使用十六分音符网格。增曲同步更新资源署名和 RagCheck 曲数。
- 《演艺人》《土耳其进行曲》使用 Mutopia 公版钢琴谱。《拨弦波尔卡》《加洛普舞曲（康康舞曲）》《野蜂飞舞》《匈牙利舞曲》第五号为游戏钢琴编曲，含移调、固定速度和装饰音简化。见[随包署名](../../BigFatFish/Assets/StreamingAssets/Entertainer-credits.txt)。
- 谱面采用连续四轨和贯通节拍线，连击数位于中央偏上、下落音符后层，判定线与触控区保持原位。连击数跟随采样时钟回弹，三位数起缩小字号，每十连扩散粒子。侧光沿节拍移动，键帽贴图在打开时生成一次，按轨着色。顶部显示曲名、难度、速度和分数。
- 旧版记录（59ce9a8）。RagCheck.Run 验证 13 首 × 两种长度 × 三档难度共 78 组满分回放，另跑原曲速度与判定回归。临时 Play Mode 检查全部 13 首默认速度完整混音，检查非静音、峰值和尾音，并验证选曲、翻页、《土耳其进行曲》演奏及暂停。日志 build/library-final.log、build/split-test.log，截图 build/rag/tall*.png、split*.png。Prototype.Windows、Windows -batchmode -petCheck 分别追加 -rhythmCheck 和 -gameCheck 均退出 0，两项失败数均为 0，见 build/catalog-windows.log、catalog-rhythm.log、catalog-game.log。未逐音人工校对，Android 真机待测。

## 节奏钢琴反馈优化

- 每轨保留一条 RagHit 判定。PERFECT 为金色星芒，GOOD 为青色光点并区分偏早、偏晚，MISS 为红色碎片并区分漏键和长按松早。长按起点、持续和收尾分别反馈。四种短音通过 RagAudio.Strike 离线合成并缓存，命中时独立播放，多押按键数衰减，全局静音时关闭，暂停和退出立即停止。
- 计分规则与窗口不变。PERFECT 按每键满分计，GOOD 为 65%，MISS 不加分并断连。顶部显示总分和同一谱面时刻的实际加分，当前连击显示在谱面中央偏上。每十连闪光，二十连起高亮。暂停与结算页按三色列出计数，区分全连和全完美。
- Unity Play Mode 临时检查脚本使用 720×828 和竖屏截图检查判定区域与统计。RagCheck.Run 追加早晚判定、四押增量、长按失败、同拍分轨反馈检查，18 组通过。日志 build/fx-short2.log。Prototype.Windows 和 -batchmode -petCheck -rhythmCheck 退出 0，困难 144 BPM 练习段自动输入 100 万分，失败 0，见 build/fx-build.log 和 build/fx-rhythm.log。独立提取四段 44.1 kHz 音效，每段 120 毫秒，无削波。手机真机、蓝牙时延与不同设备上的混音听感待验。

## 节奏钢琴《演艺人》

- 小游戏 → 节奏钢琴 → 练习段或全曲 → 开始合奏。默认普通、72 BPM、全曲。60 至 144 BPM，每次增减 4。D、F、J、K 或多指触控四轨，短条到线时按下，长条按到尾端。空格或右上角暂停，失焦自动暂停，继续后长按有 240 毫秒接回时间。返回卡片会中止演奏。
- [RagScore](../../BigFatFish/Assets/RagScore.cs) 共用十六分音符时基，取高声部同时发声的最高音生成旋律。练习段 39.5 拍，全曲 303.5 拍。简单、普通、困难全曲分别有 332、506、912 个键，判定窗口分别为 ±145、125、105 毫秒。长按提前松开超出窗口算漏键。简单仅单押，普通和困难加入和弦。每键独立计分，满分 100 万。开启游戏记录时，完成一曲通过 PetLife.Note 留一条手账，不改胜负、连败和解锁。
- [RagAudio](../../BigFatFish/Assets/RagAudio.cs) 在后台按当前速度混合钢琴与 FishSpeech 元音，随语音音高移调。语音关闭只保留钢琴，全局静音仍可打谱。使用本地[曲谱和采样署名](../../BigFatFish/Assets/StreamingAssets/Entertainer-credits.txt)，不请求网络。运行时按整首生成单声道 PCM，60 BPM 全曲浮点缓冲约 26 MiB，创建 AudioClip 时另有引擎副本。低端机内存和准备时间待实测。
- [RagStage](../../BigFatFish/Assets/RagStage.cs) 以音频采样位置驱动谱面、琴键、双手和口型。按命中的同一时刻键位组合触发 15 种姿势，四押跳跃。[RagView](../../BigFatFish/Assets/RagView.cs) 复用毛玻璃，演奏时临时隐藏底栏。退出取消准备并释放音频。公共入口沿用游戏页与 FishRoom 更新循环，未修改聊天请求、记忆格式或演出表。
- Unity 2022.3.62f3c1 独立副本 build/rag。Editor 的 RagCheck.Run 覆盖两种曲长、三档难度和 60、72、144 BPM，验证无同轨重叠、长按早放、空打、满分和全部组合。Play Mode 检查竖屏和短窗口，72 BPM 全曲含准备与尾音约 256.67 秒，导出混音采样均为有限值。
- Prototype.Windows 通过。Windows 加 -batchmode -petCheck，分别追加 -rhythmCheck、-gameCheck、-voiceCheck、-stageCheck，均退出 0、失败 0。音游专项覆盖准备期间退出、重进、暂停续播、四押、自动输入与结算，144 BPM 困难练习段 100 万分。日志在 build/rag-*.log。不追加专项参数的 -petCheck 也通过。Android 多指和蓝牙音频延迟未实测。
- RoomCheck.Run 在 RoomCheck.cs 第 150 行 Independent smile and happy eyes 失败，改动前 1472cc8 同条件复现。后续断言未执行。详见 build/rag-room.log 和 build/rag-baseline-room.log，交演出窗口跟进。

## 游戏卡片与语音

- [GameCards](../../BigFatFish/Assets/GameCards.cs) 与 GlassChat 共用聊天面板。OnGlass 包含全部底栏页面以及 Gomoku、Board、Rhythm。首次进入调用 EnterChat，横滑或点击相邻底栏只移动内容，保留毛玻璃、头像、面板高度和聊天草稿。聊天请求未完成时切到游戏会取消该次请求并还原问题，切回可重新提交。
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
