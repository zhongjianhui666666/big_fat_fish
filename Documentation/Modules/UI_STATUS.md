# UI · 公共界面

**当前** v0.6.0 本地测试。GameCards 两列三行。布置页含全景预览、确认移除和取消恢复。日记增加目录跳转、日期收藏和大屏贴纸，高度不足时优先保留正文与翻页。游戏记忆页包含记录、开场回忆与闲时邀请。已在 Unity Game 视图验看 720×828 和 564×1089。 验收证据见[游戏状态页](Game_STATUS.md)。

**历史** v0.5 已有实现。voiceChatChecks.log 和 speechFilm.log 覆盖桌面交互。Android 选图已实现，尚未验证（本机 build/ 历史记录，未复跑）。

- **已完成**　IMGUI 面板、聊天拖动、动态头像、图文、记忆与语音设置。
- **在做**　待核实，基线无在途记录。
- **未实现**　完整 LaTeX 和全量 SVG 规范。
- **主脚本**　[PetHud.cs](../../BigFatFish/Assets/PetHud.cs)、[GlassChat.cs](../../BigFatFish/Assets/GlassChat.cs)、[ChatPage.cs](../../BigFatFish/Assets/ChatPage.cs)、[ChatMath.cs](../../BigFatFish/Assets/ChatMath.cs)、[ChatSketch.cs](../../BigFatFish/Assets/ChatSketch.cs)、[ChatPhoto.cs](../../BigFatFish/Assets/ChatPhoto.cs)、[ChatFrost.cs](../../BigFatFish/Assets/ChatFrost.cs)、[ChatRim.cs](../../BigFatFish/Assets/ChatRim.cs)、[VoicePanel.cs](../../BigFatFish/Assets/VoicePanel.cs)。
- **对外协作入口**　Click、Draw、Dismiss、ScrollChat。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　核心、AI、数据、音频、游戏、演出。
- **已知问题**　ChatRim 同时改 FishRoom 和 PetHud，滚动、头像位置与相机裁剪互相影响。
- **下一步建议**　测真机输入法、返回、长回复和选图取消。

独立范围限独立数学排版或静态图形解析。风险极高，命中和导航共用。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。

## 2026-12-18 记忆管理

设置 → 记忆与人设。GlassChat 提供对话、长期、棋局、人设和备份面板。ChatPhoto 和 Android PhotoPicker 复用文件选择流程。Windows 预览可用。Android 文件选择、长档性能待真机测试。

## 多对话与 AI 记忆

GameCards 处理聊天左边缘右滑抽屉与新建、切换、删除。左滑到游戏不变。GlassChat 在记忆管理第四栏加入 AI 记忆页。切换会中止正在等待的普通回复，文字草稿仅在当前进程保留，未发图片不跨对话。

## 2026-12-19 毛玻璃导航与分日日记

GameCards 管理五页滑动，Slot 依次为 -1 至 3。PetHud.GlassMenu 绘制和命中喂食与设置，松手确认，喂食经 Dismiss 回调执行。聊天靠左起滑打开对话列表。日记纸面翻页、两侧换模块。书页绘制见 [FishDiary](../../BigFatFish/Assets/FishDiary.cs)。
Windows 预览构建成功。build/glass-{game,chat,voice,desk,pet,stage}Check.log 各专项零失败。宠物与演出在最终调整日记断行和设置文案前执行，其余在调整后复跑。覆盖翻页、底栏切换、对话抽屉、投喂、日记写入失效、联网材料过滤、语音及动画测试台。Android 与真实 API 未测。
