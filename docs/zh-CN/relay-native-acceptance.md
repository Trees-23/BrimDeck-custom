# CC Switch 双环境原生验收

路线图第五阶段（额度、认证与后台边界）和第六阶段（隔离原生客户端验收）已按首轮 Claude / Codex 直连范围完成。这里的完成不代表 CC Switch 所有全局功能都已支持双环境，也不代表两端日常安装已交付。

## 验收对象与隔离方式

- 验收 CC Switch 原有 Tauri 桌面窗口、原供应商界面及真实 Rust IPC；不使用替代网页或模拟后端。
- Windows 客户端配置、应用数据库、WebView 数据和日志放在仓库 `src-tauri/target/native-acceptance-*`。
- WSL 配置只放在 `/home/kdm/.brimdeck-environment-tests-acceptance-*` 中，不使用日常 `.claude` / `.codex`。
- 独立应用标识避免单实例机制把验收动作转发给日常安装。所有 Key 和账号夹具均为合成数据。
- 验收前后只读比较日常 Windows / WSL 客户端配置摘要；不输出文件内容，不对正在运行的日常 SQLite 整库作字节比较。

## 验收矩阵

| 范围 | 验证方式 | 当前结果 |
| --- | --- | --- |
| 原界面 Windows / WSL 分段及初始归属 | 真实桌面窗口 | 通过；旧 WSL 指针不复制给 Windows |
| 查看环境不换 Key | GUI 操作前后比较四目标配置 | 通过；客户端文件逐字节不变 |
| 四目标使用、新增和编辑 | 原按钮与真实 IPC，核对目标配置 | 四目标全部通过 |
| 环境内排序、额度脚本凭证来源 | 原生 IPC 与受控本地上游 | 四种合成 Key 分别获得不同结果，排序不换号 |
| 编辑时锁定环境及错误反馈 | 原生窗口、损坏的合成配置 | 通过；失败可见且指针不前进 |
| 正常退出、重启及状态保留 | 同一独立目录重启完整 EXE | 四目标名称、当前指针与新增记录均保留 |
| 半发布事务恢复 | 测试二进制留下中断状态，生产 EXE 启动恢复 | 自动前滚，界面/文件/指针一致，其他目标不变 |
| 原库迁移归属与回退 | 合成原库、分环境库与旧指针对比 | 原供应商库不变；合成回退演练通过，非任意历史版本降级认证 |
| 托管官方登录、令牌轮换与失败恢复 | 原认证引擎及环境服务测试 | 最终环境筛选及原认证模块回归通过 |
| 官方额度周期、换号及缓存隔离 | 服务与前端测试；不连接真实官方账号 | 通过；未做真实官方 HTTP/重新登录验收 |
| WSL 终端路径、引号、变量和清理 | 实际 WSL 执行合成命令 | 最终原生环境筛选中通过，未启动日常 Claude/Codex CLI |
| 未适配的旧全局写入 | Rust policy 测试与真实 IPC 拒绝 | 六个未适配/未知命令与全局目录设置均在写入前拒绝 |

## 首轮支持边界

本轮支持 Windows / WSL 中的 Claude / Codex 直连供应商管理、文件型官方登录、所选环境 live 导入和终端准备。托管账号沿用原授权中心账号库，当前登录槽位、恢复记录和 Codex live marker 按环境区分；不能复制同一套 Claude 轮换令牌到两个 live 槽位并承诺同时使用。

Codex keyring / auto / ephemeral 等非文件凭据存储不属于本轮已支持范围；不擅自改成 file，不借宿主凭据返回另一环境的额度。路由、聚合、故障转移、MCP、Skills、全局提示词、云端恢复及其他工具的环境写入也未纳入本轮；预览内明确拒绝或暂停相关入口，普通启动保持原行为。

官方额度协议与周期转换使用原实现，本轮不消耗真实官方登录做网络或重新授权验收。中转额度脚本使用本地受控上游时，只证明真实脚本执行链和环境凭证选择；星渡真实日期接口的既有结论仍见交互设计说明。

## 复现入口

CC Switch 仓库：

```powershell
.\scripts\Test-ExecutionEnvironments.ps1 -WslTestRoot '\\wsl.localhost\Ubuntu\home\kdm\.brimdeck-environment-tests'
.\scripts\Build-WindowsLocal.ps1
.\scripts\Test-NativeEnvironmentAcceptance.ps1 -Action Prepare
.\scripts\Test-NativeEnvironmentAcceptance.ps1 -Action Start -Root <Prepare返回的root>
```

通过返回的 CDP 地址连接完整 EXE 中的 WebView2，验收结束后先正常退出。`Stop` 只作专用进程清理后备；`Interrupt` 必须在该专用实例退出后执行，用于准备合成的半发布事务。不要用日常安装或真实 Key 替代这些隔离步骤。

详细本机日志、截图与去敏断言放在 CC Switch `output/playwright/`，不提交凭据、数据库或整份客户端配置。

## 验收中发现并修正的问题

- 原本地构建脚本仅执行 `cargo build --release`，缺少 `tauri/custom-protocol`，EXE 启动仍访问 `devUrl`，断开开发服务器即白屏/连接失败。已修正发布构建参数；此前“完整 EXE 编译成功”只证明能编译，不能追溯认定为离线可运行的桌面包。最终需重新验收嵌入 renderer 的构建。
- 原启动逻辑无条件向共享旧库补默认官方卡片。预览内已暂停，防止查看新环境时写回旧供应商库；普通启动保留原逻辑。
- 旧工具安装枚举、环境变量扫描、托盘导航/页面上报、更新状态和自动模型价格同步会在预览内触发未适配命令，造成不必要报错。预览内已暂停自动调用，未知全局写入仍由原生策略拒绝。
- 最终原生新用户流程发现，引导页除了 `onboardingTourSeen` 还同时保存 `newLayoutNoticeConfirmed` 与 `whatsNewSeenVersion`；三个字段均属于 UI 已读偏好，已一并允许，并加入原生策略测试。切换工具时的单次环境变量扫描也已暂停；不能只处理启动时的批量扫描。
- 原共享表单会预读其他工具（如 zcode）的全局供应商；预览内禁用这些查询并使用单独缓存身份。引导页的已读状态属于 UI 偏好，加入允许保存字段。
- 独立启动器在 PowerShell 7 中遇到 JSON ISO 日期被还原成 `DateTime`，字符串比对误报进程身份不符；改为按同一 UTC 时间点与完整 EXE 路径校验，未放宽专用进程检查。
- 等待构建期间，日常 Windows Codex 配置在新 EXE 尚未启动时出现字节摘要变化。保留初始证据，未回滚用户配置。后续连续比对的 TOML 字段值一致，最终原生验收重新记录字节与字段值两种摘要；不能将最初全时段声称为字节未变。

## 最后修正版构建前的完整运行结果

18:12 构建的嵌入 renderer 版本已在关闭开发服务器的条件下，通过四目标原界面编辑、使用、新增、环境锁定；实际原生 IPC 排序和四种独立合成 Key 的受控额度脚本；损坏 WSL Codex TOML 时的可见错误和指针不变；正常退出与重启后的四目标状态保留；测试二进制留下半发布事务后生产 EXE 自动前滚，界面、配置和指针一致。原库始终保留四条合成供应商，未再自动补卡。

合成回退演练在实例正常退出后，使用 SQLite 自身的 checkpoint 与排他日志切换确认无运行中的连接，再恢复预先保存的 12 个显式文件状态。客户端文件与旧供应商库摘要恢复一致，旧 `relay-a` 指针可读。没有启动旧日常安装；新环境的独立库保留用于审计，普通旧模式不读取它们。本演练不等于对任意历史旧版安装包、任意旧数据库版本做了降级兼容验证。

最后修正仅涉及上述引导偏好与单次扫描；修正后最终 67 项原生环境测试再次全部通过（包括真实 WSL），前端 18 项环境测试、类型检查和 renderer 构建再次通过。

## 最终结论与产物

- CC Switch 提交 `d49b21df6` 已推个人 `origin/feature/relay-environments`，官方 upstream push 仍禁用。
- 最后修正版完整发布 EXE：`src-tauri/target/release/cc-switch.exe`，63,109,632 字节，构建时间 2026-12-27 18:42:54；SHA256 `db216678a218d29ffe73a5668ea67670adbb85476b0a3847670ebfcfbd9b9541`。只验证 PE 可执行格式，不宣称官方签名或官方发行包。
- 该版本在全新隔离目录再次通过上表所有运行流程：引导已读偏好保存、四目标查看/编辑/使用/新增、另一环境客户端实际内容不变、排序与受控额度脚本、失败可见且指针不变、正常退出/重启、中断后生产恢复、合成回退。重启不再重复弹引导或改版说明；正常流程控制台无业务错误。
- 最终测试根为 `cc-switch/src-tauri/target/native-acceptance-d40c1c643956478caa4464255c707af1`，WSL 根具有同一后缀。验收后实例正常退出，受控上游关闭，合成回退后旧库与客户端文件摘要与初始一致。
- 最终原生验收时段内，日常 Windows / WSL 十个受检路径的存在状态、字节与解析内容摘要均一致。较早等待编译时的并发字节变化另保留证据，不声称整个长会话都没有其他进程写文件。原日常 CC Switch / BrimDeck 进程继续保留；未切换真实 Key、未重新授权、未调用真实官方额度接口、未安装或重打 MSI。
- 去敏汇总：`cc-switch/src-tauri/target/environment-native-acceptance-verification.json`；原生断言：`cc-switch/output/playwright/native-runtime-evidence.json`；截图：`native-windows-claude.png`、`native-wsl-claude.png`、`native-windows-codex.png`、`native-wsl-codex.png`、`native-failed-switch.png`、`native-recovered.png`，均在同一 `output/playwright/`。

下一阶段为 BrimDeck 正式桥接和主动导入，继续使用原岛组件。首轮支持边界继续有效，最终两端安装交付另在第八阶段处理。
