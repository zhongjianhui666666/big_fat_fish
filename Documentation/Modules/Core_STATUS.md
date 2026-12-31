# Core · 公共核心

**当前** v0.6.0 本地测试。HomeRoutine 接入空闲调度。饱食和精力不足、忙碌及菜单打开时不发邀请。按本机日期与时段记录已做的日常，回拨不重复。关记录或开场回忆也会停用邀请。Picture 走原 Walk 和 Arrive。普通玩家保留问候，Checking 跳过新档问候，避免与摸头表情测试重叠。 验收证据见[游戏状态页](Game_STATUS.md)。

**历史** v0.5 已有实现。voiceRoomChecks.log 的 Pet 检查为 0 失败（本机 build/ 历史记录，未复跑）。

- **已完成**　房间初始化、离线推进、触摸与家具分派。
- **在做**　待核实，基线无在途记录。
- **未实现**　独立活动调度器。
- **主脚本**　[FishRoom.cs](../../BigFatFish/Assets/FishRoom.cs)、[PetInteraction.cs](../../BigFatFish/Assets/PetInteraction.cs)。
- **对外协作入口**　Pointer、Release、Feed。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　房间、数据、界面、演出、音频、游戏。
- **已知问题**　活动字符串和多处提前返回易漏掉更新。
- **下一步建议**　先测试菜单、后台、聊天之间的状态切换。

独立范围限经协调的单一交互分支。风险极高，帧顺序。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
