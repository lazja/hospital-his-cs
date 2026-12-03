# 「澄心 HIS」三级医院 / 一院多区医院信息系统（纯 C/S 信创版）

基于 **.NET 10 LTS + Avalonia 12（Semi / Ursa 现代医疗风）+ ASP.NET Core 10 模块化单体 + PostgreSQL 18（SqlSugar）+ `canvas-editor` EMR + `fo-dicom` PACS** 的全院一体化 C/S 医院信息系统。

- **适用定位**：同一法人、一院多区的三级综合医院（单库单账套，`campus_id` 院区核算）
- **架构形态**：纯 C/S 跨平台原生桌面客户端（Windows / 麒麟 / 统信）+ Linux 服务端模块化单体集群
- **全院自研范围（第一期 P0~P6）**：门诊闭环、住院闭环、结构化电子病历（EMR）、自研检验（LIS，含仪器双向通讯与室内质控）、自研影像（PACS/RIS，含 2D DICOM 阅片器）、自研合理用药、自建 PKI/CA、药库/药房、物资耗材（含高值 UDI 追溯）、运营驾驶舱与报表
- **合规目标**：电子病历应用水平 5 级、互联互通四级甲等、等保三级、密评（医保接口延后至确定目标省份后启动，核心表已预留国家医保贯标编码）

---

## 文档与设计导航

- [01-HIS产品设计书.md](./docs/01-HIS产品设计书.md)（v2.1：一院多区组织模型、全院业务闭环、16 大功能域、Fluent 2 现代医疗风 UI 设计规范、技术架构、安全合规与分期路线图）
- [02-数据库核心模型设计.md](./docs/02-数据库核心模型设计.md)（v2.1：18 个模块 Schema、ER 图、闭环节点、LIS/PACS/合理用药/PKI 核心表、防超卖与红冲机制、亿级大表按月分区、信创数据库兼容基线）
- [his-ui-prototype.html](./design/his-ui-prototype.html)（高保真交互式 UI 原型：Shell 框架、浅/暗色主题与密度切换、`Ctrl+K` 命令面板、门诊医生站、病区护士站床位卡、PACS 阅片台、院长驾驶舱）

---

## 目标代码仓库结构（v2.1 规划）

```text
his/
├── docs/                                # 产品设计书、数据库设计、接口规范、ADR
├── design/                              # UI 交互原型与 Design Tokens
├── deploy/                              # Linux 部署编排（Docker Compose / systemd / Nginx / Patroni）
├── db/
│   ├── postgresql/                      # PostgreSQL 18 版本化迁移脚本
│   ├── dm8/                             # 达梦 DM8 方言脚本
│   └── kingbase/                        # 人大金仓 KES 方言脚本
├── src/
│   ├── Shared/His.Contracts/            # 前后端共享 DTO、枚举、错误码
│   ├── Server/
│   │   ├── His.Server.Host/             # ASP.NET Core 10 启动项目
│   │   ├── His.Server.BuildingBlocks/   # 雪花ID、国密、审计、幂等、UoW、方言隔离
│   │   └── Modules/                     # 17 个业务模块
│   ├── Pacs/His.Pacs.DicomServer/       # 独立 DICOM 服务进程（fo-dicom）
│   ├── Lis/His.Lis.InstrumentGateway/   # 独立仪器接入网关（串口/TCP、ASTM/HL7 插件）
│   ├── Tools/                           # 仪器模拟器、DICOM 模拟设备、压测数据生成器
│   ├── Client/
│   │   ├── His.Client.Shell/            # Avalonia 12 桌面壳程序
│   │   ├── His.Client.Theme/            # Design Tokens、浅/暗色主题、思源黑体/Inter
│   │   ├── His.Client.Controls/         # PatientBanner、CodeSearchBox、OrderGrid、BedCard、VitalChart
│   │   ├── His.Client.Core/             # Refit、SignalR、SQLite 字典缓存、事件总线
│   │   ├── His.Client.Devices/          # 读卡器 / 扫码枪 / 打印机 / 国密 UKey 跨平台抽象
│   │   ├── His.Client.EmrHost/          # CefGlue 宿主 + JS Bridge
│   │   ├── His.Client.DicomViewer/      # SkiaSharp GPU 2D 阅片器
│   │   ├── His.Client.Gallery/          # 组件演示程序
│   │   └── Modules/                     # 各工作站 UI 模块（按权限延迟加载）
│   └── EmrWeb/                          # 基于 canvas-editor 的结构化电子病历前端（TS + Vite）
└── tests/                               # 领域单测、Testcontainers 集成测试、架构守护、Headless UI 测试
```

> **仓库演进说明**：当前 `src/` 下的代码为早期 v1.1 脚手架（.NET 8 + Avalonia 11），将在 **P0 阶段** 升级至 `.NET 10 + Avalonia 12` 并按上述 17 模块与 18 Schema 结构重构演进。

---

## 分期实施路线图概览（个人全职 + AI 辅助）

| 阶段 | 预计周期 | 核心目标 |
| :--- | :--- | :--- |
| **P0 底座与设计系统** | 2 个月 | .NET 10 / Avalonia 12 升级、Theme/Controls/Shell、一院多区 RBAC、字典本地同步、自建 PKI、信创验证 |
| **P1 门诊闭环与合理用药** | 4~5 个月 | EMPI、排班挂号、分诊叫号、门诊医生站、合理用药规则引擎与知识库工具、门诊收费/退费/日结、门诊药房 |
| **P2 住院闭环与物资耗材** | 5~6 个月 | ADT、住院医生站、医嘱引擎、护士站（床位卡/执行/体温单）、住院药房、每日滚费、出院结算、物资 UDI |
| **P3 结构化电子病历（EMR）** | 4 个月 | `canvas-editor` 医疗扩展、WS 445 数据元、三级模板、审签留痕、PKI 签名、三级质控、归档与病案首页 |
| **P4 自研检验（LIS）** | 4~5 个月 | 合管条码、采集/物流/签收闭环、仪器双向通讯网关 + 模拟器、自动审核、危急值、Westgard 室内质控 |
| **P5 自研影像（PACS/RIS）** | 5~6 个月 | RIS 预约登记、`His.Pacs.DicomServer` + 模拟设备、自研 SkiaSharp 2D 阅片器、结构化双签报告 |
| **P6 运营驾驶舱与报表** | 2 个月 | `analytics` 预聚合宽表、院长驾驶舱、院区/科室运营对比、财务/药耗/医技报表 |
| **P7~P8 专科扩展与合规评级** | 后续期 | 专科自研（院感 → 输血 → 手麻 → 重症 → 体检）、目标省份医保与电子票据、等保三级/密评/5 级/四甲 |
