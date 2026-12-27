# 正式开发进度

本文件记录进入正式开发后的代码与验证边界；交互验收以 [Spec](relay-environment-spec.md) 与第三轮草图为准。

## 第一批：CC Switch 显式环境基础

源码位于 `D:\Code\Worker\cc-switch` 的 `feature/relay-environments`。本批提交：`c220ad52c`（显式环境基础；不是完整双环境客户端）。

- `src-tauri/src/execution_environment/`：Windows / WSL 发行版与用户的稳定环境身份，Claude / Codex 目录及本机状态目录的显式上下文。展示文案仅 Windows / WSL，内部不丢失发行版与用户身份。
- 配置目录与恢复记录隔离；校验目录归属、重叠以及已有符号链接/目录联接。识别 `wsl$`、`wsl.localhost` 和扩展 UNC 路径，不把未知 WSL 路径回退为 Windows。
- 原生 `live::engine` 新增按状态目录隔离的写锁；旧调用者保留原锁行为。原生事务适配器复用原 `mode::operation` 的备份、冲突重算、多文件发布及恢复机制，不复制实验 worker。
- 环境指针保存在各环境自己的设备状态中，不向原全局 `current_provider_*` 或数据库 `is_current` 写入。状态损坏/版本未知时停止，不清空指针继续操作。
- `get_execution_environment_legacy_plan`：只读确认原配置目录及当前指针属于哪一个环境，按工具判断；尚未执行迁移。
- `get_execution_environment_provider_catalog`：从原供应商库返回 `tool / id / name / official`，名称原样来自 `Provider.name`，不导出 Key、完整配置或备注。仅提供可供选择的目录，不自动导入岛内，也不将共享目录中的配置宣称为某环境已生效。
- 前端新增两项只读 API 的类型定义，后续原界面复用。未挂载虚假的环境选择器，也未改变日常“使用”按钮行为。

## 验证范围

测试入口：`cc-switch/scripts/Test-ExecutionEnvironments.ps1`。使用 MSVC、固定 Rust 1.95，复用 Release 依赖缓存，测试主体使用 opt-level=0 / 64 codegen units 以缩短原版大型单元测试集的编译；正式产品 Release 设置不变。可传 `-WslTestRoot`，指定 WSL 用户目录内专用 `.brimdeck-environment-tests*` 测试目录；实际 I/O 只发生在新建的随机临时子目录。

测试覆盖名称和凭证过滤、旧配置归属、路径边界、工具指针独立、并发、保留已有字段、解析失败、备份、中断恢复、损坏状态拒绝，以及可选的实际 Windows / WSL 四目录读写。基础测试使用合成字段与原生 JSON / TOML 补丁，不代表已完成真实供应商切换或官方登录验证。

本批验证结果：新增环境测试 22 / 22（包含真实 WSL 四目标测试），原生写入引擎回归 4 / 4，多文件事务/恢复回归 18 / 18，共 44 项全部通过。前端 TypeScript 类型检查通过；完整桌面 Release EXE 已重新构建成功（包括前端打包，未启动/安装）。另以只读 SQLite 元数据确认本机 Claude / Codex 各 2 条供应商记录均有非空原名称，没有输出名称内容或凭证。首批 WSL 路径归属识别限于 `/home/<user>` 或 `/root` 下的配置，其他布局明确拒绝，后续另加显式绑定。

## 下一批

把上下文贯穿原供应商服务的使用、编辑、添加路径，包括官方认证、Codex auth/模型目录、Claude MCP、代理/聚合模式边界、重启/失败反馈。接通完整路径后，才将已确认的左上选择器挂入原界面。随后接 BrimDeck 原组件、选择导入与查询。

尚未交付可安装的双环境版本；未安装新软件、未更改当前真实 Key 或日常配置。


## 本批构建与保存结果

- CC Switch 个人远程功能分支已保存提交 `c220ad52c`：<https://github.com/Trees-23/cc-switch-custom/commit/c220ad52c>。
- `scripts/Build-WindowsLocal.ps1 -PrepareFrontend` 完成：冻结依赖安装、类型检查、Vite 打包、原始发布优化设置下的完整 Windows x64 GUI EXE 均成功。
- 验证证据：`cc-switch/src-tauri/target/execution-environment-verification.json`，记录源码摘要、44 项测试、测试编译设置和产物摘要，不含真实凭证或余额。
- 本批未重新生成 MSI；旧 MSI 为前次构建产物。新 EXE 未启动、未安装，正式功能链路仍按“下一批”清单继续，不交付替换日常版。
- 文档、第三轮草图、第一版对照稿和用户提供的界面参考统一保存于 BrimDeck 私有仓库功能分支。官方远程推送仍禁用。


## 第二批：原供应商界面与显式环境服务（2026-12-27）

已新增受控预览开关 `CC_SWITCH_ENVIRONMENTS_PREVIEW=1`，普通启动保留原行为。当前未交付给日常安装，未启动新的原生 EXE。用户要求的最终效果不变；开关用于在认证、模式、迁移未完成前避免把部分实现当正式版。

已写入代码：

- 原侧栏 Logo 下加入 Windows / WSL 分段；复用原列表和使用/编辑/添加表单。查询键、当前指针、用量缓存按环境隔离；切换查看不会写凭证；请求捕获目标环境，操作进行中及原添加/编辑表单打开时锁住选择器。
- 新增 `services/provider/environment.rs`。两个环境首次以原供应商库为种子（只读，不改原库），首次保存后各自维护配置快照。环境内改名、Key、模型、添加/删除只影响该环境；名称仍来自 CC Switch 原供应商编辑表单，身份按环境＋工具＋供应商 ID 绑定。后续 BrimDeck 必须查询对应环境目录，不能继续只查旧全局库。
- 供应商快照与 live 文件共用原生 pending 发布/恢复事务，不先修改数据库标记。复用原 Claude 投影、Codex 凭证计划/模型目录，以及原编辑器三方差异处理。Codex 登录暂存和标记落到目标环境的 Windows 本机状态目录；客户端文件按目标目录读写。
- 保留现有官方登录：原生合成登录测试验证 Codex 官方→中转 Key→官方的登录保留/恢复；Claude 未绑定托管账号的官方配置沿用目标已有登录。不跨环境借用 Windows 原登录。
- 中转站脚本/余额/套餐查询读对应环境记录，不写旧全局用量缓存。普通切换成功、导入/移除式成功说明不新增，只按需给出客户端重启要求或错误。

明确边界：

- 托管 OAuth 账号切换、官方额度查询、路由/聚合与故障转移的双环境适配尚未完成。预览中对应操作明确拒绝/禁用；不能将其报作兼容性已经完成。
- 原终端启动、排序、原 live 导入、脚本测试等仍依赖全局路径的供应商入口先拒绝执行，避免选择 WSL 却操作 Windows；后续逐项迁移。全局 MCP/Skills/授权中心/设置尚未按环境重构，仍需按 Spec 逐项划定边界。
- 启动后台同步、托盘、外部修改监听和升级迁移尚未完全贯穿新上下文，因此不提供日常预览启动器，不在真实配置上启动验收。当前预览仅用于合成浏览器 API 与隔离 Rust 服务测试。
- 自选添加到 BrimDeck、岛内正式组件和真实双向通知仍未接入。

验证：

- 环境/服务筛选测试 42 项通过，含 22 项基础测试、12 项供应商服务测试和 8 项其他匹配环境关键词的既有测试；其中实际 WSL 两项均显式启用并通过（四目标基础写入，以及原供应商投影下的新增/编辑/切换）。
- 原供应商模块回归 294 项通过、1 项需 WSL 显式路径的测试在该回归命令中忽略（已在前一命令显式执行通过）。包括原 Codex auth、原编辑器和用量凭证解析。
- 前端 102 项（10 项新增隔离测试＋52 项原供应商操作＋40 项原模式面板）通过；官方额度/既有表单回归另 77 项通过；TypeScript 检查通过。
- Playwright 访问原 Vite 构建并注入合成 Tauri API：验证环境查看不触发使用、Windows / WSL 原使用按钮发送各自目标、分别保存使用中状态、编辑表单锁环境。截图在 `cc-switch/output/playwright/cc-switch-environments-*.png`，不会包含真实凭证。本地 HTTP 仅为浏览器验证，不能当原生 IPC 联调。
- 完整 Release EXE 构建成功（59,038,208 字节），前端类型检查及打包成功；未重打 MSI、未启动原生 EXE、未安装或替换日常版。构建仅有测试用 Value 导入的 unused import 提示，无编译失败。

下一步优先迁移：官方认证/额度读取的显式目标，原终端与模式边界，启动后台/托盘同步隔离，临时原生 GUI 与迁移回退验收；再接 BrimDeck 自选导入和岛内组件。不要直接开启现有原生进程的预览变量来替代隔离验收。


第二批最终保存：CC Switch 个人功能分支提交 `ece1f6b2b` 已推送 `origin/feature/relay-environments`。去敏证据位于 `cc-switch/src-tauri/target/environment-provider-verification.json`，包含源码摘要、各批测试数量及重叠说明、EXE 摘要和未完成项。另运行原写入引擎 4 项、恢复事务 18 项回归均通过。浏览器测试和临时本地服务已关闭；添加表单/折叠侧栏的额外浏览器流程未完成（合成浏览器取消按钮定位超时），不宣称该流程已验收；添加/编辑锁定已由前端单元测试与编辑窗口浏览器检查覆盖。


## 第三批：文件登录的官方额度与缓存环境边界（进行中）

- 新增按目标环境读取的官方额度服务 `services/subscription/environment.rs` 与 `get_environment_subscription_quota` 命令。Claude 只读目标 `.credentials.json`；Codex 只读目标 `auth.json`，尊重 `cli_auth_credentials_store`。file 或默认文件模式已接；keyring / auto / ephemeral / 未识别模式明确拒绝，不借 Windows 钥匙串代替 WSL 登录。
- 文件检查沿用环境路径归属校验及写锁，不触发 pending 恢复；目录/登录文件读写在后台线程，HTTP 期间释放锁。使用原官方查询和周期解析函数，保留五小时/每周等原始 tiers；不启动 CLI、不刷新登录、不改 Key。
- 请求结束再次核对凭证指纹；中途换号时返回确定性失败，清除 keep-last-good，不能把旧账号额度显示为新账号额度。指纹只在内存比较，不写磁盘或日志。
- Codex 调用只读请求函数，不经过会更新原全局路由额度保护的旧包装器。新端点不填充旧全局用量缓存、不发送缺少环境身份的旧通知。
- 已接原官方订阅 hook 和官方订阅脚本显示路径；环境、工具与供应商仍明确绑定。托管账号卡片继续受限；Claude 默认套餐名尚未接环境读取。
- 修复旧 `usage-cache-updated` 的环境污染：预览中拒绝将无环境标识的 Claude/Codex 旧事件写入当前环境缓存；同时额度 queryFn 捕获发起时环境，避免重试/切换查看时改变请求归属。正常旧版入口仍保留原参数和行为。

本轮未访问用户真实官方登录发起网络查询；测试用合成凭证、受控返回与专用 WSL 临时目录。测试与完整构建结束后补最终数量和提交号。

后台审计结果（未宣称已解决）：`lib.rs` 启动会运行旧 pending 恢复、Claude 墓碑清理、Codex 历史迁移、默认登录恢复、`mode::controller::startup` 及官方模型/账号后台同步；云同步导入后 `commands/sync_support.rs::run_post_import_sync` 会调用全局 live 同步。这些入口仍需贯穿环境上下文，单靠前端缓存修复不能开启日常预览。继续保留受控预览默认关闭，不启动新原生 EXE 验收真实环境。


第三批已通过前端相关回归 124 项（环境 API/请求固定 12、缓存桥 5、订阅底部 49、实时额度 17、Antigravity 账号 41），TypeScript 检查及 Vite 构建通过。最终 Rust 测试包含查询中途换号、未知凭据存储清旧值、缺少登录不回落、原周期转换和真实 WSL 合成凭据隔离；执行结果待补。本轮出现并修正了测试 async 闭包的所有权编译错误；修正后重新编译，不沿用修正前结果。

## 第三批完成记录（2026-12-27）

- 原生环境筛选测试 53 项通过，包含真实 WSL 临时凭证目录用例；订阅模块回归 30 项通过。订阅命令另有 1 项 WSL 专用测试在该次回归中忽略，该项已在环境筛选命令中启用并通过。
- 前端环境 API、缓存桥、官方订阅与 Antigravity 回归共 124 项通过；TypeScript 检查与 Vite renderer 构建通过。
- `scripts/Build-WindowsLocal.ps1` 完成完整 Windows Release EXE 构建。产物为 `src-tauri/target/release/cc-switch.exe`，59,055,616 字节，PE 签名有效。去敏源码和产物摘要位于 `cc-switch/src-tauri/target/environment-quota-verification.json`。
- 没有启动或安装新 EXE，没有访问真实官方额度接口，没有改动真实 Key。没有重打 MSI。
- 当前批次已验证文件型官方登录的额度查询与缓存边界。托管 OAuth、Codex 非文件凭证库、后台/托盘与启动迁移、原终端及模式入口、BrimDeck 正式导入和岛内联动仍未完成。预览开关继续默认关闭，当前构建不是可替换日常安装的完整交付版。

下一批按上方未完成边界继续贯穿认证和启动/后台路径，再做隔离原生 GUI 验收；随后实现 BrimDeck 的显式导入与联动。当前完整工作树已推送到各自个人仓库的 `feature/relay-environments` 分支。
