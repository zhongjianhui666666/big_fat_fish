# Game · 小游戏

**当前** v0.5 已有实现。Windows-0.5/stage5.log 的 Stage 检查覆盖棋局。voiceRoomChecks.log 覆盖电脑入口。所有结局组合待核实（本机 build/ 历史记录，未复跑）。

- **已完成**　井字棋、单人和合作电脑活动、连败反馈与解锁。
- **在做**　待核实，基线无在途记录。
- **未实现**　统一终局协议、五子棋。
- **主脚本**　[Noughts.cs](../../BigFatFish/Assets/Noughts.cs)。
- **对外协作入口**　BeginRound、PlaceMark、StartStarGame。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　核心、数据、演出、界面。
- **已知问题**　Result 为零不表示必然平局，两个游戏使用不同统计入口。
- **下一步建议**　给重复点击、退出、平局和合作计时加回归样例。

独立范围限Noughts 规则与策略。风险高，结算分散。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
