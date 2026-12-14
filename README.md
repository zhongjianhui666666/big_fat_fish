# BigFatFish · v0.1 本地原型

用 Unity 2022.3.62f3c1 打开 `BigFatFish/`，打开 `Assets/Room.unity`，把 Game 视图调为竖屏，按 Play。房间和角色在运行时生成。场景使用内置渲染管线和自定义卡通着色器，无需安装 URP。当前版本的目标是验证 Android 角色表现和触摸，暂未实现喂食、存档、小游戏和 AI。

## Windows 互动预览

桌面上的「大肥鱼 · 互动预览」直接打开本地 `build/Windows/BigFatFish.exe`。保留程序同目录的资源、运行库和 `build/BigFatFish.ico`。程序启动时短暂显示参考姿势，然后进入待机。预览支持鼠标点击。

| 按键 | 功能 |
|---|---|
| R | 回到浅蓝背景，定格参考姿势。点击即可恢复互动 |
| B | 切换浅蓝背景与房间 |
| 空格 | 从头播放跺脚 |
| J | 跳跃 |
| Esc | 退出 |

角色材质使用原贴图和头部描边遮罩，按 Blender 中各自的 MToon 阴影色、光源和阈值近似计算。桌面预览在常用窗口尺寸下以双倍宽高渲染后缩小，手机沿用直接渲染。两端使用同一份角色材质。像素爱心只在预览定格和跺脚时显示。

重建桌面程序前先关闭预览窗口，在 Unity 切换到 Windows x86_64，选择 **BigFatFish → Build Windows preview**。用 `-captureStudio` 启动独立程序可在程序目录保存一张 Studio.png 后退出。

## 互动

- 点头部会笑。连续快速摸三次会生气，短于 0.16 秒的重复输入会被过滤。
- 点身体播放约五秒的跺脚反应。点角色上方的舷窗跳跃。演出期间不重复排队。
- 点脚下偏左或偏右的地面会走几步，长按可引导视线。空闲会呼吸、眨眼和走动。
- 仅在本地验证。模型、贴图、衍生资源、视频和内含模型的 APK 的对外分发范围待确认。不要上传这些文件。

## 文件与重建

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

在 Unity 菜单选择 **BigFatFish → Build Android**。输出到仓库根目录下的 `build/BigFatFish-0.1-Toon.apk`，包名 `com.bigfatfish.pet`，ARM64、IL2CPP、最低 API 26、目标 API 35，使用本机调试签名。此环境的 Android Gradle 插件 7.4.2 对 API 35 会发出兼容性警告。

真机验收需另测触摸、横竖屏锁定、断网冷启动、切后台再返回、发热和十分钟帧率。编辑器帧率不能代表手机表现。
