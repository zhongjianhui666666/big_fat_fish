# AI · 对话与意图

**当前** v0.5 已有实现。voiceChatChecks.log 的 Chat 检查零失败，覆盖本地请求与模拟回复。客户端请求已实现，端到端联网尚未验证（本机 build/ 历史记录，未复跑）。

- **已完成**　DeepSeek 双模式、图片请求、当天回顾、动作前缀。
- **在做**　待核实，基线无在途记录。
- **未实现**　多服务商适配、网络流式接收、持久分日日记。
- **主脚本**　[PetDialogue.cs](../../BigFatFish/Assets/PetDialogue.cs)。
- **对外协作入口**　SendChat、CancelChat、PetDialogue.AnswerText。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　数据、界面、演出、音频、游戏。
- **已知问题**　Connected 不检测余额。旧 JSON 与文本解析规则不同，Friends 凭据可提取。
- **下一步建议**　用脱敏样例覆盖取消、错误返回、未知标签和过长回复。

独立范围限协议解析与模拟输入。风险高，联网和动作时序。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
