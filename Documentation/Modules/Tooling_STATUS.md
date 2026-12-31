# Tooling · 构建与验收

**0.6.4**　基于 v0.6.0，Android versionCode 10。Prototype.Build 和 Prototype.Windows 使用 LauncherArt 从原有模型生成应用图标，私有图像留在 Assets/Private/Launcher。构建产物为 build/BigFatFish-0.6.4.apk 和 build/Windows-0.6.4。

**当前** v0.6.0 本地测试。Prototype.Build 与 Prototype.Windows 普通构建输出 0.6.0，Android versionCode 6。调试签名已核对。新增 KeepsakeCheck.Run 与 Windows -petCheck -homeCheck。独立测试目录仅同步运行素材和脚本，禁止向外发送含内置额度的 Friends 测试包。当前未测试真实 Android 安装。 验收证据见[游戏状态页](Game_STATUS.md)。

**历史** v0.5 已有实现。speechWin64Windows.log、speechWin64Friends.log 显示 Windows 构建完成，speechAndroidBuild.log、speechAndroidFriends.log 显示 APK 成功。Windows-0.5/console2.log 记录 Console 零失败（本机 build/ 历史记录，未复跑）。

- **已完成**　Windows 和 Android、独立测试台、编辑器检查、权限后处理。
- **在做**　待核实，基线无在途记录。
- **未实现**　仓库内自动 CI 流水线。
- **主脚本**　[DesktopPreview.cs](../../BigFatFish/Assets/DesktopPreview.cs)、[AnimationDesk.cs](../../BigFatFish/Assets/AnimationDesk.cs)、[Editor/Prototype.cs](../../BigFatFish/Assets/Editor/Prototype.cs)、[Editor/FishImport.cs](../../BigFatFish/Assets/Editor/FishImport.cs)、[Editor/FishExpressions.cs](../../BigFatFish/Assets/Editor/FishExpressions.cs)、[Editor/FaceStudy.cs](../../BigFatFish/Assets/Editor/FaceStudy.cs)、[Editor/ExplicitPermissions.cs](../../BigFatFish/Assets/Editor/ExplicitPermissions.cs)、[Editor/RoomCheck.cs](../../BigFatFish/Assets/Editor/RoomCheck.cs)。
- **对外协作入口**　Prototype.Windows、Build、Friends、RoomCheck.Run。跨模块调用参见[调用契约](../INTERFACES.md)。
- **依赖与协作**　全部运行模块、私有资产、工具链。
- **已知问题**　独立工作树缺私有资源。测试和录屏会在程序目录写同名文件。
- **下一步建议**　日志同时记录提交、平台和参数，普通构建检查无共享凭据。

独立范围限专用测试样例或离线工具。风险极高，重建与输出覆盖。跨域改动按[协作规则](../AI_DEVELOPMENT_RULES.md)交接。

## 最小验收选择

[README 的环境与重建说明](../../README.md)给出完整调用方式。每次单选专项，避免多个开关命中前置分支。

|触及范围|检查|
|---|---|
|编辑器数据与房间|RoomCheck.Run 先 CheckPet、CheckStage，再 Play Mode。不要传 -quit |
|Windows 基线|普通程序带 -petCheck，查 Pet checks failed 为 0。菜单快速路径追加 -uiCheck |
|触摸、棋局、姿态|分别追加 -stageCheck 或 -acting |
|测试台、舞蹈|分别追加 -deskCheck、-dances -fin、-dances -spring |
|聊天、语音|分别追加 -chatCheck、-voiceCheck。默认模拟数据，不验证在线模型 |
|导入或平台|核对目标构建结果及包内资源。Android 另测权限、后台、中文输入与性能 |

每次检查记录构建提交、命令、退出码、失败计数和日志相对路径。截图标签只证明走到对应步骤，外观要另验。角色资源缺失、平台不可用或日志无法归属时，明确写出缺口。
