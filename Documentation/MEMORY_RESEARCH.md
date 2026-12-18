# 长期记忆调研 · 源码与取舍

2026-12-18 核查。以下链接固定到所读的 GitHub 快照。只做静态检查，未运行插件、后端或基准测试。名称相近的插件以链接中的仓库为准。实施时只需阅读[大肥鱼方案](MEMORY_DESIGN.md)。

## 1. AstrBot 核心如何保持上下文

- [ConversationManager](https://github.com/AstrBotDevs/AstrBot/blob/83886cf0032abc0644aa45dbfb27515d11af2f67/astrbot/core/conversation_mgr.py#L61) 管理会话与消息事件写入，也提供[删除回调](https://github.com/AstrBotDevs/AstrBot/blob/83886cf0032abc0644aa45dbfb27515d11af2f67/astrbot/core/conversation_mgr.py#L217)。[按上下文预算触发压缩](https://github.com/AstrBotDevs/AstrBot/blob/83886cf0032abc0644aa45dbfb27515d11af2f67/astrbot/core/agent/context/manager.py#L24)后，[LLMSummaryCompressor](https://github.com/AstrBotDevs/AstrBot/blob/83886cf0032abc0644aa45dbfb27515d11af2f67/astrbot/core/agent/context/compressor.py#L130) 按整轮划分旧内容与保留原文的近轮。摘要适合接续话题，不足以证明用户有某项长期偏好。
- [内置群聊上下文](https://github.com/AstrBotDevs/AstrBot/blob/83886cf0032abc0644aa45dbfb27515d11af2f67/astrbot/builtin_stars/astrbot/group_chat_context.py#L156) 在异步图片描述返回后检查缓冲区是否仍有效，按消息 ID 消费到本轮之前。大肥鱼可以借此处理请求中途清空记忆、切换游戏和重复注入当前问题。单人宠物无需平台路由、群消息缓冲和每次上下文超长时的额外摘要请求。

## 2. 四个社区插件解决了不同问题

| 项目与实查入口 | 已观察到的机制 | 对大肥鱼的判断 |
|---|---|---|
| Bluezeamer / [astrbot_plugin_memory](https://github.com/Bluezeamer/astrbot_plugin_memory/blob/587a884805aa3e15eed5e86e6ce9ea442690b70f/main.py#L278) · [查详情](https://github.com/Bluezeamer/astrbot_plugin_memory/blob/587a884805aa3e15eed5e86e6ce9ea442690b70f/main.py#L352) · [创建](https://github.com/Bluezeamer/astrbot_plugin_memory/blob/587a884805aa3e15eed5e86e6ce9ea442690b70f/main.py#L431) | 按用户维护角色设定、画像、历史索引、备忘录。请求拼入索引，工具按记录 ID 读详情。也有修改角色设定的工具 | 保留短索引和详情分离。按问题取几张卡，固定人设由游戏持有。完整索引随记录增长，整份发送会泄漏无关内容 |
| lxfight-s-Astrbot-Plugins / [astrbot_plugin_livingmemory](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/managers/profile_manager.py#L356) · [提取](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/processors/memory_processor.py#L718) | 处理对话并形成结构化记忆。画像 set / remove 核对证据与置信度，不足时进入候选，append 有独立逻辑 | 优先借鉴。大肥鱼对追加也检查来源。模型自报置信度不能代替用户确认，宠物说过的话不能当成用户自述 |
| 同上 · [混合检索](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/retrieval/hybrid_retriever.py#L42) · [双路](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/retrieval/dual_route_retriever.py#L41) · [工具预算](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/tools/agentic_recall_budget.py#L17) | 文档层将 BM25、向量排名融合，另有文档和图结果合并，工具预算分别限制次数、时间和结果长度 | 先用精确槽位、事件过滤、中文词组和一跳关系。借用多重预算，首版省去图服务、向量模型与多次模型往返 |
| 同上 · [归并](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/managers/consolidation_manager.py#L156) · [寿命](https://github.com/lxfight-s-Astrbot-Plugins/astrbot_plugin_livingmemory/blob/886465581db26e709052b68d81b0e7eb0aa079b4/core/managers/atom_lifecycle_manager.py#L65) | 按作用域分组后可做语义聚合。过期与延后移出全文索引有不同阶段 | 适合按局、按日聚合。自动降权和用户主动删除走不同路径，后者必须清除正文和衍生物 |
| zouyonghe / [astrbot_plugin_agentmemory](https://github.com/zouyonghe/astrbot_plugin_agentmemory/blob/7500c5773edb4a40e0aa540972c7078fbb67753d/main.py#L24) · [查询与采集](https://github.com/zouyonghe/astrbot_plugin_agentmemory/blob/7500c5773edb4a40e0aa540972c7078fbb67753d/main.py#L206) · [工具](https://github.com/zouyonghe/astrbot_plugin_agentmemory/blob/7500c5773edb4a40e0aa540972c7078fbb67753d/main.py#L375) | project、平台、发送者组合限定作用域，扩大检索后再过滤。提供查、记、忘工具。响应钩子可把截短的双方对话交给外部服务，capture 缺省为开 | 区分工具查询与后台采集。查之前就限定本地存档，不做远程全量采集。模型只能申请有限读取或提出候选，删除由本机用户确认 |
| yussica1016 / [astrbot_plugin_memory_system](https://github.com/yussica1016/astrbot_plugin_memory_system/blob/ee869021248943420e88a2d88276b897187bf3a0/main.py#L170) · [合并](https://github.com/yussica1016/astrbot_plugin_memory_system/blob/ee869021248943420e88a2d88276b897187bf3a0/main.py#L220) · [主动浮现](https://github.com/yussica1016/astrbot_plugin_memory_system/blob/ee869021248943420e88a2d88276b897187bf3a0/main.py#L310) | 按需计算时间衰减，核心层单独保留。对近期同类项做二元组相似度或包含匹配，综合重要度、情绪和未解决状态挑选回忆 | 借用按需衰减和未完事件。相似度只找候选，“喜欢甜的”和“不喜欢甜的”不能合并。检索不增加可信度，避免反复提到同一件事 |

## 3. 两个通用开源系统补充了什么

- Mem0 的[抽取和去重](https://github.com/mem0ai/mem0/blob/01e71093f862b7a76d83384433f7be3a955da06e/mem0/memory/main.py#L952)将上游错误与无结果分开，对本批及取回的既有条目查内容哈希，并有[写入历史](https://github.com/mem0ai/mem0/blob/01e71093f862b7a76d83384433f7be3a955da06e/mem0/memory/main.py#L1096)。适合借鉴失败分型、批内防重和来源追踪。内容哈希无法区分两盘同结果的棋，不能作为事件主键。历史保留旧正文会增加用户彻底删除的难度。
- Graphiti 的[边字段](https://github.com/getzep/graphiti/blob/cdb6ff92721d4b575ea7e5c70465b3cb0791552f/graphiti_core/edges.py#L80)和[时间失效逻辑](https://github.com/getzep/graphiti/blob/cdb6ff92721d4b575ea7e5c70465b3cb0791552f/graphiti_core/utils/maintenance/edge_operations.py#L771)区分事实有效期、记录失效时间和出处。大肥鱼只需在记录中区分发生、获知、有效截止三个时间。用户改口和纠错含义不同，前者可以保留过去，后者应消除错误。当前规模不需要图数据库。

## 4. 方案选择依据

| 路径 | 优势 | 当前代价与决策 |
|---|---|---|
| 继续所有笔记随请求发送 | 改动少 | 无关内容长期占用上下文，无法可靠表达时间、冲突和撤回。优先替换 |
| 本地有界文件 + 结构化事件 + 按需选取 | 复用 Unity 序列化及游戏事件，断网可回忆，容易逐条核验 | 对别名和长距离语义弱。先用[验收用例](MEMORY_CASES.md)测，再根据漏召回样本升级 |
| 本地 SQLite / FTS | 索引与事务适合更大规模 | 需确认 Android IL2CPP、中文分词、迁移与备份删除。只有实测超预算或跨记录一致性需要时引入 |
| 云端记忆服务 / 图谱 / 每轮模型提取 | 有利于跨设备、大语料和开放式查询 | 增加服务依赖、传输范围、费用及撤回难度。首版没有这些依赖 |

以上只借鉴机制，未引入第三方代码、数据库或服务。若后续复用具体实现，再核对对应版本许可、依赖与真实设备表现。
