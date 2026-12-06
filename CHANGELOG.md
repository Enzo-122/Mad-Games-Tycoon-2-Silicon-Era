# Changelog / 更新说明 — Mad Games Tycoon 2 · Silicon Era (《疯狂游戏大亨 2 · 硅谷纪元》)

> **Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79** (由 NexusMods: zjjans、GitHub: Enzo-122、hhx79 提供)
> Built upon [yellowottomany](https://bbs.3dmgame.com/thread-6307858-1-1.html) and **MiyoMod**
>
> - **GitHub**: https://github.com/Enzo-122/Mad-Games-Tycoon-2-Silicon-Era
> - **Nexus Mods**: https://www.nexusmods.com/madgamestycoon2/mods/48
> - **Support / 赞助**: [Ko-fi](https://ko-fi.com/enzo122) · [爱发电 Afdian](https://afdian.com/a/zjjans0122)

---

## v1.0.2 (2026-12-06) — Console Fix, Realistic Valuations & Management Depth Rebalance
## v1.0.2 (2026-12-06) — 主机/掌机发售修复、真实企业估值与 AI/硬件经营深度强化

### English

#### Critical Bug Fix — Console & Handheld Forced Double-Release & 0 Score
- **Fixed Hardware Department Console & Handheld Release Bug**: 36 mod-added parts in `Mad Games Tycoon 2_Data/Extern/Text/DATA/Hardware.txt` (10 cooling parts, 16 controllers, and 10 handheld displays) were missing `[ONLY_STATIONARY]` / `[ONLY_HANDHELD]` exclusivity tags. During release, `Menu_KonsolenReview.GetGesamtbewertung()` indexed `-1` on unused slots and threw `IndexOutOfRangeException`, leaving the platform score at **0** and preventing `taskKonsole` from being destroyed (forcing repeated releases).
- **Runtime Defense-in-Depth + Normalized Scoring (`BepInEx/plugins/MGT2_SiliconEraBalance.dll`)**:
  - Automatically enforces hardware slot exclusivity at runtime (works on both new and existing saves).
  - Full bounds-checked review calculation so console/handheld publishing never throws or produces a 0-score bug.
  - Normalizes per-slot outdated-part penalties for the expanded 387-component Silicon Era hardware catalog.

#### Realistic Historical Tech Giant & Publisher Valuations
- **Company Values & Acquisition Pricing Aligned with Live Historical Market Caps**: Removed vanilla's `$1.35B` / `$450M` / `$30M` company valuation caps and the `$200M` historical acquisition cap across Publisher/Developer lists, sorting, and M&A buyouts:
  - **2020 Examples**: **Apple** `~$1.29T`, **Microsoft** `~$1.20T` (was `$1.35B`), **Google / Amazon** `~$920B` (was `$450M`), **Tencent** `~$460B`, **Nvidia** `~$144B`, **Sony** `~$83.3B`, **Nintendo** `~$48.1B`, **EA** `~$31.3B`, **Activision** `~$5.5B`, **Capcom** `~$2.97B` (was `$29.5M–$50M`).
- **Sustainable Subsidiary Upkeep**: Monthly subsidiary upkeep remains balanced so acquiring major studios stays playable.

#### Deeper AI, GPU & Studio Management Impact
- **AI Dev Assist Scaled by AI Model Tier & Owned Compute**:
  - **AI Core Dev**: `+12%` → **`+28%` to `+75%`** dev speed, PLUS **`+4%` to `+12%` Gameplay & Technical quality** and **`25%–55%` fewer dev bugs**.
  - **AI Art & Audio**: `+10%` → **`+25%` to `+65%`** polish speed, PLUS **`+4%` to `+12%` Graphics & Sound quality**.
  - **AI Automated QA & Localization**: **`+30%` to `+78%`** bugfixing speed and **`+35%` to `+80%`** update/localization speed.
  - **AI-Assisted Hardware R&D**: Trained AI models & compute speed up console/handheld prototyping by **`+18%` to `+50%`**.
- **GPU Ecosystem & Studio Synergies**:
  - Upgraded in-house GPU PC game sales demand boost from a `+5%` cap to a smooth curve scaling up to **`+35%`–`+40%`**.
  - Added **`+3%` to `+8%` Graphics & Tech quality edge** for your PC games when shipping driver-optimized GPUs, plus **`+10%` to `+25%` studio hype synergy** from your GPU & AI ecosystem.
  - Tuned `BepInEx/config/mgt2.acquisitionbuffs.cfg` default `Scale` to `1.35`.
- **Configurable**: All features can be toggled or tuned via `F1` (`ConfigurationManager`) or `BepInEx/config/mgt2.siliconerabalance.cfg`.
- **Preserves v1.0.1 4K Performance Fix & `[StockSyncFix] READY` Multiplayer Integrity**.

### 中文

#### 严重 Bug 修复 —— 主机与掌机重复发售及评分归零
- **修复硬件工程部主机 / 掌机发售异常**：`Mad Games Tycoon 2_Data/Extern/Text/DATA/Hardware.txt` 中 36 个模组新增部件（10 款散热器、16 款手柄、10 款掌机屏幕）缺少 `[ONLY_STATIONARY]` / `[ONLY_HANDHELD]` 独占标记，导致发售评分计算访问 `-1` 槽位抛出 `IndexOutOfRangeException`，造成**平台评分为 0 且任务无法关闭、被迫反复发售**。
- **运行时双重保护 + 387 部件评分归一化（`BepInEx/plugins/MGT2_SiliconEraBalance.dll`）**：
  - 运行时自动补全硬件独占标记（同时兼容新旧存档）。
  - 全面边界校验杜绝评分异常与重复发售。
  - 针对硅谷纪元 387 个历史硬件部件归一化单槽位扣分上限，确保主机与掌机评分准确合理。

#### 真实历史科技巨头与游戏厂商市值对齐
- **公司估值与收购价格全面对齐实时历史市值**：移除原版 `$1.35B` / `$450M` / `$30M` 估值上限及历史收购 `$200M` 封顶，在开发商/发行商列表、排序及收购界面同步真实历史体量：
  - **2020 年示例**：**苹果**约 `$1.29T`、**微软**约 `$1.20T`（原仅 `$1.35B`）、**谷歌 / 亚马逊**约 `$920B`（原仅 `$450M`）、**腾讯**约 `$460B`、**英伟达**约 `$144B`、**索尼**约 `$83.3B`、**任天堂**约 `$48.1B`、**EA** 约 `$31.3B`、**动视**约 `$5.5B`、**卡普空**约 `$2.97B`（原仅 `$29.5M–$50M`）。
- **保持合理子公司维护费**：确保收购大型厂商后月度维护费可控、可玩性良好。

#### AI、显卡与工作室经营深度强化
- **AI 辅助研发按自研大模型等级 + 自有算力动态成长**：
  - **AI 核心开发**：速度加成由固定 `+12%` 提升至 **`+28%` ~ `+75%`**，附带 **`+4%` ~ `+12%` 玩法/技术分加成**与 **`25% ~ 55%` Bug 减少**。
  - **AI 美术/音效**：打磨速度由 `+10%` 提升至 **`+25%` ~ `+65%`**，附带 **`+4%` ~ `+12%` 画面/音效分加成**。
  - **AI 自动测试与本地化**：除虫速度提升至 **`+30%` ~ `+78%`**，更新/多语言速度提升至 **`+35%` ~ `+80%`**。
  - **AI 辅助硬件研发**：拥有自研大模型与算力集群时，主机/掌机研发提速 **`+18%` ~ `+50%`**。
- **自研显卡生态与工作室并购协同强化**：
  - 自研显卡 PC 游戏销量需求加成由原最高 `+5%` 提升至平滑曲线最高 **`+35%` ~ `+40%`**。
  - 驱动优化显卡为自家 PC 游戏带来 **`+3%` ~ `+8%` 画面与技术品质加成**；显卡 + AI 生态同时提供 **`+10%` ~ `+25%` 热度增长加成**。
  - `BepInEx/config/mgt2.acquisitionbuffs.cfg` 默认 `Scale` 调整为 `1.35`。
- **支持 `F1` 自定义配置**：所有选项均可在 `F1` 配置管理器或 `BepInEx/config/mgt2.siliconerabalance.cfg` 自由微调。
- **完整保留 v1.0.1 帧率性能优化与 `[StockSyncFix] READY` 联机股市校验**。

---

## v1.0.1 (2026-12-05) — 30 FPS Bottleneck Fix (150x Lower Mod CPU Overhead)
## v1.0.1 (2026-12-05) — 修复 30 帧卡顿瓶颈（模组每帧 CPU 开销降低 150 倍）

- **English**: Added `MGT2_PerfFix.dll` and upgraded `MGT2_Localization.dll` to event-driven menu hooks, eliminating per-frame `FindObjectOfType` full-scene scans (~27 ms/frame → ~0.18 ms/frame; 4K live benchmark improved from **29.4 FPS → 73.3 FPS**) while keeping `MiyoStockMarket.dll` binary untouched for `MGT2_StockSyncFix`.
- **中文**：新增 `MGT2_PerfFix.dll` 并将 `MGT2_Localization.dll` 升级为事件驱动注入，彻底消除每帧 `FindObjectOfType` 全场景扫描（模组单帧 CPU 耗时从 ~27 ms 降至 ~0.18 ms，4K 实测帧率由 **29.4 FPS 提升至 73.3 FPS**），且不改动 `MiyoStockMarket.dll` 文件，完整保留联机同步校验。

---

## v1.0.0 (2026-11-30) — Initial Release / 首个正式版本

- **English**: Full Silicon Era modpack with 100% Native Unity UGUI hardware/AI/operations/subscription/esports interfaces, In-House Laptops (6 shells), Discrete GPUs & Compute Cards (6 designs), AI Data Centers & LLMs, Real Stock Market (`F8`) with 1976/2020 historical calibration & multiplayer sync, and built-in 11-language localization (`Ctrl + Shift + L`) covering 4,089 companies and 10,838+ game titles.
- **中文**：《疯狂游戏大亨 2 · 硅谷纪元》首个完整整合包，包含 100% 原生 Unity UGUI 六大核心窗口、自研笔记本（6 款外观）、独立游戏显卡与算力卡（6 款外观）、AI 算力机房与大模型商业化、真实历史股市（`F8`）与联机同步，以及内置 11 国语言实时切换（`Ctrl + Shift + L`，覆盖 4,089 家公司与 10,838+ 部游戏标题）。
