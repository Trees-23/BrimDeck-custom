# 第八阶段：交付包与迁移验收

**2026-12-28 更新：用户已明确授权安装和启用，现已完成。** 两端已安装到 `%LOCALAPPDATA%\Programs\TreesRelay`，真实配置副本已启用，桌面三个入口均带“-魔改版”，启动和联动目录检查通过。原版安装保留，实际 CLI 配置启动前后未变化。见[正式安装记录](relay-installed-status.json)。下方“尚未启用”描述为本包准备时的历史状态；当前剩余用户交互及需要时的真实官方账号验收。

日期：2026-12-27。**交付准备、备份预演和隔离安装验收已完成；真实迁移启用尚未执行。** 日常安装、快捷方式与真实 Key 保留。下一步是审阅本页中的具体文件、目标目录和回退边界后启用，不能把当前状态说成已经替换日常版。

## 可以验收的结果

| 项目 | 当前结果 |
| --- | --- |
| 个人启动配置 | 两端 EXE 同目录 `relay-profile.json`；双击自动启用环境管理，无需设置预览环境变量 |
| 数据和单实例 | 独立个人数据根、独立应用/单实例标识；BrimDeck 可连接 CC Switch 自定义数据目录 |
| 更新保护 | CC Switch 不注册官方 updater 且后端拒绝更新；BrimDeck 使用无网络的手动更新后端，关于页指向个人仓库 |
| 完整包 | Windows x64 便携 ZIP 和独立安装器；BrimDeck 包含完整 .NET 桌面运行时、通知与 CLI 程序，不只交付小 EXE |
| 安装行为 | 使用新的安装标识，不关闭、覆盖、启动原版，也不自动迁移凭据；卸载不删除应用数据 |
| 开机启动 | BrimDeck 普通自启动使用独立注册值；高优先级服务暂不接管原版 |
| 真实数据 | 已只读盘点、在线 SQLite 备份与副本恢复预演；尚未写入个人正式数据根、未实际切换真实 Key |

## 本机文件

- 安装器：`D:\Code\Worker\BrimDeck\.artifacts\delivery-stage8\TreesRelay-2026.12.27-Setup.exe`。
- 便携包：同目录 `TreesRelay-2026.12.27-Portable-x64.zip`。
- 可直接审阅的完整目录：同目录 `payload`，包含 `README-启用与回退.txt`、`Enable-TreesRelay.ps1`、`Start-TreesRelay.vbs`、两个应用子目录和文件校验清单。
- 成功的私有备份：`D:\Code\WorkerData\relay-backups\stage8-20261227-03`。不在 Git 仓库中，目录仅当前 Windows 用户可访问；原始 Key/登录资料不会进入交付包或提交记录。前两个尝试目录仅为私有中间结果，不用于启用。
- 正式二开数据目标：`%LOCALAPPDATA%\TreesRelay\CCSwitch` 和 `BrimDeck`。启用前不存在时才创建，已有内容不会覆盖。
- 安装器默认程序目录：`%LOCALAPPDATA%\Programs\TreesRelay`，可选择其他独立目录。原 `D:\software\CC_Switch`、`D:\software\BrimDeck` 不变。

这两个包针对本次 Windows 用户准备，profile 数据路径和备份来源是本机的。向其他电脑/用户分发时必须重新盘点和生成 profile，不能连真实凭据一起拷走。包内没有个人数据库、settings.json、auth.json 或 secrets.dat。

## 真实盘点与备份预演

- 旧 CC Switch 数据为 `C:\Users\14524\.cc-switch`，Claude/Codex 两个目录均属于 WSL Ubuntu 的 kdm 用户，旧 current 指针不得用于认定 Windows 已使用。
- 此次快照 Claude 2 条、Codex 3 条供应商记录；其他工具的原数据也备份保留，但不因此开放它们的环境写入。
- BrimDeck 默认目录中的 data-location.json 指向 `D:\software\BrimDeck\brimdeck`；默认位置和实际位置均已覆盖到备份。迁移副本使用实际数据，去除指向原数据的 location 引用，避免二开副本继续写原目录。
- SQLite 使用在线 backup API，包含 WAL 中已提交内容，目标检查 integrity_check 后转为独立快照；不直接复制运行中的 db/WAL 组合。112 个文件已备份，副本恢复逐文件一致，供应商数据库未因迁移而改写。
- 没有复制同一套 OAuth 凭据到两个 live 槽位；Windows/WSL 实际 CLI 配置和必要凭据仅私有备份，没有执行 live 切换。岛内显示列表保持主动导入，不根据现有供应商自动填充。
- 最终只读来源校验仍通过。正式启用前会再次比较供应商、账号、设置和私有快照；来源变化则拒绝过期迁移，需更新备份。

## 验证

| 验证 | 结果 |
| --- | --- |
| 环境与交付 profile 原生测试，含实际 WSL | 72 项通过 |
| 更新策略、原更新上下文和环境前端 | 3 文件 / 25 项通过 |
| BrimDeck 核心回归含 profile/手动更新 | 3216 项通过 |
| 最终 CC Switch 独立 profile + 原服务 / C# 管道 | 30 项通过 |
| 不设置预览变量的 CC Switch 原窗口启动 | profile 生效、环境已启用、官方 updater 不可用 |
| 自包含 BrimDeck 原岛 | 读取自定义 discovery、初始空、主动导入、重启保留并重连通过 |
| 启用/停用脚本 | 合成目录两次启用/停用通过，保留停用后的二开数据；来源设置/供应商变化会被拒绝 |
| 独立安装器 | 实际安装到专用验收目录、校验全部包内文件、卸载通过；原安装未覆盖 |
| 分发内容 | ZIP 476 项，个人配置/数据库/凭据文件 0 项 |

证据：BrimDeck `.artifacts/relay-stage8-*.json`、`.log`；原岛 `.artifacts/relay-native-stage8-delivery`；CC Switch `src-tauri/target/relay-stage8-tests.log`、`relay-stage8-build.log`、`native-acceptance-stage8-profile`；去敏提交摘要见 [stage8 verification](relay-stage8-verification.json)。这些检查与阶段七已有检查有重叠，不相加宣称独立总数。

## 启用和回退

1. 验收完整目录或独立安装器。安装文件本身只放程序和独立快捷入口，不执行真实迁移。
2. 启用时先退出原 CC Switch 和 BrimDeck（包括托盘）。脚本会检查进程，保留原安装，不强杀日常软件。
3. 在最终程序目录运行 `Enable-TreesRelay.ps1 -Action Activate`。脚本校验包、私有快照及来源新鲜度，创建私有 pending 目录后发布为个人数据根；有原二开数据时拒绝覆盖。
4. 双击 `Start-TreesRelay.vbs`。两端都用原界面；不自动导入显示、不自动切换模型 Key。开始菜单也有联动入口。
5. 停用运行同脚本 `-Action Rollback`：只停止匹配本安装路径的二开进程、清理匹配的个人普通自启动值，保留二开数据为 `.disabled-*`，原安装和数据库不覆盖。

**回退边界**：如果用户在二开版已经真正切换过 CLI，停用前先选回原来的配置。停用脚本不会盲目把初始 Key/过期 OAuth 令牌写回正在使用的 CLI；否则 CLI 保留最后实际使用的配置。这一区别已写入包内说明。真实 OAuth 重新登录/轮换不使用旧快照回滚，必要时按官方登录流程恢复。

当前准备只完成了副本迁移和恢复，真实启用这一步仍待安装前审阅。不要未经审阅运行 Activate，也不要以随意切换真实 Key 代替验收。

## 保留限制

官方真实网络/重新登录未使用真实账户验收，仍需用户自有授权账户的最终检查。Claude/Codex 直连范围不扩大，路由/聚合、非文件 Codex 凭据和其他全局环境写入仍受限。官方本地统计不等于按账户账单。个人更新暂为手动审阅安装，未发布带自动升级的个人更新渠道。
