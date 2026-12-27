# 当前接续摘要

更新：2026-12-27。先读本页，再读 [Spec](relay-environment-spec.md) 和 [第七阶段计划](relay-stage7-plan.md)。历史批次仅见 [开发记录](relay-implementation-progress.md)，不要重新按历史未完成项开工。

## 当前位置与本次授权

- 第 1–6 阶段已完成；第 5–6 阶段按 Claude / Codex 直连范围结项。
- 本次用户要求：先整理 Spec、当前位置、注意事项和下一步，压缩接续信息；然后读取 Spec，连续推进第 7 阶段至完成，不在小批次结束时索要“继续”。
- 第 7 阶段开始前两个工作树干净。CC Switch 基线 `d49b21df6`；BrimDeck 文档基线 `ed699c6d`。后续以最新 `git status` 与提交为准。
- 当前已有原 CC Switch 双环境功能和原生验收；BrimDeck 正式联动尚未实现。`RelayLabWindow` / `environment-worker` 仅为旧原型，不作为正式集成继续扩展。

## 仓库、权限和运行边界

| 项目 | 本地 | 个人 origin |
| --- | --- | --- |
| CC Switch | `D:\Code\Worker\cc-switch` | `Trees-23/cc-switch-custom` |
| BrimDeck | `D:\Code\Worker\BrimDeck` | `Trees-23/BrimDeck-custom` |

- 两边分支 `feature/relay-environments`；官方为 `upstream`，push URL 是 `DISABLED-OFFICIAL-PUSH`。已授权向个人 origin 提交推送；禁止推官方。`gh` 已登录 Trees-23。
- 已授权开发、测试、修复和隔离原生验收，不需再次确认总体交互。不得擅自安装替换日常软件，或用切换真实 Key 代替测试。
- 日常路径：`D:\software\CC_Switch`、`D:\software\BrimDeck`。真实 CC Switch 旧工具目录指向 WSL Ubuntu `/home/kdm/.claude` 和 `.codex`。
- 不启动子代理；除非后续用户明确要求委派。

## 不再改变的交互

- 两端可见标签只有 `Windows / WSL`，内部仍区分发行版和用户。
- CC Switch 保留原布局，只增加左上环境分段；原使用/编辑/添加操作所选环境，更多菜单增加“添加到 BrimDeck”。
- BrimDeck 用原岛组件、主题、列、配额环/条，不新增第三个客户端。双环境显示列表初始为空；仅主动导入指定配置，官方账号也不自动加入，同站其他 Key 不顺带导入。
- 身份为环境＋工具＋稳定供应商 ID；名称实时来自 CC Switch `Provider.name`，不维护 Key A/B 别名，不按名称或域名认同账户。
- 站点组可包含多个已导入配置；分组是展示，不合计未知归属的余额。移除显示不删除 CC Switch 记录。
- 查看环境、导入显示、真正使用分开；前两者不换 Key。成功后不新增重复底部文字；失败、旧缓存、结果不确定、重启要求按需保留。
- 官方保留 5 小时/每周等原周期、重置与紧凑用量。中转展示余额和今日/7日/30日费用、Token、请求数，不造官方周期条；字段缺失不假装为 0。

## 已完成的真实基线

- 原侧栏和原供应商 API 已接环境上下文、独立库/指针与原事务引擎，查看不写客户端文件。
- 文件型官方额度/套餐、托管 Claude 登录快照与恢复、Codex 令牌准备/轮换校验/刷新写回、live 导入、终端准备和额度脚本按环境处理。
- 原生 IPC 明确允许列表；预览内未适配全局写入拒绝，旧全局迁移/云恢复/跨工具后台暂停。普通启动保留原行为，预览默认关闭：`CC_SWITCH_ENVIRONMENTS_PREVIEW=1`。
- 范围外：Codex keyring/auto/ephemeral 等非文件凭据；路由/聚合/故障转移；其他工具、MCP/Skills/全局提示词等的环境写入。不能把拒绝入口称作已支持。
- Claude 账号库共享，但不能把同一套轮换令牌复制到两个 live 槽位并承诺并行使用。官方真实网络查询和重新登录没有使用真实账号验收。
- 最终环境测试 67 项含真实 WSL 通过；原功能/前端回归分批通过且有重叠。发布 EXE 内嵌 renderer，开发服务器关闭时通过原窗口四目标 CRUD/使用、排序/脚本、失败、正常重启、半发布恢复与合成回退。
- EXE 63,109,632 字节；SHA256 `db216678a218d29ffe73a5668ea67670adbb85476b0a3847670ebfcfbd9b9541`。未重打 MSI、未安装到日常路径。见 [原生验收](relay-native-acceptance.md)。

## 星渡接口事实

- `GET https://xindu.xyz/v1/usage`；Bearer 模型 Key，支持 `start_date`、`end_date`、`days`、`timezone=Asia/Shanghai`。既有 1/7/30 日只读研究返回 200。
- 汇总所选日期 `daily_usage` 的 `actual_cost`、`total_tokens`、`requests`；1 日是今天，7/30 日含今天。不可将 `usage.total` 当日期汇总，不混 `cost` 与 `actual_cost`。
- 两环境共用同 Key 时看到的是该凭证可见站点用量，不是环境独占。Claude Key 曾返回 401，不保证所有站点/Key 均支持；401 不显示为零。
- 旧公开证据 `.artifacts/xindu-design-research/usage-period-evidence.json`；不记录 Key、金额或完整真实响应。CC Switch 脚本与 BrimDeck 脚本格式不同，不直接复制执行。

## 工具和复现

- 工具根 `D:\Code\Worker\.brimdeck-tools`；.NET `dotnet\dotnet.exe` 10.0.405；Rust 1.95 MSVC；VS `D:\software\Microsoft Visual Studio`，SDK 10.0.26100。
- 前端 `corepack pnpm@10.12.3`。CC Switch 构建 `scripts/Build-WindowsLocal.ps1`，必须 `tauri/custom-protocol`；裸 Cargo Release 可能仍指向开发服务器，编译成功不等于可独立运行。
- 原生测试 `scripts/Test-ExecutionEnvironments.ps1 -WslTestRoot '\\wsl.localhost\Ubuntu\home\kdm\.brimdeck-environment-tests'`。
- 原生实例用 `scripts/Test-NativeEnvironmentAcceptance.ps1` 的 Prepare/Start/Stop/Interrupt；新建带标记根、独立 app ID/WebView 和专用 WSL 目录。回退后的根留作证据，复验重新 Prepare。
- 桌面验收使用 Playwright CLI 连接真实 WebView2 CDP；已应用技能 `C:/Users/14524/.codex/skills/playwright/SKILL.md`。证据在 CC Switch `output/playwright/`，汇总在 `src-tauri/target/environment-native-acceptance-verification.json`。
- BrimDeck 既有核心测试 3173 项为阶段前历史基线，不能当第 7 阶段新代码测试。旧原型 36/25 项也不能代替正式桥接测试。

## 接下来按顺序做

按 [第七阶段计划](relay-stage7-plan.md) 实现与验收：正式本机桥接 → 主动导入与持久绑定 → 原岛环境/站点组/Key 控件 → 官方及中转额度 → 双向刷新/失败/重启 → 两端隔离联调。阶段完成才汇报；最终真实迁移与安装交付留在第 8 阶段。