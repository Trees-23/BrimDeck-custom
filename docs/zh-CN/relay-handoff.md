# 当前接续摘要

## 2026-12-29 已实际拆分两个独立安装目录（当前部署，以本条为准）

用户指出此前只有解释，没有拆目录。本轮已分别制作并执行两个独立安装器，当前程序为 `D:\software\CCSwitch-魔改版` 与 `D:\software\BrimDeck-魔改版`；不再使用共同程序父目录。两个目录保留完整文件、运行时、许可证和原 `relay-profile.json`，分别有卸载登记。桌面两个应用入口及可选“联动启动”均已更新，两个独立Run项仍启用。可选联动脚本位于 `%LOCALAPPDATA%\TreesRelay`，只是同时启动两个独立程序。

两个实际进程路径和响应、四目标Windows/WSL目录查询、CC Switch 5项和BrimDeck 469项完整payload文件核对通过。供应商库、岛显示绑定、凭据与六个实际CLI文件摘要均未变化，没有切Key、没有重复Activate。数据仍在 `%LOCALAPPDATA%\TreesRelay\CCSwitch` / `BrimDeck`。未重启Windows，不宣称登录启动验收完成。

旧 `D:\software\TreesRelay-魔改版` 已整体移至仓库外私有备份 `D:\Code\WorkerData\relay-backups\split-20261229-102758\old-combined-installation`，旧组合卸载登记先备份后撤销，不调用旧卸载程序。activation记录使用 `layout=standalone` 与两个 `programDirectories`；旧组合包的Activate/Rollback不适用于此布局。桌面、两个安装目录和仓库中的本机安全更新提示词均已更新。新模板 `installer/CustomStandalone.iss` 可分别打包任一应用。本轮不改业务代码，不发布二进制Release。

验证见[拆分记录](relay-standalone-split-verification.json)，当前路径见[安装状态](relay-installed-status.json)。下方“用户只要求解释、没有移动”和组合目录均为历史记录。


## 2026-12-29 两个仓库已公开（最新发布状态）

用户明确授权Public，两个个人仓库 `Trees-23/BrimDeck-custom` 和 `Trees-23/cc-switch-custom` 已从PRIVATE改为PUBLIC，默认分支仍为 `feature/relay-environments`。未登录GitHub API访问已验证两个README、对比图、SETUP和通用安全更新提示词可读取。下方旧“仍PRIVATE”均为历史状态，不作为当前结论。

两个首页已重写为非官方Custom魔改版，互链伙伴仓库、列出新增能力和限制；保留上游README存档与原许可证。A/B图片来自本地上游资源和原生合成数据验收，已标注来源，不含用户真实账单。通用提示词在两仓 `docs/custom/SAFE_UPDATE_PROMPT.md`，安装/独立使用说明在 `docs/custom/SETUP.md`，不要求采用维护者电脑路径。

公开前用经SHA256验证的Gitleaks8.30.1扫描公开远程两个分支可达patch历史及暂存改动。BrimDeck1852、CC Switch4555个提交diff的初扫命中均在继承上游历史，逐项确认测试/示例用途；仅精确指纹记入.gitleaksignore，复扫无未审阅命中。不是全依赖安全审计或绝对无泄露保证，范围/限制见两仓 `docs/custom/PUBLICATION_REVIEW.md`。

两个软件技术上可独立安装和启动，当前同父目录只是此前安装器布局，不是强制合并；用户本轮只要求解释，没有再次移动日常程序。BrimDeck原功能可单独用，新增联动导入/查询/切换依赖魔改CC Switch后台；联动profile当前仍需有效CC Switch数据根。没有宣称通用首次安装向导已经完成，没有发布用户私有profile/数据库/备份或新的二进制Release。

## 2026-12-29 软件盘迁移和自启动已完成（最新）

用户已自行删除原版，明确授权完整封装迁至D盘并开启两个魔改程序自启动。已用正式安装器迁到 `D:\software\TreesRelay-魔改版`，两应用分别完整位于 `CCSwitch`、`BrimDeck`，没有散放DLL到软件盘根目录。真实数据仍在 `%LOCALAPPDATA%\TreesRelay\CCSwitch` 和 `BrimDeck`，不要重复Activate或搬实际CLI目录。桌面三个“-魔改版”入口、开始菜单、卸载登记和activation记录均改到D盘。旧C盘程序已存档至本轮私有备份，不留日常可误启动副本。

CC Switch自启动补齐：`588d35d29`，独立Run值 `Trees.CCSwitch.Relay`，作用域允许set_auto_launch及launchOnStartup/silentStartup设置，设置页开机自启/静默启动均开启；BrimDeck独立 `Trees.BrImDeck.Relay`，普通开机启动“开”已从实际设置页核对，不接管高优先级服务。75项环境测试含实际WSL通过。D盘进程、四目标管道、文件清单、桌面入口、Run路径/StartupApproved、正常无调试端点重启均检查；未真正重启Windows，不能称已完成登录启动验收。供应商/显示/凭据和六个CLI文件一致。

最新安装位置与备份证据见[迁移记录](relay-d-software-migration.md)、[验证JSON](relay-d-software-verification.json)。桌面及安装目录均有“魔改版-安全更新提示词.txt”/“安全更新提示词.txt”，仓库模板[relay-safe-update-prompt.txt](relay-safe-update-prompt.txt)。以后更新目标为D盘现安装，维护当前数据、自启动和快捷方式，不能用旧路径/旧包覆盖。

两个个人仓库现场确认仍PRIVATE，最新功能分支已推；本轮不直接改公开，不声称完成完整历史秘密审计。拟开源前应参数化本机部署路径/profile、审计拟公开历史与包、保留MIT/Apache-2.0和第三方声明。不要将“代码已推最新”与“通用公开发行就绪”混淆。

## 2026-12-28 列外移除确认、折叠Win已安装（最新）

用户要求“移除”放到岛内列头外侧，不放Key列表；已实现岛内确认，取消/×不删除，确认只移除点击的显示引用。组内剩余项保留，最后一项后组消失；不删CC Switch、不切Key。CC Switch折叠Win/WSL，展开Windows/WSL，内部身份不变。业务提交CC Switch `102014735` / BrimDeck `2cb73c96`；新程序已替换正式安装并启动，桌面三快捷方式保留。

22项相关前端、3224项核心及隔离原窗口确认/取消/×/移除后重新导入通过；实际已安装CC Switch折叠/展开文案核对通过，BrimDeck真实用户显示只测取消，绑定文件未变化。当前供应商/显示/凭据和六个CLI配置均与更新前一致。副本备份、交付包及摘要见[验证记录](relay-remove-win-verification.json)。不重复Activate。

用户问题的准确回答与开源边界见[运行说明](relay-remove-and-operation.md)：魔改CC Switch须后台运行才可从岛导入/查询/切换，窗口可到托盘，已选CLI无需管理软件常驻；“联动启动”仅打开两程序。原版可卸程序但保留配置/备份，别删实际.cli目录或整个含旧数据的BrimDeck目录；本轮未执行原版卸载。星渡是代码中硬编码精确域名/接口的专用适配，不是默认账户/Key/强制路由，其他站点原机制保留；公开通用包前需参数化本机交付profile/路径并审计历史，未执行公开发布。

## 2026-12-28 安装后验收热修复已应用（最新）

用户反馈导入浮层残留、星渡余额404、Token难读，现已修复并更新正式安装。CC Switch `bc30b2f7f`，BrimDeck业务 `dac7c6ee`；后续文档提交以实际HEAD为准。内置精确星渡 `/v1/usage` 自动识别Claude/Codex，无需给新供应商手写脚本；余额与日期共用读取/缓存。岛内可滚动选择面板替代ContextMenu，×关闭、选择/换页/收起清除；K/M/B缩写且悬停完整数量。

74项环境含实际WSL、47项前端、3224项核心、30项最终管道通过；实际已安装配置余额/日期成功，原岛余额/三行缩写/×/移开随岛收起/重开不残留通过。不是只做模拟验证。当前供应商、显示绑定和凭据未改变，六个live客户端文件一致，未切真实Key。安装包/完整payload/私有备份路径与摘要见[修复记录](relay-hotfix-20261228.md)和[验证JSON](relay-hotfix-20261228-verification.json)。Windows卸载登记及三个桌面快捷方式已复核。进程以无调试端点的正常模式重启。

后续升级应从当前已启用数据继续，不重复Activate、不用旧stage8包覆盖热修复。下方先前安装状态供历史参考。

## 2026-12-28 正式安装已完成（当前最高优先状态）

用户明确授权安装并启用真实配置副本，确认原版已关闭，要求桌面快捷方式加“-魔改版”。已经完成安装、启用和启动检查，之前“等待安装授权/尚未真实启用”均为历史状态。

- 程序：`C:\Users\14524\AppData\Local\Programs\TreesRelay`；数据：`C:\Users\14524\AppData\Local\TreesRelay\CCSwitch` 与 `BrimDeck`。原版两个安装目录及原桌面快捷方式保留。
- 桌面入口：`CC Switch-魔改版`、`BrimDeck-魔改版`、`联动启动-魔改版`。三个入口已核对指向已安装目录。
- 安装前重新生成私有备份，113 文件，位置见[正式安装记录](relay-installed-status.json)。安装包文件校验、启用来源校验、真实原进程启动和命名管道目录读取通过。
- Windows/WSL 四目标可用；原 WSL current 保留，Windows 不自动认领旧 WSL current。启动前后六个实际 CLI 设置/凭据文件的摘要一致，没有点击使用切真实 Key。BrimDeck 初始显示列表为空符合主动导入约定。
- 日常只运行魔改组合，原版保留回退，不同时操作两套 CC Switch：它们仍可能写同一实际 CLI 配置。未自动更改原版自启动。
- 剩余为用户实际交互验收；真实官方登录/网络仍未使用真实账号验收。后续升级保留当前魔改数据，不能重复首次 Activate 或从旧原版备份覆盖。

更新：2026-12-27。**阶段 1–7 已完成；第八阶段交付准备与隔离验收已完成，等待安装前审阅和真实启用。** 先读本页和[第八阶段交付记录](relay-stage8-delivery.md)。历史批次只见开发记录，不按旧“未完成”项重新开工。

## 第八阶段当前位置（覆盖下方阶段前描述）

日常共存和以后升级入口见[维护说明与复用提示词](relay-upgrade-maintenance.md)。程序/数据虽分离，原版与二开版仍可能写同一实际 CLI 配置；日常退出原版，只运行二开组合。已启用后的版本升级不能重复首次 Activate 或用原版旧备份覆盖二开库。

- 最新 CC Switch `27fd14a13`；两个原客户端已支持相邻 relay-profile.json 正式启动配置，数据根需有 .relay-data-owned 标记，失败不回退原版；双击无需预览变量。个人数据根为 %LOCALAPPDATA%/TreesRelay/CCSwitch、BrimDeck。BrimDeck discovery 显式指向 CC Switch 自定义数据根。
- CC Switch 不注册官方 updater、后端拒绝更新，BrimDeck 手动后端不访问官方并显示个人仓库。原无profile模式保留行为。个人普通启动注册值独立，高优先级服务未接管。
- 实际 BrimDeck 数据已移动到 D:/software/BrimDeck/brimdeck；成功私有备份 D:/Code/WorkerData/relay-backups/stage8-20261227-03（112文件、SQLite online backup/integrity、恢复逐文件相同）。Claude/Codex旧目录均WSL；快照Claude2、Codex3条，Windows current不从旧WSL推断。未切真实Key、未写个人正式数据根。
- 交付目录 BrimDeck .artifacts/delivery-stage8/payload；最终 Portable-x64.zip / Setup.exe 同级。带完整.NET运行时，无真实设置/数据库/凭据。`.draft-stage7`为旧中间文件，不能交付，最终报告只引用正式.exe/.zip。
- 72项环境含WSL、25项相关前端、3216项核心、30项最终profile实际管道通过；无预览变量真实原窗口、原岛自定义数据/导入/重启、隔离安装校验卸载、合成启用停用及来源过期拒绝通过。证据见 relay-stage8-verification.json 和 .artifacts/relay-stage8-*。
- 启用前先审阅具体包/目标/回退边界；退出原两软件后运行包内 Enable-TreesRelay.ps1 -Action Activate，再双击Start-TreesRelay.vbs。脚本来源变化或已有二开数据时拒绝覆盖。当前没有执行真实Activate。
- 停用Rollback只停止匹配路径二开进程并保留数据为disabled；若已实际切过CLI，停用前先选回原配置，不盲写旧Key/OAuth。真实官方登录仍需用户授权账户验收，不能宣称全阶段真实日常验收完成。
- 新源码 RelayDeliveryProfile.cs / RelayMigrationReview.cs / RelayPreview.cs；CC Switch relay_delivery.rs；打包/启用 scripts/delivery，安装器installer/TreesRelay.iss。不要同时跑占用DLL的fixture再编译。
- 下一步是安装前审阅/正式启用/用户日常验收；不重复阶段7、不重新设计UI、不把已有安装包说成已覆盖日常版。以下保留阶段7细节供参考。

## 当前位置与权限

用户本次要求先整理 Spec/当前位置/注意事项、压缩接续信息，再连续推进下一阶段。文档整理已推 BrimDeck `6a48b572`，第七阶段代码和隔离原生验收已完成。第八阶段真实迁移、日常入口、个人更新与安装交付尚未执行。安装前先做具体产物、备份、迁移清单和回退预演，不擅自覆盖日常安装。不启动子代理，除非用户明确要求。已授权提交和推两个个人 origin，不推官方。

| 项目 | 路径 | origin |
| --- | --- | --- |
| CC Switch | `D:\Code\Worker\cc-switch` | `Trees-23/cc-switch-custom` |
| BrimDeck | `D:\Code\Worker\BrimDeck` | `Trees-23/BrimDeck-custom` |

两边分支 `feature/relay-environments`；官方为 upstream，push URL `DISABLED-OFFICIAL-PUSH`。gh 登录 Trees-23。最新提交看两仓 HEAD。日常 `D:\software\CC_Switch`、`D:\software\BrimDeck` 未替换；真实旧工具目录属于 WSL Ubuntu `/home/kdm/.claude`、`.codex`，不能当作 Windows 已使用。测试只用有标记的独立 home/app ID/WebView/WSL 根和合成凭据，没有切真实 Key。

## 不变的交互

- 标签只有 Windows / WSL，内部身份保留发行版和用户。CC Switch 原布局，仅左上环境分段和原更多菜单“添加到 BrimDeck”；原使用/编辑/添加指向所选环境。
- BrimDeck 原岛列/主题/环/条；双环境列表初始空。仅主动导入指定配置，官方也手动导入，不附带同站其他 Key。分组不等于同账户，不合计未知共享余额。
- 身份环境＋工具＋供应商 ID；名称实时取对应环境 Provider.name，没有 Key A/B 独立别名。查看环境、导入、选择显示 Key 不使用；点击使用才切换。移除只删显示引用。无重复成功文案，必要异常/旧数据/结果待确认/重启提示保留。
- 官方保留原周期/重置/进度及今日/七日本地统计。本地 CLI 记录不区分 Key/账户，费用可能估算，不是账户账单。中转实际日期统计与本地估算分开，缺字段/401不假零。

## 第七阶段实现和验证

CC Switch 原进程内版本化命名管道，显式 TokenUser SID 的唯一允许 DACL，拒绝远程，大小/超时限制。discovery 为数据目录 brimdeck-bridge.json。不导出 Key/完整配置/OAuth；只给引用/显示元数据/随机 revision/已验证工具目录供原日志读取。BrimDeck 只持久显示引用、组和选择。

使用复用原认证/事务，写锁内复核目标配置和当前指针。相同请求重放结果，不同载荷拒绝。超时或发布后不能确认不盲重试。慢额度不阻塞使用；旧轮次结果被丢弃。导入 outbox 在绑定保存后 ack。元数据5秒轮询，额度成功/失败均限频1分钟，手动可重试。离线旧额度变暗、禁用使用，重启重新发现管道。

最终检查：环境70（含实际WSL）、桥接专项4、前端48、BrimDeck核心3206、最终Rust/C#实际管道30；部分重叠。原窗口已验证导入、组内选择不使用、使用双向刷新、原编辑页改名、两环境列表、删除/恢复、离线和两端重启。实际管道owner/唯一ACE/保护DACL通过。

原岛丰富布局使用受控协议数据验证，不冒充真实官方HTTP。真实官方HTTP/网页登录未用真实账号验收；星渡接口依据既有只读研究，本轮测试本地HTTP/解析/401/重定向拒绝及原服务余额链路。

最终CC Switch EXE 63,788,032字节，SHA256 `a9ec3c9080c46c56636423319df631fa09118511b8d9a9c11c550ed125817a07`。BrimDeck为完整WPF Release目录，不能只发小启动器EXE。本阶段无MSI、未安装到日常路径。详见验收记录及 [JSON摘要](relay-stage7-verification.json)。

## 限制和注意

- 当前明确预览：CC_SWITCH_ENVIRONMENTS_PREVIEW=1 / BRIMDECK_CC_SWITCH_PREVIEW=1。普通启动保持原行为。第八阶段需正式入口、支持自定义CC Switch数据目录的discovery，避免日常手输变量。
- 联动用量页最低280 DIP保留控件和统计行。官方跨环境模型明细钻取暂不开放，避免进入旧全局数据；今日/七日Token和估算费用保留。
- 仅Claude/Codex直连；Codex非文件凭据、路由/聚合/故障转移、其他工具及MCP/Skills/提示词/云恢复等环境写入仍受限。不能把拒绝称为支持。
- 同套轮换OAuth令牌不能简单复制至两个live槽位并承诺并行安全；真实官方网页登录留最终授权账号验收。
- 星渡 GET https://xindu.xyz/v1/usage，Bearer模型Key，start_date/end_date/days/timezone=Asia/Shanghai。今日/7/30含今天自然日，汇总daily_usage的actual_cost/total_tokens/requests，不用usage.total、不混cost。币种仅识别明确单位。无行/缺字段未知，401不补零。同Key是凭证可见站点量，非环境独占；Claude Key曾401。旧证据 .artifacts/xindu-design-research/usage-period-evidence.json。

## 工具与接续入口

工具根 `D:\Code\Worker\.brimdeck-tools`；dotnet/dotnet.exe 10.0.405，Rust1.95 MSVC，VS `D:\software\Microsoft Visual Studio`，SDK10.0.26100，前端corepack pnpm@10.12.3。

CC Switch scripts/Build-WindowsLocal.ps1 必须 tauri/custom-protocol；Test-ExecutionEnvironments.ps1 和 Test-NativeEnvironmentAcceptance.ps1。BrimDeck核心测试为自定义Exe，--cc-switch-native连接实际Rust，--cc-switch-render-fixture仅合成渲染。不要构建测试DLL时同时运行fixture占用文件。

原岛隔离脚本 Test-CcSwitchNative.ps1 / Invoke-CcSwitchIslandUi.ps1 / Assert-CcSwitchIslandState.ps1 / Assert-CcSwitchIslandTexts.ps1；实际ACL用Test-CcSwitchPipeAcl.ps1。均要求标记根并验证进程身份。

实际根：CC Switch src-tauri/target/native-acceptance-stage7-20261227；BrimDeck .artifacts/relay-native-stage7-20261227。受控渲染根 .artifacts/relay-native-render-stage7。证据留本地，不提交配置和凭据；只提交去敏摘要和合成截图。

Playwright技能已使用 `C:/Users/14524/.codex/skills/playwright/SKILL.md`，CLI连接实际WebView2；wrapper cc-switch/output/playwright/pw.ps1，attach --cdp URL。源码入口CC Switch src-tauri/src/relay_bridge，BrimDeck CcSwitch*.cs / App.CcSwitch.cs / MainWindow.CcSwitch*.cs / UsagePanel.cs。

## 下一步

按第八阶段计划：只读盘点 → 仓库外备份/副本迁移和回退预演 → 日常入口和稳定discovery → 个人更新与完整打包 → 审阅具体迁移安装结果 → 最终日常验收。不能把第七阶段功能和隔离联动完成说成已装好日常二开版。
