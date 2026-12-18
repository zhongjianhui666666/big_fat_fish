# Audio · 语音与音频

**当前** v0.5 已有实现。speechFilm.log 与 voiceLive.log 的 Voice 检查零失败。手机录音、权限拒绝与后台恢复已实现，尚未验证（本机 build/ 历史记录，未复跑）。

- **已完成**　离线拟声、六项设置、嘴型采样、变调学舌。
- **在做**　待核实，基线无在途记录。
- **未实现**　真人语义朗读、统一混音管理。
- **主脚本**　[FishSpeech.cs](../../BigFatFish/Assets/FishSpeech.cs)、[FishVoice.cs](../../BigFatFish/Assets/FishVoice.cs)、[EchoShell.cs](../../BigFatFish/Assets/EchoShell.cs)。
- **对外协作入口**　Speak、Caption、FinishVoice、EchoShell.Toggle。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　核心、演出、界面、数据。
- **已知问题**　音效归 StagePlayer，舞曲归 MoodDance，音频暂停与打断需要同步考虑。
- **下一步建议**　用 -voiceCheck 验证长句与静音，再检查真机录音清理。

独立范围限FishSpeech 波形算法。风险中，时钟与资源释放。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
