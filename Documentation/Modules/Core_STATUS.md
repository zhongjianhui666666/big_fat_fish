# Core · 公共核心

**当前** v0.5 已有实现。voiceRoomChecks.log 的 Pet 检查为 0 失败（本机 build/ 历史记录，未复跑）。

- **已完成**　房间初始化、离线推进、触摸与家具分派。
- **在做**　待核实，基线无在途记录。
- **未实现**　独立活动调度器。
- **主脚本**　[FishRoom.cs](../../BigFatFish/Assets/FishRoom.cs)、[PetInteraction.cs](../../BigFatFish/Assets/PetInteraction.cs)。
- **对外协作入口**　Pointer、Release、Feed。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　房间、数据、界面、演出、音频、游戏。
- **已知问题**　活动字符串和多处提前返回易漏掉更新。
- **下一步建议**　先测试菜单、后台、聊天之间的状态切换。

独立范围限经协调的单一交互分支。风险极高，帧顺序。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
