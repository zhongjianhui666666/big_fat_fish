# BigFatFish · v0.3 海边卧室

用 Unity 2022.3.62f3c1 打开 `BigFatFish/`，打开 `Assets/Room.unity`，把 Game 视图调为竖屏，按 Play。房间和角色在运行时生成。场景使用内置渲染管线和自定义卡通着色器，无需安装 URP。宠物、手账和房间互动均在本地运行。

## 房间底栏

从左到右依次为喂食、聊天、小游戏、日记和设置。点击同一入口或菜单外可收起，切换入口可直接换菜单。聊天和日记的金钥匙表示需要 API Key。本版只有提示和设置预览，不接收或保存密钥，不发起模型请求。井字棋也仅作界面预留。手账作为本地互动记录保留在设置里。

## 照顾大肥鱼

| 点击位置 | 会发生什么 |
|---|---|
| 喂食 → 鱼饼 / 布丁 | 饱食 +30 / +15。生气时吃布丁有和解台词。饱食到顶就不再消耗食物 |
| 床 | 爬上床打盹，睡满 12 秒增加 24 精力，睡着时可以点醒 |
| 桌面、键盘、书 | 到桌前读一个故事，读完写入手账 |
| 电脑显示器或小游戏 → 捉星星 | 在 9 秒内等星星亮起并点显示器，共三次。成功会庆祝，失败会跺脚。浏览菜单时暂停倒计时 |
| 台灯或右上角太阳 / 月亮 | 切换昼夜并记住选择 |
| 设置 → 手账 | 查看近期的喂食、阅读、小憩、游戏和偷吃事件，最多保留 60 条。点下方翻页 |

每小时下降 4 点饱食；归零时她会自己找吃的，恢复 20 点。12 小时冷却，长时间离线只补一件偷吃事件。没有死亡或物品损失。用户不用登录。空闲时她会散步、读书、打盹或自己玩电脑。

存档在 Unity 的 Application.persistentDataPath 下，Windows 为 `%USERPROFILE%\AppData\LocalLow\BigFatFish\BigFatFish\pet-v1.json`。编辑器使用独立的 pet-editor.json。保留一个 .bak 副本。设备间没有自动同步。请勿把真实存档纳入 Git。

## Windows 互动预览

桌面上的「大肥鱼 · 互动预览」直接打开本地 `build/Windows-0.3/BigFatFish.exe`。保留程序同目录的资源、运行库和 `build/BigFatFish.ico`。程序默认进入卧室，支持鼠标点击。

| 按键 | 功能 |
|---|---|
| R | 回到浅蓝背景，定格参考姿势。点击即可恢复互动 |
| B | 切换浅蓝背景与房间 |
| 空格 | 从头播放跺脚 |
| J | 跳跃 |
| Esc | 返回上一级菜单，主界面下退出 |

角色材质使用原贴图和头部描边遮罩，按 Blender 中各自的 MToon 阴影色、光源和阈值近似计算。桌面预览在常用窗口尺寸下以双倍宽高渲染后缩小，手机沿用直接渲染。两端使用同一份角色材质。像素爱心只在预览定格和跺脚时显示。

重建桌面程序前先关闭预览窗口，在 Unity 切换到 Windows x86_64，选择 **BigFatFish → Build Windows preview**。用 `-captureStudio` 启动独立程序可在程序目录保存一张 Studio.png 后退出。

## 互动

- 点头部会笑。连续快速摸三次会生气，短于 0.16 秒的重复输入会被过滤。
- 点身体播放约五秒的跺脚反应。点角色上方的舷窗跳跃。演出期间不重复排队。
- 点脚下偏左或偏右的地面会走几步，长按可引导视线。空闲会呼吸、眨眼和走动。
- 仅在本地验证。模型、贴图、衍生资源、视频和内含模型的 APK 的对外分发范围待确认。不要上传这些文件。

## 文件与重建

底栏图标、表情、舷窗海景、贝壳墙纸、地毯和被面的源图形在 `Tools/harbor-art.cjs`。Unity 直接使用 `Assets/Resources/Harbor` 中的 PNG。只有重新绘制时才需要 Node.js，在仓库根目录运行以下命令。

```powershell
npm.cmd install --prefix build/icon-tools @resvg/resvg-js@2.6.2
$env:NODE_PATH = (Resolve-Path build/icon-tools/node_modules).Path
node Tools/harbor-art.cjs
```

本机私有目录 `BigFatFish/Assets/Private/` 中已经生成带材质、控制器与动画的 `Resources/Fish.prefab`。代码仓库不包含角色文件。只克隆代码时可看到房间，角色互动需要有权使用的模型。

在仓库根目录准备 `Fish_Motion.blend` 与 `Fish_Stomp.blend`，关闭 Unity 编辑器，在 PowerShell 执行以下命令。重建会更新私有目录下的导出资源及工程的 Room 场景，使用前保存本地改动。

```powershell
$blender = 'D:\SteamLibrary\steamapps\common\Blender\blender.exe'
$unity = 'D:\app\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
$project = (Resolve-Path .\BigFatFish).Path
New-Item -ItemType Directory -Force .\build | Out-Null
& $blender -b --factory-startup -Y Fish_Stomp.blend --python-exit-code 1 -P Tools/export_fish.py
if ($LASTEXITCODE -ne 0) { throw 'Blender export failed' }
function Invoke-FishEditor([string]$method,[string]$flags) {
    $argsList = "-batchmode -projectPath `"$project`" -buildTarget Android -executeMethod $method $flags -logFile `"$PWD\build\$method.log`""
    $p = Start-Process $unity -WindowStyle Hidden -Wait -PassThru -ArgumentList $argsList
    if ($p.ExitCode -ne 0) { throw "$method failed" }
}
Invoke-FishEditor 'Prototype.Init' '-quit'
Invoke-FishEditor 'RoomCheck.Run' '-recordRoom'
Invoke-FishEditor 'Prototype.Build' '-quit'
```

- Blender 4.5 的导出脚本读取原文件副本，合并 24 fps 动作轨，输出 FBX 与 6 张贴图。Idle 0–72、Walk 73–97、Jump 98–146、Stomp 147–266。改动帧范围时同步修改 `Assets/Editor/FishImport.cs`。
- `Prototype.Init` 负责首次生成或重建私有角色和房间。一般开发直接用 Unity 的 Play。预览菜单仅供本地检查，使用编辑器临时网格抓取姿势。
- `RoomCheck.Run` 在实际 Play Mode 中用模拟触点检查待机、摸头、跺脚、打断保护、复位、跳跃与走动。可去掉 `-recordRoom` 省去序列帧。运行时请勿传 `-quit`。
- 正式项目的入口脚本为 `Assets/FishRoom.cs`，房间布置在 `Assets/Harbor.cs`。运行时表情由 Animator 和 LateUpdate 协调，跺脚片段独占面部通道。

## Android

在 Unity 菜单选择 **BigFatFish → Build Android**。输出到仓库根目录下的 `build/BigFatFish-0.3.apk`，包名 `com.bigfatfish.pet`，ARM64、IL2CPP、最低 API 26、目标 API 35，使用本机调试签名。此环境的 Android Gradle 插件 7.4.2 对 API 35 会发出兼容性警告。

## 检查

`RoomCheck.Run` 先检查饱食结算、时钟回拨、偷吃、冷却和备份恢复，再进入 Play Mode 检查角色与卧室。Windows 独立程序带 `-petCheck` 启动时会用独立内存状态执行底栏、家具、小游戏、投喂与手账测试，在程序目录输出截图，结束时退出。加上 `-uiCheck` 只跑菜单和昼夜预览。测试不改用户存档。

真机验收需另测触摸、横竖屏锁定、断网冷启动、切后台再返回、发热和十分钟帧率。编辑器帧率不能代表手机表现。
