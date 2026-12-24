# Mad Games Tycoon 2 · Silicon Era (疯狂游戏大亨 2 · 硅谷纪元)

> **Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79** (由 NexusMods: zjjans、GitHub: Enzo-122、hhx79 提供)
> Built upon and integrated with [yellowottomany](https://bbs.3dmgame.com/thread-6307858-1-1.html) and **MiyoMod**
>
> **100% Native Unity UGUI · Hardware, AI & Tech Empire Modpack · 11 Languages Built-In**

---

### 🌍 Read in Your Language / 选择你的语言

[简体中文](docs/README_zh-CN.md) · [繁體中文](docs/README_zh-TW.md) · [English](docs/README_en.md) · [Français](docs/README_fr.md) · [Deutsch](docs/README_de.md) · [Русский](docs/README_ru.md) · [Español](docs/README_es.md) · [Português](docs/README_pt.md) · [Italiano](docs/README_it.md) · [日本語](docs/README_ja.md) · [한국어](docs/README_ko.md)

---

### ⬇️ Download / 下载整合包

- 👉 **GitHub Releases**: **[Download Latest Release (Mod-Only Complete Pack)](https://github.com/Enzo-122/Mad-Games-Tycoon-2-Silicon-Era/releases/latest)**
- 👉 **Nexus Mods**: **[Silicon Era at Mad Games Tycoon 2 Nexus](https://www.nexusmods.com/madgamestycoon2/mods/48)**

> Requires the Steam base game *Mad Games Tycoon 2* (verified Steam Build: `20855306`).
> 本整合包为**纯模组完整包**，需搭配 Steam 正版《Mad Games Tycoon 2》使用。

---

## ✨ Highlights / 核心特色

### v2.0.4 · 社区与股吧 AI 深度升级、解除节流卡顿与长文防截断 / Community & Stock Forum AI Overhaul

原生整合 9 种玩家人格与暴躁散户股吧风格（离线 6 楼起评 + 实时 LLM 多样化评测），支持 `BepInEx/config/SiliconEra_LLM_Opinion_Prompt.txt` 与 `SiliconEra_LLM_Review_Prompt.txt` 热编辑提示词、帖子卡片内「继续盖楼 (LLM)」及 20 楼存档上限（不冲突 `F10`）；解除旧版 3 周硬节流与单并发 3 秒丢包（新增可配置 `OpinionCooldownWeeks` 默认 `0`、并发数默认 `3` 与后台排队队列），并根治社区长文截断、解析误拒收与 `UiPool` 刷新错位。无需新开档，完整包含 v2.0.3 ~ v2.0.0 全部更新。特别感谢 NexusMods: shiqian114 贡献社区 AI 风格原型与提示词设计。

Natively integrated 9-persona gamer community & expressive retail stock-forum voices (6-floor offline threads + live LLM), hot-reloadable external prompt files (`BepInEx/config/SiliconEra_LLM_*.txt`), in-card LLM thread continuation up to 20 saved floors (zero `F10` conflict), non-dropping queued LLM dispatch (`OpinionCooldownWeeks = 0`, `MaxConcurrentLlmRequests = 3`), and fixes for multi-line UI truncation, strict parser rejections, and `UiPool` structure keys. Compatible with existing saves; includes all v2.0.3–v2.0.0 updates. Special thanks to NexusMods: shiqian114 for the community AI style prototype and prompts.

### v2.0.3 · 笔记本与显卡供应链联动热修 / Laptop & GPU supply-chain hotfix

修复笔记本「显卡供应链」硬编码最多显示 3 张自研显卡（且停售旧卡占槽挤掉新卡）的问题，改为多行排布、最新研发优先并默认折叠停售卡；显卡产品页新增停售/停产卡默认折叠与一键展开开关；修复 `MGT2_HardwareSuite` 笔记本直选卡片在 `UiPool` 复用下的 `Postfix_BuildDesignTab` 空引用异常与刷新失效，恢复笔记本研发直选自研全家桶配件与实时预览。无需新开档，完整包含 v2.0.2 大存档热修、v2.0.1 退出崩溃修复与 v2.0.0 全部玩法。感谢 NexusMods: shiqian114 反馈问题并提供日志定位。

Removed the 3-card cap in Laptop Design's GPU supply chain (now multi-row, newest-first, with paused GPUs folded behind a toggle), added a default filter toggle for paused/discontinued cards in the GPU Products tab, and fixed `MGT2_HardwareSuite`'s `Postfix_BuildDesignTab` `NullReferenceException` under `UiPool` reuse so custom CPU/RAM/storage/display/battery selection and live preview work reliably again. Compatible with existing saves; includes all v2.0.2, v2.0.1, and v2.0.0 updates. Thanks to NexusMods: shiqian114 for the bug reports and log diagnostics.

### v2.0.2 · 大存档与业务附档热修 / Large saves and business data recovery

解决 32 位游戏反复打开存档和读档列表时，由于整份读取大存档而导致的内存不足和正常槽位误显示为空的问题。现在每份主档只探测 16 字节文件头，槽位名称和版本信息按需限量读取与缓存。单个损坏槽不再中断其他槽位的刷新。

单机覆盖保存先写临时文件，写完再替换原档。笔记本、显卡与 AI 附档优先按原哈希校验。遇到保存中断或单独还原主档时，系统会检查原件和备份，只恢复结构有效、含业务数据且最多领先主档四周的记录。恢复前保留原件，成功后请核对机型、显卡库存和模型，再手动保存到原槽。若附档时间较新，请先让游戏时间追上。无法安全恢复时，系统会阻止空数据覆盖该附档，请还原同一次备份。

无需新开档。保留 v2.0.1 退出崩溃修复和 v2.0.0 全部玩法。联机不执行哈希自愈。升级前请完整备份存档与配置，退出游戏后将整合包解压到 Steam 游戏根目录。感谢 NexusMods: shiqian114 提供大存档内存诊断。

Silicon Era v2.0.2 · Large saves and business data recovery

The save and load menus no longer read entire saves just to identify occupied slots. A 16-byte check and a bounded metadata cache reduce memory use in the 32-bit game. One unreadable slot no longer stops the rest of the list from loading.

Single-player overwrites now finish writing a temporary save before replacing the previous file. Laptop, GPU and AI data still use strict hash checks first. If a save was interrupted or restored on its own, the fallback checks the sidecar and its backup. It accepts valid business data at most four weeks ahead of the main save and preserves the original files. Check your models and inventory, then save manually to the same slot. If the data is ahead, wait for the game date to catch up. When recovery is unsafe, the affected sidecar is protected against an empty overwrite. Restore the matched backup set.

Continue your existing save. All v2.0.0 features and the v2.0.1 shutdown fix are included. Hash recovery is disabled in multiplayer. Close the game and back up saves and custom settings before extracting to the Steam game folder. Thanks to NexusMods: shiqian114 for the large-save memory diagnosis.

### 手动备份与还原 / Back up and restore a slot

完全退出游戏。N 是文件名中的数字，按同一个 N、同一次保存成套备份。可直接复制下列两个目录到带日期的备份文件夹，保留子目录和文件名。
Close the game. N is the number in the filename. Keep every file from the same slot and save generation together. Back up both locations, including their subfolders.

- 在 %USERPROFILE%\AppData\LocalLow\Eggcode\Mad Games Tycoon 2\ 中，保留 savegameN.sav（主档 / main save）、laptopbiz_savegameN.json（笔记本 / laptops）、savegameN.industry.json（显卡、AI 和运营 / GPUs, AI and operations）。同时保留同槽的 .bak、.pre_recover.bak、股市和其他伴随文件。Keep all backups, stock data and other sidecars for that slot.
- 游戏根目录 / Game folder → BepInEx\config\ 中，按实际存在的文件保留 SiliconEraWorld_Saves\slot_N.tsv、SiliconEraOps_Saves\slot_N.tsv、HardwareSuite_Saves\slot_N.json，以及其他 `*_Saves\slot_N.*` 和 .bak。Keep all matching slot files and backups under these folders.

还原时先另存现有文件，再将同一批备份放回相同路径和槽号。请勿把不同公司的同号文件拼在一起。时间与结构匹配不能证明它们来自同一家公司。仅需严格校验时，在 BepInEx\config\mgt2.siliconerabalance.cfg 的 [SaveRecovery] 中设 EnableSidecarHashRecovery = false。恢复前原件后缀为 .pre_recover.bak。主附档和 .bak 对齐后也请保留这份原件。
Before restoring, make a separate copy of the current files. Restore the matching set to the original paths and slot number. Do not mix companies. A compatible date and structure alone cannot prove ownership. For strict matching only, set EnableSidecarHashRecovery = false under [SaveRecovery] in BepInEx\config\mgt2.siliconerabalance.cfg. Keep the original .pre_recover.bak even after saving again.

32 位游戏建议轮换两个以上槽位，保留足够空间写入新主档和备份，保存结束后再退出。列表检查不等于完整性检查。进入世界仍要载入全部模拟数据，特别大的存档仍受 32 位地址空间约束。
Rotate at least two slots, leave room for the new save and backups, and wait for saving to finish before quitting. Listing a file does not verify its entire contents. Loading the full simulation still uses the game's 32-bit address space.

### v2.0.1 · 退出游戏稳定性热修 / Exit crash hotfix

修复 32 位 Unity Mono 退出时的访问冲突。请覆盖 `BepInEx/core/MonoMod.Utils.dll`，仅更新插件目录不会生效。保留 v2.0.0 全部玩法和存档。
This release fixes an access violation during 32-bit Unity Mono shutdown. Update `BepInEx/core/MonoMod.Utils.dll` as well as the plugins folder. All v2.0.0 features and saves are retained.

### v2.0.0 · 深度重塑 / Company strategy and community

| 入口 / Entry | 经营选择 | What changes |
| --- | --- | --- |
| Ctrl+Shift+W | 福布斯企业与掌门人榜、封面专访、多楼层讨论 | Compare wealth, respond to interviews and join player discussions. |
| Ctrl+Shift+F | 拆股或合股前核对持股、股价、挂单与冷却 | Preview splits and reverse splits before changing your listed capital. |
| 玩家社区 / Community | 发现彩蛋、承诺重发经典作品，兑现或失约 | Follow Easter egg discoveries and decide whether to promise a new release within 144 weeks. |
| 系列开发 / Series | 沉寂 8 年以上的系列既有回归红利，也有翻车风险 | Win back longtime fans or face a backlash after a long hiatus. |
| AI → 企业合同与伦理 / Contracts & Ethics | 调配闲置算力，选择创作路线，参加季度评比 | Deliver enterprise contracts, choose an ethics policy and compete in benchmarks. |
| Ctrl+Shift+S | 接受集团注资和考核，积累资金后赎身 | Trade independence for investment and distribution, then buy back your studio. |

新增经营操作仅限单机。升级前请备份游戏存档及伴随文件。详见 [更新说明](CHANGELOG.md)。
New management actions are single-player only. Back up saves and sidecars before upgrading. See the [release notes](CHANGELOG.md).

Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79
特别感谢 / Special thanks to NexusMods: shiqian114

- **v1.9.1 · 七项体验修复 / Seven gameplay fixes**
  - 显卡改名与定价即时生效，硬件大团队研发提速，股市投研支持分层周报与五家自选，原版全资收购显示独立控股标识。数字商店容量随年代扩展，错峰移植支持同阵营多平台，评测会对照前作。感谢 NexusMods: shiqian114。
  - GPU submissions, hardware staffing, tiered research and watchlists, full ownership labels, scalable digital stores, staggered ports and series-aware reviews. [更新说明 / Changelog](CHANGELOG.md)

- **v1.9.0 · 影视改编工坊、IP 营收估值、众筹 2.0 与 4A 内存优化 / Film Adaptation Workshop, IP Valuation, Crowdfunding 2.0, 4A Balance and Memory Improvements**
  - 4A 工作量与 Bug 密度平滑、无上限系列营收 IP 估值、64 位 IP 购买及五档 IP 分级众筹。
  - Smoother 4A development, revenue-backed IP pricing, 64-bit IP purchases and five IP-tiered crowdfunding levels.
  - 按 **Ctrl+Shift+W** 进入专利与 IP 页面，选择声望至少 80 的自有 IP，筹拍动画剧集、流媒体真人剧或院线电影；伴随存档原子写入与界面节点复用显著降低内存波动。
  - Use **Ctrl+Shift+W** to adapt a game IP with 80+ reputation into an animated series, streaming show or theatrical film; atomic sidecar saves and UI element reuse reduce memory churn.
  - 保留完整的 BepInEx/config 备份。Keep a backup of your saves and BepInEx/config before upgrading.
  - [更新说明 / Release notes](CHANGELOG.md) · NexusMods: shiqian114

- **v1.8.2 · 原版画风与 UI 素材统一 / Native UI Art and Controls**
  - 经营、研发与硬件界面共用原版控件和图标。安装时请同时保留 MGT2_VanillaSkin.dll 和 MGT2_UIKit 素材目录。
  - Management, research and hardware windows share the game’s native controls and icons. Install MGT2_VanillaSkin.dll together with the MGT2_UIKit asset folder.
  - [更新说明 / Release notes](CHANGELOG.md) · NexusMods: wk4funny

- **v1.8.1 · Hardware production, QA room performance, IP licensing and market hotfix / 硬件生产、质量保证部性能、IP 授权与股市热修**
  - Enable automatic restocking on individual GPU cards. Laptop cards show stock, assembly status and a shortcut to production. For the Hardware Lab, research Console Development under Miscellaneous, then build the room and assign an idle Technician.
  - Browse all eligible IPs in **Ctrl+Shift+W** and drag the title bar to move the window. This update reduces repeated QA room work and clears stale valuations when changing campaigns.
  - 在显卡卡片上逐款开启自动补货，笔记本卡片可查看缺料情况并跳转生产。自动补货会消耗资金与产能，默认关闭，联机只读。
  - **Ctrl+Shift+W** 的专利与 IP 页面支持翻页和拖动。多间质量保证部同时工作时减少重复刷新，新开局和读档会清理旧市值缓存。
  - [Full notes / 完整变更](CHANGELOG.md) · NexusMods: shiqian114 · NexusMods: TBlaster

- **v1.8.0 · Crossover DLCs, digital storefronts and creators / 双向联动 DLC、数字商城与主播生态**
  - Open **Ctrl+Shift+W → Patents, Engines & Awards** to pair a host with another studio or subsidiary title. Release a new expansion for the host to activate the crossover. An unreleased guest gets a launch boost. Poor expansions face a backlash.
  - **Ctrl+Shift+D** opens the storefront (2003 or earlier with online research) and creator tools (2008). Set your commission, run promotions and build a hardware audience. Sponsor streamers or reveal three projects at a Studio Direct.
  - 按 **Ctrl+Shift+W** 进入「专利、引擎与评奖」，为两款作品拟定联动。亲手发售新资料片后，老游戏可以回暖，在研新作可以预热。低分联动会引发反噬。
  - **Ctrl+Shift+D** 打开商城与直播。2003 年或提前掌握联网技术后可自建商城，2008 年可签约主播、举办直面会并投资创作者分成。「我的游戏」与营销菜单也有快捷入口。
  - Single-player settlement only. Back up the base save and both companion folders before upgrading. / 新玩法在联机中只读。升级前请备份原版存档和两套伴随存档。 [Release notes / 更新说明](CHANGELOG.md)
  - Thanks / 致谢 · NexusMods: shiqian114 · NexusMods: ywys0722

- **v1.7.1 · Bleeding-edge technology, co-development and investor voices / 超前科技、子公司联合开发与股吧众生相**
  - Three early engine or gameplay features reduce solo development speed to 90%. Paid teams can bring it to 153% at the support cap. Each team offsets 2 percentage points of extra bugs. Integration drag ends as the features reach their original year. Toggle `EnableBleedingEdgeTechDrag` in **F1**.
  - 自研项目采用三项超前技术时，单独开发的速度为平时的 90%。子公司支援达到上限时可提高到 153%，每家实际参与的团队还能抵消 2 个百分点的额外 Bug。技术到了原定年份就不再产生阻力。按 **F1** 可关闭 `EnableBleedingEdgeTechDrag`。
  - **Ctrl+Shift+O** shows project details. **Ctrl+Shift+S** assigns subsidiaries for up to 70% additional speed. Support costs money and ties up the studio. Listed companies can still invite strategic investors on the third tab, with a 45% combined stake limit.
  - **Ctrl+Shift+O** 查看在研项目，**Ctrl+Shift+S** 抽调子公司，最高提速 70%。支援按周收费，参与的团队暂停独立立项。公司上市后可在第三页邀请战略股东，合计持股上限 45%。
  - **Ctrl+Shift+W** opens the community and investor forum. Fifteen offline traders react to rallies, choppy prices, sell-offs, deep dips and rebounds. Optional AI posts use price streaks, four-week returns and drawdown. They never place trades.
  - **Ctrl+Shift+W** 打开社区和股吧。15 个离线股民会追涨、抱怨横盘、被套吐槽、赌反弹或庆祝解套。可选的 AI 舆论会参考涨跌连击、近四周涨跌幅和高点回撤，股吧不会替玩家下单。
  - Single-player simulation, read-only in multiplayer. Back up saves, companion files and settings before upgrading. / 单机结算，联机只读。升级前请备份存档、伴随存档和个人配置。
  - Thanks / 特别感谢 **NexusMods: shiqian114** · [Release notes and compatibility / 更新与兼容说明](CHANGELOG.md)

- **v1.6.0 · Hardware Suite, trading fixes and the Financial Research Desk / 核心配件研发、交易修复与股市投研**
  - **F11** opens component R&D in single-player. Build your own laptop parts and use compatible components in consoles and handhelds. Laptop cooling and tech progression have been corrected. The optional review lock now applies only to your games.
  - 单机按 **F11** 研发 CPU、内存、存储、屏幕和电池。笔记本可选自研部件，适用部件也能用于主机和掌机设计。修复笔记本散热与技术等级。开启锁定满分后，AI 游戏仍按正常规则评分。
  - **F8** now reports order status, respects limit prices after slippage and accounts for fees when sizing a market buy. **Ctrl+Shift+F** opens a paid three-tier desk that follows 5, 8 or 10 companies. Calls are scored against the following trading week. The desk is read-only in multiplayer.
  - **F8** 显示挂单、成交与拒单原因。限价单考虑滑点，按资金比例买入会预留手续费。**Ctrl+Shift+F** 打开股市投研。团队每周收费，三级团队可借助自有算力降低 20% 维护费。命中率按下一交易周实绩计算，联机只读。
  - [Release notes and compatibility / 更新与兼容说明](CHANGELOG.md)

- **v1.5.2 · IP licensing and the Ctrl+H Control Center / IP 授权与控制中心**
  - Original titles with at least 80 IP reputation can once again enter crossovers, adaptations and co-branding deals. Existing saves are supported. The draggable Ctrl+H window fits English labels and places its five Silicon Era shortcuts in two rows.
  - 已发售、声望达到 80 点的自有原创 IP 恢复跨厂联动、影视动画改编和硬件周边联名，旧档无需重开。Ctrl+H 窗口会随分辨率调整，五个快捷按钮分两行显示。
  - Thanks / 特别感谢 **shiqian114** (IP diagnosis / IP 问题定位) and **mengmeng20002** (layout report / 界面反馈)。

- **v1.5.1 · Creative direction and AI reviews / 创意总监与 AI 深度评测**
  - In **F1 → Silicon Era Living World**, set **Gameplay → ShowExactStoryNumbers** to see story modifiers. The default preview gives creative direction. Story outcomes factor in the team's average design skill (65%) and best designer (35%). Reviews now reserve separate space for gameplay and narrative. **OptionalLLM → MaxTokens** defaults to 2,000.
  - 剧情工坊默认显示创意总监手记。在 **F1 → Silicon Era Living World → Gameplay** 开启 **ShowExactStoryNumbers** 可查看精确效果。设计能力取在岗游戏设计师平均值的 65% 和最高值的 35%。AI 评测将玩法与叙事分段，**OptionalLLM → MaxTokens** 默认 2,000。感谢 shiqian114 的建议。

- **v1.5.0 · Research and native menus / 原版菜单与超前研发**
  - Open the new tools from Research, game design, release confirmation, reviews and My Games. Research one future technology at a time in single-player. Technologies must be scheduled for the next one to three years. Multiplayer is read-only. Thanks to eddie2465 for both ideas.
  - 从研究、游戏设计、发售确认、评分和「我的游戏」直接进入相应功能。单机每次可提前攻关一项未来一至三年计划开放的技术。联机只读。感谢 eddie2465 提供这两项建议。
  - **F1** → **Silicon Era Living World** → **UI** lets you set `ShowFloatingDockPill` and `UiScale` (0.90–1.40, default 1.10). The quick menu includes **MGT2 Mods Hub** and four scale presets.
  - 按 **F1** 可在世界插件的 **UI** 设置中隐藏或恢复悬浮按钮，调整界面缩放。快捷菜单提供总控台入口和四档缩放。

- **v1.4.1 Update / 维护更新** — Faster weekly processing, a draggable Silicon Era menu button, and broader translation coverage. Drag the button to a safe spot or use **Reset Position**. Auto language follows the game.
  - **周结性能、按钮与翻译修复** — 「硅谷纪元」按钮可拖动并记住位置，快捷菜单内可复位。自动语言跟随游戏，新增文案缺少当前语言译文时可回退到英文。

- **Production & Optimization Workbench (`Ctrl + Shift + O`)** — Research reusable in-house engine techniques, tune and compress releases for their target platforms, and plan staggered launches through the vanilla porting workflow. The workbench is read-only in multiplayer.
  - **制作优化工作台** — 研发自研引擎工艺，按平台调校及压缩作品，通过原版移植流程错峰发售。联机时工作台只读。
  - Special thanks to **Nexus Mods: shiqian114** for the prototype and design suggestions. / 特别感谢原型与玩法建议。

- **💻 In-House Laptops as Native PC Platforms (1985+)** — Hardware Lab engineer-driven R&D, **6 branded laptop shells** (ROG, Apple, Lenovo, ASUS, Huawei, Mechrevo), full vanilla PC platform market share, revenue/cost/RMA/upgrade tracking, and GPU synergy.
  - **自研笔记本（原生 PC 平台）**：硬件工程部立项、6 款专属品牌外壳、全面接入原版 PC 平台装机量与营业额系统。
- **🎮 Discrete Gaming GPUs (1996+) & AI Compute Cards (2008+)** — **6 isometric GPU designs**, batch production (`1,000 / 5,000 / Max`), Driver Optimization, **Super Refresh**, Brand Reputation, RMA control, and PC game ecosystem bonuses.
  - **独立游戏显卡与算力卡**：6 款等轴显卡外观、批量排产、驱动优化、Super 改款与 PC 游戏生态加成。
- **🤖 AI Data Centers & Tech Ecosystem** — Transfer Compute GPUs to your AI farm, train LLMs, monetize via **API / Subscriptions / Enterprise Contracts**, enable **AI-Assisted Dev**, dynamic Industry Cycles & acquired tech subsidiary synergies.
  - **AI 算力机房与科技商业**：调拨算力卡训练大模型，支持 API/订阅/企业合约变现与 AI 辅助研发。
- **📈 Publishing, Live Seasons, Day-1 Subscriptions, Esports & Real Stock Market (`F8`)** — 4-week launch reviews & Crisis PR, Online Seasons, Studio Auto-Collab, Day-1 Subscription Pre-Booking, Official Esports Sponsorship, Merch & Aftermarket, Stock Terminal with slippage & 1976/2020 historical calibration + full multiplayer sync.
  - **发行、赛季、订阅、电竞与真实股市**：发售复盘与危机公关、在线赛季、工作室自动协作、Day-1 首发预约订阅、官方电竞赞助、周边/二手市场及 `F8` 真实股市与联机同步。
- **🎨 100% Native Unity UGUI & 11-Language Global Localization** — All core windows rebuilt in vanilla-styled Unity UGUI; **11 languages** switchable live in-game (`Ctrl + Shift + L` or Options menu button), covering **4,089 companies** and **10,838+ game titles**.
  - **100% 原生 UGUI 与 11 国语言实时切换**：六大核心窗口与右侧销量栏全原生化，内置 11 国语言（含 4,089 家公司与 10,838+ 部游戏标题全覆盖）。

---

## ⌨️ Hotkeys / 快捷键一览

| Hotkey | Function | 功能 |
| --- | --- | --- |
| `Ctrl + Shift + O` | Production & Optimization Workbench | 制作优化工作台 |
| `F11` | Hardware Suite (single-player) | 核心配件全家桶（单机） |
| `Ctrl + Shift + F` | Financial Research Desk | 股市投研部门 |
| `F8` | Real Stock Market Terminal | 真实股市系统 |
| `F9` | Laptop R&D & Business | 自研笔记本研发与经营 |
| `Ctrl + Shift + Ins` | Discrete GPU & Compute Card R&D | 独立游戏显卡 / 算力卡研发制造 |
| `Shift + Y` | Subscription Day-1 Pre-Booking | 订阅 Day-1 首发入库与预约 |
| `Y` / `T` | Subscription Catalog / Toggle Latest Game | 订阅目录 / 快速入库或移出 |
| `Ctrl + Shift + F7` | Official Esports Sponsorship | 官方电竞赛事赞助 |
| `G` | Business Trend Charts | 经营趋势图表 |
| `F1` | Mod Configuration Manager | 模组配置管理器 |
| `Ctrl + Shift + W` | Living World Hub (Community & Investor Forum / AI Press Reviews / Patents, Engines & Award Lobbying / Rival Sales Blitzes / Dynamic Events / Story Workshop) | 行业生态中心（社区与股吧 / AI 深度评测 / 专利引擎评奖 / 宿敌销量狙击 / 动态事件 / 剧情工坊） |
| `Ctrl + Shift + G` | Custom Game Story Workshop & Studio Chronicle (100 Tags · Tech-Ahead `★` Unlocks) | 游戏剧情设定工坊与作品编年史（100 标签 · 研发 `★` 提前解锁） |
| `Ctrl + Shift + S` | Corporate Operations (Subsidiaries, Co-Development, Crowdfunding, Strategic Investors) | 企业运营中心（子公司 / 联合开发 / 众筹 / 战略股东） |
| `Ctrl + Shift + C` | Custom Crowdfunding & Public Backlash Hub | 自定义众筹与舆论反噬管理 |
| `Ctrl + Shift + L` | 11-Language Switcher | 11 国语言选择器 |
| `Esc` | Close Active Mod Window | 关闭当前模组窗口 |

---

## 📦 Installation / 安装方法

1. Exit the game and back up your saves and `BepInEx/config`. / 退出游戏并备份存档及 `BepInEx/config`。
2. Download the ZIP from **[Releases](https://github.com/Enzo-122/Mad-Games-Tycoon-2-Silicon-Era/releases/latest)** and extract all top-level files into `Steam\steamapps\common\Mad Games Tycoon 2\` (overwrite when prompted so `Mad Games Tycoon 2.exe` and `BepInEx` are in the same folder). / 下载 Releases 中的完整包解压覆盖至游戏根目录。
3. Launch via Steam. For multiplayer, all players must install the exact same package. / 从 Steam 启动；多人联机须确保房主与客机安装一致的版本。

---

## 📂 Repository Structure / 仓库结构

- `docs/` — Full installation & feature guides in all **11 languages**
- `lang/` — Editable `.tsv` localization packs (10 UI translation tables + `games.tsv` + `games_all.tsv` covering 10,838+ game titles)
- `src/MGT2_HardwareSuite/` — Component design, production, console and laptop integration, save handling and the F11 window
- `src/MGT2_HardwareNativeUI/` — C# source for the 100% native Unity UGUI hardware/AI/ops/subscription/esports plugin
- `src/MGT2_Localization/` — C# source for the 11-language runtime localization engine & native language picker
- `src/MGT2_PerfFix/` — C# source for the v1.0.1 runtime performance fix (eliminates per-frame `FindObjectOfType` scans)
- `src/MGT2_SiliconEraBalance/` — C# source for run-time stock trading repairs, laptop cooling, tech progression, player-only review locks, the console/handheld review fix, realistic historical company valuations, currency formatting safeguard & AI/GPU management rebalance
- `src/MGT2_SiliconEraOps/` — C# source for Active Subsidiary Operations & Custom Crowdfunding Goals / Public Backlash (100% native UGUI)
- `src/MGT2_SiliconEraWorld/` — C# source for the Financial Research Desk, Production & Optimization Workbench, Living World & Era-Locked AI Press Engine: Living World Context Bridge (`WorldContextBridge`), 1952–2025 Era Knowledge Base (`EraKnowledgeBase`), 3-Outlet + 5-Player World-Aware Offline & Async LLM Reviews (`AiReviewEngine`), Floating HUD Alerts, Top-Bar Quick Launcher & ESC Guard, Real 8-Week Rival Sales Blitzes & Counter-Crush, Proprietary Engine Tradeoffs, Award Lobbying Backlash, Game Patents, IP Crossovers & Dynamic Events (100% native UGUI)

---

## ☕ Support / 赞助支持

- **International / 海外玩家**：If you enjoy this modpack and would like to support future updates, you can buy us a coffee on **[Ko-fi](https://ko-fi.com/enzo122)** (PayPal / Credit Card)!
- **中文玩家 / China**：如果你喜欢本整合包并希望支持后续持续更新与维护，欢迎前往 **[爱发电 (Afdian)](https://afdian.com/a/zjjans0122)** 或 **[Ko-fi](https://ko-fi.com/enzo122)** 支持作者，感谢每一份鼓励！

---

## 🙏 Credits / 致谢

- Provided by / 整合与制作：**NexusMods: zjjans · GitHub: Enzo-122, hhx79**（由「NexusMods」zjjans、「GitHub」Enzo-122、hhx79 提供）
- Based on & integrated with **[yellowottomany](https://bbs.3dmgame.com/thread-6307858-1-1.html)** and **MiyoMod**.
- **NexusMods: wutuwenli** — Hardware Suite, laptop and Game of the Year fixes / 核心配件、笔记本与年度最佳游戏评分修复。
- **NexusMods: shiqian114** — Trading report, research desk concept and earlier AI, story and workbench contributions / 交易反馈、投研构想与此前的 AI、剧情及工作台设计。
- AI World-Context Bridge & Era-Accurate Press Review Engine inspired by & integrated from prototype by **NexusMods: shiqian114**.
