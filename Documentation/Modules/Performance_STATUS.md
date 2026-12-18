# Performance · 演出

**当前** v0.5 已有实现。Windows-0.5/stage5.log、Windows-0.5/hairAct.log、Windows-0.5/tripleCapture.log、Windows-0.5/springLive.log 分别记录 Stage、Acting、Fin、Spring 零失败，均为旧记录（本机 build/ 历史记录，未复跑）。

- **已完成**　节拍推进、有限恢复、手势、情绪待机、两段舞。
- **在做**　待核实，基线无在途记录。
- **未实现**　多层挂起与进程重启逐帧恢复。
- **主脚本**　[PetShows.cs](../../BigFatFish/Assets/PetShows.cs)、[StagePlayer.cs](../../BigFatFish/Assets/StagePlayer.cs)、[FacePerformance.cs](../../BigFatFish/Assets/FacePerformance.cs)、[GestureRig.cs](../../BigFatFish/Assets/GestureRig.cs)、[MoodDance.cs](../../BigFatFish/Assets/MoodDance.cs)。
- **对外协作入口**　Perform、ShowClock.Enter、RequestDance。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　核心、房间、音频、数据。
- **已知问题**　模型骨名、BlendShape 和姿态比例耦合，旧测试早于语音版。
- **下一步建议**　重验跺脚配音、拖拽恢复和舞曲切换。

独立范围限已分配的单组节拍或独立面部调整。风险高，骨骼与节拍共享。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。
