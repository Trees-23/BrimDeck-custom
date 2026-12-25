# 第一轮可行性验证结果

日期：2026-12-25。

**结论：目标在技术上可行，额度接入、Windows / WSL 文件访问及本机通信已有实测依据。完整双向切换仍需扩展 CC Switch 的环境管理，尚未完成真实应用联调，不能将本报告当作成品交付。**

## 验收速览

| 项目 | 结果 | 证据和范围 |
| --- | --- | --- |
| BrimDeck 能否从源码编译 | 通过 | Release 完整解决方案构建，0 警告、0 错误 |
| 原有核心测试基线 | 通过 | 原版 `BrimDeck.Tests` 输出 `3173 checks passed.` |
| Windows / WSL 独立配置 | 基础验证通过 | 在 Windows 临时目录与 Ubuntu `/tmp` 临时目录分别建立 Claude、Codex 配置，逐一替换，其他三份文件不变 |
| Windows 与 WSL 双向可见 | 通过 | Windows 写入 WSL UNC 路径后由 Linux Python 读取；Linux 写入后由 Windows Python 读取 |
| 星渡当前 Codex Key 查询 | 通过 | GET `/v1/usage` 返回 200；使用本机现有脚本 extractor 得到的余额与 BrimDeck Core 实际脚本宿主解析一致，不记录金额或凭证 |
| 星渡当前 Claude Key 查询 | 接口仍拒绝 | GET `/v1/usage` 返回 401，验证链路将其作为失败处理，不视为有效零余额 |
| 零余额、错误响应、旧数据 | 通过 | 在真实 BrimDeck Core 中验证零余额、401 后旧数据标识、HTML、缺失金额、禁用 Key |
| 多 Key 查询隔离 | 通过 | 不同 Key 分别请求；同一 Key 被多个配置引用时请求去重 |
| 本机跨进程通信 | 基础验证通过 | 两个独立 .NET 进程通过当前用户限制的 Windows 命名管道交换带环境与请求 ID 的夹具消息；没有连接真实 CC Switch |
| CC Switch 原版双环境管理 | 不满足需求 | 源码只有每工具一个目录、一个当前配置指针；Profile 也是工具槽位，没有 Windows / WSL 状态维度 |
| CC Switch 桥接与实际切换 | 尚未完成 | 已定位可复用服务，但没有编译扩展版 CC Switch，也未在真实安装中切换 |
| 现有使用配置 | 检查通过 | 验证前后，对 Windows / WSL 的 Claude 设置、Codex 配置和认证文件，以及两款软件的主要设置文件比较摘要，内容未变化 |

隔离验证脚本最终运行 37 个检查，全部通过。其中包含静态源码结构断言，不能理解为 37 个产品端到端用例。“Claude 401 分类通过”表示错误处理正确，不表示该 Key 可用。

## 本轮使用的源码和工具

- BrimDeck：`D:\Code\Worker\BrimDeck`，基线提交 `5b2deaef`。
- 后续采用用户提供的 CC Switch：`D:\Code\Worker\cc-switch`，提交 `ec229fe02b50a10443cd57625005ae00af985cc5`，版本字段 4.0.61。
- 用户提供源码前，为核对发布版另行获取过 `D:\Code\Worker\.brimdeck-tools\cc-switch-4.0.61`，后续验证已改用用户提供目录。
- .NET SDK 10.0.405 安装在 `D:\Code\Worker\.brimdeck-tools\dotnet`；未修改系统 PATH，也未替换现有运行时。
- 当前未检测到 Rust 工具链；通过 Visual Studio 查询也未检出所需 C++ 工具组件。CC Switch 编译和运行验证留到桥接原型阶段，工具链需补齐。

## 已确定的设计约束

CC Switch 的当前状态不是按环境管理。可复用 `ProviderService::switch` 和 `query_usage`，但它们依赖全局目录设置、工具级指针以及相关登录与模式状态。

因此，不能采用“临时把全局目录改成 Windows，切完再改回 WSL”的做法：后台查询、同步或其他操作可能使用错误目标。也不能只新增一张环境表而忽略官方认证、模式、缓存和并发处理。

推荐后续在 CC Switch 二开版中引入明确的环境上下文，将 Windows、WSL 各自的目录、当前配置和相关状态隔离；桥接与原有 UI 调用同一业务层。BrimDeck 负责操作和展示，避免两边重复维护实际切换逻辑。

本轮已证明 Windows 能操作 Ubuntu 临时文件，不需要为了基本文件访问另装 Linux 常驻服务。是否需要针对官方登录、凭证存储和特定客户端增加 Linux 侧辅助能力，仍需验证。

命名管道已验证可用，适合作为首选桥接候选。正式协议还要定义版本、错误、超时、订阅通知、并发与访问权限，不能直接使用测试夹具作为产品服务。

## 本轮没有证明的事情

- 没有启动源码构建的完整 WPF 主程序，以免与日常安装争用单实例及数据；本轮证明了编译，未证明隔离 GUI 启动。
- 没有构建、启动或修改 CC Switch 桥接服务；源码可复用点不等于集成已完成。
- 没有切换真实 Windows / WSL Key 或模型，也没有验证运行中的 Claude / Codex 是否热更新。
- 临时文件验证使用合成配置，证明文件访问和隔离能力，不证明正式配置编辑器可保留所有用户设置，或多文件更新具有事务性。
- 没有验证官方登录、刷新令牌、官方订阅网络读取；仅确认原版额度源仍存在和核心测试通过。
- 没有把多 Key 余额相加，也没有据此认定多个 Key 属于同一账户。
- 没有进行模型生成、重启客户端、发布、推送或修改 Git 远程。

## 下一步实施顺序

1. 为两个仓库准备独立开发分支和推送保护；官方作为拉取上游，个人仓库作为二开推送目标。个人远程尚未提供，不能擅自创建或假定地址。
2. 在 CC Switch 中实现最小环境上下文原型，先用合成凭证和临时目录跑通四个目标；补齐 Rust / C++ 构建环境。
3. 编译并验证最小本机桥接：列出目标、读取当前配置、查询额度、隔离切换；官方登录及错误恢复作为单独验收项。
4. 在 BrimDeck 中接入桥接，再实现站点分组、多 Key 和明确的环境切换界面。
5. 实测双向同步、客户端重启提示、官方兼容及回退，最后生成可日常使用的安装产物。

用户不需要手工执行脚本。后续验收以可运行的界面与结果为主，而不是要求用户完成技术配置。

## 可复查的文件

- [需求与总体计划](relay-environment-spec.md)
- [Python 隔离验证入口](../../scripts/feasibility/run_probe.py)
- [真实 BrimDeck Core 与命名管道验证程序](../../scripts/feasibility/Program.cs)
- 机器结果：仓库 `.artifacts/feasibility/results.json`（Git 忽略，不含 Key、金额或接口响应正文）。
- 构建日志：`D:\Code\Worker\.brimdeck-tools\brimdeck-build.log`。
- 原版测试日志：`D:\Code\Worker\.brimdeck-tools\brimdeck-tests.log`。

复跑步骤（由开发者执行；`--live` 会对当前 Claude、Codex 供应商各做一次允许列表内的只读额度请求）：

```powershell
& 'D:\Code\Worker\.brimdeck-tools\dotnet\dotnet.exe' build scripts/feasibility/QuotaBridgeProbe.csproj -c Release
$env:PYTHONUTF8 = '1'
python scripts/feasibility/run_probe.py --dotnet 'D:\Code\Worker\.brimdeck-tools\dotnet\dotnet.exe' --cc-source 'D:\Code\Worker\cc-switch' --live
```
