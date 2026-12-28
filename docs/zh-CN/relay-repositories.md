# 二开仓库交付记录

2026-12-29 公开更新：用户已明确授权，两个仓库均已设为PUBLIC并验证未登录可访问，默认分支为 `feature/relay-environments`。两仓当前README明确标注非官方二开、互相链接，包含A/B截图和通用更新提示词。公开前扫描范围及上游测试样例精确排除见 `docs/custom/PUBLICATION_REVIEW.md`；下方PRIVATE描述仅为历史。本次公开源码，未将维护者私有配置或本机组合安装包作为通用发行物发布。

2026-12-29 更新：个人功能分支保持推送，CC Switch新增独立魔改自启动 `588d35d29`；BrimDeck维护软件盘迁移与安全更新模板。两个仓库现场查询均为PRIVATE，默认分支 `feature/relay-environments`。仅说明源码已同步，不代表完成公开发布；通用profile/路径、全历史秘密/个人信息和许可证审计应在公开前完成。日常程序已迁至 `D:\software\TreesRelay-魔改版`，详见[部署记录](relay-d-software-migration.md)。

日期：2026-12-25。

Windows GitHub CLI 已登录用户 `Trees-23`（KenDeMu_ovo），通过用户现有 WSL 授权完成，凭证未写入项目文件或日志。

| 项目 | 个人私有仓库（origin） | 官方只读上游（upstream） |
| --- | --- | --- |
| BrimDeck | <https://github.com/Trees-23/BrimDeck-custom> | <https://github.com/MoFeng2223/BrimDeck> |
| CC Switch | <https://github.com/Trees-23/cc-switch-custom> | <https://github.com/farion1231/cc-switch> |

本地路径仍为 `D:\Code\Worker\BrimDeck` 与 `D:\Code\Worker\cc-switch`。

## 分支约定

- `main`：保留当前官方源码基线，供比较与上游合并使用；初建时不混入实验改动。
- `feature/relay-environments`：当前二开分支，保存需求、验证结果与隔离原型，作为个人仓库初始默认分支。
- 本地两个分支分别跟踪个人 `origin` 的同名分支。
- 官方更新用 `git fetch upstream` 获取，先在合并分支处理差异、测试通过后再并入二开分支。不自动把官方更新部署到本机安装。

## 推送和自动化

- `remote.pushDefault=origin`，`push.default=simple`，避免默认推送到官方。
- `upstream` 的 push URL 为 `DISABLED-OFFICIAL-PUSH`；不向官方创建提交或 PR。
- GitHub Actions 在新仓库初建时关闭，避免官方发布和定时工作流在个人仓库自动执行。后续需要自己的构建流程时再启用并调整。
- 首次备份包含源码历史、许可证、Spec、验证脚本和隔离原型。构建缓存、安装工具、实验配置、真实凭证和本机额度响应不加入提交；不推送官方全部标签或其他无关分支。
- 更新至 2026-12-27：完整 CC Switch 发布 EXE 与 BrimDeck Release 目录已经构建并通过第七阶段隔离联动；尚未安装替换日常版、未进行最终真实迁移。构建和验收以[第七阶段验收](relay-stage7-acceptance.md)为准，早期原型记录不代表当前状态。

## C++ 构建环境

用户已手动完成 Microsoft C++ 构建工具安装。此前自动静默安装被执行策略拒绝（仅返回 `blocked by policy`，细因未知），现已解除环境阻塞。安装器位于 `D:\Code\Worker\.brimdeck-tools\vs_BuildTools.exe`，签名已验证为 Microsoft。

已识别 MSVC 14.44.35207 和 Windows SDK 10.0.26100，使用项目固定的 Rust 1.95 MSVC 实际生成完整 Release EXE 与 MSI；未安装或启动新程序。完整说明与产物位置保存在 CC Switch 的 `docs/windows-build-setup-local.md`。
