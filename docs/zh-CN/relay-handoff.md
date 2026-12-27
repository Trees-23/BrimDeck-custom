# 精简接续摘要

更新：2026-12-27。恢复工作时先读此文件，再读 [Spec](relay-environment-spec.md)。本摘要压缩当前确定信息，不代替实现验证。

## 当前停在哪

最新接续点：用户要求连续完成第五、六阶段，现已按首轮 Claude / Codex 直连范围完成。CC Switch `d49b21df6` 已推个人 `origin/feature/relay-environments`。最终 67 项原生环境测试（含实际 WSL）、相关原认证/供应商/终端/订阅回归和前端检查通过；发布 EXE 已内嵌 renderer，在关闭开发服务器时完成四目标真实原窗口与 IPC、错误、正常重启、中断恢复及合成回退演练。最终 EXE 63,109,632 字节，SHA256 `db216678a218d29ffe73a5668ea67670adbb85476b0a3847670ebfcfbd9b9541`。全部验收实例和本地受控上游已结束，日常安装未替换，真实 Key 未切换。详见[原生验收记录](relay-native-acceptance.md)。

下一步是第七阶段：CC Switch 原更多菜单的“添加到 BrimDeck”、正式供应商目录/凭据引用/使用与查询桥接，然后接 BrimDeck 原岛组件的主动导入、分组多 Key、官方周期与中转日期统计，最后双向通知。不要再扩展实验客户端，不重复索要总体设计确认。受控预览仍默认关闭；路由/聚合、MCP/Skills/全局提示词、其他工具与 Codex keyring/auto/ephemeral 等不属于首轮已支持范围，当前明确拒绝或暂停，不能混称已经全部双环境化。真实官方 HTTP 与重新登录未用真实账号验收；普通非预览行为保留。最终日常安装交付是第八阶段。

## 已确定的目标

- Windows 上操作一个日常入口，独立控制 Windows / WSL Ubuntu 内 Claude Code / Codex 的 Key、站点与模型；状态按“环境＋工具”独立。
- CC Switch 原形态保持：左上加 Windows / WSL 滑动开关，其他布局、原使用/编辑/添加按钮不变。操作只作用所选环境；更多菜单新增“添加到 BrimDeck”。不在 CC Switch 重排成站点折叠分组。
- BrimDeck 沿用原岛面板、配额环、主题与分列，保留环境滑动开关。初始为空，自主搜索/选择导入供应商，官方账号也手动导入；只显示所选配置与 Key，不自动带上同站其他 Key，各环境显示列表独立。
- 同站已导入配置在岛内成组，可选择工具和 Key 后执行使用。查看环境、导入显示、真实切换三者独立。移除显示不删除 CC Switch 配置。完整 Key/模型管理沿用 CC Switch 原表单。
- 文案简洁，去除岛内“演示数据 · 账户归属待确认”等常驻解释；错误、旧缓存和重启提示仍按需反馈。
- 余额下提供 1 / 7 / 30 日费用、Token、请求数。官方订阅能力保留，不自动显示。

## 仓库与本机

| 项目 | 本地 | 个人私有 origin |
| --- | --- | --- |
| BrimDeck | `D:\Code\Worker\BrimDeck` | `https://github.com/Trees-23/BrimDeck-custom.git` |
| CC Switch | `D:\Code\Worker\cc-switch` | `https://github.com/Trees-23/cc-switch-custom.git` |

- 两边都在 `feature/relay-environments`；个人默认分支同名，`main` 保留官方基线。默认推送 `origin`；官方 `upstream` 的 push URL 是 `DISABLED-OFFICIAL-PUSH`。Windows `gh` 已登录 Trees-23，无需索要令牌。个人仓库 Actions 暂关闭。
- 本轮启动前基线：BrimDeck `2814177b`，CC Switch `8ddc83dd2`；第一批正式代码已在 CC Switch 提交 `c220ad52c`。后续开始前重新 `git status`，不要覆盖工作区设计资料。
- 本轮保存的设计资料包括：Spec 改动，`relay-interaction-design.md`、第三版 HTML、第一版存档 `relay-interaction-draft-v1.html`、`design-reference/cc-switch-current-user.png`，以及本摘要。
- 日常程序仍在 `D:\software\BrimDeck` 与 `D:\software\CC_Switch`。CC Switch 数据在用户 `.cc-switch`，当前真实工具目录指向 WSL `/home/kdm/.claude`、`.codex`。勿卸载、覆盖日常安装或切换真实配置来代替隔离验收。

## 已验证，勿重复混淆

- BrimDeck：完整构建成功，3173 项原核心测试通过。
- 原型：CC Switch `crates/environment-worker` 独立实验 Rust 程序，36 项测试；BrimDeck `RelayBridge.cs`＋`RelayLabWindow.cs`，25 项跨进程测试。仅实验目录与合成 Key，原型余额模拟；不是原 CC Switch UI 联动。
- 完整 CC Switch：Rust 1.95＋MSVC v143＋Windows SDK，Release EXE 与 MSI 已构建成功。安装器静默审批曾被拒绝，用户后来手动安装成功，环境阻塞已解除。
- SDK：`D:\Code\Worker\.brimdeck-tools\dotnet`（10.0.405）；Rust/Cargo 同工具目录；MSVC `D:\software\Microsoft Visual Studio`，工具 14.44.35207，Windows SDK 10.0.26100。前端用 `corepack pnpm@10.12.3`；固定 Rust 1.95，不用 stable 1.101 代替。
- 构建脚本：CC Switch `scripts/Build-WindowsLocal.ps1`；EXE `src-tauri/target/release/cc-switch.exe`；MSI `src-tauri/target/release/bundle/msi/CC Switch_4.0.61_x64_en-US.msi`。未安装/启动新正式程序；本机 MSI 不用于官方自更新分发。
- 第二版草图已浏览器验证 18 项交互/宽屏检查与 740px 窄屏，文件引用及 JS 语法通过。只证明草图，不证明业务实现。临时测试浏览器及 HTTP 服务已关闭。

## 星渡日期接口事实

- 当前 Codex Key：`GET https://xindu.xyz/v1/usage`，Bearer 模型 Key；参数 `start_date`、`end_date`、`days`、`timezone=Asia/Shanghai`。1 / 7 / 30 日三组真实只读请求均 200，无需网站登录。
- `daily_usage` 有日期、`actual_cost` 实际费用、`total_tokens`、`requests` 等；从所选日期明细汇总。1日为今天，7 / 30日含今天，按自然日与明确时区。
- 不将 `usage.total` 当日期汇总（尚未确认其过滤语义）；不混用 `cost` 与 `actual_cost`；字段缺失不报零。两环境共用同 Key 时，用量是该凭证可见站点用量，不是环境独占。
- 多 Key 共享余额/账户范围未知，不合计。Claude Key 上次 401；不保证任意 Key 或其他站点都有相同接口。
- 公开资源 `https://xindu.xyz/assets/KeyUsageView-DXF27pQ4.js` 已核实查询方式；去敏证据 `.artifacts/xindu-design-research/usage-period-evidence.json`，没有保存 Key、金额或完整响应。

## 尚未实现与下一步

1. CC Switch 生产环境上下文、原侧栏切换及原生验收已完成首轮直连范围；继续沿用独立目录/库/指针，不临时切全局目录或直接改旧库标记。
2. 正式供应商目录/凭证引用/使用/查询桥接，原更多菜单添加到 BrimDeck；保留官方登录、模式和事务逻辑。
3. BrimDeck 原组件自选导入、按环境显示绑定、组内 Key 弹层、余额与日期用量。不要把域名相同等同同账户。
4. 两端真实双向同步与整体回归后，再做最终日常二开交付。当前 CC Switch 隔离 GUI/恢复/合成回退已验收；两端完整链路及任意历史旧版降级仍不能据此视为通过。

后端隔离架构尚可调整，原型进程只复用补丁器，不等于复用了完整 `ProviderService::switch`。MCP、插件、授权中心等全局功能的环境边界应逐项评估，避免扩大重构。


## 历史设计与开发记录（当前状态以上方接续点为准）

下方保留早期确认和各批历史结论；其中“尚未启动”等过去状态不覆盖本页顶部的第五、六阶段最终完成记录。

### 草图第三轮修订：最小改动包含原版信息密度

- 两端环境按钮统一 `Windows / WSL`，不显示 Ubuntu；内部仍区分实际发行版。
- BrimDeck 官方额度保留原版周期（如 5 小时、每周）、已用百分比、重置时间、细进度条，以及今日 / 七日 Token 与费用。不能因为增加中转站而删减原官方信息。
- 中转站沿用原版紧凑列和底部统计行：余额一行，今日 / 七日 / 30日分别显示 Token、实际费用、请求次数，替代上一版大号余额和日期选项卡。
- 星渡的日期费用不是官方周期配额；没有已确认的周期限额 / 重置数据时不画虚假 5 小时或每周进度。官方缺少来源的 30日统计也不编造。
- 第三轮及后续名称、成功提示精简均已确认，已授权开始代码开发与测试。


### 配置显示名称来源补充

- BrimDeck 组内配置按钮、选择列表与使用按钮均直接读取 CC Switch 对应供应商记录的 `Provider.name`；不维护独立 Key A / Key B 别名。例：`Codex · XinDu-GPT`，备用记录显示 `Codex · XinDu-GPT · 备用`。
- 已核对 CC Switch 源码：`src-tauri/src/provider.rs` 的 `Provider` 结构以及 `src/types.ts` 的前端接口都包含必需的 `id`、`name`。正式目录桥接必须传递名称；本轮只验证源码有字段，尚未完成生产桥接取值联调。
- 引用身份按环境＋工具＋稳定供应商 ID 保存，名称仅作显示；CC Switch 改名后应同步更新岛上文案，不因改名丢失绑定。同名配置不按名称合并；长名称省略并可查看完整名称。
- 不将 API Key 内容作为显示名或名称缺失时的回退。来源记录缺失时明确提示配置不可用，不编造别名。站点组名与具体供应商配置名称分别处理。


### 去除重复成功文案

切换后不显示“Windows · 已使用 XXX”等底部成功文字；当前选中配置及“使用中”状态已表达结果。导入和移除成功也直接通过列表变化表达，不保留“已导入 / 已添加 / 已移除”底部提示或空白占位。失败、结果不确定、需要重启、旧缓存等必要反馈仍按需呈现；不能以精简文案掩盖异常。

当前第一批代码及验证状态见[正式开发进度](relay-implementation-progress.md)，不把基础事务测试视作原界面真实供应商切换已经完成。

第一批正式代码已提交到 CC Switch 功能分支 `c220ad52c`；新增环境测试 22 项（包含真实 WSL），原写入引擎 / 操作恢复回归 22 项，共 44 项通过。完整桌面构建结果以正式开发进度文档最新记录为准。原 UI 的使用 / 编辑 / 添加链路仍未接入新上下文，不能启动新 EXE 来替代最终验收。

本批完整桌面 Release EXE 已重新构建通过，未启动或安装，未重打 MSI。代码已推个人 `origin/feature/relay-environments`，官方 push 仍禁用。可复现测试脚本与去敏构建证据路径见正式开发进度。下一批接原使用/编辑/添加链路的显式上下文与认证/模式边界，再挂原侧栏环境开关；不要扩大临时实验窗口。


第二批接续：已写原侧栏开关＋原供应商 API 环境路由、原生按环境供应商服务（种子原库，环境内修改独立存），第二批代码已提交并推个人仓库 `ece1f6b2b`。42 项环境筛选原生测试、294 项原供应商回归、179 项前端测试通过。官方原生登录合成往返测试通过；托管登录/官方额度/路由/终端/启动同步仍未完成，预览用 `CC_SWITCH_ENVIRONMENTS_PREVIEW=1` 控制且普通启动默认关闭。不要在真实安装上开启；原界面浏览器测试仅注入合成 API，实际 WSL 文件测试用专用临时目录。最新完整构建/提交结果见正式开发进度。

第二批完整 Release EXE（59,038,208 字节）已构建成功，原写入引擎 4 项和恢复事务 18 项回归也通过。浏览器原界面合成检查截图在 cc-switch/output/playwright/cc-switch-environments-wsl.png 与 windows.png；原生 EXE 未启动/安装。下一步先解除受控预览里的认证/额度/模式/后台同步边界，再做真实隔离 GUI 验收与 BrimDeck 联动。不要把 ece1f6b2b 当成完整日常交付版。

第三批进行中：文件登录的官方额度已按环境接入；新版查询不启动 CLI，不调用全局额度保护包装器。旧缓存通知缺少环境身份的问题已修复，queryFn 固定发起时环境。最终原生测试和完整 EXE 正在构建，完成后看开发进度记录；不要把真实官方 HTTP 或后台迁移当已验收。

## 当前开发状态补充（第三批完成）

CC Switch 已在个人功能分支完成文件型官方额度按 Windows / WSL 环境读取，并隔离无环境身份的旧用量缓存事件。原生环境筛选 53 项与订阅模块回归 30 项通过，前端 124 项及类型检查、renderer 构建通过，完整 Windows Release EXE 已构建。详见 [正式开发进度](relay-implementation-progress.md)。EXE 未启动、未安装，真实登录未用于网络验证；托管 OAuth 和启动/托盘同步隔离仍未完工，受控预览默认关闭。下一步继续环境化后台与认证链路，然后再做 BrimDeck 显式导入和真实隔离 GUI 验收。
