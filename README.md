# BrimDeck Custom · Windows / WSL 灵动岛魔改版

[English](#english-summary) · [简体中文](README.zh-CN.md) · [配套 CC Switch Custom](https://github.com/Trees-23/cc-switch-custom) · [上游 BrimDeck](https://github.com/MoFeng2223/BrimDeck)

这是基于 **MoFeng2223/BrimDeck** 的独立二开项目，非官方发行版。保留原 Windows 灵动岛的主题、配额列、环与条，在原用量面板中增加环境选择、主动导入、中转站分组、多 Key 和 CC Switch 双向联动。

> 两个仓库是两个独立程序，**没有合成一个客户端**。音乐、天气、通知、系统监控等原页面保留；新增 CC Switch 导入/查询/切换由配套 Custom CC Switch 原进程执行。当前新增作用域能力限 Windows 下 Claude/Codex 直连。

## A → B：原岛增加了什么

![上游原岛与二开原岛对照](docs/custom/images/before-after.png)

A 为上游文档原配额面板；B 为本 fork **原 WPF 岛的合成数据验收截图**。保留原视觉形式，增加下面这些控制与数据，不是另做一个实验客户端。两图尺寸不同，展示功能增量，不展示真实账户账单。

| 原有表达保留 | 魔改增量 |
| --- | --- |
| 原主题、紧凑列、官方 5 小时/每周等周期、重置与进度 | Windows / WSL 视图按环境保存，互不自动带入显示项 |
| 原 Token / 费用布局 | 中转余额与今日 / 7日 / 30日实际费用、Token、请求数，K/M/B 缩写和完整数值提示 |
| 原用量页内操作 | 只显示主动导入的配置，同站其他 Key 不自动出现；名称跟随 CC Switch |
| 原界面风格 | 站点组内选 Key 仅改变显示，“使用”才切换；列外“移除”需要确认 |
| 原岛收起/切页生命周期 | 导入与 Key 选择都在岛内，可 × 关闭；收起/换页清除，不残留岛外窗口 |

### 选择导入和确认移除

| 岛内导入 | 列外移除的确认 |
| --- | --- |
| ![只导入用户选择的配置](docs/custom/images/import-panel.png) | ![确认后仅移除岛内显示](docs/custom/images/remove-confirmation.png) |

初始显示列表为空；官方账号也需要主动导入。显示身份为环境＋工具＋供应商 ID，名称实时取 `Provider.name`。同站分组**不代表同一账户**，不合计未知共享余额。查看环境、导入、选择显示 Key 都不切换；移除不删除 CC Switch 供应商，最后一个显示移除才删除空组。

## 配套项目

- **本仓库**：[BrimDeck Custom](https://github.com/Trees-23/BrimDeck-custom)，保存显示引用、分组和选中项，呈现用量/使用入口。
- **配置与事务**：[CC Switch Custom](https://github.com/Trees-23/cc-switch-custom)，管理真实 Key/OAuth、认证准备、环境配置和额度查询。
- **协议**：当前用户本机命名管道；目录、版本守卫、明确使用结果和双向刷新。BrimDeck 不复制模型凭据，不直接写另一端数据库。

## 独立软件，可选联动

两个项目是两个独立应用，**不要求同一文件夹，也不要求一次启动两个**。

```text
D:/Apps/CCSwitch-Custom/     # 完整 CC Switch 程序目录
D:/Apps/BrimDeck-Custom/    # 完整 BrimDeck 程序目录
```

| 场景 | 是否需要另一个程序 |
| --- | --- |
| CC Switch 管理当前支持范围内的供应商/模型配置 | 不需要 BrimDeck |
| BrimDeck 音乐、天气、通知、系统监控等原有功能 | 不需要 CC Switch |
| BrimDeck 的 CC Switch 供应商导入、刷新额度和使用/切换 | 需要 **Custom CC Switch 在后台运行**，主窗口可以收进托盘 |
| 已配置好的 Claude/Codex CLI 调用模型 | 不要求两个管理软件常驻 |

BrimDeck 不另存模型 Key 或 OAuth，切换交给 CC Switch 原服务和事务完成。程序目录可以分开，联动通过 profile 中的 **CC Switch 数据目录**及当前用户命名管道发现，不靠 EXE 在同一文件夹。“联合启动”脚本只是一种可选快捷入口，不会自动导入、选供应商或切换 Key。

普通启动与联动模式有区别：不提供二开 profile 时保留上游默认行为；有效 profile 才启用独立数据/身份与双环境联动。BrimDeck 联动模式仍需有效的 CC Switch 数据目录和标记，暂未提供自动发现/首次设置向导。详见 [安装与配置](docs/custom/SETUP.md)。

## 用量口径

- 官方周期保留上游服务返回的维度；今日/七日本地 CLI Token 与费用只读所选环境目录，本地记录不按 Key/账户隔离，无法定价时不假装为已知零。
- 中转余额沿用 CC Switch 原查询/内置适配；星渡由另一端的精确域名适配器查询 `/v1/usage`，新增配置不需要手写余额脚本。
- 今日 / 7日 / 30日含今天、按上海时区自然日汇总 `daily_usage` 的 `actual_cost / total_tokens / requests`，不使用全量 `usage.total` 冒充选定日期，不混 `cost` 与实际费用。
- 缺字段、401、不支持和离线不补零；旧缓存会标记。慢额度查询不阻塞使用，过期响应不会覆盖新配置；不确定结果不盲目重试。

## 获取和构建

当前公开源码不是维护者本机配置的公开备份，也没有通用首次安装向导。没有本 fork 的实际 Release 时请从源码构建；**不要下载上游包后期待已有魔改功能**。

```powershell
dotnet build src/BrimDeck/BrimDeck.csproj -c Release
# 或发布独立目录（需 .NET 10 SDK）
dotnet publish src/BrimDeck/BrimDeck.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o <独立输出目录>
```

必须保留完整输出、运行时/DLL、LICENSE、ThirdPartyNotices 和自己的 profile；小 EXE 不是完整自包含软件。按 [安装与配置](docs/custom/SETUP.md) 选择普通启动/联动模式及各自数据根。`scripts/delivery` 和本地阶段记录有部署假设，不能原样当作适用于所有人的安装器。

上游的完整功能说明保存在 [原英文 README](README.upstream.md) / [原中文 README](README.upstream.zh-CN.md)。上游下载地址不代表本 fork 的新版下载地址。

## 官方更新后如何保留魔改

两个仓库都附有可直接复制、**不依赖维护者电脑路径**的 [安全更新提示词](docs/custom/SAFE_UPDATE_PROMPT.md)。填写自己的源码、程序、数据路径与目标版本，交给助手执行：

> 读取本项目 `docs/custom/SAFE_UPDATE_PROMPT.md`，升级到官方【tag/commit】，保留定制功能；在独立升级分支适配、备份当前数据、完成双端兼容和原生隔离验证，再按我的安装授权交付。

基本流程：`fetch upstream → 独立升级分支合并适配 → 回归/双端联调 → 新包与回退方案 → 安装`。Git 无冲突不代表功能兼容，提示词也不等于自动升级保证。

- `upstream` 只拉取官方源码；个人 `origin` 保存修改，不向官方推送，不强推改写已发布历史。
- 当前二开数据继续保留，**不要重复首次 Activate，不要拿原版旧库覆盖已经使用的二开库**。
- 官方自动更新在有效 Custom profile 下被拦截，当前采用人工审阅后手动更新。
- 迁移目录或升级时保留完整运行时/DLL/profile，更新单独快捷方式、自启动项和卸载登记；不能只拿走一个 EXE。

## 当前边界与验证

新增的 Windows/WSL 作用域能力按 **Windows + Claude/Codex 直连**验证。路由/聚合/故障转移、非文件型 Codex 凭据、其他工具及未环境化的 MCP/Skills/全局提示词/云恢复等入口不因本 fork 自动获得双环境支持；受限入口会拒绝。未启用 Custom profile 时，上游普通模式行为保留。

官方原周期/重置/进度保留；官方“今日/七日”是所选环境本地 CLI 记录，不能当作按账户分开的账单，费用可能为估算。真实官方网页登录/网络未使用真实官方账号完成验收。星渡读取的是该凭证可见站点用量，同一 Key 在不同环境使用不代表两份独立账单。

曾通过实际 WSL、两端原窗口、Rust/C# 命名管道、离线/重启、导入/使用/移除、数据保留及相关核心/前端测试。具体批次见仓库内验收记录，筛选有重叠，不能简单累加；更换机器/版本后需重新验证。

## 贡献、隐私与许可证

请向本 fork 报告新增功能相关问题，说明模式、版本和复现步骤；截图和日志去敏，**不要上传真实 Key/OAuth、个人数据库、私有备份或完整账单**。源码内历史本机验收说明是开发证据，不是必须采用的电脑路径。

保留上游 **Apache-2.0** 许可证、版权及第三方声明：见 [LICENSE](LICENSE) 和 [ThirdPartyNotices](src/BrimDeck/ThirdPartyNotices.txt)。感谢 [MoFeng2223/BrimDeck](https://github.com/MoFeng2223/BrimDeck) 原作者与贡献者；本 fork 的变化并非上游官方承诺。[图片来源与说明](docs/custom/images/SOURCES.md)。

## English summary

An independent, unofficial fork of [BrimDeck](https://github.com/MoFeng2223/BrimDeck). It keeps the native island look and adds explicit Windows/WSL display bindings, opt-in provider import, station groups and multiple keys, confirmed display removal, compact counts, and integration with [CC Switch Custom](https://github.com/Trees-23/cc-switch-custom). The apps can be installed and launched separately; only optional provider import/quota/switch operations require the custom backend. See [setup](docs/custom/SETUP.md) and the reusable [safe update prompt](docs/custom/SAFE_UPDATE_PROMPT.md). Screenshots use upstream reference assets and synthetic acceptance data; no real account credentials are bundled. Apache-2.0 and upstream attribution are preserved.
