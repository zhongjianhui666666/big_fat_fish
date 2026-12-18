# Room · 房间与渲染

**当前** v0.5 已有实现。voiceRoomChecks.log 覆盖床、书桌和电脑。材质已实现，跨设备一致性尚未验证（本机 build/ 历史记录，未复跑）。

- **已完成**　卧室布置、可移动家具组、角色和环境着色器。
- **在做**　待核实，基线无在途记录。
- **未实现**　运行时房间编辑器。
- **主脚本**　[Harbor.cs](../../BigFatFish/Assets/Harbor.cs)、[CabinMesh.cs](../../BigFatFish/Assets/CabinMesh.cs)。
- **对外协作入口**　Harbor 构造、Home、Bed、Desk、Group。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　核心、资源、演出。
- **已知问题**　家具视觉和交互位置分开维护，改家具可能使触点错位。
- **下一步建议**　改几何后复查两种竖屏比例的点击和遮挡。

独立范围限不改锚点的装饰几何。风险中，命中与材质。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
