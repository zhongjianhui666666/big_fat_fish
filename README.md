# BigFatFish · v0.5 一起吃饭

用 Unity 2022.3.62f3c1 打开 `BigFatFish/`，打开 `Assets/Room.unity`，把 Game 视图调为竖屏，按 Play。房间和角色在运行时生成。场景使用内置渲染管线和自定义卡通着色器，无需安装 URP。宠物、手账和房间互动均在本地运行。

## 房间底栏

**朋友测试版**（文件名含 Friends）默认使用共享测试额度。设置 → DeepSeek 可以本次停用，也可填入个人密钥覆盖。留空并选择「使用共享测试额度」可恢复。重启后恢复共享额度。拿到包的人可以提取密钥，请只私下分发。测试结束时在服务商后台撤销这把密钥，已分发的旧包才会失去访问权限。

从左到右依次为喂食、聊天、小游戏、日记和设置。手账与记忆管理都在设置里。点击聊天，大肥鱼会跟着面板升起。点右上角 × 返回房间。联网聊天和当天日记回顾需要在设置中填写 DeepSeek 密钥，仅本次运行有效。

在输入框上方选择闲聊或认真模式。闲聊偏向短句，可请大肥鱼跳舞或画画。认真模式开启深度思考，适合需要推理或分步说明的问题。可滚动查看长文、复制最新回复、停止等待。停止不能撤销已经提交的请求或费用。

本次运行保留最近 12 轮对话。输入「记住：我喜欢蓝莓布丁」离线保存，再输入「查记忆 蓝莓」查询。最多 128 条，每条 96 字。「设置 → 记忆与人设」可新增、编辑、置顶、设为仅本机或删除。保存人设选项、修改或删除长期记录都会清空本次短期对话。原路径 `notes-v1.json` 原地升级到 v2，旧客户端不兼容。文件为明文，请勿保存敏感信息。

联网发送和回顾可能计费。DeepSeek 会收到当前问题、人设和宠物状态。「记忆与人设 → 人设与选项」可编辑人设或恢复默认，并分别控制长期引用（默认关）、近期对话和今日手账（默认开）。手账在问到今天或日记时最多带四条。仅本机限制长期条目的引用，自己在普通联网消息里写出的内容仍会发送。点击面板上方的大肥鱼会触发本地反馈，连续点几下还会有不同台词。反馈也计入近期对话。

### 语音设置

从设置打开「语音设置」，可以试听、单独关闭配音，或拖动音量、语速、音高、音色亮度、起音滑音和句间停顿。改动保存在本机。总音效关闭时，语音也会静音。恢复默认使用大肥鱼的原始声线和 55% 播放音量。

房间、小游戏和闲聊使用 [bibibobo](https://github.com/hakihakii/bibibobo) 的大肥鱼声线，在本地合成拟声对白。一个汉字一声，英文单词和数字按组发声。问号上扬、感叹号升调，省略号下滑。声音无需联网或额外 API。聊天在收到回复后按音频进度逐字显示，点「显示全文」可以跳过。认真模式或静音时整段显示。代码块、公式和 SVG 跳过配音。

### 聊天图文

按住聊天面板顶部的短柄或标题往上拖，超过一半松手即可展开。大肥鱼会从玻璃后方缩进回复旁的圆形头像。往下拖标题可让她重新扒住面板。拖动消息区只滚动聊天记录。点 ×、再次点聊天或按返回键，会收起面板并回到房间。

点输入栏左侧的图片按钮选一张图，预览后可以点缩略图取消。按发送才会把本次图片交给 DeepSeek。Windows 支持 JPG 和 PNG，Android 使用系统选图器。已发图片只在本次运行的对应消息中保留缩略图，之后不会自动重发图片。不要上传不愿分享的个人信息。

回复支持常用 Markdown 标题、列表、引用、强调、代码块和表格。数学式可用 `$...$`、`$$...$$`、`\(...\)`、`\[...\]`，支持上下标、分数、平方根和常见符号。复杂 LaTeX 环境暂不支持。可以试试「用 SVG 画一条微笑的小鲸鱼」。聊天内只画静态基础图形，复杂图形可复制最新回复查看源码。

## 照顾大肥鱼

| 点击位置 | 会发生什么 |
|---|---|
| 喂食 → 鱼饼 / 布丁 | 饱食 +30 / +15。生气时吃布丁有和解台词。饱食到顶就不再消耗食物 |
| 喂食 → 一起吃 | 她把热饭递到面前。点碗接下，她会眯眼拍手。等一会儿，她会自己吃掉。两种结果都不改变饱食度 |
| 床 | 爬上床打盹，睡满 12 秒增加 24 精力，睡着时可以点醒 |
| 书桌左侧的小本子 | 拿出画板画鲸鱼，画完给你看 |
| 小游戏 → 井字棋 | 你执蓝圈先手。她会观察局面、庆祝、闹脾气。完成一局后，设置中可找到回声贝壳 |
| 桌面、键盘 | 到桌前读一个故事，读完写入手账 |
| 电脑显示器或小游戏 → 捉星星 | 在 9 秒内等星星亮起并点显示器，共三次。成功会庆祝，失败会跺脚。浏览菜单时暂停倒计时 |
| 台灯或右上角太阳 / 月亮 | 切换昼夜并记住选择 |
| 设置 → 手账 | 查看近期的喂食、阅读、小憩、游戏和偷吃事件，最多保留 60 条。点下方翻页 |

每小时下降 4 点饱食；归零时她会自己找吃的，恢复 20 点。12 小时冷却，长时间离线只补一件偷吃事件。没有死亡或物品损失。用户不用登录。空闲时她会散步、读书、打盹或自己玩电脑。

存档在 Unity 的 Application.persistentDataPath 下，Windows 为 `%USERPROFILE%\AppData\LocalLow\BigFatFish\BigFatFish\pet-v1.json`。编辑器使用独立的 pet-editor.json。保留一个 .bak 副本。设备间没有自动同步。请勿把真实存档纳入 Git。

## Windows 互动预览

桌面上的「大肥鱼 · 互动预览」直接打开本地 `build/Windows-0.5/BigFatFish.exe`。保留程序同目录的资源、运行库和 `build/BigFatFish.ico`。程序默认进入卧室，支持鼠标点击。

| 按键 | 功能 |
|---|---|
| R | 回到浅蓝背景，定格参考姿势。点击即可恢复互动 |
| B | 切换浅蓝背景与房间 |
| 空格 | 从头播放跺脚 |
| J | 跳跃 |
| Esc | 返回上一级菜单，主界面下退出 |

角色材质使用原贴图和头部描边遮罩，按 Blender 中各自的 MToon 阴影色、光源和阈值近似计算。桌面预览在常用窗口尺寸下以双倍宽高渲染后缩小，手机沿用直接渲染。两端使用同一份角色材质。像素爱心只在预览定格和跺脚时显示。

重建桌面程序前先关闭预览窗口，在 Unity 切换到 Windows x86_64，选择 **BigFatFish → Build Windows preview**。用 `-captureStudio` 启动独立程序可在程序目录保存一张 Studio.png 后退出。

## 动画测试台

桌面双击「大肥鱼 · 动画测试台」可直接进入独立预览。普通房间里点「设置 → 动画测试台」，Windows 也可按 F2。请先结束正在进行的捉星星对局或等待联网回复。预览会替换当前动作，退出后回到房间，不会计入手账或结算游戏奖励。独立窗口退出时直接关闭。

点分类再点动作即可播放。顶部控制声音，下方可查看时间、当前动作和表情。支持单次、循环、重播、暂停以及 0.5 / 1 / 2 倍速。变速时声音的音高也会变化。空格暂停或继续，R 重播，方向键左右切换同组动作，Esc 退出。

Windows 启动参数 `-animationConsole` 直接打开独立测试台。`-petCheck -deskCheck` 自动检查菜单入口、演出覆盖、切换、暂停、倍速和退出恢复。

## 互动

- 站在房间里空闲时，点右上角心情图标可以轮播两段舞。默认先跳摆尾舞，超开心时先跳坐着转圈的弹弹舞。跳舞时再点可以切舞，轻戳她可以打断。无需密钥。
- 得意、超开心等心情会触发专属待机。试试一起吃时接过她的饭碗，等上十几秒看她庆祝。困倦和饥饿会优先影响她的选择。
- 轻点头发、脸侧或身体，心情和饱食度会影响反应。短间隔连续点四次，她可能躲到床后。再点一下会扑回来。躲藏有冷却。
- 在头顶左右轻抚，或按住身体向上拖再松开。画画过程中短暂抚摸她，回应完会接着画。
- 点舷窗跳跃，点地板散步。她还会根据时间和状态主动伸懒腰、偷吃、画画、玩游戏和睡觉。
- 在设置中可开关音效。回声贝壳解锁后，点录音可在本机录制最多三秒并变调学舌，退出时清理，不上传。Android 首次授权后再点一次录音。
- 开发时参阅 [统一演出时间轴、触发条件与测试](Performance.md)。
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

在 Unity 菜单选择 **BigFatFish → Build Android**。输出到仓库根目录下的 `build/BigFatFish-0.5.apk`，包名 `com.bigfatfish.pet`，ARM64、IL2CPP、最低 API 26、目标 API 35，使用本机调试签名。此环境的 Android Gradle 插件 7.4.2 对 API 35 会发出兼容性警告。

## 检查

`RoomCheck.Run` 先检查饱食结算、时钟回拨、偷吃、冷却和备份恢复，再进入 Play Mode 检查角色与卧室。Windows 独立程序带 `-petCheck` 启动时会用独立内存状态执行底栏、家具、小游戏、投喂与手账测试，在程序目录输出截图，结束时退出。加上 `-uiCheck` 只跑菜单和昼夜预览。加上 `-acting` 可单独检查表情、摸头和递碗的两种结局。测试不改用户存档。

真机验收需另测触摸、横竖屏锁定、断网冷启动、切后台再返回、发热和十分钟帧率。编辑器帧率不能代表手机表现。
