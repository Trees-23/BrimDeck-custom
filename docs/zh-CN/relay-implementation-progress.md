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
