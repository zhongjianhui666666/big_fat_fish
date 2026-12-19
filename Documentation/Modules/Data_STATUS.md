# Data · 公共数据

**当前** v0.5 已有实现。voiceChatChecks.log 覆盖临时记忆文件。RoomCheck.CheckPet 有备份和回拨断言，本次未运行（本机 build/ 历史记录，未复跑）。

- **已完成**　v1 宠物 JSON 及备份、本地聊天记录和明文长期记忆。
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
- 首批清空短期的行为已被后续更新替代。未做逐轮依赖追踪、跨文件清理日志、自动画像和事件接入。实际界面见 README，下一步按[方案](../MEMORY_DESIGN.md)补故障测试与结算回执。
- Windows Prototype.Windows 和两次 -petCheck -chatCheck 退出 0，含临时旧文件迁移、请求过滤、离线查称呼和设置页操作。build/mem-chat.log 与 mem-visible.log。未测 Android、真实联网和故障注入。

## 2026-12-18 持久对话与五子棋

- 取消 12 轮文字淘汰。在原记忆路径后加 .chat.jsonl 逐轮追加，缩略图只留最近 12 轮内存。启动读取全部文字，主界面每页渲染 24 轮。修改记忆后保留原文，以 epoch 隔离旧轮。单删聊天后，后续轮仅本机可见。备份导入及棋局见[接口](../INTERFACES.md)。
- 大档启动、合并和删除仍同步进行，受设备内存与空间限制。聊天文件异常时停止写入并保留原件。两份存档间无事务，可能遗漏保存后的最后一局。未做自动画像。
- Windows Prototype.Windows 构建成功。-petCheck -chatCheck 与 -petCheck -gameCheck 退出 0，日志 build/mem-chat.log、build/mem-game.log。包含 51 轮临时档重载、备份去重、开场冷却和真实棋局终局消费。Android Java 桥通过 API 35 javac 编译。系统文件对话框、真机和真实联网未测。

## 多对话与 AI 记忆

原 .chat.jsonl 归 main，其余按 GUID 分文件。v2 兼容添加 topics、active、profile、noAI。仅载入活跃对话，导入导出也只作用于活跃对话或手动笔记。清除 AI 摘要会轮换 epoch，旧轮保留本机。新版删对话按来源撤回。v2 新增 facts（属性、值、原句片段、来源对话和轮次）、withheld（停止引用的轮次 ID）。无来源的旧 profile 仅本机可见。单条撤回与更正会同步扫描各对话，屏蔽直接引用，改写或同义转述可能漏掉，短词可能误伤。原聊天仍可本机查看和导出。

## 2026-12-19 毛玻璃导航与分日日记

PetLife.days 保存按本地日历日去重的活动短句。原有 history 仍用于手账。ChatMemory.Pages 打开日记时按日期合并获准聊天、活动和五子棋。Store.diary 持久保存 AI 文本，删除对话会清理相关日期，清空 AI 记忆会整体失效。历史日期优先沿用已存版本。旧版无年份的历史不回填。多会话扫描仍同步，长档耗时待测。
