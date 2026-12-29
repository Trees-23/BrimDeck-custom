# 软件盘迁移、自启动和更新入口

## 当前部署：已拆成两个独立安装目录

```text
D:\software\CCSwitch-魔改版\
D:\software\BrimDeck-魔改版\
```

2026-12-29 按用户要求实际完成拆分，分别通过独立安装器安装，含完整运行时、许可证、profile及各自卸载入口。桌面快捷方式、开始菜单、两个自启动命令和activation记录同步更新。两个应用已从新路径运行并响应，Windows/WSL四目标目录查询通过。当前供应商/显示绑定/凭据及六个CLI文件不变，数据目录不迁移、不重复Activate。未真正重启Windows。

旧共同程序目录已移至本轮仓库外私有备份，旧组合卸载项已先备份后撤销。可选“联动启动”脚本放在 `%LOCALAPPDATA%\TreesRelay`，只启动两个独立程序，无需共同安装目录。不要拿旧组合包Activate/Rollback处理现布局。维护时保留两个独立路径；安装提示词和安装状态已同步。

详见[拆分验证](relay-standalone-split-verification.json)、[安装状态](relay-installed-status.json)。下文是首次迁入D盘时的历史组合布局，不再代表当前目录。

## 历史：首次迁入软件盘


用户要求：原版已自行删除，将当前魔改组合完整封装到 `D:\software`，开启两端开机自启动；提供可复用安全更新提示词，核对个人仓库是否最新。

**2026-12-29 已完成安装迁移和自启动设置。** 正式安装器放置完整组合，两端已从目标目录运行，桌面/开始菜单/卸载/activation记录更新；旧C盘程序存档至私有备份。实际设置页和Windows Run项均已开启两端自启动，CC Switch额外开启静默到托盘。未重启Windows，下一次登录启动仍待实际观察。完整文件、进程/管道、75项环境测试、数据保留和启动登记验证见[本轮验证](relay-d-software-verification.json)。

## 目标布局

```text
D:\software\TreesRelay-魔改版\
  CCSwitch\                 CC Switch完整应用目录，含EXE、profile和许可证
  BrimDeck\                 BrimDeck完整应用目录，含全部.NET运行时/DLL/profile/许可证
  Start-TreesRelay.vbs       同时启动两个魔改应用，不切换Key
  package-manifest.json      交付文件摘要和源码版本
  Enable-TreesRelay.ps1      首次启用/检查工具，已启用用户不能重复Activate
  unins000.exe / .dat        新路径对应的卸载入口
```

只迁移程序组合，不将DLL散放在 `D:\software` 根目录。真实配置保留在 `%LOCALAPPDATA%\TreesRelay\CCSwitch` 和 `BrimDeck`。保留 `relay-profile.json`，不重置current指针、显示绑定或OAuth，不回退原版目录。实际Windows/WSL的CLI目录维持原样。

## 开机启动

- CC Switch魔改版使用独立当前用户Run值 `Trees.CCSwitch.Relay`，设置页“开机自启”可以控制；原无profile版本继续使用原名称。
- BrimDeck魔改版使用独立Run值 `Trees.BrImDeck.Relay`，设置页“开机自启动 → 开”控制普通登录启动。高优先级服务不接管原版。
- 本轮只开启普通登录自启动，不增加额外联动启动计划任务或第二份启动项。两端各自单实例防重复；BrimDeck轮询等待CC Switch就绪。
- 必须校验Run项和设置开关都已开启、路径指向D盘，并检查任务管理器StartupApproved中未被用户禁用。未实际重启Windows时，只报告登记/开关和启动验证，不声称已完成重启验收。

## 后续升级

可直接复制[安全更新提示词](relay-safe-update-prompt.txt)，替换目标版本发送给助手。详细维护工作流见[维护说明](relay-upgrade-maintenance.md)。迁移后升级目标必须用D盘新路径，保留当前魔改数据，不重复初次Activate。

新版安装前备份当前程序/数据/快捷方式/自启动和卸载登记。完整目录发布，检查新旧文件和运行时；首次迁移旧C盘程序副本待新位置验证后移至私有备份，不留两份可误启动的日常安装。桌面三个“-魔改版”快捷方式及开始菜单、激活记录、卸载登记一起更新。

## 仓库和公开边界

两个个人仓库 `Trees-23/cc-switch-custom` / `Trees-23/BrimDeck-custom` 的功能分支为 `feature/relay-environments`；官方为只读upstream，push仍禁用。当前仓库可见性需现场查询；此前为PRIVATE，不能把已推最新代码称为已公开。

本轮没有授权直接公开所有历史或发布release。现有仓库有本机路径、安装记录、去敏测试证据与专用交付profile；公开前需审计完整拟公开历史和包、剔除秘密/个人资料、参数化首次部署、保留CC Switch MIT与BrimDeck Apache-2.0及第三方声明。不能仅看当前HEAD无Key就承诺公开安全。

本页记录目标与约束；迁移后的实际路径、启动项和校验结果以本轮验证JSON和接续摘要为准。
