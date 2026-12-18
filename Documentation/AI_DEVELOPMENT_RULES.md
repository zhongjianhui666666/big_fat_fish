# 多窗口协作规则

## 新窗口启动顺序

1. 读 [PROJECT_GUIDE](PROJECT_GUIDE.md)，确认目标版本和任务所属模块。
2. 读本页，确认哪些文件需要协调。
3. 只读该模块的 `Modules/<模块>_STATUS.md`，路径见总览。
4. 按需查 [接口](INTERFACES.md)、[模块表](MODULES.md)、[架构](ARCHITECTURE.md)、[编码规范](CODING_STANDARDS.md) 或 [演出专项](../Performance.md)。操作和构建查 [README](../README.md)。
5. 检查 `git status --short --branch`、`git worktree list` 和相关实现及调用者。按符号定位，避免无关全库搜索、私有素材和整份构建日志。
6. 写清任务、基线提交、分支、目录、允许写入的文件、只读依赖、接口影响和验收方式。核对并行任务后开始。已有未提交改动要保留。

## 分工与交接

一个窗口原则上只承担一个模块。先复用已有组件，避免再造播放器、输入分派、存档或额外框架。其他模块默认只读。需要变更公共接口时先提出当前调用方、拟变更签名或行为、兼容策略、测试和合并顺序，交由集成窗口协调后再改。受阻时继续完成范围内独立工作。

- 集成窗口持有 main、公共文件和跨模块测试。分配时共享一张简表，字段为「窗口 / 模块 / 分支 / 基线 / 写入文件 / 依赖 / 状态」。每个任务只在自己模块状态页的“在做”行记负责人、分支、范围和阻塞。
- 工作树中的未合并状态彼此不可见。启动前查共享分工及分支，必要时用 `git show 分支名:Documentation/Modules/UI_STATUS.md`。不要把各分支未提交的状态当作全局锁。重启时以实际分支、未提交文件和最近交接记录为准。
- 一个共享文件同一时段只给一个写入者。尤其是 FishRoom.cs、PetHud.cs、StagePlayer.cs、PetLife.cs、PetShows.cs、DesktopPreview.cs、Editor/Prototype.cs 和 Editor/RoomCheck.cs。partial 跨文件同名字段、生命周期和状态写入也要协调。
- 场景、Prefab、控制器、.meta、导入脚本、ProjectSettings、Packages 两份清单及生成资源由指定窗口串行修改。禁用批量重序列化和无关格式化。不要并行重建同一批资产或共用 Library。
- 私有资源、真实存档、密钥、Friends 包和缓存不入库。默认普通离线测试，联网、分发和共享额度按任务授权范围处理。

## Git 工作流建议

以下 PowerShell 示例从仓库根执行，以本地 main 为例。先确认基线已包含所需提交。已有工作树就复用，勿重复检出同一分支。每次换任务使用唯一名称。

```powershell
git status --short --branch
git worktree list
git log -1 --oneline main
$wt = Join-Path $env:USERPROFILE '.codex\worktrees\fish-audio-01\fishfeed'
git worktree add -b codex/audio-01 $wt main
git -C $wt status --short --branch
```

创建后将工作树关联到对应 Codex 窗口，确认当前目录。打开该树的 BigFatFish/。单独准备已授权的 Assets/Private/ 及所需 .meta。不要把它链接到其他窗口的可写资源。缺资源时记录受阻项，可先做静态核对。不要默认执行会重写 Room.unity 的 Prototype.Init。

开发窗口先测本模块，显式暂存实际改动。示例仅适用于这两个文件均属本任务时。

```powershell
git -C $wt diff --stat
git -C $wt add -- BigFatFish/Assets/FishSpeech.cs Documentation/Modules/Audio_STATUS.md
git -C $wt diff --cached --check
git -C $wt diff --cached
git -C $wt commit -m "Adjust speech timing and record checks"
```

集成窗口在干净的 main 工作树逐支合并，先兼容接口，再调用方，最后资源与集成检查。每支开始前记录 HEAD，确认分支名和差异。下面两段命令分开执行。

```powershell
git branch --show-current
git status --short
git diff --stat main...codex/audio-01
git merge --no-ff --no-commit codex/audio-01
```

冲突时用 `git diff --name-only --diff-filter=U` 定位。代码按接口契约合并并核对双方调用点。Unity YAML 冲突请资产负责人选定一致基线，在编辑器重做另一侧修改，核对 GUID、引用和导入结果。不要对目录整体选 ours/theirs。不确定时在此前干净的合并树执行 `git merge --abort`，保留开发分支重新协调。

解决后逐文件 `git add -- 路径`。检查编译和资源引用，跑[工具页](Modules/Tooling_STATUS.md)的基础检查及双方专项。检查退出码、失败数和截图，记录未测平台。测试构建也用独立目录。同机不同树可能共用 persistentDataPath 和 PlayerPrefs，不并发操作真实存档。通过后再提交。

```powershell
git diff --cached --check
git status --short
git commit -m "Integrate audio changes after regression checks"
```

不自动推送。不清理未合并或有改动的树。

## 完成与维护

更新本模块 STATUS，在做项完成后移入已完成，写明证据、已知问题与下一步。未跑写「已实现，尚未验证」，事实不明写「待核实」。重要接口变化与 [INTERFACES](INTERFACES.md) 同步交付。边界变化更新模块表，重要合并由集成窗口统一记 [CHANGELOG](CHANGELOG.md)。使用说明、演出细节和进度各留一处，其他页链接引用。

交接格式：`模块 / 分支 / 提交｜修改文件｜新增或修复｜接口变化｜依赖与合并顺序｜测试命令与结果｜未测和风险｜文档更新｜下一步`。无变化填“无”。

## 新窗口提示词

> 你负责 BigFatFish 的【模块】，任务是【目标和验收条件】。工作树【路径】，分支【分支】，可写【文件及本模块状态页】，其余只读。依次阅读 Documentation/PROJECT_GUIDE.md、Documentation/AI_DEVELOPMENT_RULES.md、Documentation/Modules/【模块】_STATUS.md。只按需查专项文档与相关源码。先核对 Git、依赖和写入范围，复用已有实现。涉及公共接口或越界修改先给方案并协调。完成后运行针对性检查，更新状态和必要的接口、变更记录，按协作规则交接。未验证项明确标注，不顺手重构。
