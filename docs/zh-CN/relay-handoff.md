# 当前接续摘要

更新：2026-12-27。**阶段 1–7 已完成，下一步为第 8 阶段。** 先读本页，再读 [Spec](relay-environment-spec.md)、[第七阶段验收](relay-stage7-acceptance.md)、[第八阶段计划](relay-stage8-plan.md)。历史批次只见开发记录，不按旧“未完成”项重新开工。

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