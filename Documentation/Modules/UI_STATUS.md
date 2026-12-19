# UI · 公共界面

**当前** v0.5 已有实现。voiceChatChecks.log 和 speechFilm.log 覆盖桌面交互。Android 选图已实现，尚未验证（本机 build/ 历史记录，未复跑）。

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

GameCards 处理聊天右滑抽屉与新建、切换、删除。左滑到游戏不变。GlassChat 在记忆管理第四栏加入 AI 记忆页。切换会中止正在等待的普通回复，文字草稿仅在当前进程保留，未发图片不跨对话。
