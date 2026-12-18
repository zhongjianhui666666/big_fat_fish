# Data · 公共数据

**当前** v0.5 已有实现。voiceChatChecks.log 覆盖临时记忆文件。RoomCheck.CheckPet 有备份和回拨断言，本次未运行（本机 build/ 历史记录，未复跑）。

- **已完成**　v1 宠物 JSON 及备份、内存短期对话和明文长期记忆。
- **在做**　待核实，基线无在途记录。
- **未实现**　跨设备同步、通用版本迁移。
- **主脚本**　[PetLife.cs](../../BigFatFish/Assets/PetLife.cs)、[ChatMemory.cs](../../BigFatFish/Assets/ChatMemory.cs)。
- **对外协作入口**　Advance、Round、Finish、Load、Save、Edit。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　核心提供时钟和路径，AI 与界面读写。
- **已知问题**　宠物备份机制不覆盖 notes。运行时与编辑器文件区分，独立树的普通玩家仍可能共享同一存档。
- **下一步建议**　用临时路径测损坏、缺字段、时间回拨及备份恢复。

独立范围限纯数据边界测试。风险极高，存档兼容。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
