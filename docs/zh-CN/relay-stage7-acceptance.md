# 第七阶段验收：两个原客户端正式联动

日期：2026-12-27。结论：第七阶段完成，下一步为[第八阶段迁移与交付](relay-stage8-plan.md)。所有可变验证使用专用 Windows / WSL 目录和合成凭据，日常安装未替换。

## 完成范围

- CC Switch 原布局保留；原更多菜单新增“添加到 BrimDeck”。通过原进程内命名管道复用环境化认证、切换和事务，不使用旧 worker 改数据库。
- BrimDeck 原用量面板和紧凑环增量接入 Windows / WSL、主动导入、站点组、组内配置选择、使用和移除显示。初始为空；官方也不自动导入。名称实时取 `Provider.name`。
- 查看环境、导入、选择显示配置均不换 Key；“使用”才操作所选环境与工具。移除显示不删除 CC Switch 配置。
- 官方保留原套餐、5 小时/每周等原周期、重置、进度和紧凑环；今日/七日复用原本地日志和费用统计，只读对应环境目录。提示明确本地记录不区分 Key/账户、估算费用不是站点账单。
- 中转余额调用原查询服务；星渡日期查询在 CC Switch 内使用对应配置的 Key，汇总 `daily_usage.actual_cost / total_tokens / requests`，上海时区含今天的 1/7/30 个自然日。货币取已识别的接口单位，不凭空补美元。缺字段/401/不支持均不假零。
- 元数据轮询与额度查询分开；失败查询也限频。慢额度不阻塞使用，使用后的旧查询轮次被丢弃。缓存按完整引用与版本隔离，离线旧结果明确标记，切换结果不确定不盲目重试。

## 安全与协议

协议为版本化 JSON 行、UUID 请求 ID、请求/响应大小和连接/读写超时限制。discovery 文件在 CC Switch 数据目录 `brimdeck-bridge.json`。命名管道 DACL 显式使用进程 TokenUser SID，避免管理员运行时默认 owner 变成管理员组；实际管道 owner/DACL 已检查。传输拒绝远程客户端。

目录仅返回引用、名称、官方标记、站点、当前状态、随机 revision、已验证的工具目录及导入意图。工具目录仅供原本地日志读取，不导出 Key、完整供应商配置或 OAuth 令牌。BrimDeck 持久文件仅保存显示引用、分组和选择，不保存目录快照或凭据。

使用前校验 revision，在原环境写锁内再次比较目标配置和当前指针；同请求 ID 的相同变更重放已保存结果，不同载荷拒绝。发布后无法取得确认状态返回结果待确认。额度查询结束后复核对应配置与环境，拒绝过期结果。

## 验证结果与证据

| 检查 | 结果 |
| --- | --- |
| 原生环境筛选，含实际 WSL | 70 项通过 |
| 桥接日期、HTTP 与写锁内过期快照专项 | 4 项通过，与上一筛选部分重叠 |
| 前端菜单、环境捕获、列表新鲜度和额度隔离 | 4 文件 / 48 项通过 |
| BrimDeck 核心回归 | 3206 项通过，包含显示持久化、官方四目标日志、限频、慢查询并发等新增检查 |
| 最终 Rust 服务与 C# 客户端真实命名管道 | 30 项通过 |
| 实际命名管道权限 | owner 为当前用户、唯一允许 ACE、保护 DACL 通过 |
| 原 CC Switch WebView2 与原岛 WPF | 主动导入、组内多 Key、两环境、使用、改名、删除、恢复、离线、重启检查通过 |
| 原岛官方及中转丰富布局 | 受控协议数据 + 原窗口 UI Automation 与截图通过 |

真实窗口已验证：CC Switch 原菜单只添加指定配置；岛上选择 Key 不切换；岛上使用后 CC Switch 自动刷新；CC Switch 原编辑页改名后岛上跟随；Windows 不混入 WSL 列表；删除引用和删除配置各自语义正确；旧配置被删除后不自动选用其他 Key；两端重启后引用保留并重连新管道。

本地证据（Git 忽略，均不含真实凭据）：

- CC Switch `src-tauri/target/relay-stage7-final-build.log`、`relay-stage7-bridge-tests.log`。
- CC Switch `src-tauri/target/native-acceptance-stage7-20261227/relay-pipe-acl.json` 与 `output/playwright/` 的真实 WebView 快照。
- BrimDeck `.artifacts/cc-switch-stage7-core-tests.log`、`relay-stage7-native-bridge.json`。
- BrimDeck `.artifacts/relay-native-stage7-20261227/ui-checks.json`、各状态原岛截图。
- BrimDeck `.artifacts/relay-native-render-stage7/render-text-checks.json`：受控协议渲染，不当作真实官方 HTTP 证据。
- 可提交摘要：[验证摘要](relay-stage7-verification.json)。

下图来自最终原 WPF 岛组件，全部为合成数据；左侧官方周期和本地今日/七日，右侧中转余额与三行日期用量。未增加产品内“演示数据”等常驻说明。无法定价的本地费用显示“—”。

![原岛官方与中转两列，合成验收数据](assets/relay-stage7/original-island-controlled.png)

## 最终构建及实际限制

- CC Switch：`src-tauri/target/release/cc-switch.exe`，63,788,032 字节；SHA256 `a9ec3c9080c46c56636423319df631fa09118511b8d9a9c11c550ed125817a07`。发布优化、内嵌 renderer，开发服务器关闭时通过最终原生桥接复验。
- BrimDeck：`src/BrimDeck/bin/Release/net10.0-windows10.0.22621.0/`，完整 WPF Release 目录构建通过。EXE 是运行时启动器，不能只复制这个小 EXE 当作完整安装包；第八阶段处理便携运行时/安装包。
- 当前均为明确启用的预览：CC Switch `CC_SWITCH_ENVIRONMENTS_PREVIEW=1`；BrimDeck `BRIMDECK_CC_SWITCH_PREVIEW=1`。隔离验收使用有标记的专用入口，不修改日常单实例、数据目录或启动项。普通启动保留原行为。
- 官方真实 HTTP 和重新登录未使用真实账号验收；官方丰富 UI 使用受控协议数据验证，官方认证服务沿用阶段 5–6 已验证实现。星渡真实接口的既有研究不等于本轮用真实 Key 重新验收；本轮验证解析、受控 HTTP、401/重定向拒绝、原查询链路和 UI。
- 支持边界仍为 Claude/Codex 直连；非文件 Codex 凭据、路由/聚合/故障转移和其他全局环境写入未扩大。
- 为保留新增控制及原统计行，联动预览的用量页最低高度为 280 DIP，沿用原字体层级及布局。官方跨环境的本地模型明细钻取暂未开放，避免误进入旧全局数据视图；今日/七日 Token 与估算费用保留。

## 复现入口

- CC Switch：`scripts/Build-WindowsLocal.ps1 -PrepareFrontend`；`scripts/Test-ExecutionEnvironments.ps1 -WslTestRoot <专用 WSL 根>`；`scripts/Test-NativeEnvironmentAcceptance.ps1`。
- BrimDeck：原核心测试项目正常运行；`BrimDeck.Tests --cc-switch-native <CC Switch 隔离根> <证据路径>` 连接实际 Rust 服务。
- 原岛：`scripts/Test-CcSwitchNative.ps1`、`Invoke-CcSwitchIslandUi.ps1`、`Assert-CcSwitchIslandState.ps1`、`Assert-CcSwitchIslandTexts.ps1`。脚本限定有标记的隔离实例。
- 受控渲染：测试程序 `--cc-switch-render-fixture <native-acceptance-render-* 根>` 仅提供合成协议数据，无真实 Key、无外部 HTTP；与实际桥接验收分开记录。
