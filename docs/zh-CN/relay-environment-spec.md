# 中转站多 Key 与 Windows / WSL 独立管理 Spec

- 日期：2026-12-25
- 状态：已完成第一轮可行性验证与第二阶段隔离二开原型；日常使用版本仍在开发。见[可行性报告](relay-environment-feasibility.md)和[原型验收说明](relay-environment-prototype.md)。
- 适用项目：BrimDeck 二开版，与 CC Switch 的本机集成。
- 本文不包含真实 Key、登录凭证或余额快照。

最新构建进展：用户已完成 C++ 工具安装，2026-12-25 使用 Rust 1.95＋MSVC v143＋Windows SDK 10.0.26100 实际构建成功完整 CC Switch Release EXE 与 MSI。此前“完整桌面版尚未构建成功”的结论已解除；本次未安装或启动新产物，环境切换功能的生产集成仍待完成。复现脚本位于 CC Switch 的 `scripts/Build-WindowsLocal.ps1`。

## 项目背景与后续接续约定

用户已将两个项目的源码准备在本机，后续开发使用以下目录：

| 项目 | 用户提供的源码目录 | 当前日常运行程序 |
| --- | --- | --- |
| BrimDeck | `D:\Code\Worker\BrimDeck` | `D:\software\BrimDeck\BrimDeck.exe` |
| CC Switch | `D:\Code\Worker\cc-switch` | `D:\software\CC_Switch\cc-switch.exe` |

- CC Switch 源码是用户在可行性验证期间另外拉取并明确提供的，后续涉及其源码阅读、修改、构建和桥接开发，均以 `D:\Code\Worker\cc-switch` 为准。
- 接入验证时，该源码位于 `main`，提交 `ec229fe02`，版本字段为 4.0.61。提交是历史基线，后续工作开始前应重新检查工作区和版本，不得据此覆盖用户新增改动。
- 早期验证临时获取的 `D:\Code\Worker\.brimdeck-tools\cc-switch-4.0.61` 只是发布版参考副本，不作为后续二开工作目录。
- 用户明确要求两个项目都按二开项目维护：官方仓库作为 `upstream` 拉取更新，自己的仓库作为 `origin` 保存和推送二开代码；不向官方仓库推送。官方更新先合并、解决冲突并验证，再发布自己的构建。
- 两个项目已创建 `feature/relay-environments` 分支，官方远程为 `upstream`，其 push URL 设为 `DISABLED-OFFICIAL-PUSH`。2026-12-25 已用用户 `Trees-23` 创建两个个人私有仓库，分别为 `https://github.com/Trees-23/BrimDeck-custom` 和 `https://github.com/Trees-23/cc-switch-custom`，本地均已配置为 `origin` 和默认推送目标。推送与分支最终状态见[仓库交付记录](relay-repositories.md)。
- 源码目录与日常运行程序分离。第一轮仅调研，第二阶段已在 CC Switch 仓库新增独立实验组件并修改 BrimDeck 源码；未替换日常安装。先做隔离原型，再迁移到日常使用版本。
- 用户希望由开发者完成验证和实现，用户主要验收结果；具体技术步骤由开发者执行，进度与限制需在文档中持续记录。

## 1. 目标：用户平时只操作灵动岛

在 Windows 顶部的 BrimDeck 灵动岛中，查看中转站额度，并分别管理 Windows 和 WSL 中 Claude Code、Codex 的连接配置。

用户已经确认的目标：

1. 一个中转站作为一个组，组内可以添加、编辑、删除多把自定义 Key，并查看各自对应的余额或额度。
2. Windows 和 WSL 分开控制；同一环境内，Claude Code 与 Codex 也分别选择配置，互不覆盖。
3. 可以为选中的“环境＋工具”选择中转站、Key 和模型，也能使用官方配置。
4. 保留 BrimDeck 原来的官方订阅额度显示能力。
5. BrimDeck 与 CC Switch 保持同步，避免在两边重复维护配置；具体集成方式仍需验证。
6. 二开代码保存在自己的仓库，后续可以合并官方更新，不向官方仓库推送二开代码。

示例：Windows Codex 使用星渡 Key A，WSL Ubuntu Codex 使用 Key B，WSL Claude Code 使用另一个中转站。切换 Windows Codex 时，其余组合保持原状。

两边独立的是配置选择。若使用同一把 Key，消耗的通常仍是同一份余额。

## 2. 用户操作流程

1. 展开灵动岛，选择目标环境：Windows 或 WSL Ubuntu。
2. 选择目标工具：Claude Code 或 Codex。
3. 选择中转站组、Key 和模型，或者选择官方配置。
4. 发起切换，只更新该“环境＋工具”的配置。
5. 界面显示真实切换结果；需要重启目标客户端时明确提示。
6. 岛上显示该配置的额度和查询状态；在 CC Switch 中修改后，岛上也同步更新。

建议的界面：收起时显示当前查看的环境、配置别名和额度；展开后显示组内 Key、适用工具、当前选择、查询状态和更新时间。具体布局在开发前用草图确认。

## 3. 已完成的只读调研

以下为本次调研时的本机状态，不代表以后版本不变。

| 对象 | 结果 |
| --- | --- |
| 源码目录 | `D:\Code\Worker\BrimDeck` 是完整 Git 源码仓库，并非仅有安装产物 |
| 源码基线 | `main`，提交 `5b2deaef`，合入 1.4.3 发布；调研前工作区干净 |
| Git 远程 | 当前 `origin` 指向 `https://github.com/MoFeng2223/BrimDeck.git` |
| 正在使用的 BrimDeck | `D:\software\BrimDeck\BrimDeck.exe`，版本 1.4.3 |
| CC Switch 快捷方式 | `C:\Users\14524\Desktop\CC Switch.lnk` 指向 `D:\software\CC_Switch\cc-switch.exe` |
| CC Switch 数据 | `C:\Users\14524\.cc-switch`；本机版本标记为 4.0.61 |
| 当前连接模式 | Claude、Codex 都是直连，未启用本地代理 |
| 当前配置目标 | CC Switch 的 Claude、Codex 配置目录都指向 WSL Ubuntu 中对应目录 |
| 开发环境 | 未检测到 .NET SDK；BrimDeck 主项目要求 .NET 10 Windows / WPF、x64 |

当前 CC Switch 指向 WSL 只是现状，不能作为新功能仅支持 WSL 的限制。

### 3.1 BrimDeck 已有能力

- 支持官方工具额度，以及 New API、Sub2API 和自定义 JavaScript 额度查询。
- 每个显示项有独立身份和凭证存储，可以复用现有额度展示、缓存、提醒等基础。
- API Key 已有 Windows 当前用户范围的 DPAPI 存储，无需重新设计一套明文存储。
- 目前按独立显示列组织，最多同时显示 7 列；尚无本需求所需的站点分组、组内 Key 切换和环境绑定。
- 自定义额度脚本在沙盒中运行，不能访问文件、启动进程或直接操作 CC Switch。额度接入与配置切换需要分别设计。

### 3.2 星渡和现有脚本

- 已核对前一轮公开对话、已有诊断记录和本机已保存的查询脚本。
- XinDu-GPT 已配置使用 `/v1/usage`，解析 `remaining` 或 `balance`；前一轮曾验证查询成功。
- 前一轮 Claude `#4050` 查询曾返回 401。本次没有重新检查其当前有效性，也没有重新查询余额。
- CC Switch 使用请求描述与 `extractor` 的脚本格式；BrimDeck 使用 `fetchUsage(ctx)`。不能直接原样复制。
- BrimDeck 内置 Sub2API 同样使用 `/v1/usage`，但预期字段更具体。路径相同不等于结构兼容，应以已验证的返回结构做适配验证。

### 3.3 CC Switch 联动边界

- 核查的 4.0.61 公开源码中有内部 `switch_provider` 和既有额度查询逻辑。
- 已核查的 `ccswitch://` 入口主要用于导入，未发现按已有配置 ID 直接切换的对外入口。
- 已核查的代理路由不能据此视为现成的外部配置管理 API。
- 脚本额度缓存主要在进程内，读取数据库不能直接取得界面上的最新查询结果。
- 直接修改数据库的“当前供应商”标记不等于完成实际切换，不作为实现方案。
- 原版能否同时管理 Windows 与 WSL 两套目标，尚未完成验证，不能承诺开箱即用。

## 4. 推荐技术方向（待原型验证）

优先复用两个项目已有能力：

| 部分 | 建议职责 |
| --- | --- |
| BrimDeck | 日常操作界面、环境选择、中转站分组、Key 与额度展示、切换结果 |
| CC Switch | 尽量复用其供应商配置、额度查询、真实切换和官方登录兼容逻辑 |
| 本机桥接 | 获取列表与当前状态、请求查询与切换、返回结果、同步变化 |

推荐评估为 CC Switch 增加小范围本机桥接入口，调用既有服务逻辑，减少两份脚本和切换逻辑各自维护。是否必须二开 CC Switch、桥接采用命名管道还是本机 HTTP，需在技术验证后确定。

若原版 CC Switch 不能同时管理两套环境，需要比较：扩展其环境管理，或由桥接层补充环境能力。目标是每类配置有明确的管理归属，不能让两边各写各的。

仅修改 BrimDeck 可以先完成额度与分组，但不能因此认定完整双向切换已解决。

### 4.1 数据关系

- 环境：Windows 或具体 WSL 发行版。首轮以当前 Ubuntu 为目标，内部标识应能区分不同发行版。
- 工具：Claude Code、Codex。
- 中转站：站点组，可包含多个账户或 Key。
- Key：别名、凭证引用、适用工具、查询方式，可被多个环境引用。
- 生效绑定：按“环境＋工具”记录当前连接配置，包括站点、Key、模型、接口格式及必要选项。
- 额度：记录属于账户、Key 还是订阅，并带有单位、更新时间和查询状态。
- 官方配置：沿用官方登录与额度能力；登录凭证来源需明确到对应环境。

同一域名不必然意味着同一账户。分组不能仅按域名自动认定余额归属。

### 4.2 必须保持的行为

- 修改一个“环境＋工具”不得改变其他组合。
- 同一账户的多个 Key 若共享余额，不得直接相加成组总余额。
- 账户余额、Key 限额、周期配额、本机会话费用估算必须区分。
- 查询失败、未配置、无限额度、余额为零、旧缓存应能区分；401 不能转成零余额。
- 切换成功后才更新生效标记；失败时不能只让界面看起来已切换。
- 配置切换与运行中客户端是否已使用新配置分别表达。直连 Codex 通常需要重启，具体行为需要在目标环境验收。
- 额度查询只访问必要的查询接口，不以模型生成请求作为余额检查。
- 凭证不进入日志、Git、普通配置导出或命令行 / URL；桥接访问应有本机权限控制。
- 双向同步应避免循环触发；并发操作及失败后的恢复方式需要在接口设计中明确。

## 5. 开发顺序与验收

以下为分阶段计划。当前已完成范围见[第一轮可行性报告](relay-environment-feasibility.md)与[第二阶段原型说明](relay-environment-prototype.md)，不将实验原型等同于日常产品功能。

| 阶段 | 工作内容 | 验收结果 |
| --- | --- | --- |
| 1. 设计确认 | 细化环境、工具、站点、账户、Key 的关系；画简单交互草图；验证 CC Switch 的双环境支持及桥接可行性 | 明确配置归属、切换对象、联动方式与需要修改的项目 |
| 2. 开发基线 | 建立自己的远程与开发分支；准备 .NET 10 SDK；构建原版；隔离测试数据及实例 | 能运行可回退的原版构建，测试不影响现有安装 |
| 3. 单 Key 额度 | 以 XinDu-GPT 为首个样例接入只读额度；验证脚本适配或查询桥接 | 两边结果一致，单位、缓存与失败状态正确 |
| 4. 分组与多 Key | 实现组、Key 管理、环境工具绑定和额度归属 | 一个中转站多个 Key 可管理，余额不重复累计 |
| 5. 独立切换 | 接通真实切换，分别验证 Windows / WSL 的 Claude / Codex | 只修改选定目标，正确保留其他设置，明确重启要求 |
| 6. 双向同步 | 从 CC Switch 或岛上操作后同步；处理离线、并发和失败 | 当前状态一致，不循环切换，不虚报成功 |
| 7. 回归与交付 | 验证官方额度、官方配置切回、原有功能和升级回退；打包部署 | 可安装或运行的二开版、迁移和回退说明 |

不在首轮默认范围内：自动故障转移、余额不足自动换 Key、强制重启客户端、所有工具适配、跨机器同步，以及为方便切换而默认开启本地代理。需要时另行确认范围。

## 6. 仓库、更新和本机部署计划

- 两个项目官方远程为 `upstream`，禁用向官方推送；个人私有仓库为 `origin`，地址和分支安排见[仓库交付记录](relay-repositories.md)。
- 用户已提供 CC Switch 源码：`D:\Code\Worker\cc-switch`。该项目同样实行“官方上游拉取、个人仓库推送、独立维护二开”的原则，不向官方推送。第一轮只读，第二阶段已在此目录新增 `crates/environment-worker` 隔离实验组件。
- 自己的功能分支维护二开补丁，官方更新先合入测试分支，经验证后重新发布自己的构建。
- 保留 Apache 2.0 许可证及相关声明；若修改 CC Switch，也保留其许可证与声明。
- BrimDeck 当前更新地址指向官方发布，二开版需管理自己的更新入口，避免官方安装包覆盖定制功能。
- 官方版与二开版默认共用数据目录和单实例标识。只换安装目录不能隔离，测试前需处理数据目录、实例标识及相关集成入口。
- 默认先交付隔离试运行版本，通过后再切换日常使用；保留原安装和配置备份，迁移与回退需验证。

## 7. 主要依据

本地源码：

- [BrimDeck 支持的工具与脚本协议](ai-tools.md)
- [显示项与数量限制](../../src/BrimDeck.Core/Settings.cs)
- [内置额度查询脚本](../../src/BrimDeck.Core/ProviderScripts.cs)
- [脚本宿主与请求限制](../../src/BrimDeck.Core/ScriptProvider.cs)
- [凭证存储](../../src/BrimDeck/Native/ProviderSecrets.cs)
- [数据目录](../../src/BrimDeck.Core/DataHome.cs)
- [单实例启动](../../src/BrimDeck/App.xaml.cs)
- [官方更新入口](../../src/BrimDeck/Updates/GitHubUpdates.cs)
- [主项目框架与依赖](../../src/BrimDeck/BrimDeck.csproj)
- [发布脚本](../../scripts/Publish-Release.ps1)

CC Switch 4.0.61 公开源码与文档：

- [切换命令](https://github.com/farion1231/cc-switch/blob/v4.0.61/src-tauri/src/commands/provider.rs)
- [深链接解析](https://github.com/farion1231/cc-switch/blob/v4.0.61/src-tauri/src/deeplink/parser.rs)
- [用量缓存](https://github.com/farion1231/cc-switch/blob/v4.0.61/src-tauri/src/services/usage_cache.rs)
- [切换与生效方式](https://github.com/farion1231/cc-switch/blob/v4.0.61/docs/user-manual/zh/2-providers/2.2-switch.md)

前序星渡接口测试只作为已完成调研的历史依据；后续开发应重新验证所需接口和当前凭证，不沿用历史余额快照作为实时结果。
