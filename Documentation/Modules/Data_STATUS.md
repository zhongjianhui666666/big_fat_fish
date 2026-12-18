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

## 2026-12-18 记忆 P0 首批

- ChatMemory 在旧文件原路径原子替换为 v2，避免保留会被误导入的旧副本。旧客户端不能安全回写。异常旧记录会保留原件并停写。宠物 v1 独立。128 条笔记带 ID、时间、来源、置顶和本机限制，配置与笔记一并保存。当前无加密，敏感词拦截有限。
- 修改、删除和设置保存后整批清空短期。未做逐轮依赖追踪、跨文件清理日志、自动画像和事件接入。实际界面见 README，下一步按[方案](../MEMORY_DESIGN.md)补故障测试与结算回执。
- Windows Prototype.Windows 和两次 -petCheck -chatCheck 退出 0，含临时旧文件迁移、请求过滤、离线查称呼和设置页操作。build/mem-chat.log 与 mem-visible.log。未测 Android、真实联网和故障注入。
