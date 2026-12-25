# 第二阶段：可运行的隔离二开原型

日期：2026-12-25。

**当前交付是可点击验收的实验版，已跑通 BrimDeck → Rust 工作进程 → Windows / WSL 实验配置。它不是可以替换日常安装的完整版本。**

## 如何验收

双击本机文件：`D:\Code\Worker\BrimDeck\.artifacts\relay-lab\启动验收版.cmd`。

1. 在目标列表选择 Windows 或 WSL 下的 Claude / Codex。
2. 选择演示中转站的 Key A 或 Key B，各自带有不同模型。
3. 点击“应用到选定目标”，观察只有该目标变化，其余三个目标保持不变。
4. 点击“模拟外部切换”，另一个原生进程完成切换，界面随后自动同步。
5. 点击“还原该目标”，恢复该实验目标的初始文件内容。

所有 Key、模型和界面余额均是演示数据。WSL 文件确实写到 Ubuntu 的独立 `/tmp/brimdeck-lab-…` 目录，不是将 Windows 目录简单标注成 WSL。程序不会调用模型或重启客户端。

原型从 BrimDeck 的 `--relay-lab` 入口进入，使用单独窗口，不执行日常 App 的设置、单实例、Hook、更新与启动逻辑，因此可以与已安装的 BrimDeck 同时运行。正式岛内展示和交互尚未接入。

## 本轮实现

| 项目 | 实现情况 |
| --- | --- |
| 环境状态 | Windows / WSL × Claude / Codex 四个独立绑定 |
| 多 Key | 演示组内多个预置 Key，可切换对应模型；界面没有增删编辑能力 |
| 原生后台 | CC Switch 源码仓库新增独立 Rust 工作进程，复用官方字段定义和 JSON / TOML 补丁器 |
| BrimDeck 调用 | Core 新增版本化 IPC 客户端；父子进程私有 stdin/stdout，不开放网络端口 |
| 冲突保护 | 每目标文件锁与预期版本校验；旧版本请求被拒绝 |
| 中断恢复 | pending 日志恢复配置与状态发布；遇到外部冲突停止 |
| 双向机制原型 | 独立进程写入后由界面轮询发现；尚非 CC Switch 原界面联动 |
| 回退 | 每个实验目标可恢复第一次写入前的文件字节 |
| 凭证隔离 | 清单只含合成 Key，IPC 读取接口不返回 Key；不读取日常认证文件 |

当前实验进程的配置补丁能力不是生产 `ProviderService::switch` 完整业务层。后者的官方认证、登录切换、代理模式和多文件事务不能由本原型的成功推定为已完成。

## 实测结果

- Rust：36 项测试通过，包含 9 项新增工作进程测试与 27 项复用的字段 / 补丁器测试。
- Release 原生进程已编译成功，最终构建没有警告。
- C# → Rust → Windows / 实际 WSL：25 项跨进程检查通过，包括四目标隔离、外部切换可见、并发竞争和精确还原。
- WPF 界面自动化：目标与 Key 选择、真实后台切换、外部切换轮询同步、还原均已通过。
- BrimDeck 主项目 Release 构建通过，0 警告、0 错误。
- 本轮重新构建并运行原有核心测试，3173 项全部通过。

验证源文件：

- [C# 桥接客户端](../../src/BrimDeck.Core/RelayBridge.cs)
- [WPF 验收窗口](../../src/BrimDeck/RelayLabWindow.cs)
- [跨进程检查](../../tests/BrimDeck.RelayChecks/Program.cs)
- [隔离验收环境生成器](../../scripts/feasibility/prepare_relay_lab.py)
- [界面自动化检查](../../scripts/feasibility/Test-RelayLabUi.ps1)
- CC Switch 原生组件：`D:\Code\Worker\cc-switch\crates\environment-worker`。

截图：本机 `.artifacts/relay-lab/preview.png`。验收配置与入口信息记录在 `.artifacts/relay-lab/session.json`，这些实验产物被 Git 忽略。

## 本次遇到的构建限制

自动审批拒绝了 Visual Studio C++ 构建工具静默安装，未继续执行该安装。改用已有 MinGW 与独立 GNU Rust 工具链，已成功构建和测试实验组件。

完整 CC Switch Tauri 主项目执行过 GNU `cargo check --lib`，目前在 `tauri-build` 的 Windows 构建步骤失败，报路径不存在；尚未构建出可替换现有安装的 CC Switch GUI。原生组件构建通过不能代替这一项。

## 仓库状态

两个仓库均已创建 `feature/relay-environments` 分支，原官方 `origin` 改名为 `upstream`，并将其 push URL 设置为 `DISABLED-OFFICIAL-PUSH`。官方更新仍可正常拉取，当前没有配置个人推送远程，没有提交或推送代码。

## 距日常版本还差什么

1. 将独立环境上下文接入 CC Switch 生产业务层和界面，解决主项目构建；验证官方登录与订阅兼容。
2. 对接真实供应商目录、受保护的 Key 管理及额度查询，避免两份配置各自维护。
3. 完成 Key 的新增、编辑、删除和账户余额归属。
4. 将验收窗口能力融入灵动岛，接入真实双向通知与冲突提示。
5. 测试日常配置迁移、客户端生效方式、官方更新合并与安装包回退，再交付日常安装版本。

以上属于后续开发，不计为本轮完成。当前原型可以验收环境隔离与跨进程切换机制。
