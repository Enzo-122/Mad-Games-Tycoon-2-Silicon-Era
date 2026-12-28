# Changelog / 更新说明 — Mad Games Tycoon 2 · Silicon Era (《疯狂游戏大亨 2 · 硅谷纪元》)

> **Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79** (由 NexusMods: zjjans、GitHub: Enzo-122、hhx79 提供)
> Built upon [yellowottomany](https://bbs.3dmgame.com/thread-6307858-1-1.html) and **MiyoMod**
>
> - **GitHub**: https://github.com/Enzo-122/Mad-Games-Tycoon-2-Silicon-Era
> - **Nexus Mods**: https://www.nexusmods.com/madgamestycoon2/mods/48
> - **Support / 赞助**: [Ko-fi](https://ko-fi.com/enzo122) · [爱发电 Afdian](https://afdian.com/a/zjjans0122)

---


## v2.3.2 · 后期性能优化与厂商库精简 / Late-game performance and studio roster

### 中文

- 公司估值按周汇总 IP 价值。股市按公司汇总软件和硬件数据，保留原有定价、股价和抢先体验结算规则。
- 多家子公司共用一次作品筛选。NPC 集中立项时，新作品即时可查，减少反复扫描整个场景。销量卡片只写入变化的内容，周榜按批次刷新。
- 厂商记录由 4,089 条精简到 916 条。原有 911 条核心记录不变，另保留 Kakao Games、Pearl Abyss、Amazon Game Studios、Yostar 香港和盛趣游戏并修正入场年月。合并 20 个重复 ID 对应的 32 条作品，保留原厂商 ID 和图标编号。作品库保留 9,360 条，历史评分同步调整。
- 不删除旧档对象。默认暂停无玩家关联的闲置填充工作室入场和新立项。子公司、持股、平台、在执行合同等关系受保护。可在 F1 → Performance 中关闭 `SleepLegacyFillerStudios`。联机各端须使用同一版本和相同设置。

### English

- Weekly valuations aggregate IP value once. The stock market groups software and hardware figures by company. Pricing, share movements and Early Access settlement keep their existing rules.
- Subsidiaries share one pass over eligible games. Newly created NPC games remain visible during the batch. Sales cards update only changed fields, and the weekly chart refreshes once per batch.
- The roster now contains 916 records, down from 4,089. All 911 core records remain intact. Kakao Games, Pearl Abyss, Amazon Game Studios, Yostar Hong Kong and Shengqu Games keep their original IDs with corrected entry dates. We reassigned 32 titles from 20 duplicate IDs, preserved the existing logo IDs and aligned historical scores with the 9,360 remaining titles.
- Existing saves retain all objects. Eligible idle studios from the 2026 batch pause entry and new projects by default. Subsidiaries, holdings, platform owners and active contracts are protected. Toggle `SleepLegacyFillerStudios` under F1 → Performance. Hosts and clients should use the same version and setting.

感谢 NexusMods: shiqian114 提供反馈。 / Thanks to NexusMods: shiqian114 for the feedback.

---

## v2.3.1 · 硅谷硬核、创业经济与 AI 竞赛 / Silicon Hardcore, studio economics and the AI race

### 中文

- 新游戏和沙盒的难度列表增加第 7 档「硅谷硬核」。它保留原版传奇的基础难度，额外增加 28% 的开发期 Bug，不直接扣减玩法、画面、音效或技术点。旧档可从「硅谷纪元」快捷菜单切换标准均衡、硅谷硬核、硅谷爽游三种经济规则；切入硬核时自动启用原版传奇并记忆原存档难度（切回标准/爽游即自动恢复），不会重算历史收入。
- 工作室早期可以租试玩摊位、向杂志送测、处理压盘良率和洽谈地区铺货。12 种事件先核对年份、作品和经营条件。1976 年新团队不会收到经典复刻或头部主播邀约。事件金额随年代和难度变化。
- 申请专利需要科研部，硬核还要求发售过自研游戏。四个时代各有一套专利题材。标准、硬核、爽游可同时生效 10、6、12 项专利。IP 联动有声望门槛，结束后该 IP 分别冷却 24、40、12 周。
- 超前研发需要科研部，三档分别需要至少 1、3、0 名在岗科研员工。超前 1、2、3 年的基础报价约为常规基数的 3.5、8、16 倍。硬核最多超前两年。攻克后分别等待 12、24、4 周才能再次挑战。
- 按 Ctrl+Shift+W，在「专利与 IP 联动」和「影视工坊」分别开启专利维护、IP 续签、影视排片。三项默认关闭，最近六次处理结果只记在托管栏。自动申请专利和开拍前至少保留本次费用三倍的现金，拍摄沿用上次选择。
- 收购 Nvidia 或 AMD 后，可从「收购协同」或「AI 排行榜」选择开放、限额或断供，并可指定一家重点对手。两家同时控股时全面断供会损失 45% 的外部算力卡需求。持续限制供货会损害风评，对手从第 16 周起逐步转向替代芯片。
- 已上线模型最多可微调三次，升级至 v1.5、v2.0、v2.5。每次基础工期 3 至 5 周，微调与新模型共享训练室人手。闭源合同加价 6%，开源合同降价 8%，换取榜单加分和最高 10% 的算力卡需求提升。切换后冷却 8 周。2015 年起每年第 48 周颁发五项 AI 奖，荣誉墙保留最近 15 届。
- 硬核下宿敌更容易发起狙击，负面风评加重 35%，正面恢复减少 20%，训练室超频周费提高 30%。2025 年旗舰算力卡的标准、硬核、爽游基准周需求分别为 700、525、840 张，实际销量还取决于售价、备货和供货策略。

- 算力显卡的市场需求终于会随年代增长。2012 年前后的旗舰卡目标周销仍为 10 张，到 2025 年为 700 张，档内周容量为 840 张。价格、库存和竞争依然会影响实际销量。游戏显卡的需求规则保持不变。
- 显卡设计页会列出当年已解锁的全部厂商，游戏显卡与算力卡各用自己的显存选项。生产和机房调拨可选动态批量。处理器、内存、存储、屏幕和电池新增 2027 至 2034 年参考硬件，远期设计支持 2050 年以后。
- 在显卡窗口选择「打开完整 AI/运营终端」，进入「AI 模型与算力机房」。可指派一间空闲科研部或硬件工程部。员工技能决定提速幅度，房间另有任务时自动让出。全程有人参与的团队能在完工时调优品质，最高 0.98。
- 标准、算力集群、极限超频三档可切换。加速先用闲置算力，不足时付费租用，冲刺另计电费。现金不够会自动降档。窗口会显示预计周数、上周开销和暂停原因。
- 2015 年起可选多模态或代码、图像、对话、竞技风控四种专精。多模态新立项加收 25%，旧模型不补扣。专精训练效率提高 15%，匹配企业合同溢价 18%。在「AI 排行榜」查看五条赛道、季度名次变化和全球对手。冲进前三会影响合同和科技估值。
- 按 Ctrl+Shift+W 打开社区，展开「公司风评墙」。六项评价决定工作室外号，玩家会在重大事件后或每隔 12 至 16 周翻出旧账。系统记住最近 12 件事，墙上显示最近 8 件。风评影响抢先体验转化和首发口碑，失信处罚单独计时。
- 修复抢先体验（Early Access）在 `MiyoMods.dll`（`SummerSalePatch` 等）与其他修改 `gameScript.SellGame` 的插件共存时，因最终销量 IL 锚点校验过严而误报「原版结算接口未能加载」并关闭报名入口的问题：新增多形态指令/局部变量兼容、`gamePass_AbosLetzteWoche` 唯一字段第二锚点与 `SalesLink` 安全回退通道。
- 已有存档随进度继续，旧模型默认按多模态处理。联机期间新增经营操作只读。F1 可分别关闭 EnableComputeGpuEraScaling 与 EnableStudioReputation。联机玩家请保持版本和算力市场设置一致。

感谢 NexusMods: shiqian114 持续分享游戏体验。

### English

- New Game and Sandbox gain a seventh option, Silicon Hardcore. It uses the base game's highest difficulty and generates 28% more development bugs without cutting gameplay, graphics, sound or tech points. The Silicon Era shortcut menu lets existing saves switch between Standard, Hardcore and Tycoon economic rules: entering Hardcore applies Legendary base difficulty while remembering your original difficulty (restored automatically when switching back), without recalculating past income.
- Book a demo booth, send a build to a magazine, deal with a faulty production run or negotiate regional distribution. All 12 events check the year and the studio's circumstances before selection. A new team in 1976 will no longer get streamer or nostalgia windfalls. Money scales with the era and mode.
- Patents require a research department. Hardcore also requires a released in-house game. Patent topics change over four eras. Standard, Hardcore and Tycoon allow 10, 6 and 12 active patents. IP deals require reputation and have a 24, 40 or 12 week cooldown per IP.
- Researching ahead needs a research department with at least 1, 3 or 0 staff respectively. The base quote rises to about 3.5, 8 or 16 times the reference cost for one, two or three years ahead. Hardcore caps the lead at two years. Breakthroughs trigger a 12, 24 or 4 week cooldown.
- Press Ctrl+Shift+W to automate patent filing, IP deals or adaptation scheduling in the IP and film tabs. Each switch starts off. The six most recent results stay in the automation log. Automatic filing and film production require cash of at least three times the cost. New adaptations reuse your last production choices.
- Acquire Nvidia or AMD to ration supply or impose an embargo from the acquisition or AI rankings tab. Single out a rival at the cost of external sales and reputation. A full embargo with both suppliers cuts external compute card demand by 45%. Rivals start developing alternatives after 16 weeks.
- Fine-tune a live model up to three times, reaching v1.5, v2.0 and v2.5. Each round takes 3 to 5 base weeks and shares lab staff with new training runs. Closed models earn a 6% enterprise premium. Open weights trade 8% of enterprise revenue for ranking points and up to 10% more compute card demand. Switching takes an eight-week cooldown. Starting in 2015, five awards are presented in week 48. The rankings retain 15 years of winners.
- Hardcore rivals strike sooner. Reputation losses rise by 35%, recovery falls by 20% and weekly overclock charges rise by 30%. A 2025 flagship compute card has weekly base demand of 700, 525 or 840 units in Standard, Hardcore or Tycoon. Prices, stock and supply policies still matter.

- Compute card demand now grows with the market. A flagship targets 10 units a week through 2012 and 700 in 2025, when the segment can absorb 840. Price, stock and competition still matter. Gaming GPU demand is unchanged.
- GPU design shows all unlocked vendors and filters memory by market. Production and server transfers support batch sizes. Five component lines gain 2027–2034 references, and hardware designs extend beyond 2050.
- Open the full AI and operations terminal from the GPU window. Assign an idle research or hardware department to training. Staff skills affect speed. Existing projects take priority. A team present throughout training can fine-tune final quality up to 0.98.
- Choose standard training, cluster boost or extreme overclock. Boosts draw on spare capacity before renting more. Overclocking also costs extra power. The lab scales back when cash runs short and shows its estimated finish, last bill and any pause reason.
- From 2015, choose multimodal, code, image, dialogue or competitive security. New multimodal projects cost 25% more. Specialists train 15% more efficiently and earn an 18% premium on matching contracts. Compare quarterly moves across five leaderboards. Top-three finishes affect contracts and technology valuation.
- Open Community with Ctrl+Shift+W and expand Studio Reputation. Six traits shape your nicknames. Players revisit your decisions after major events or every 12–16 weeks. The wall shows eight of twelve remembered events. Reputation affects Early Access conversion and launch reception. The breach-of-trust penalty has a separate timer.
- Fixed an Early Access compatibility issue where coexisting `gameScript.SellGame` transpilers (such as `MiyoMods.dll`'s `SummerSalePatch`) or runtime IL variations could trigger "The game's sales or cancellation hook is unavailable" and lock out enrolment: hardened `SalesLink` / `EarlyAccessSales` with multi-form local/branch matching, a unique `gamePass_AbosLetzteWoche` secondary anchor, and a safe `SalesLink` fallback channel.
- Existing saves continue with legacy models treated as multimodal at no extra charge. New management actions are read-only in multiplayer. F1 exposes EnableComputeGpuEraScaling and EnableStudioReputation. Use matching versions and market settings in multiplayer.

Thanks to NexusMods: shiqian114 for continued player feedback.

## v2.2.0 · 商战狙击、逆向借鉴与抢先体验 / Rival campaigns, reverse engineering and Early Access

### 中文

- 主动狙击。按 Ctrl+Shift+W 打开「行业宿敌与狙击」，用在售或即将推出的自研作品挑战对手。精准档期压低对手销量 22%–30%，全网围剿压低 32%–42%。投放持续 8 周，同一厂商冷却 12 周。评分领先至少 4 分可吸引对方客流，落后至少 6 分会让对手销量反涨 15%–25%。两档都要先付营销费，还会损害双方关系。

- 拆解借鉴。在「开发新游戏」中按年份、评分和销量寻找 NPC 作品，沿用类型、主题、设计配比和兼容特性。未解锁的特性可跳过，也可付费研究，仅供本作使用。像素级抄袭的开发速度为 2 倍，媒体扣 4–7 分。微创新借鉴为 1.65 倍，扣 1–3 分。最终评分反超原作至少 8 分，可获得 6 周口碑带来的额外销量。

- 版权纠纷。发售后第 2–6 周可能收到原厂投诉。请在「动态事件中心」的倒计时内回应。可支付项目营收的 15%–30% 和解，聘请法务应诉，或公开致歉、改名并下架。逾期按败诉处理。

- 抢先体验。自 2005 年起，进度在 35%–85% 的付费自研项目可在行业生态中心的「抢先体验」页按六折、八折或原价开卖。团队继续开发，每周结算数字销售。持续更新有助于修复 Bug，正式版前四周会抵扣部分重复购买。正式版表现出色可享受 6 周口碑增益，停更或低分可能引发退款。

- 放弃更新。主动放弃、取消研发或连续 48 周没有进展会触发紧急退款，按抢先体验收入的 15%–25% 扣款，最多扣至现金为零。工作室损失粉丝和 35 点口碑，接下来 96 周新开抢先体验与众筹的转化率减半。

- 社区与股吧增加 17 个事件话题，离线也有针对事件的六楼讨论。启用 AI 后，媒体和社区可参考商战、借鉴与履约记录。

### English

- Rival campaigns. Open Rivals & Sales Blitzes with Ctrl+Shift+W. Back a current or upcoming in-house game with a focused campaign (−22% to −30% rival sales) or a full offensive (−32% to −42%). Each run lasts eight weeks with a 12-week cooldown per studio. Lead by four review points to draw customers away. Trail by six and rival sales rise 15%–25% instead. Either way, you pay up front and damage the relationship.

- Reverse engineering. In Develop a New Game, filter NPC hits by year, score and sales. Adopt genres, themes, design settings and compatible features. Skip locked features or pay for project-only research. A close copy develops at 2× speed and loses 4–7 review points. A reinterpretation runs at 1.65× and loses 1–3 points. Beat the original by eight points after deductions for a six-week sales boost.

- Copyright claims can arrive in weeks 2–6 after launch. Respond in Industry Events before the deadline. Settle for 15%–30% of project revenue, hire counsel or apologize, rename and withdraw the game. Ignoring the claim results in a loss.

- Early Access. From 2005, paid in-house games at 35%–85% completion can open sales at 60%, 80% or 100% of the list price in the Industry Hub. Development continues and digital revenue arrives weekly. Regular updates help fix bugs. The first four weeks of 1.0 sales account for returning buyers. A strong launch can boost sales for six weeks. Poor reviews or stalled updates can trigger refunds.

- Abandoning a game, cancelling development or making no progress for 48 consecutive weeks triggers refunds of 15%–25% of Early Access revenue, capped at available cash. Lose fans and 35 reputation points. Conversion for new Early Access and crowdfunding campaigns falls by half for 96 weeks.

- Seventeen new events bring six contextual offline replies per thread to the community and investor boards. Optional AI reviews and discussions can reference campaigns, copying disputes and broken promises.

新增操作仅在单机有限资金模式下可用。三个开关默认开启，可在 F1 的 Commerce 分组调整。EarlyAccessStartYear 最早可设为 1976。已有存档继续使用 VER 9 伴随文件。退出游戏并备份存档与配置后，将完整包解压到游戏根目录，保留同名个人配置。

The new actions require single-player with limited funds. All three switches default to on in F1 under Commerce. EarlyAccessStartYear can be set as early as 1976. Existing saves keep their version 9 sidecars. Exit the game, back up saves and settings, then extract the full pack into the game root. Keep your customized configuration files.

特别感谢 / Special thanks to NexusMods: shiqian114

Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79

## v2.1.0 · 授权外传、网游活跃榜与社区热评 / Licensed spin-offs, NPC activity and forum replies

中文

• 按 Ctrl+Shift+S 进入「子公司主动运营」，选择已发售的自有根 IP 和一家空闲子公司。确认报价后，母公司一次支付研发费，子公司开发继承系列、题材和类型的外传。母公司可以同时开发同系列作品。每个 IP 同一时间只能有一项未上市的子公司授权项目。
• 授权外传由子公司发行。销售分成按母公司 70%、子公司 30% 结算，零头跨次累计。普通子公司项目沿用原有规则。新项目和上市表现会进入社区讨论，已上市母公司的股价在首发阶段会小幅反映作品评分和实际分账。
• 按 Ctrl+Shift+W 打开「社区与媒体热评」，选择「NPC 网游活跃榜」。可按 MMO 或 F2P 筛选，查看每款在营作品的周活跃估算与份额。合计包含玩家在营网游，按作品统计，同一玩家可重复计入。榜单不会给 NPC 凭空增加销量或收入。
• 修正反垄断听证、专利诉讼、收购、联动、众筹、重启和改编等话题错用游戏购买评论的问题。热评区分事件进展与结果，AI 生成和续楼也会参考首帖。旧帖只替换能精确识别的默认回复，保留原点赞、后续回复和官方回应。

安装与兼容

需要 Steam 原版游戏。退出游戏，将本完整包解压到游戏根目录，允许覆盖同名文件。v2.0.5 玩家无需先装补丁或另开新档。建议更新前备份存档和 BepInEx/config 下的伴随数据。
授权立项用于单机有限资金模式。联机仅房主生成本地只读榜单，客机不独立模拟。无需安装 LiveOps，兼容接口见 docs/LiveOps-NPC.md。

感谢 shiqian114 提供授权立项建议、NPC 网游规模参考和社区热评反馈。

English

• Press Ctrl+Shift+S and open Subsidiary Operations. Pick a released original IP that you own, choose an available studio and confirm the development budget. The parent pays once. The subsidiary develops a spin-off with the original series, theme and genre. The parent can work on the same IP in parallel. Only one subsidiary license per IP may be pending release.
• The subsidiary publishes the spin-off. The parent receives 70% of sales proceeds and the studio keeps 30%, with fractional amounts carried forward. Ordinary subsidiary projects keep their existing rules. New licenses and releases generate discussion. Reviews and actual receipts can modestly affect a listed parent's shares during the launch period.
• Press Ctrl+Shift+W and select NPC online chart in the community tab. Filter by MMO or F2P to compare estimated weekly activity and market share. Totals include active player-run games and count activity per title. These estimates do not add sales or income.
• Fixed off-topic forum replies about antitrust hearings, patent cases, takeovers, licensing, crowdfunding, revivals and adaptations. Replies distinguish announcements from outcomes. AI threads and follow-ups use the opening post as context. Only recognizable default replies in older threads are replaced. Likes, later comments and official responses are preserved.

Installation and compatibility

Requires the Steam base game. Exit the game, extract this full mod pack into the game folder and overwrite matching files. Existing v2.0.5 saves are supported. Back up saves and companion data under BepInEx/config before updating.
New licenses require a single-player game with limited funds. In multiplayer the activity chart runs locally on the host only. LiveOps is optional. See docs/LiveOps-NPC.md for the integration API.

Thanks to shiqian114 for the licensing proposal, NPC activity reference and forum feedback.
Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79

## v2.0.5 · 硬件、存档与社区稳定性热修 / Hardware, saves and community stability hotfix

中文

本次更新保留 v2.0.4 全部玩法。已有存档可继续游玩。

硬件与保存
- 修复硬件套件初始化失败，恢复 F11、配件研发、每周推进及硬件数据的主档内嵌保存与独立备份。
- 单机保存会检查主档和经营附档。未完成整套写入时提示失败并尝试恢复上一次保存，避免显示虚假的保存成功。下次启动也会检查中断的写入。
- 存档管理器可成套备份单机槽位。确认删除时先备份，备份失败则保留主档。

股市、经营与发售
- 修复 NPC 拆股、合股后限价单数量和限价不同步的问题。合股后不足一股的订单会撤销，读档会清理旧零股挂单。恢复 NPC 拆合股年份限制。
- 修复客机收到主机交易结果后 F8 仍显示等待的问题。签约期间不能反向收购母公司，完成管理层收购后可恢复正常收购。
- 新安排的延期作品在实际开卖时结算首发效果。等待状态随档保存。AI 停运和复运后，本季度排名及估值溢价及时更新。

社区与股吧
- 同帖的自动生成和手动续写依次处理，保留官方回复。队列满时已接收任务继续，新帖保留离线评论并给出提示。
- 修正 20 楼上限附近的新增楼层数和跨存档状态残留。切换语言后可区分本地化预览与原帖总数，也可查看完整原帖。
- 上涨、下跌、连涨、反弹和横盘有各自的离线回复。补齐英文按钮、身份标签及提示。
- 评测和舆论提示词均支持热改。中文沿用原文件，其他语言使用 BepInEx/config 下的 SiliconEra_LLM_Opinion_Prompt.en.txt 和 SiliconEra_LLM_Review_Prompt.en.txt。清空文件后会写回默认内容。

安装
退出游戏，备份存档和 BepInEx/config。将完整包解压覆盖到 Steam 游戏根目录。联机双方请使用相同版本。升级后建议先另存一个槽位。旧版本从未写入且没有备份的硬件记录不会凭空恢复。已有数量异常的非零挂单请核对后撤单重挂。

English

This update keeps the v2.0.4 features and supports existing saves.

Hardware and saves
- Fixed Hardware Suite startup. F11, component R&D, weekly progress, embedded hardware data and the separate recovery file work again.
- Single-player saves now check the main file and companion data together. If a write fails, the game reports the failure and attempts to restore the previous set. Interrupted saves are checked on startup.
- Save Browser now backs up the slot and its companions together. Confirming deletion creates a backup first. If the backup fails, the main save stays in place.

Markets and operations
- NPC splits and reverse splits now adjust limit order quantities and prices consistently. Orders below one share are cancelled. Loading clears old zero-share orders. The NPC split year setting works again.
- F8 now reflects the host’s trade decision on the client. You must regain independence before buying your own parent company.
- Newly scheduled releases apply launch effects when sales actually begin. Pending launches survive reloads. Pausing or resuming AI operations updates the current quarter’s ranking and valuation premium.

Community and investor forum
- Automatic replies and follow-up requests on the same thread run in order. Official replies are preserved. A full queue keeps accepted jobs and leaves new threads with offline replies and a notice.
- Reply counts reflect what was actually added near the 20-reply limit. Status messages no longer carry over between saves. Localized previews show how many replies are visible and let you open the full original thread.
- Rising, falling, rallying, rebounding and sideways markets now receive distinct offline replies. English controls, role labels and messages have been updated.
- Both review and community prompts support live edits. Chinese keeps the original files. Other languages use SiliconEra_LLM_Opinion_Prompt.en.txt and SiliconEra_LLM_Review_Prompt.en.txt in BepInEx/config. Empty templates are repopulated with defaults.

Installation
Close the game. Back up your saves and BepInEx/config, then extract the complete mod pack into the Steam game folder. Use the same version on the host and clients. Save to a fresh slot first. Missing hardware records cannot be reconstructed without a saved copy. Check existing nonzero orders affected by earlier splits and replace them if necessary.

---

## v2.0.4 · 社区与股吧 AI 深度升级、解除节流卡顿与长文防截断 / Community & Stock Forum AI Overhaul, Queue & Truncation Fixes

原生整合社区与股吧 AI 风格化、可热编辑提示词与 20 楼主动盖楼系统，同时根治旧版节流吞事件与长回复截断问题：

1. **9 种玩家人格 + 暴躁散户股吧全面焕新（离线与实时 LLM 双覆盖）**：
   - 玩家社区与股吧离线兜底均升级为 6 楼起评（自带楼层互相引用如「回复 2L / 回复 4L」与多元立场对线），告别以往千篇一律的书面研报口吻；多语言界面下自动提供对应英文社区与散户风格，不串语言。
   - 实时 LLM 舆论与发售三媒体评测默认注入多元人格与风格要求（三家媒体错开文风与角度、5 位不同人格玩家、仅在确有前作的续作/重制时输出「前作 vs 续作细节档」并防止破坏文末 `|||` 分隔符）；彩蛋挖掘与经典请愿贴也同步接入实时 LLM。
2. **外部提示词热重载（无需重编译）**：
   - 首次启动自动在 `BepInEx/config/` 生成 `SiliconEra_LLM_Opinion_Prompt.txt` 与 `SiliconEra_LLM_Review_Prompt.txt`，修改后下次生成即刻生效（可在 F1 通过 `EnablePromptFileHotReload` 开关，删空自动重建默认版）。
3. **帖子内置「继续盖楼 (LLM)」与 20 楼存档上限**：
   - 社区与股吧帖子卡片新增「继续盖楼 (LLM)」按钮（不抢占二手市场 `F10` 快捷键），可为当前热帖按对应人设续写 3~5 楼互怼/引用楼层，单帖楼层与存档上限由 6 提升至 20（100% 兼容旧存档）；带切档会话保护与重复官方回复防护。
4. **解除 LLM 节流吞事件与并发瓶颈**：
   - 新增配置 `OpinionCooldownWeeks`（默认 `0` 周，所有新事件均可触发实时 LLM，按需可在 F1 调回 1~12 省额度）与 `MaxConcurrentLlmRequests`（默认 `3`，范围 1~6）。
   - 移除旧版 `_activeOpinion` 单并发丢包锁，改为有界后台排队队列（最多缓存 6 项），连续事件不再因前一条 3 秒 HTTP 请求而被静默丢弃；手动速报冷却由 12 秒降至 3 秒。
5. **彻底修复长回复 UI 截断、解析拒收与 `UiPool` 刷新错位**：
   - 修复 `NativeWorldHubWindow` 中 `FlowText`、评测全文与世界上下文预览因开启 `resizeTextForBestFit` 与 `VerticalWrapMode.Truncate` 导致长文末尾被裁切的问题。
   - 补全 `ReadStructureKey()` 对展开楼层数、Feed/评测数量、世界上下文展开状态及按钮布局的追踪，防止 `UiPool` 轻刷新错位。
   - 强化 `ParseOpinion`（支持 4~8 条回复、自动过滤 Markdown 代码块与空行、宽容 `->` / 全角 `｜` / 编号前缀、安全转义 `<`/`>`）与 `ExtractChatContent`（安全处理推理模型与 `"content": null`）。
   - 内置旧版独立补丁 `MGT2_WorldCommunityStyle.dll` 冲突检测：若尚未删除旧补丁将自动避免重复追加提示词并在界面提示移除。

无需新开档，完整包含 v2.0.3 硬件供应链热修、v2.0.2 大存档热修、v2.0.1 退出崩溃修复与 v2.0.0 全部玩法。特别感谢 NexusMods: shiqian114 提供社区/股吧 AI 风格化原型、提示词设计与问题定位。

Silicon Era v2.0.4 · Community & Stock Forum AI Overhaul, Queue & Truncation Fixes

Natively integrated vibrant community/investor AI personas, hot-reloadable prompt files, and 20-floor LLM thread continuation while fixing LLM throttling drops and long-text truncation:

1. **9-Persona Player Community & Expressive Retail Stock Forum (Offline & Live LLM)**:
   - Upgraded offline fallback discussions for both Player Community and Investor Forum to 6 cross-referencing floors with distinct viewpoints (fully localized for both Chinese and non-Chinese UI).
   - Enriched live LLM opinion and 3-outlet launch review prompts with sharp editorial diversity, 5 distinct player personas, and predecessor-vs-sequel checklists (scoped strictly to actual sequels/remasters with fullwidth `｜` protection); Easter egg and classic petition threads also receive live LLM generation.
2. **Hot-Reloadable External Prompt Files**:
   - Auto-generates `BepInEx/config/SiliconEra_LLM_Opinion_Prompt.txt` and `SiliconEra_LLM_Review_Prompt.txt` on launch; edits apply immediately on the next generation without restarting (`EnablePromptFileHotReload` in F1).
3. **In-Card "Continue Thread (LLM)" & 20-Floor Persistence**:
   - Added a native `继续盖楼 (LLM)` button directly on community and stock-forum thread cards (avoiding any global `F10` conflict with AfterMarket), appending 3–5 contextual replies up to 20 floors with full save/load persistence, session-switch safety, and official-reply preservation.
4. **Removed Aggressive LLM Throttling & Request Drops**:
   - Added `OpinionCooldownWeeks` (default `0`, range `0–12`) and `MaxConcurrentLlmRequests` (default `3`, range `1–6`) under `[OptionalLLM]`.
   - Replaced the single-slot drop lock with a bounded background FIFO queue (up to 6 pending jobs) so consecutive events are no longer dropped during 3-second HTTP calls; manual briefing debounce lowered from 12s to 3s.
5. **Fixed Multi-Line Text Truncation, Strict Parser Rejections & `UiPool` Keys**:
   - Fixed `NativeWorldHubWindow` `FlowText`, full review dossiers, and world-context preview cards clipping long replies by disabling `resizeTextForBestFit` on multi-line body blocks, switching to `VerticalWrapMode.Overflow`, and tightening height measurement.
   - Added reply counts, feed/review counts, and preview toggles to `ReadStructureKey()` to keep `UiPool` structure keys exact.
   - Hardened `ParseOpinion`, `ParseFilmReview`, and `ExtractChatContent` against Markdown code fences, blank lines, `->` arrows, fullwidth separators, reasoning fields, and `"content": null`, plus added conflict detection for the legacy standalone `MGT2_WorldCommunityStyle.dll`.

Continue your existing save. Includes all v2.0.3, v2.0.2, v2.0.1, and v2.0.0 updates. Special thanks to NexusMods: shiqian114 for contributing the community/stock-forum AI style prototype, prompts, and diagnostics.

---


## v2.0.3 · 笔记本与显卡供应链联动热修 / Laptop & GPU supply-chain hotfix

修复三项硬件原生 UI 与自研全家桶联动问题：

1. **笔记本「显卡供应链」不再截断 3 张自研卡，且默认过滤停售旧卡**：移除了 `NativeLaptopWindow.BuildDesignTab` 中最多只绘制 3 张自研显卡的硬编码上限，改为多行自动排布（每行 4 张）并按**最新研发优先**排序，新研发的显卡不再被旧卡挤出列表；已暂停销售的显卡默认折叠隐藏（右上角提供「显示停售卡 (N)」按需展开），同时补全 `NativeHardwareKeys.Structure(1)` 对显卡状态变化的追踪。
2. **显卡产品页默认折叠已停售 / 已停产显卡**：`NativeGpuWindow.BuildProductsTab` 默认仅展示研发中与在售显卡，避免旧卡长期占满产品列表；顶部产能栏新增「显示停售/停产 (N)」/「隐藏停售/停产 (N)」切换按钮，随时展开查看或恢复销售，并明确区分 `[在售]`、`[已停售]` 与 `[已停产]` 状态标签。
3. **修复笔记本立项页自研全家桶直选卡片空引用与刷新失效**：修复 `MGT2_HardwareSuite` 的 `Postfix_BuildDesignTab` 在 `UiPool` 池化复用下直接调用 `AddComponent<VerticalLayoutGroup>` / `AddComponent<LayoutElement>` 导致反复抛出 `NullReferenceException` 并隐藏整块自研配件直选区的问题；同时将自研配件草稿状态纳入 `NativeLaptopWindow.Rebuild()` 缓存键与结构键，点击「选用自研 / 一键选最强 / 恢复全外购」立即刷新界面与实时预览，并过滤已停产的自研消费级配件。

无需新开档，完整保留 v2.0.2 大存档内存保护、v2.0.1 退出崩溃修复与 v2.0.0 全部玩法。感谢 NexusMods: shiqian114 反馈问题并协助提供日志定位。

Silicon Era v2.0.3 · Laptop & GPU supply-chain hotfix

Fixed three hardware native UI and Hardware Suite integration issues:

1. **Removed the 3-GPU cap and hid paused GPUs by default in Laptop Design**: `NativeLaptopWindow.BuildDesignTab` no longer truncates custom GPUs to the first 3 entries. Active gaming GPUs now display in wrapped multi-row grids (4 per row), ordered newest-first so newly developed GPUs are immediately selectable. Paused GPUs are folded by default with a `Show Paused (N)` toggle, and `NativeHardwareKeys.Structure(1)` now tracks GPU product state changes properly.
2. **Folded paused and discontinued GPUs by default in the GPU Products tab**: `NativeGpuWindow.BuildProductsTab` now focuses on in-development and on-sale GPUs, adding a `Show Inactive (N)` / `Hide Inactive (N)` toggle in the top capacity bar and clearly distinguishing `[On Sale]`, `[Paused]`, and `[Discontinued]` badges.
3. **Fixed `Postfix_BuildDesignTab` NullReferenceException and stale preview in Laptop Design**: Migrated `MGT2_HardwareSuite`'s injected custom-component selector card to `UiPool.Add<T>` and safe sibling ordering, eliminating repeated NREs that hid custom CPU/RAM/storage/display/battery selection after UI pool reuse. Draft link state is now included in `NativeLaptopWindow`'s UI and structure keys so selecting or clearing custom components updates the live preview immediately, while filtering out discontinued consumer parts.

Continue your existing save. Includes all v2.0.2 save-memory guards, the v2.0.1 exit-crash fix, and all v2.0.0 features. Thanks to NexusMods: shiqian114 for reporting the bugs and sharing log diagnostics.

---


## v2.0.2 · 大存档与业务附档热修 / Large saves and business data recovery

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

## v2.0.1 · 退出游戏稳定性热修 / Exit crash hotfix

硅谷纪元 v2.0.1 · 退出游戏稳定性热修

修复部分玩家从主菜单退出或关闭游戏窗口时出现的 0xC0000005 崩溃。问题出在加载器对 32 位 Unity Mono 程序集字段位置的判断。现在会在首次使用时识别实际布局，保留游戏正常的保存与退出清理流程。

完整保留 v2.0.0 的玩法、平衡、界面、快捷键与存档格式。无需新开档。玩法插件仍显示 2.0.0，修复位于 BepInEx/core/MonoMod.Utils.dll。

升级前请完全退出游戏，备份存档、伴随文件和自定义配置。将完整包解压到 Steam 游戏根目录并允许覆盖。已经安装纯净 v2.0.0 的玩家也可仅覆盖上述 DLL。只复制 plugins 文件夹不会安装本次修复。请勿再用旧版加载器覆盖该文件。

Silicon Era v2.0.1 · Exit crash hotfix

Fixed a 0xC0000005 crash when quitting from the main menu or closing the game window. The loader now detects the assembly layout used by 32-bit Unity Mono on first use. Normal save and shutdown routines remain intact.

All v2.0.0 gameplay, balance, UI, shortcuts and save formats are unchanged. You can continue your existing save. Gameplay plugins still report 2.0.0. The fix is in BepInEx/core/MonoMod.Utils.dll.

Close the game and back up your saves, sidecar files and custom settings. Extract the complete pack into the Steam game folder and allow overwrites. If you already have the unmodified v2.0.0 pack, you can replace just the DLL above. Copying only the plugins folder will miss this fix. Reinstalling the old loader will undo it.

Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79
MonoMod compatibility backport · https://github.com/MonoMod/MonoMod/pull/330

---

## v2.0.0 · 深度重塑 / From independent studio to tech group

硅谷纪元 v2.0.0 · 从独立工作室到科技集团

1. 打开硅谷纪元快捷菜单或公司统计页的「福布斯财富榜」，切换企业和掌门人排名。每周比较现金与股权、根 IP、硬件与商城、全资子公司四类资产。首次进入前 20、前 10、前 5 或登顶时，可接受封面专访或专注研发。掌门人榜按时代与模拟持股估值，金额为游戏数据。
2. Ctrl+Shift+F 管理上市公司股本。支持 1 拆 2、3、5、10 和 2、5、10 合 1。开市才能执行，冷却 24 周。拆股后股价至少 $1，合股后至少保留 10 万股。挂单不能换成整股时，先撤销相关委托。
3. Ctrl+Shift+W 展开玩家论坛和股吧热评。高分新作在第 2–6 周可能被挖出彩蛋，可由官方回应。停售三年的经典作品可能收到重发请愿。承诺后须在 144 周内推出符合条件的作品，失约会损失好感，不回应不会受罚。
4. 沉寂 8、12、18 年的系列分档回归。前作有口碑或 IP 声望，立项就能获得期待。新作至少 80 分且没有大幅退步，可获十周销量加成。低于 68 分或落后前作至少 15 分，会损失粉丝、声望和销量。
5. 2015 年起，在 AI 窗口的「企业合同与伦理」接单。训练和既有业务优先消耗算力，只有余量能用于交付。缺交没有当周分成，还会损害客户关系。季度排名影响合同价格与技术资产估值。手作认证、透明分成和全栈 AI 各有成本与风险。
6. Ctrl+Shift+S 可主动加入集团或接受收购。注资先结清战略股东，加入后获得渠道支持、紧急信用和招牌 IP 合作机会。母公司分走周净利的 25%–35%，并考核新作。赎身按当前估值的 1.5 倍与签约注资总额取高，再偿还已用信用。

安装前退出游戏并备份存档和模组配置，将完整包解压到同版 Steam 游戏根目录。无需旧版整合包。新经营操作仅限单机，联机只读。个人大模型可选，离线也有跟帖。沿用 v1.9.1 伴随存档，回退前请恢复对应版本的存档备份。

已知问题：返回主菜单后退出桌面仍可能触发 Mono 原生异常，请在退出前正常存档。

Silicon Era v2.0.0 · From independent studio to tech group

1. Open Forbes from the Silicon Era launcher or company statistics. Compare companies and executives each week. Cash and equity, original IP, technology and stores, and wholly owned subsidiaries are shown separately. Top 20, 10, 5 and first place unlock cover interviews. Executive wealth uses era-specific profiles and estimated stakes in the game.
2. Manage listed capital with Ctrl+Shift+F. Split shares 2, 3, 5 or 10 ways, or consolidate 2, 5 or 10 shares into one. The market must be open. A 24-week cooldown applies. Keep the new price at $1 or higher after splits and at least 100,000 shares after consolidation. Cancel orders that would leave fractional lots.
3. Expand replies in the community and investor forums with Ctrl+Shift+W. Fans may discover secrets in well-reviewed games during weeks 2–6. Respond to a petition for a classic off the market for three years and you have 144 weeks to release a qualifying follow-up. Silence carries no penalty.
4. Dormant series can return after 8, 12 or 18 years. A strong legacy creates early hype. A score of 80 or better can boost sales for ten weeks. Scoring below 68 or losing at least 15 points against the previous entry costs fans, IP reputation and sales.
5. From 2015, use Contracts & Ethics in the AI window. Enterprise orders consume spare capacity after existing work. Missed deliveries cost income and client trust. Quarterly rankings affect contract premiums and tech valuations. Choose handcrafted production, revenue sharing or full-stack AI.
6. Use Ctrl+Shift+S to approach a parent or accept an offer. Existing investors are settled first. Gain distribution, emergency credit and flagship IP opportunities in exchange for 25–35% of weekly profits and board targets. Buying back independence costs the higher of 1.5 times current valuation or the original gross investment, plus credit drawn.

Exit the game and back up saves and configuration before extracting this standalone mod pack into the matching Steam game folder. New management actions are single-player only. Multiplayer is read-only for these features. Forum replies work offline. Existing v1.9.1 sidecars load with defaults. Restore matching backups before downgrading.

Known issue: exiting to the desktop after returning to the main menu can still trigger a native Mono crash. Save before quitting.

Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79
特别感谢 / Special thanks to NexusMods: shiqian114

---

## v1.9.1 · 七项体验修复 / Seven gameplay fixes

1. 显卡研发会提交输入框里的最新名称和售价。改完直接启动即可，移开焦点会更新预览。外壳跟随最终型号。
2. 硬件工程部前 6 人按实际技能线性贡献，之后增员仍能加快研发，边际收益逐步降低。状态栏显示在岗人数、研发力和预计工期。
3. 投研周报分蓝筹、中盘、小盘三个层次。打开投研部门，搜索上市公司并按 + 号，最多自选 5 家。从下一期开始跟踪，不挤占常规席位，不重复计算命中率。
4. 单机中，原版已全资收购的上市子公司会标明 100% 控股。原有证券和成本单独保留，控股期间暂停买卖与限价单撮合，解除归属后恢复。联机沿用原交易规则。
5. 数字商店按年代与等级拓展月活和合作发行商规模。抽成、运维和营销费用按有效用户规模递减折算，大平台仍需平衡佣金与增长。
6. 单一生态首发后第 6–40 周跨生态移植，可同时选同一目标生态的多个平台。第 12–24 周为黄金期。品质加成 10%–16%，首发热度增加 22–34 点，销量加成 18%–32% 持续 8 周。原有优化奖惩仍独立生效。
7. 续作、重制与外传会对照前作销量、评分、间隔及已记录的故事线。离线媒体和玩家短评也能谈及老玩家回归与新手门槛。系列沉寂满 8 年后会标明重启。

感谢 NexusMods: shiqian114 提供细致的体验反馈。
升级前请备份存档及 BepInEx/config，退出游戏后将完整包解压到 Steam 游戏根目录。联机双方请使用相同版本。

1. GPU research reads the current name and price on submission. Leaving the field refreshes the preview. The shell is assigned to the final model name.
2. Each of the first six hardware engineers contributes according to skill. Larger teams still finish sooner, with diminishing returns. The status bar shows staffing, output and estimated weeks.
3. Weekly research balances large, mid and small caps. Search for a listed company and press + to follow up to five stocks from the next issue. Watchlist entries take no extra report seats and do not count twice toward accuracy.
4. In single player, an acquired subsidiary displays 100% corporate control separately from share balances and cost basis. Trades and limit fills pause during ownership and resume when the company becomes independent. Multiplayer trading rules are unchanged.
5. Store capacity and publisher reach now grow with the era and platform tier. Commission revenue, server costs and promotion budgets scale with effective reach.
6. After launching in a single ecosystem, port to one or more platforms in another ecosystem during weeks 6–40. Weeks 12–24 give the strongest bonus. Gain 10–16% quality, 22–34 launch hype and 18–32% more sales for eight weeks. Optimization penalties still apply separately.
7. Sequels, remasters and spin-offs now draw on previous sales, scores, release gaps and story records. Offline reviews and player reactions address returning fans and newcomers, with a comeback angle after eight years away.

Thanks to NexusMods: shiqian114 for the detailed feedback.
Back up saves and BepInEx/config, exit the game and extract the full package into the Steam game folder. Both multiplayer clients should use the same version.

---

## v1.9.0 · 影视改编工坊、IP 营收估值、众筹 2.0、4A 开发与内存优化 / Film Adaptation Workshop, IP Valuation, Crowdfunding 2.0, 4A Balance and Memory Improvements

4A 开发与 Bug 密度平滑
单机自研 4A 游戏计入平台复杂度后，每项开发工作量超过 160 点的部分平滑递减，额外工作量至少保留 35%。从 16 项玩法特性起，新增可见和隐藏 Bug 逐步减少，到 64 项时最多减少 45%。不追溯清除已有 Bug。

IP 营收估值与众筹 2.0
IP 报价按系列已发售作品的营收、周边利润、声望、口碑与活跃度动态计算，打破原版 1.3 亿/2 亿上限，并以原版报价托底。订阅与内购收入只计算一次。大额买入按 64 位金额扣款，避免超过 21.47 亿时反向到账。联机付款消息仍受原版 32 位字段限制。F1 的 IpValuation 分组可关闭新估值，或在 0.25 至 3 倍之间调整营收权重。股市公司估值规则保持原样。

全新原创 IP 与成熟/旗舰/殿堂级 IP 续作现在拥有差异化的众筹安全基准与成功率。查看系列历史、IP 等级与信任加成，再决定要承诺多少。五档最高目标依次为基准的 3、3.5、4、5 和 6 倍。四周内宣传热度会影响最终结果。启动费为目标的 4%（最低 1 万），成功后扣除 8% 平台与履约费。高额募资提高发售评分要求，失约会按比例加重掉粉、IP 声望损失与公众舆论反噬。

IP 影视动画改编工坊 2.0
在 Ctrl+Shift+W 的专利与 IP 页面，选择声望至少 80 的自有 IP。沿用游戏剧情或重新组合五项标签，选择预算与改编路线。动画剧集、流媒体真人剧、院线电影分别需要 16、20、24 周。立项支付联合出品费用，上映后分账 12 周。口碑会影响粉丝和 IP 声望，原作销量联动持续 8 周。

在社区或影视档案查看三家媒体与五位观众的评论。默认可离线使用，已配置个人模型服务的玩家也可启用生成式影评。

存档加固与界面内存优化
世界、运营与硬件套件的伴随存档增加原子写入与上一代备份，降低 32 位环境写盘损坏风险。压缩冗余历史记录，复用窗口和列表节点，减少反复打开界面造成的内存波动。升级前建议备份原版存档和 BepInEx/config。请将完整包解压到游戏根目录，联机双方使用相同版本。

Silicon Era v1.9.0 · Film Adaptation Workshop, IP Valuation, Crowdfunding 2.0, 4A Balance and Memory Improvements

4A development and bug density smoothing
For in-house 4A games in single player, individual tasks above 160 points after platform complexity scale more gently. Each extra point still costs at least 35% of its original weight. From 16 to 64 gameplay features, new visible and hidden bugs fall by up to 45%. Existing bugs stay in place.

Revenue-backed IP valuation and Crowdfunding 2.0
IP prices now reflect released franchise revenue, merchandise profits, reputation, reviews and recent activity with no artificial $130M/$200M ceiling, while keeping the original valuation as a floor. Subscription and in-app revenue count once. Purchases use 64-bit amounts to prevent credits on trades above 2.147 billion. Multiplayer payment messages still use the original 32-bit limit. In F1, use IpValuation to turn off revenue pricing or adjust its weight from 0.25 to 3. Stock market company valuations are unchanged.

New original IPs and established flagship franchises now have distinct crowdfunding baselines and success odds. Check a franchise’s track record, tier and trust bonus before making a promise. The five tiers allow targets up to 3×, 3.5×, 4×, 5× and 6× the safe goal. Hype during the four weeks can change the outcome. Launch costs 4% of the target (minimum 10,000). Successful campaigns pay 8% for platform and fulfillment costs. A bigger promise raises the review target. Missing it costs fans, IP reputation and public goodwill.

IP Film & Animation Adaptation Workshop 2.0
Open the patents and IP tab with Ctrl+Shift+W and select an IP you own with at least 80 reputation. Keep the original story or remix its five tags, then choose a budget and adaptation approach. Animated series take 16 weeks, live-action streaming series 20, and theatrical films 24. Pay a production contribution up front and collect revenue shares for 12 weeks after release. Reception affects fans and IP reputation. The original games feel the impact for eight weeks.

Read three critics and five viewer reactions in the community or film archive. Offline reviews work out of the box. Players who configure their own model service can opt into generated reviews.

Save resilience and UI memory improvements
World, Operations and Hardware Suite now use atomic sidecar writes and keep the previous generation for recovery. Bounded history and reusable window elements reduce memory churn. Back up your game saves and BepInEx/config before upgrading. Extract the complete pack into the game folder and use the same version on both multiplayer clients.

致谢 / Thanks
NexusMods: shiqian114 — 4A 开发平衡、IP 估值与众筹反馈、影视改编方案、存档加固与界面内存排查 / 4A balance, IP valuation and crowdfunding feedback, film adaptation design, save resilience and UI memory analysis
Provided by NexusMods: zjjans · GitHub: Enzo-122, hhx79

## v1.8.2 · 原版画风与 UI 素材统一 / Native UI Art and Controls

### 中文

- 硅谷纪元、公司运营、硬件和语言窗口现在共用游戏的窗框、按钮、输入框与卡片素材。蓝色标题栏搭配原版功能图标，按钮在悬停、按下和禁用时显示不同状态。
- 统一快捷菜单、投研、次世代研究、IP 授权和发行平台入口的外观。笔记本、显卡、AI、订阅、电竞和发行运营也采用相同的交互反馈。
- 调整长标题与按钮文字的排版，保留原有快捷键和语言选项。更新后请将完整包解压到游戏根目录，保留 BepInEx/plugins/MGT2_UIKit 下的素材和 MGT2_VanillaSkin.dll。
- 感谢 NexusMods: wk4funny 建议复用游戏原有美术素材，让模组窗口与原版界面更协调。

### English

- Silicon Era, company operations, hardware and language windows now share the game's frames, buttons, input fields and cards. Blue title bars feature game icons, and buttons give visual feedback on hover, press and when disabled.
- The quick launcher, investment research, next-generation research, IP licensing and distribution shortcuts now follow the same style. Laptop, GPU, AI, subscription, esports and launch management screens use matching controls.
- Long headings and button labels have updated layouts. Existing keyboard shortcuts and languages remain available. Extract the complete pack to the game folder, including BepInEx/plugins/MGT2_UIKit and MGT2_VanillaSkin.dll.
- Thanks to NexusMods: wk4funny for suggesting that we reuse the game's artwork to make mod windows feel at home in the game.

---

## v1.8.1 (2026-12-21) — Hardware, QA rooms, IP licensing and market stability / 硬件、质量保证部、IP 授权与股市稳定性

### 中文

- 全套自研配件的笔记本保留最低 1 美元现金装配费，避免成本降为零后周结算中断。
- 在售自研显卡可以逐款开启自动补货。开关跟随存档，默认关闭，手动生产仍可用。补货优先满足笔记本装配，受库存、共享产能和现金储备限制。联机只读。
- 笔记本卡片会显示装配状态、关联显卡库存和缺料原因，并提供显卡生产入口。
- 减少多间质量保证部同时工作时的重复翻译、房间查找和悬浮窗刷新。支持切换语言后恢复原文。
- 打开 Ctrl+Shift+W 的专利与 IP 页面，可翻页选择第 5 个及之后的旗舰 IP。授权按钮随窗口缩放，拖动标题栏即可避开遮挡。
- 新开局、读档与切换场景时清理市值缓存。额外保护历史行情写入路径，避免拆股后的单股报价与游戏股本混用。已有持股和历史 K 线不会被重算。
- 2020 单机新局保留小公司 3,750 万至 6,250 万美元的难度区间。基础估值不足 100 万美元的适用公司，按规模降低区间内的额外加价。
- 英文硬件提示明确指出所需的 Console Development 房间、研究入口和技师要求。

请先备份存档、伴随数据与个人配置，退出游戏后将完整包解压至游戏根目录。联机双方请保持相同版本。部分环境仍可能在退出桌面时出现旧版也有的 Unity 崩溃报告，请先手动保存。

感谢 NexusMods: shiqian114 提供详细的问题报告，感谢 NexusMods: TBlaster 提出英文硬件引导建议。

### English

- Laptops built entirely from in-house parts retain a minimum $1 cash assembly cost to prevent a division by zero during weekly production.
- Enable automatic restocking per active GPU model. It defaults to off, is saved with your game and leaves manual production available. Laptop assembly gets priority within shared capacity and cash limits. The switch is read-only in multiplayer.
- Laptop cards now show assembly status, linked GPU stock, shortage reasons and a shortcut to production.
- Reduced repeated translation, room lookups and status window updates when several QA teams work at once.
- Press Ctrl+Shift+W and open the patents and IP page to browse beyond the first four IPs. Licensing buttons resize with the window. Drag the title bar to move it.
- New games, loads and scene changes clear stale valuations. A compatibility guard prevents split-adjusted prices from being applied directly to in-game share counts. Existing holdings and historical candles are preserved.
- New 2020 single-player campaigns keep the $37.5–62.5 million small-company range. Eligible companies valued below $1 million receive a smaller premium above the floor.
- Hardware Lab guidance now identifies the Console Development room, the research path and the Technician requirement.

Back up saves, companion files and personal settings before installing. Close the game and extract the complete pack into the game folder. All multiplayer participants should use the same version. Some systems may still report a Unity crash on exit, as in earlier builds. Save manually before quitting.

Thanks to NexusMods: shiqian114 for the detailed reports and NexusMods: TBlaster for the Hardware Lab feedback.

---

## v1.8.0 (2026-12-18) — Two-Way In-House & Subsidiary Crossover DLCs, Original Digital Storefront & Livestreaming Creator Ecosystem

### 中文

- 在 Ctrl+Shift+W 的「专利、引擎与评奖」里，把自家或子公司的两款游戏配成联动。先选在售主游戏和客座作品，再亲手为主游戏制作并发售新的资料片。仅立项没有收益。
- 联动成功后，两款在售作品互相带动 8 周。在研客座先获得热度，等它发售再享受 4 周销量加成。资料片评分低于 65 分，加成减半，社区和股吧都会有反应。离线评测与可选的 AI 评测都会关注这次合作。
- 按 Ctrl+Shift+D 打开数字发行与直播窗口。2003 年或提前掌握联网技术后，花费 60 万美元、筹建 4 周即可开设商城。选择 12%、20% 或 30% 的抽成，权衡首发独占、大促与免费送。独占期按实际 PC 数字销量返还渠道费，小平台也会损失部分销量。自研硬件预装能带来自然增长。
- 2008 年开放三档主播赞助、工作室直面会与创作者分成。直面会最多展示 3 款在研作品。顶流试玩可能让高分佳作持续走红，也可能让低分作品当场翻车。
- 新增「我的游戏」与营销菜单入口，支持 11 种语言。三项新玩法只在单机结算，联机只读。支持旧档，升级前请备份存档、伴随存档和个人配置。
- 部分环境在返回主菜单后退出程序时会出现 Unity 崩溃报告。请在退出前保存进度。

感谢 NexusMods: shiqian114 提出双向 IP 联动建议，感谢 NexusMods: ywys0722 提出数字商城与直播生态建议。

### English

- Pair two titles from your studio or its subsidiaries in Ctrl+Shift+W → Patents, Engines & Awards. Choose a host still on sale, then develop and release a new expansion for it. Planning alone grants no bonus.
- Released games boost each other for eight weeks. An unreleased guest builds hype now and receives four weeks of extra demand at launch. An expansion scoring below 65 halves the lift and draws criticism. Offline reviews, optional AI reviews and both forums react to the crossover.
- Press Ctrl+Shift+D to open your storefront and creator tools. From 2003, or earlier with online research, spend $600,000 and four weeks to launch. Choose a 12%, 20% or 30% cut, run sales and giveaways, or try launch exclusivity. The rebate follows actual digital PC sales, but a small audience can cost you sales. Your own hardware brings in new users.
- From 2008, sponsor creators at three levels, showcase up to three games in a Studio Direct and invest in revenue sharing. A star streamer can turn a hit into weeks of fan creations or expose a weak game to a huge audience.
- New shortcuts in Own Games and Marketing. All 11 languages supported. The new systems are read-only in multiplayer. Older saves load normally. Back up your saves, companion files and personal settings before upgrading.
- On some systems Unity reports a crash when exiting the application after returning to the main menu. Save before quitting.

Thanks to NexusMods: shiqian114 for the crossover idea and NexusMods: ywys0722 for the storefront and creator ecosystem.
### 玩法与存档 / Gameplay and saves

- 主题皮肤与彩蛋、剧情任务、角色与武器包都需要真实发售。只有立项后新做且对应主游戏的资料片能激活，既有资料片、合集与其他本体的内容不计入。评分决定 8 周内主游戏 +14%–28%、在售客座 +16%–34% 的需求加成。在研客座预热 +14–24，发售后 4 周需求 +10%。低于 65 分时上述销量加成减半。相同根 IP 只计一次声望。
- 主机与其他平台混合发行时，渠道费只计 PC 份额。商城升至二级需要 5 万月活，三级需要 35 万。初期独占可能压低销量，促销和赠送都要付费。大促持续 2 周、冷却 16 周，免费送冷却 8 周。服务器与带宽按周结算。
- 直面会冷却 20 周。顶流试玩评分低于 68 分的作品时有 75% 概率翻车，82 分及以上则有 40% 概率触发六周二创热潮。赞助预热合约最多等待 52 周，建议靠近发行时再签。
- World 1.8.0 写入格式 8，可读取 1–7。Ops 1.3.0 写入格式 3，可读取 1–2。升级后请另存新槽位。回退需配套恢复此前的存档和伴随文件。
- A qualifying crossover needs a newly commissioned expansion for the chosen host. Skins, quests and character packs all count. Reissues and bundles do not. Demand rises by 14–28% for the host and 16–34% for a released guest over eight weeks. An upcoming guest gains 14–24 hype and 10% extra demand for its first four weeks. Scores below 65 halve these demand bonuses. A shared root IP earns prestige once.
- On multi-platform releases the store rebate uses only the PC share. Level 2 requires 50,000 monthly users and level 3 requires 350,000. Sales last two weeks and have a 16-week cooldown. Giveaways have an eight-week cooldown. Both cost cash, and hosting and bandwidth are billed weekly.
- Studio Direct has a 20-week cooldown. A top-tier stream has a 75% chance of backfiring below 68 and a 40% chance of starting a six-week community boost at 82 or higher. Sign close to release. Pre-release sponsorships wait for up to 52 weeks.
- World 1.8.0 reads formats 1–7 and writes 8. Ops 1.3.0 reads formats 1–2 and writes 3. Save to a new slot after upgrading. Restore the matching original save and companion files if you roll back.

### 验收范围与退出问题 / Testing and exit issue

2020 新档的实机测试覆盖双向销量、主播推广、商城结算、资料片选择器、英文界面和返回主菜单。v1.7.1 独立测试档已另存并重读，筹建只扣了一次款。联机只读检查使用模拟状态，未做双机测试。评测检查覆盖离线成品和在线提示词，未调用付费模型。

本机测试完成并返回主菜单后，退出桌面时仍复现了旧版也有的程序崩溃。Steam 记录的退出码为 0xC0000374，隔离测试记录为 0xC0000005。请在退出前手动保存。本版未修复该退出问题。

The 2020 tests covered demand on both titles, creator sponsorships, store billing, expansion pickers, the English UI and return to the main menu. A v1.7.1 test save was saved to a new slot and reloaded without a second setup charge. Multiplayer checks used read-only state flags. No two-PC session or paid model call was run. Both the offline reviews and the generated AI prompt were checked.

After the tests returned to the main menu, quitting to desktop reproduced a crash also seen on earlier builds. Steam recorded exit code 0xC0000374 and the isolated copy recorded 0xC0000005. Save before quitting. This release does not fix the exit crash.

## v1.7.1 (2026-12-17) — Bleeding-Edge Tech Complexity Drag & Emotional Retail Investor Forum Voices / 超前科技研发磨合与股吧众生相

### 简体中文 · 超前科技研发磨合与股吧众生相

技术抢跑，现在要算上磨合时间。把三项未来技术装进同一个自研项目，独立开发的速度约为平时的 90%。如果三家子公司把联合开发加成推到上限，速度就能达到约 153%，额外 Bug 也会从 10% 降到 4%。

#### 开发与联合攻关
- 系统只看玩家自研、非外包项目实际选用的引擎与玩法特性。每项技术到了原定年份，就不再计入阻力。
- 超前 1 至 2 项时开发减速 6%。第 3 项起从 10% 逐步增加，最高 26%。原本会产生 Bug 的工作动作额外产生 8% 至 16% 的 Bug。独立除虫不受影响。
- 每家实际参与的子公司提速 15% 至 25%，类型匹配再加 6 个百分点。总加速上限为 70%，每家另抵消 2 个百分点的额外 Bug。仍需支付周津贴，参与支援的工作室暂停独立立项。
- 在「我的游戏」、制作优化工作台（Ctrl+Shift+O）和企业运营中心（Ctrl+Shift+S）查看项目影响。F1 中的 `EnableBleedingEdgeTechDrag` 默认开启，关闭后仍可联合开发。

#### 股吧有了脾气
- Ctrl+Shift+W 打开「股吧热议」。有人追涨怕踏空，有人横盘磨到想换股，有人被套后催老板发游戏救场。跌深了会有人赌反弹，刚回暖又有人舍不得卖。
- 新增 15 组离线股民人设与帖子。可选的 AI 舆论也会参考连涨连跌周数、近四周累计涨跌幅和距近期高点的回撤。报价不够时不编造四周收益。股吧只读行情，不改变股价或持股。
- 支持简体中文和另外 10 种语言。默认离线可用。启用实时评测与 AI 舆论后，相关事件和行情会发往玩家配置的模型服务，费用取决于服务商。

#### 升级与兼容
- 这是完整纯模组包，需要 Steam 原版游戏。退出游戏，备份存档、伴随存档和配置后，解压到游戏根目录。保留个人设置，无需先装旧版本。
- World 继续使用格式 7，Ops 继续使用格式 2。新增机制在单机结算，联机只读。联机保存不会覆盖同槽位的单机舆论记录。
- 部分环境在返回主菜单后退出程序时仍可能出现 Mono 崩溃报告，请先保存进度。

感谢 NexusMods: shiqian114 提供这两项建议。

### English · Silicon Era v1.7.1

Getting a head start on technology takes integration work. Pick three features ahead of their time and your studio develops at about 90% of its usual pace. If three subsidiaries bring support to the cap, that rises to about 153%, and the extra bug rate drops from 10% to 4%.

#### Development and co-development
- Only engine and gameplay features selected for your own non-contract projects count. Each feature stops adding drag when the game reaches its original year.
- One or two early features slow development by 6%. With three or more, the penalty starts at 10% and rises to 26%. Actions that already generate bugs produce 8–16% more. Dedicated debugging is unaffected.
- Each contributing subsidiary boosts development speed by 15–25%, plus 6 percentage points for a genre match. Total support is capped at 70%. Each team also removes 2 percentage points of the extra bug rate. Teams still cost money each week they contribute and put their own new projects on hold.
- Check Own Games, the Production & Optimization Workbench (Ctrl+Shift+O) or Corporate Operations (Ctrl+Shift+S). `EnableBleedingEdgeTechDrag` is on by default in F1. Turning it off keeps co-development available.

#### A livelier investor forum
- Open the Investor Forum with Ctrl+Shift+W. Traders chase rallies, lose patience in flat markets, complain to the boss when they’re underwater, bet on a bounce and start dreaming big again as soon as prices recover.
- Meet 15 offline trader personas. Optional AI posts use winning or losing streaks, the four-week return and the drawdown from a recent high. Missing price history stays unknown. Posts read prices without changing quotes or holdings.
- All 11 languages work offline. If you enable live reviews and AI posts, game events and market figures go to your configured provider. Its usual charges may apply.

#### Installation and compatibility
- This complete mod-only pack requires the Steam base game. Exit the game, back up saves, companion files and settings, then extract into the game root. Keep personal settings. No earlier pack is required.
- World stays on save format 7 and Ops on format 2. These features run in single-player and remain read-only in multiplayer. Saving a multiplayer game leaves the single-player forum history in that slot untouched.
- Some systems still report a Mono crash during process shutdown after returning to the main menu. Save before quitting.

Thanks to NexusMods: shiqian114 for both suggestions.

---

## v1.7.0 (2026-12-16) — Dynamic AI Public Opinion & Investor Forum, Subsidiary Co-Development Support & Strategic NPC Equity Investors / 动态舆论与股吧、子公司联合开发、战略股东

### 中文

这次更新让你在三个地方看到经营决策的后果。玩家会讨论作品，股民会评价风险，收购的工作室也能抽调人手帮你赶工。

- **社区与股吧 · Ctrl+Shift+W**　同一场专利纠纷、一次有争议的发售，或自家股价单周涨跌超过 8%，都会引发玩家与投资者的不同反应。可筛选帖子，也可生成局势速报。口碑达到 +35 后，新作热度增加 6 至 12 点，每周还会自然涨粉。口碑降到 −35 或以下，新作热度减少 6 至 10 点。股民情绪会影响评测语气，股市行情保持只读。
- **抽调联合开发 · Ctrl+Shift+S**　让已收购的工作室暂停独立立项，支援自家在研项目。每家提速 12% 至 22%，类型契合再加 5 个百分点，多家合计最多提速 55%。仅实际提供支援的周次收取津贴。没有项目时免费，现金不足时暂停相应支援。
- **战略股东与入股 · 企业运营中心第三页**　上市后可邀请擅长特定类型的独立厂商投资。单次出让 5%、10% 或 15%，外部合计上限 45%。匹配类型的作品享受 4% 至 7% 品质协同、8 点发售热度和额外类型粉丝。同一作品只取最强协同。每 12 周按盈利分红，亏损免付，欠付会影响关系与股民信心。回购价为当前持股估值的 120%。战略持股独立记账，不改变 F8 的股票或交易。

**使用与升级**

- 下载本版 ModPack.zip，备份存档、伴随存档及配置，退出游戏后解压到 Steam 游戏根目录。无需先安装旧包。保留已有的 SiliconEraWorld_Saves、SiliconEraOps_Saves 和个人配置。
- 默认离线生成帖子。若已为实时评测配置模型，F1 中的 EnableLlmDynamicOpinion 可单独关闭舆论请求。每 3 个游戏周最多请求一次，超时或应答无效时保留离线内容。
- 三项新增玩法限单机结算，联机只读。World 存档格式 7 可读 1–6，Ops 格式 2 可读 1。更新了十套翻译。
- 已知问题与上一版相同。部分环境在返回主菜单后退出游戏时可能出现崩溃报告，请先存档。

感谢 NexusMods: shiqian114 提供玩法建议与反馈。

### English

This update gives players and shareholders distinct voices, lets acquired studios help ship your next game, and adds an alternative way to fund expansion after an IPO.

- **Community and investor forum · Ctrl+Shift+W** — Patent disputes, controversial releases and weekly moves of more than 8% in your company's share price draw two perspectives. Filter the feed or request a briefing. At +35 player sentiment, launches gain 6–12 hype and fans grow each week. At −35 or below, launches lose 6–10 hype. Investor sentiment shapes the tone of reviews. Market data remains read-only.
- **Subsidiary co-development · Ctrl+Shift+S** — Assign a studio to help your own projects and pause its new independent projects. Each team adds 12–22% speed, plus 5 percentage points for a genre match. Combined support is capped at 55%. Only active support weeks incur fees. Teams pause when you cannot afford them.
- **Strategic investors · third Corporate Operations tab** — Once listed, raise capital from independent genre specialists in 5%, 10% or 15% stakes, up to 45% combined. Matching titles get a 4–7% quality contribution bonus, 8 launch hype and extra genre fans. Only the strongest match counts. Profit is shared every 12 weeks. Losses owe no dividend. Missed payments hurt relations and confidence. Buybacks cost 120% of the stake's current estimated value. This separate ledger leaves F8 holdings and trading intact.

**Installation and compatibility**

- Download the ModPack.zip asset from the release page. Back up your saves, companion files and settings, exit the game and extract into the Steam game directory. No earlier modpack is required. Keep SiliconEraWorld_Saves, SiliconEraOps_Saves and your personal settings.
- Posts work offline by default. If live reviews are configured, you can disable opinion requests separately with EnableLlmDynamicOpinion in F1. The system makes at most one such request every three in-game weeks and keeps the offline posts if the response fails.
- New mechanics settle in single-player only. Multiplayer is read-only. World format 7 reads formats 1–6 and Ops format 2 reads format 1. All ten translation packs have been updated.
- Known issue carried over from the previous release. Some systems may show a crash report when quitting the game after returning to the main menu. Save before exiting.

Thanks to NexusMods: shiqian114 for the suggestions and feedback.

---

## v1.6.0 (2026-12-15) — Full Hardware Ecosystem, Stock Trading Fix & Financial Research Desk / 硬件全家桶、股市交易修复与投研部门

### 中文

- 单机按 F11，或从硬件工程部和顶部快捷菜单进入核心配件研发。自研 CPU、内存、存储、屏幕和电池可用于笔记本。适用的部件与自研显卡也能进入主机和掌机设计。
- 修正笔记本散热与平台技术等级。打开满分锁定后，只有玩家开发的游戏会被锁为 100 分，AI 作品按正常规则评分。
- F8 修复限价买卖和部分市价买入无响应的问题。按资金比例买入会计入手续费和滑点。挂单、成交、资金不足、持股不足及滑点超限都有提示。
- 按 Ctrl+Shift+F 或从 F8 打开股市投研。三级团队每期分别跟踪 5、8、10 家公司。升级解锁风险提示、重点信号与实际命中记录。自有算力可为三级团队节省 20% 维护费。每期预测按下一交易周的实际涨跌结算，读档不会刷新预测。
- 联机时投研只读，新增核心配件业务限单机使用。升级前请备份存档和配置，将完整包解压到游戏根目录。房主和客机请使用同一版本。
- 已知问题：部分电脑在返回主菜单后退出游戏仍可能出现崩溃报告，请在退出前先存档。

**特别感谢**

- NexusMods: wutuwenli 贡献硬件全家桶、笔记本及年度最佳游戏评分修复方案。
- NexusMods: shiqian114 反馈股市交易问题、提出投研部门构想，并参与此前的 AI、剧情工坊与制作优化工作台设计。

### English

- Press F11 in single-player or open the Hardware Department or the top shortcut menu to develop CPUs, RAM, storage, displays and batteries for laptops. Compatible parts and in-house GPUs are also available in console and handheld designs.
- Fixed laptop cooling and platform tech progression. The optional 100-point review lock now applies only to games you develop. AI games keep their normal scores.
- Fixed limit buys and sells and intermittent market-buy failures in F8. Percentage presets account for fees and slippage. Orders now explain when they fill, wait or fail because of cash, holdings or price limits.
- Open the Financial Research Desk with Ctrl+Shift+F or from F8. Three tiers cover 5, 8 or 10 companies per report. Upgrades unlock risk warnings, highlighted signals and an actual track record. In-house compute cuts tier-three upkeep by 20%. Calls settle against the next trading week and cannot be rerolled by reloading.
- The desk is read-only in multiplayer. The new component business is single-player only. Back up saves and configuration, then extract the full mod pack into the game folder. All players should use the same version.
- Known issue: On some systems, quitting after returning to the main menu may still trigger a crash report. Save before exiting.

**Special thanks**

- NexusMods: wutuwenli for the Hardware Suite and the laptop and Game of the Year fixes.
- NexusMods: shiqian114 for the trading report, the research desk idea and earlier contributions to AI, the Story Workshop and the Production & Optimization Workbench.

### Compatibility and settings / 兼容与设置

- Hardware Suite 2.1.1 · Silicon Era Balance 1.1.0 · Silicon Era World 1.6.0. Ten translation tables updated. Simplified Chinese is built in. Some uncommon hardware descriptions fall back to English.
- 新增硬件业务随游戏存档保存。投研记录随对应槽位的配套存档保存，迁移时请一并复制。三级投研会分别列出全部方向预测和提前标星信号的实绩，目标命中率会随行情变化而偏离实绩。
- Hardware data travels with your save. Copy the companion files for each slot when moving research history. The desk tracks all calls and pre-marked signals separately. Targets are estimates and actual results vary.
- F1 → Silicon Era Balance → `EnableImprovedCooling`, `EnablePlatformTechCalibration`, `EnablePlayerOnlyReviewLock`. These fixes default to on. Restart after changing them. 三项修复默认开启，调整后请重启。满分限制只改变已有锁分选项的作用对象。
- The stock-market, laptop, industry, review and sync plug-ins keep their original binaries. 股市、笔记本、显卡与 AI、评分及联机同步插件沿用原版文件，本次修正在运行时生效。

---

## v1.5.2 (2026-12-14) — Critical IP Licensing Fix & Ctrl+H Control Center Layout Fix / IP 授权与控制中心修复

### IP licensing and cross-studio deals

Eligible original games now appear even when the game links the original title to itself. This restores cross-studio crossovers, film and animation adaptations, and hardware and merchandise partnerships. The same fix applies to industry events and subsidiary IP management. Existing saves work without starting over. The 80-point reputation requirement still applies. Sequels and spin-offs remain under their original IP.

### Ctrl+H Control Center

The window now centers itself on opening and after resolution changes. You can still drag it. The five Silicon Era shortcuts use two rows, with room for longer English labels. The System Tools heading, licensing confirmations and partner labels now follow your language setting.

Thanks to shiqian114 for pinpointing the IP bug and to mengmeng20002 for reporting the clipped Control Center text.

Known issue on Windows. On our test PC, exiting the game after returning to the main menu can still produce a crash report. We reproduced this with v1.5.1 and with the loader alone. Save before quitting.

Back up your saves and custom settings before extracting the complete pack into the game folder. Use the same version on the host and all clients.

---

### IP 授权与跨厂联动

修复初代作品指向自身时被误认成续作的问题。符合条件的自有 IP 现在可以发起跨厂联动、影视动画改编、硬件与周边联名。行业事件和子公司 IP 维护也会正确识别初代作品。旧档无需重开，声望门槛仍为 80 点，续作和衍生作不会单独列出。

### Ctrl+H 模组控制中心

打开窗口或切换分辨率时自动居中，仍可拖动。五个硅谷纪元快捷按钮改为两行，长英文标签有足够的显示空间。「系统工具」页标题、授权签约提示和合作方称呼也会随语言设置切换。

感谢 shiqian114 精准定位 IP 识别问题，感谢 mengmeng20002 反馈控制中心文字截断。

已知问题。在测试电脑上，返回主菜单后退出游戏仍可能触发 Windows 崩溃报告。v1.5.1 和仅启用加载器时也能复现。请在退出前先存档。

更新前请备份存档和自定义配置，将完整包解压到游戏根目录。联机时请让房主和所有客机使用同一版本。

---

## v1.5.1 (2026-12-12) — Creative direction / 创意总监手记

Silicon Era v1.5.1 — Creative direction and deeper AI reviews

Three fictional outlets now give gameplay, controls, visuals and sound their own space before turning to story, setting and technical polish. Each outlet gets two separate paragraphs. Five players share longer impressions in their own voices. The default AI response limit is now 2,000 tokens. You can adjust MaxTokens in F1. Longer responses may cost more with metered providers.

The Story Workshop now considers both the average skill of your game designers and the strongest designer on staff. A seasoned team has a better chance of turning a risky story into a cult classic. An inexperienced team may struggle with a complex script. Your choices and their effects are saved with the project. Existing stories keep their previous balance until you save a new draft.

Creative Director’s Notes replace the numerical preview by default. To see the exact effects, enable ShowExactStoryNumbers under Gameplay in the F1 settings for Silicon Era Living World. This changes only the preview.

Back up saves and settings before updating. Keep a copy of any custom AI configuration and use the same modpack on all multiplayer machines.

Thanks to shiqian114 for the suggestions.

硅谷纪元 v1.5.1 — 创意总监手记与 AI 深度评测

三家虚构媒体各用一段点评玩法、操作手感、画面和音效，再用一段讨论剧情、世界背景和技术优化。五位玩家也有更多篇幅讲述自己的游玩体验。AI 回复上限默认提高到 2,000 tokens，可在 F1 中调整 MaxTokens。使用按量计费的服务时，更长的回复可能增加费用。

剧情工坊现在会参考在岗游戏设计师的平均能力和团队中最出色的设计师。资深团队更有机会把大胆的剧本做成经典，经验不足的团队驾驭复杂叙事则更容易失手。保存剧本时会记录相应效果，旧剧本沿用原有规则，直到你重新保存。

默认由创意总监给出创作建议。想查看精确数值，可在 F1 的 Silicon Era Living World 设置中打开 Gameplay 下的 ShowExactStoryNumbers。切换显示方式不会改变结算。

更新前请备份存档和配置。使用自定义 AI 接口的玩家请保留原有设置，联机各方请使用同一版本。

感谢 shiqian114 提出的建议。

## v1.5.0 (2026-12-12) — Native Integration, Next-Gen R&D, UI Readability & Performance

Silicon Era v1.5.0 — Native menus, next-gen research and readability

- Open Patents, Optimization and Next-Gen R&D from Research. Start a story or check platform optimization while designing a game. Revisit optimization before release, open AI Press from a review and browse the Story Chronicle from My Games.
- In single-player, pay a premium to bring one technology forward by one to three years. Choose gameplay features, engine features, hardware components or hardware features. The project takes several weeks and opens the technology for normal research. Multiplayer offers a read-only preview.
- The quick menu now opens MGT2 Mods Hub and cycles between 100%, 110%, 125% and 135% UI scale. The default is 110%. To hide the floating button, set ShowFloatingDockPill to false in the World plugin settings. You can turn it back on with F1.
- Faster dynamic text matching and bounded translation caches reduce work during English and other localized sessions. Stock market rules and the stock market binary are unchanged.
- Back up your saves and BepInEx configuration before installing. Extract the complete mod-only ZIP into the Steam game folder with the game closed. Use the same package on all multiplayer machines.

Special thanks to eddie2465 for suggesting menu integration and next-generation research, and for reporting readability and mid-game performance issues.

硅谷纪元 v1.5.0 — 原版菜单联动、次世代研发与界面易读性

- 从研究菜单进入专利局、优化工艺和次世代研发。游戏设计阶段可打开剧情工坊与平台优化，发售确认时可以再次检查优化。评分窗口可查看对应作品的 AI 深度评测，「我的游戏」可打开剧情编年史。
- 单机可投入高额经费，提前一至三年攻关游戏特性、引擎特性、硬件部件或硬件功能。一次只能推进一个项目，完成后进入原版研究流程。联机仅可浏览。
- 快捷菜单加入 MGT2 模组总控台和 100%、110%、125%、135% 四档缩放，默认 110%。按 F1 在世界插件设置中关闭 ShowFloatingDockPill 即可隐藏悬浮入口，随时可以重新开启。
- 优化英文等语言的动态文本匹配，限制翻译缓存占用。保留原有股市规则和股市插件文件。
- 更新前请备份存档及 BepInEx 配置，退出游戏后将纯模组完整包解压至 Steam 游戏根目录。联机各方请使用同一版本。

特别感谢 eddie2465 提出的原版菜单融合与次世代研发建议，以及对界面可读性和中期卡顿的反馈。

---

## v1.4.1 (2026-12-11) — Performance, Draggable Dock & Global Localization

### English

- Reduced weekly stalls by filtering the confirmed high-volume developer log messages in Performance Fix 1.1.0. Warnings, errors and stock sync readiness remain visible. Stock rules are unchanged.
- The Silicon Era button starts to the left of center, away from the sales panel. It remembers dragged positions and can be reset from the quick menu. The quick menu repositions to stay on screen.
- Localization 1.1.0 follows the game's active language in Auto mode. It translates dynamic templates, refreshes UGUI and TextMeshPro after language changes, and expands coverage of reviews, events, story text and core mod menus. New content without a current-language translation can fall back to English.

### 简体中文

- 性能修复 1.1.0 过滤确认过的高频调试日志，缩短周结停顿。保留告警、错误和股市联机就绪日志，交易与估值规则保持原样。
- 「硅谷纪元」按钮默认位于顶部偏左，避开销量栏。拖动后自动保存坐标，可从快捷菜单一键复位。快捷菜单会调整方向并保持在屏幕内。
- 本地化 1.1.0 的自动模式跟随游戏语言。支持动态文案模板，切换语言后刷新 UGUI 与 TextMeshPro，扩大评测、事件、剧情和模组核心菜单覆盖。缺少当前语种译文时可回退到英文。

感谢 gyfctyu 和 eddie2465 的反馈。 / Thanks to gyfctyu and eddie2465 for the reports.

---

## v1.4.0 (2026-12-11) — Production & Optimization Workbench / 制作优化工作台

### English
Special thanks to Nexus Mods contributor shiqian114 for sharing the production optimization prototype and design suggestions.

- Open the workbench with Ctrl+Shift+O, the Silicon Era quick menu, or the in-game mod hub.
- Fund five tiers of engine optimization research. Completed techniques carry over to all in-house engines. Third-party engines use a level-1 baseline. An eligible AI data center can reduce research cost and time and unlock aggressive compression.
- Choose platform tuning and compression for each project. Install sizes reflect the era, platform, engine technology and game features. Over-budget releases or insufficiently tuned AAA multi-platform launches can draw warnings and score penalties. Compact, deeply tuned projects can earn a review bonus.
- For eligible titles, release on one platform first and use the game's port workflow 6–28 weeks later. Eligible PC, handheld and mobile ports can receive a polish bonus and up to 12 launch hype points.
- Optimization and porting now inform fictional press and community reactions. Workbench progress is saved per slot. Legacy World saves start at the default research level. The workbench is read-only in multiplayer.


### 简体中文
特别感谢 Nexus Mods 作者 shiqian114 分享制作优化原型和玩法建议。

- 按 Ctrl+Shift+O，或从「硅谷纪元」快捷菜单及模组控制台打开工作台。
- 投入资金和研发时间解锁五级引擎优化工艺，所有自研引擎继承研发成果。第三方引擎采用 Lv1 基准。可用的 AI 机房能降低研发成本、缩短工期，并解锁激进压缩。
- 为每款在研作品选择平台调校和压缩方案。体积跟随年代、平台、引擎科技和游戏特性变化。体积超限或大作仓促同步发售会影响评测，体积克制且完成深度调校的作品可获得加成。
- 先发一个平台，再间隔 6–28 周使用原版移植。符合条件的 PC、掌机或移动端移植可获得品质加成及最多 12 点首发热度。
- 优化和错峰表现进入媒体评测和社区舆论。工作台按存档槽独立保存，旧档从默认研发等级开始。联机时工作台只读。

### Compatibility / 兼容性

- Requires Steam build 20855306 and the included BepInEx 5 loader.
- Workbench persistence uses World State VER 5 and reads legacy VER 1–4. The stock-market and industry binaries are unchanged.
- 需要 Steam 构建 20855306 与包内 BepInEx 5。工作台使用 VER 5，兼容 VER 1–4。股市和产业经营插件的二进制文件保持原样。

---

## v1.3.0 (2026-12-10) — Custom Game Story Workshop & Narrative Risk/Reward Expansion (Integrated with shiqian114)
## v1.3.0 (2026-12-10) — 游戏剧情设定工坊与叙事数值博弈大更新（整合 shiqian114 原型）

### English

#### Major Feature — 100-Tag Custom Game Story Workshop & Real Narrative Mechanics (`MGT2_SiliconEraWorld.dll` v1.3.0)
> **Special Credits**: Deeply integrated, expanded, and rebalanced from the *MGT2 GameLore* tag-based story prototype generously contributed by **NexusMods: shiqian114**!

1. **5-Slot × 20-Tag Curated Narrative Workshop (100 Handcrafted Tags · 3,200,000 Combinations!)**
   - Built **100% in Native Unity UGUI** as **Tab 5 (`Story Workshop` / `剧情设定工坊`)** inside our isolated `MGT2_SiliconEra_OverlayCanvas` (`Ctrl + Shift + G`, Silicon Era Quick Launcher, or NativeHub — **never hijacks single keys like `P` while typing!**).
   - Expanded from 50 to **100 carefully curated tags** across **World Setting, Protagonist, Core Conflict, Narrative Structure, and Ending Tone**, plus **8 dynamic synopsis templates**, automatic **Pure-Gameplay guard** (picking `No-Story Pure Gameplay` automatically ignores incompatible ending tones), and automatic **Sequel / Franchise Continuity** (sequels & remasters automatically reference their predecessor's story!).
   - Includes a dedicated **Studio Story Chronicle (`作品剧情编年史`)** so every title you ship becomes a remembered chapter in your 1976–2050 studio history!
2. **Verified Real `EngineFeatures.txt` Tech-Ahead (`★`) Early Unlocking**
   - Replaced prototype's estimated feature indices with **100% verified real `EngineFeatures.txt` IDs** reading `mS.eF_.engineFeatures_UNLOCK` & `engineFeatures_RES_POINTS_LEFT <= 0f` directly (zero reflection, zero `FindObjectOfType`).
   - Researching advanced engine tech ahead of calendar (e.g., *OpenWorld 3D*, *Advanced AI*, *Surround Sound*, *Advanced Physics*) unlocks future narrative tags years early with a **`★` Tech-Ahead Pioneer badge** and real innovation rewards!
3. **Real, Balanced Gameplay Mechanics & Narrative Risk/Reward Tradeoffs**
   - **Classic Synergy / Harmony**: Cohesive setting + protagonist + conflict + structure unlocks **+2%..+6% Review Quality Ceiling** and **+10..+24 Launch IP Prestige**.
   - **Tech-Ahead (`★`) Narrative Innovation**: Early-unlocked tech tags add **+3%..+7% Quality Ceiling** and **+8..+14 Launch Hype**.
   - **Bold Mashup & Narrative Controversy Risk/Reward** (e.g., *Medieval Kingdom + Android*, *Plot Twist + Tragic Sacrifice*, *Branching/Meta + Nihilistic Silence*):
     - Immediately sparks **+12..+22 Launch Hype**, a **4-Week Viral Topic Sales Surge (+10%..+18% weekly sales via `SellGame`)**, and community debate threads!
     - **Real Post-Launch Verdict**: Score **≥ 80%** → hailed as a **Cult Classic / Masterpiece Twist** (`+22` IP Prestige, `+2.5%` fans surge + green HUD Toast); Score **< 76%** → blasted as **Plot Kill / Broken Premise** (`-16` IP Prestige, `-2%` fan backlash + red HUD Toast)!
   - **Pure Gameplay Purity**: Choosing `No-Story Pure Gameplay` gives a steady **+3.5% Gameplay Quality focus** with zero controversy risk.
4. **Full Integration Across AI Press Reviews, World Context Bridge & Per-Save `VER 4` Persistence**
   - **AI Press Reviews (Both Live LLM & Offline Mode!)**: Injects your game's custom story tags, synopsis, controversy profile, and sequel lineage directly into `AiReviewEngine.BuildFullReviewPrompt` AND the built-in Offline 3-Outlet Press Review generator!
   - **`WorldContextBridge`**: Includes your studio's landmark story archive in `【行业世界状态】`.
   - **Per-Save Slot Persistence (`VER 4`)**: Stored cleanly per save slot (zero cross-save leakage; 100% backward-compatible with `VER 1–3` saves; auto-imports legacy `GameLore.json` if present!).
   - Updated all 10 language `.tsv` packs (+12 new terms, **616 entries each** + Chinese native).
   - **Live Unity QA Verified (`UnityErrors=0`, `Findings=0`, `QA_ALL_PASS`)**: Tested 2020 start + map switches, Pure Gameplay & Wild Mashup evaluations, AI prompt & offline dossier injection, `WorldContextBridge`, Cult Classic & Backlash launch verdicts, `VER 4` Save/Load round-trip, all 5 UGUI tabs, Back to Main Menu reload (zero title-screen leaks), 1976 calendar lock + real `EngineFeatures` `★` Tech-Ahead unlock, and `[StockSyncFix] READY version=0.5.4 hooks=28` intact!

### 中文

#### 重磅功能 —— 100 标签游戏剧情设定工坊与叙事数值博弈（`MGT2_SiliconEraWorld.dll` v1.3.0）
> **特别致谢**：本版本的标签组合式剧情系统与科技树提前解锁理念，基于 **NexusMods: shiqian114** 慷慨分享的 `MGT2 GameLore` 原型深度整合、全面数值化并重构为全原生 UGUI！

1. **5 槽位 × 20 精选标签（100 标签 · 320 万种剧情组合！）与全原生 UGUI 工坊**
   - 完整融入独立隔离画布 `MGT2_SiliconEra_OverlayCanvas` 下的**第 5 页签「剧情设定工坊」**（支持 **`Ctrl + Shift + G`**、顶部「硅谷纪元」快捷菜单及 NativeHub 一键进入，**彻底避免原型单键 `P` 与输入游戏名冲突的问题**）。
   - 从 50 标签扩充至 **100 个精修标签**（覆盖世界观 / 主角身份 / 核心冲突 / 叙事结构 / 结局基调），内置 **8 套题材化剧情梗概模板**、**「无剧情纯玩法」冲突自动免疫**，以及**同 IP 续作 / 重制版自动前作剧情传承**！
   - 附带**「作品剧情编年史」**视图，让 1976–2050 年开发的每一款代表作都留下清晰可追溯的故事档案。
2. **接入真实 `EngineFeatures.txt` 引擎特性研发的 `★` 领先时代解锁**
   - 彻底修正原型中推测的引擎索引，全面对照真实 `EngineFeatures.txt` 映射（如 3D 图形、开放世界 3D、环绕声、高级 AI、高级物理等），直接读取玩家真实研发完成状态（`engineFeatures_UNLOCK && RES_POINTS_LEFT <= 0`）。
   - 只要抢先研发对应引擎技术，即可提前数年解锁未来前沿标签并点亮 **`★ 科技领先`** 徽章与先驱加成！
3. **真实平衡的叙事数值与风险博弈机制（告别纯装饰！）**
   - **经典黄金契合**：世界观、主角、冲突与结构高度咬合 → 品质上限 **`+2%..+6%`**，发售 IP 声望 **`+10..+24`**。
   - **科技领先叙事（`★`）**：每启用一项靠研发提前解锁的前沿标签 → 品质上限 **`+3%..+7%`**，发售热度 **`+8..+14`**。
   - **破格跨界混搭 / 高争议剧情博弈**（如「中世纪王国 + 仿生人」「反转真相 + 悲壮牺牲」「多结局/元叙事 + 虚无沉默」）：
     - 自带强话题流量：发售热度 **`+12..+22`** + **发售首月 4 周话题销量飙升（`+10%..+18%`，接入 `SellGame` 真实销量链路）** + 自动引爆社区讨论帖！
     - **发售口碑两极裁决**：综合评分 **≥ 80%** 封神破格（IP **`+22`**、粉丝暴涨 + 绿色 HUD 捷报）；综合评分 **< 76%** 遭「剧情杀 / 设定割裂」反噬（IP **`-16`**、掉粉 + 红色 HUD 预警）！
   - **纯正玩法至上**：选择「无剧情纯玩法」可稳定获得 **`+3.5%` 玩法品质专注加成**，零争议风险。
4. **全系统打通：AI 深度评测 + 世界桥接 + 分存档 `VER 4` 持久化**
   - **同时接入实时 AI 大模型与默认离线三媒体评测**：无论是否配置 API Key，媒体与玩家点评都会直接结合你为本作挑选的世界观、反转、跨界混搭与争议度发声！
   - **接入 `WorldContextBridge`**：自动将工作室代表作剧情档案汇总至 `【行业世界状态】`。
   - **分槽位存档持久化（`VER 4`）**：彻底解决原型全局 JSON 跨存档串档问题，向下 100% 兼容 `VER 1–3` 旧档，并自动兼容导入旧版 `GameLore.json`！
   - 全部 10 套语言包同步更新（每套 **616 条** + 简体中文原生）；**实机 Unity 全流程 QA 零报错通过（`UnityErrors=0, Findings=0, QA_ALL_PASS`）**，联机股票 `[StockSyncFix] READY version=0.5.4 hooks=28` 完整无损！

---

## v1.2.2 (2026-12-09) — Full-Plugin Stability & Scene-Reload Hardening Update
## v1.2.2 (2026-12-09) — 全插件稳定性加固与返回主菜单重载修复更新

### English

#### Bug Fixes & Hardening (`MGT2_SiliconEraWorld.dll` v1.2.2 · `MGT2_SiliconEraOps.dll` v1.1.3 · `MGT2_SiliconEraBalance.dll` v1.0.4)
1. **Fixed HUD Alert Pill / Toast Leaking onto Title Screen after "Back to Main Menu" + Complete Vanilla Canvas Decoupling**:
   - **Root Cause**: Returning to the Title Screen (`Menu_BackToMainMenu.BUTTON_Yes() -> SceneManager.LoadScene`) left stale pending-event / blitz state active before a new game started, causing the `WorldAlertHud` pending pill to appear right on top of the Title / New Game screen.
   - **Fix**: Moved `NativeWorldHubWindow` and `WorldAlertHud` onto our 100% isolated `MGT2_SiliconEra_OverlayCanvas` (`sortingOrder = 55`), and moved `NativeOpsHubWindow` onto its own isolated `MGT2_SiliconEra_OpsCanvas` (`sortingOrder = 56`)—**ZERO child objects are ever added to vanilla `CanvasInGameMenu`!** Gated `WorldAlertHud.Tick()` / `ShowToast()` strictly on active gameplay, and subscribed all 3 plugins to `SceneManager.sceneLoaded` to cleanly hide overlays and reset stale scene references.
2. **Hardened Async LLM Review Queue Across Save Switches (`SessionGeneration` + Main-Thread ID Allocation)**:
   - Added a session generation guard to `AiReviewEngine` so any in-flight background LLM response from a previous save is cleanly discarded after `Back to Main Menu`, `InitNewGame`, or `Load`, and moved `WorldState.AllocId()` onto the Unity main thread inside `DrainQueues()`.
3. **Eliminated All Remaining Unsafe `mainScript.AddFans()` & `sellsPerWeek[0]` Calls (26 Call Sites)**:
   - Replaced all 26 raw `mS.AddFans(...)` calls across `PatentAndIpEngine`, `IndustryEventsEngine`, `LivingWorldAndAiEngine`, `SubsidiaryOpsEngine`, and `CrowdfundingEngine` with bounds-checked `SafeAddFans(...)`, preventing `IndexOutOfRangeException` on uninitialized `genres_FANS` arrays.
   - Guarded `g.sellsPerWeek[0]` inside `LivingWorldAndAiEngine.TriggerRivalBlitz` with `SafeLatestWeekSales(g)`.
4. **Hardened `EscapeKeyGuard` Frame-Order Handling for All UGUI Windows**:
   - Added lightweight O(1) static-bool frame tracking (`TrackUguiState`) so closing `NativeLanguageWindow` or `HardwareNativeUI` with `ESC` never accidentally triggers the vanilla Pause Menu on the same frame regardless of Unity script execution order, and cleared cached `ModWindowProbe` instances on scene reload.
5. **Fixed Stale Session Caches in `MGT2_SiliconEraBalance` & Added Lifecycle `try/catch` in `MGT2_SiliconEraOps`**:
   - Cleared `_marketCapById`, `_cachedMarketStamp`, and `_qualityBoostApplied` on `InitNewGame`, `Load`, and `SceneManager.sceneLoaded` so switching saves on the same calendar date never reuses stale valuations or skips AI/GPU quality bonuses.
   - Wrapped `SiliconEraOpsPlugin.Postfix_InitNewGame`, `Postfix_Save`, and `Postfix_Load` in defensive `try/catch`.
6. **Verified End-to-End in Live Unity Stress QA**:
   - Automated full stress test covering **2020 Start Year + Multi-Map Switch -> ALL 6 injected vanilla popups verified -> 8 weekly ticks + Dynamic Event + Toast -> Back to Main Menu (`SceneManager.LoadScene`) -> Title Screen clean (`dock=False, toast=False, pill=False`) -> 2nd New Game (1976) -> all mod windows open cleanly** with **0 findings** and `[StockSyncFix] READY version=0.5.4 hooks=28` intact!

### 中文

#### 全插件稳定性修复与防御性加固（`MGT2_SiliconEraWorld.dll` v1.2.2 · `MGT2_SiliconEraOps.dll` v1.1.3 · `MGT2_SiliconEraBalance.dll` v1.0.4）
1. **彻底修复「返回主菜单」后行业事件提示胶囊残留到主标题界面的 Bug + 全模组窗口与原版画布完全隔离**：
   - **根因**：点击「返回主菜单」（`Menu_BackToMainMenu` → `SceneManager.LoadScene`）重载场景后，旧局残留的待处理事件会导致 `WorldAlertHud` 胶囊直接显示在主标题/开新档界面上。
   - **修复**：将 `NativeWorldHubWindow` 与 `WorldAlertHud` 整体迁入完全独立的 `MGT2_SiliconEra_OverlayCanvas`，同时将 `NativeOpsHubWindow` 迁入独立 `MGT2_SiliconEra_OpsCanvas`——**不再向原版 `CanvasInGameMenu` 添加任何子物体！** 严格限定 HUD 推送与胶囊仅在局内正式游玩时显示，并在全部 3 个插件中监听 `SceneManager.sceneLoaded`，返回主菜单瞬间自动清理隐藏所有悬浮层与旧场景引用。
2. **修复异步 AI 大模型评测跨存档串流与线程安全隐患**：
   - 为 `AiReviewEngine` 增加 `SessionGeneration` 会话代数校验与主线程 ID 分配，玩家在 AI 后台生成评测期间返回主菜单或切换存档时，旧存档的异步返回会被自动丢弃，绝不串档或弹错弹窗。
3. **全面替换 26 处未保护的 `mS.AddFans(...)` 与数组越界风险**：
   - 将 `World` 与 `Ops` 两个插件中剩余全部 26 处直接调用 `mS.AddFans(...)` 统一升级为带边界保护的 `SafeAddFans(...)`，彻底杜绝 `genres_FANS` 未初始化或类型索引异常导致的 `IndexOutOfRangeException`；同时为宿敌狙击中的 `g.sellsPerWeek[0]` 增加空值与长度保护。
4. **加固 `EscapeKeyGuard` 跨插件同帧关闭顺序兼容**：
   - 新增 O(1) 轻量帧状态追踪，避免在 `NativeLanguageWindow`（语言选择）或 `HardwareNativeUI` 按 `ESC` 关闭的同一帧因脚本执行顺序差异误弹出原版暂停菜单，并在场景重载时自动清空旧实例缓存。
5. **修复 `MGT2_SiliconEraBalance` 跨局缓存未清空问题 & 加固 `MGT2_SiliconEraOps` 生命周期钩子**：
   - 在 `InitNewGame`、`Load` 与 `SceneManager.sceneLoaded` 时自动清空市值缓存 `_marketCapById` 与品质加成去重表 `_qualityBoostApplied`，避免同日期开新档/读档复用旧局估值或漏加 AI/显卡品质加成；并为 `Ops` 插件的新档/存读档钩子补全 `try/catch` 隔离。
6. **实机压力回归测试全部通过**：
   - 已自动实机跑通「2020 开档 + 多次切换地图 → 6 个原版窗口注入按钮全部实测验证 → 8 周推进触发事件与推送 → 返回主菜单重载场景（主界面 0 残留胶囊/弹窗）→ 二次开 1976 新档并正常打开全部模组窗口」，**0 问题**，联机股票 `[StockSyncFix] READY version=0.5.4 hooks=28` 完整无损！

---

## v1.2.1 (2026-12-09) — Critical Hotfix: Fixed New Game Map Selection Double-UI & Freeze Bug
## v1.2.1 (2026-12-09) — 紧急热修：彻底修复开新档选地图出现两层界面并卡死的严重 Bug

### English

#### Critical Bug Fix (`MGT2_SiliconEraWorld.dll` v1.2.1)
- **Fixed New Game Map Selection Double-UI / Freeze (`Transform child out of bounds`)**:
  - **Root Cause**: In v1.1.2–v1.2.0, `SiliconEraDockAndHubBridge` injected `MGT2_SiliconEra_TopBtn` directly as a child of vanilla `GUI_MainButtons` during `InitNewGame`, which caused a `Transform child out of bounds` exception inside `Menu_NewGameSettings.BUTTON_OK() -> InitStartjahr() -> unlockScript.CheckUnlock()`, aborting the New Game transition before closing the Map Selection screen so a second click stacked two map/UI layers and froze controls.
  - **Fix**: Removed ALL modifications to vanilla `GUI_MainButtons` and `CanvasInGameMenu` child hierarchies! The **Silicon Era (`硅谷纪元`)** quick-launch pill and 5-button launcher now render on their own **100% isolated `MGT2_SiliconEra_OverlayCanvas`**, stay completely hidden on Title / New Game / CEO / Map Selection screens, and appear cleanly only once active gameplay starts.
  - Added defensive `try/catch` guards around `Postfix_InitNewGame` and `Postfix_Load`.
  - **Verified End-to-End in Live Unity QA**: Ran the full automated New Game flow (*Title -> New Game -> Company -> CEO -> switch maps 3 times -> Start Game*) with **0 errors**, all startup/map menus closing cleanly on the first click, zero children leaked into `GUI_MainButtons`, `EscapeKeyGuard` active, and `[StockSyncFix] READY version=0.5.4 hooks=28` intact!

### 中文

#### 严重 Bug 紧急修复（`MGT2_SiliconEraWorld.dll` v1.2.1）
- **彻底修复开新档选地图时出现两层界面、再次点击导致 UI 卡死无法游玩的问题**：
  - **根因定位**：`v1.1.2–v1.2.0` 在 `InitNewGame` 阶段向原版 `GUI_MainButtons` 内直接注入了子物体 `MGT2_SiliconEra_TopBtn`，导致随后的 `Menu_NewGameSettings.BUTTON_OK() -> InitStartjahr() -> unlockScript.CheckUnlock()` 触发 `Transform child out of bounds` 异常中断，地图选择界面未能关闭；玩家再次点击确认时便会叠加两层地图与界面导致卡死。
  - **彻底修复**：全面移除对原版 `GUI_MainButtons` 与 `CanvasInGameMenu` 子节点结构的任何修改！**「硅谷纪元」**快捷胶囊与 5 项功能菜单现改由**完全独立的 `MGT2_SiliconEra_OverlayCanvas`** 渲染，在主菜单、创建公司、创建 CEO 与选地图界面完全隐藏，仅在正式进入局内游戏后自动显示；同时为 `Postfix_InitNewGame` 与 `Postfix_Load` 加上防御性异常隔离。
  - **实机全流程 QA 验证**：已实机自动化跑完「主菜单 → 新游戏 → 公司 → CEO → 多次切换地图 → 确认开局」全流程，**0 报错**，开局后所有新游戏/选图菜单一次关闭干净，独立快捷胶囊正常显示，`EscapeKeyGuard` 与联机股票 `[StockSyncFix] READY version=0.5.4 hooks=28` 完整无损！

---

## v1.2.0 (2026-12-09) — Living-World AI Press Review & Context Bridge Expansion (Integrated with shiqian114)
## v1.2.0 (2026-12-09) — 行业生态 AI 时代深度评测与世界桥接大更新（整合 shiqian114 桥接原型）

### English

#### Major Feature — Era-Locked, World-Context-Aware AI Press & Community Review Engine (`MGT2_SiliconEraWorld.dll` v1.2.0)
> **Special Credits**: Deeply integrated and expanded from the Living World Bridge prototype & era-accurate review prompt engineering generously contributed by **NexusMods: shiqian114**!

1. **Built-In Living World Context Bridge (`WorldContextBridge`) + Public API**
   - Dynamically synthesizes a token-budgeted **`【行业世界状态】`** snapshot covering your **active Rival Sales Blitzes & Counter-Crushes**, **top extreme Rival Studios (relations & agendas)**, **active Game Patents**, **recent Award Lobbying / Bribery Scandals**, **active Dynamic Events**, and **newest Community Buzz** (fixed newest-first ordering!).
   - Exposes clean `public static` in-memory APIs (`WorldContextBridge.GetCurrentWorldContext()`, `GetEraTechBenchmark(year)`, `GetHistoricalMilestoneContext(year)`, `AiReviewEngine.BuildFullReviewPrompt(...)`) for zero-disk-IO cross-plugin integration.
   - **Backward-Compatible Safe External `AI_GameDesc` Bridge**: If you also have `mods/AI_GameDesc` installed, automatically exports `world_context.txt` and safely syncs `【行业世界状态】` into `ai_config.json` on weekly/launch events using atomic writes, `.siliconera.bak` auto-backup, and a **strict recursive-descent JSON syntax validator** (never corrupts config files!).
2. **Built-In 1952–2025 Era Tech & Historical Milestone Knowledge Base (`EraKnowledgeBase`)**
   - Ships with a complete **1976–2025 year-by-year graphics & platform benchmark table** plus curated **1952–2024 gaming history milestones** strictly filtered to `Year <= releaseYear`—so a 1996 review compares your game against *Super Mario 64*, *Quake*, and *Resident Evil*, with zero future spoilers!
   - Computes your **Studio Track Record & Franchise Lineage** (recent average score, hot streak vs. slump, same-IP predecessor scores, proprietary engine mastery tier, and qualitative strengths/weaknesses without leaking raw sub-score numbers).
3. **3-Outlet Diverging Press + 5-Player Review Dossiers (Works Both Offline & Live LLM!)**
   - **Zero-Latency World-Aware Offline Mode (Default)**: Automatically generates an era-authentic 3-outlet press & player review dossier on every launch (with era-appropriate fictional outlets like *Pixel & Current* in the 1980s vs. *Silicon Valley Game Research* in the 2020s) that genuinely references active rival blitzes, bribery scandals, rival feuds, patent moats, and proprietary engine mastery!
   - **Optional Live Async LLM Mode (`F1` → `mgt2.siliconeraworld.cfg`)**: Enable `EnableLiveLlmReviews = true` with **DeepSeek, OpenAI, local Ollama, or any OpenAI-compatible API** (now with **TLS 1.2** enabled on Unity Mono + configurable `Temperature`, `MaxTokens`, `TimeoutSeconds`). Generates vivid **3 diverging media outlets (`>= 8` pt spread) + 5 distinct player personas + Trailblazer/Innovation verdict (`|||`)** in your active game language on background threads (zero FPS impact!).
4. **Upgraded Tab 0 In-Game AI Press Control Bar & Persistent Review Dossiers (`VER 3` Saves)**
   - Right inside **`Ctrl + Shift + W` → Tab 0**: 1-click **"Generate Deep Review (Latest Game)"**, inline **"Preview Live World Context for AI"**, **"Test AI API Connection"**, and expandable/collapsible **Era-Locked Deep Launch Review Dossiers** persisted per save slot (`VER 3`, 100% backward-compatible with v1.1.x saves!).
   - Updated all 10 language `.tsv` packs (+10 new terms, **604 entries each** + Chinese native); live Unity QA passed 100% with 0 errors and intact `[StockSyncFix] READY version=0.5.4 hooks=28`.

### 中文

#### 重磅功能 —— 行业生态感知 AI 时代深度评测与世界桥接体系（`MGT2_SiliconEraWorld.dll` v1.2.0）
> **特别致谢**：本版本的行业世界上下文桥接、时代锁定三媒体分歧评测提示词与 1952–2025 游戏史技术年表，基于 **NexusMods: shiqian114** 慷慨分享的 `AI评测桥接原型` 深度整合与重构升级！

1. **内置 Living World 行业世界桥接（`WorldContextBridge`）与公开内存接口**
   - 自动汇总并控制 token 长度，生成实时 **`【行业世界状态】`** 上下文：涵盖**宿敌销量狙击/口碑反杀战况、头部极端关系大厂与野心、玩家有效专利、评奖公关与贿赂丑闻、进行中的行业事件**以及**最新社区热议**（按最新优先排序）。
   - 向外部模组暴露干净的 `public static` 内存接口，零写盘零反射开销。
   - **原生兼容外部 `AI_GameDesc`（安全加固版）**：若玩家同时安装了 `mods/AI_GameDesc`，将在每周/发售节点自动导出纯文本 `world_context.txt`，并使用**首次 `.siliconera.bak` 备份 + 严格递归下降 JSON 语法校验 + 原子替换写入**安全同步 `ai_config.json`，彻底杜绝写坏配置的风险！
2. **内置 1952–2025 时代技术基准与游戏史里程碑库（`EraKnowledgeBase`）**
   - 内置逐年 **1976–2025 画面/硬件主流基准年表**与 **1952–2024 里程碑名作库**，严格按 `年份 ≤ 发售年` 过滤——1996 年的媒体只会把你的新作与《马力欧 64》《雷神之锤》《生化危机》横向对比，绝不剧透未来游戏史！
   - 自动提炼**工作室历史均分走势（回暖/滑坡/延续）、同 IP 前作口碑、私有自研引擎阶段**及玩法/画面/音效相对长短板。
3. **三家立场分歧媒体 + 五类玩家口碑特刊（离线增强 & 实时大模型双模式！）**
   - **默认离线世界感知模式（零配置零延迟）**：无需 API Key，每款新作发售自动生成符合所属年代气质的三家虚构媒体短评与玩家口碑，并真实结合当前宿敌狙击、贿赂丑闻、独家专利与引擎精通度发声！
   - **可选实时 AI 大模型模式（`F1` → `mgt2.siliconeraworld.cfg`）**：开启 `EnableLiveLlmReviews = true` 并填写 **DeepSeek / OpenAI / 本地 Ollama** 等任意 OpenAI 兼容接口（新增 **TLS 1.2** 兼容与 `Temperature` / `MaxTokens` / `TimeoutSeconds` 配置项），后台异步生成**尖刻小报 / 权威大刊 / 玩家社区三家分歧评鉴 + 5 位不同身份玩家短评 + 开创性判定（`|||`）**，自动匹配当前 11 国游戏语言，绝不卡帧！
4. **Tab 0 评测特刊与快捷调试栏升级（`VER 3` 存档）**
   - 在 `Ctrl + Shift + W` →「社区与媒体热评」顶部新增三大一键功能：**「为最新发售游戏生成深度评测」**、**「预览注入 AI 的行业世界状态」**（游戏内直接查看，无需翻日志）、**「测试 AI 接口连通性」**；支持展开/收起阅读历代作品的**时代深度首发评测特刊**并分槽位持久化保存（向下兼容旧版存档）。
   - 全部 10 套翻译包同步新增 10 条词条（每套达 **604 条** + 简体中文原生），实机 Unity QA 全部通过，0 报错、`[StockSyncFix] READY version=0.5.4 hooks=28` 完整无损。

---

## v1.1.2 (2026-12-09) — Hotfix: Fixed ESC Pause/Main Menu Hijack & Added Visible UI Entry Buttons Everywhere
## v1.1.2 (2026-12-09) — 紧急修复：修复 ESC 键无法打开暂停/主菜单，全面修复并新增所有功能的可见界面按钮

### English

#### Critical Bug Fixes (`MGT2_SiliconEraWorld.dll` v1.1.2 & `MGT2_SiliconEraOps.dll` v1.1.2)
1. **Fixed `ESC` Key Hijack Blocking the Vanilla Pause / Return to Main Menu Screen (`EscapeKeyGuard`)**
   - Diagnosed a root-cause bug in legacy `MenuPresentation.dll`: `MenuPresentation.ShortcutDown(KeyCode.Escape)` unconditionally set `modOwnsEscape = true` even when zero mod windows were open, causing vanilla `GUI_Main.Update()` to never receive `KeyCode.Escape`.
   - Added `EscapeKeyGuard` (zero per-frame overhead, runs only on `ESC` tap): clears `modOwnsEscape` whenever no mod window is open so pressing `ESC` **always closes vanilla dialogs and opens the Pause / Save / Main Menu cleanly**—while still consuming that single `ESC` press cleanly when closing any open mod window!
2. **Fixed Missing In-Window Buttons Inside All 6 Vanilla Menus (`WindowMain` / `Menue` Placement)**
   - Vanilla MGT2 popups mount their actual visible dialog frame inside child `WindowMain` or `Menue` (while the root component is a full-screen overlay). Both `MGT2_SiliconEraOps.dll` and `MGT2_SiliconEraWorld.dll` now inject their buttons directly onto the popup's visible `WindowMain` / `Menue` header bar right next to the close button (`Subsidiary Ops`, `Crowdfunding`, `Living World & Rivals`, `Patents & IP`).
3. **Added Dedicated Top-Bar "Silicon Era" Quick-Launcher + NativeHub "Mod" Menu Integration (`SiliconEraDockAndHubBridge`)**
   - Injected a sleek native **`Silicon Era` (`硅谷纪元`)** button directly into the main in-game toolbar (`GUI_MainButtons` `HorizontalLayoutGroup`) for 1-click mouse access to **Living World Hub**, **Patents/Engines/Awards**, **Subsidiary Ops**, **Custom Crowdfunding**, and the **11-Language Switcher**—no hotkeys required!
   - Also added a **`Silicon Era World & Ops`** button row inside the existing top-bar **Mod (`模组`)** Command Center panel (`MGT2_NativeHub`).
   - Added **+7 new quick-launcher UI terms** across all 10 language `.tsv` packs (594 entries each + Chinese native), verified in live Unity QA with 0 errors and intact `[StockSyncFix] READY version=0.5.4 hooks=28`.

### 中文

#### 关键修复与体验优化（`MGT2_SiliconEraWorld.dll` v1.1.2 & `MGT2_SiliconEraOps.dll` v1.1.2）
1. **彻底修复 `ESC` 键被占用导致无法打开游戏暂停/返回主菜单的问题（`EscapeKeyGuard`）**
   - 定位到根因为旧版 `MenuPresentation.dll` 中的 `ShortcutDown(KeyCode.Escape)` 即使在**没有任何模组窗口打开**的情况下，也会无条件把 `modOwnsEscape` 设为 `true`，导致原版 `GUI_Main` 永远收不到 `ESC` 键。
   - 新增 `EscapeKeyGuard`（仅在按下 `ESC` 当帧触发，零帧率开销）：当所有模组窗口都已关闭时立即释放 `ESC` 给原版游戏，**按下 `ESC` 随时可正常关闭原版弹窗或打开暂停/保存/返回主菜单界面**；当任意模组窗口打开时，按 `ESC` 仍仅关闭当前模组窗口而不会同时弹出暂停菜单。
2. **修复原版 6 个弹窗中按钮不可见的问题（精准挂载至 `WindowMain` / `Menue` 对话框标题栏）**
   - 原版子公司、市场营销、发行商列表、我的 IP 与 IP 交易弹窗的根节点是全屏遮罩，实际可见弹窗位于子节点 `WindowMain` 或 `Menue` 下；现已在 `MGT2_SiliconEraOps.dll` 与 `MGT2_SiliconEraWorld.dll` 中统一精准挂载至各弹窗可见标题栏右上角关闭按钮旁，打开即见、一键直达。
3. **新增顶部主工具栏常驻「硅谷纪元」快捷按钮 + 接入「模组」总控面板（`SiliconEraDockAndHubBridge`）**
   - 在游戏内主工具栏（`GUI_MainButtons`）直接加入原生**「硅谷纪元」**按钮，鼠标一点即可展开快捷菜单直达**行业生态中心 / 专利引擎评奖 / 子公司主动运营 / 自定义众筹 / 11 国语言切换**，无需死记快捷键。
   - 同时在原有顶部栏**「模组」**按钮打开的经营面板中新增**「硅谷纪元生态与经营」**快捷入口行。
   - 同步更新全部 10 套语言包（+7 条，每套达 594 条 + 简体中文原生），实机 Unity QA 全部通过，0 报错、`[StockSyncFix] READY version=0.5.4 hooks=28` 完整无损。

---

## v1.1.1 (2026-12-09) — Interconnected Systems Phase 1: Floating HUD Alerts, Rival Sales Blitz & Counter-Crush, Proprietary Engine Tradeoffs & Award Lobbying Backlash
## v1.1.1 (2026-12-09) — 系统联动第一弹：悬浮 HUD 事件推送、宿敌真实销量狙击与口碑反杀、自研引擎磨合/精通权衡与评奖贿赂反噬

### English

#### Interconnected World & Management Upgrades (`MGT2_SiliconEraWorld.dll` v1.1.1)
1. **Floating Screen-Level HUD Alert Banner & Persistent Pending-Event Pill (`WorldAlertHud`)**
   - You will never miss Dynamic Industry Events, Rival Sales Blitzes, Quality Counter-Crushes, Engine Mastery milestones, or Award Scandals even without opening `Ctrl + Shift + W`.
   - Clicking the top-center toast banner (or the compact persistent pending-action pill) jumps straight to the relevant tab inside the Living World Hub. Can be toggled anytime in `F1` (`EnableFloatingHudAlerts`).
2. **Upgraded Rival Sales Blitzes + Quality Counter-Crush + News Broadcasts**
   - Hostile rivals (`Relation <= -30`) now launch a **real 8-week weekly sales blitz (`-22%` to `-32%` actual weekly unit/revenue suppression + `-12` hype)** on your active market title via native `gameScript.SellGame()` integration (no double-accounting, 100% chart & stock compatible).
   - **Quality Counter-Crush**: If your game's review score beats the rival's quality bar by **`>= 4` points**, the blitz backfires spectacularly—triggering a **+22% to +35% weekly sales surge for 8 weeks**, `+15` hype, bonus fans, and a rival morale shock!
   - Every blitz and counter-crush now broadcasts via **BOTH vanilla Left News headlines** (`"[Rival Blitz] <Rival> is targeting your <Game>!"`) **and the Floating HUD Banner**, plus a live battle tracker at the top of Tab 2.
3. **In-House Proprietary Engine Onboarding Curve vs. Mastery Tradeoff**
   - **Private in-house engines** (`ownerID == myID && !sellEngine`) now carry a real engineering tradeoff:
     - **Games 0–1 (Onboarding & Ramp-Up)**: Slower dev speed (`-14%` / `-7%`) and higher bug generation (`+28%` / `+14%`) while your team learns the proprietary architecture.
     - **Game 2 (Stabilized)**: Penalties disappear (`0%`), unlocking `+2%` quality ceiling.
     - **Games 3–5+ (Proprietary Mastery)**: Faster dev speed (`+6%` to `+15%`), fewer bugs (`-15%` to `-22%`), and **`+4%` to `+10%` exclusive quality ceiling edge**!
   - **Third-party engines and publicly sold engines (`sellEngine == true`)** remain completely neutral (zero onboarding penalty, zero exclusive proprietary bonus). Existing saves automatically backfill familiarity from already-shipped titles!
4. **Annual Mad Games Awards Lobbying & Bribery Scandal Backlash**
   - Inside Tab 1 (`Patents, Engines & Awards`), spend era-scaled cash to lobby the annual jury for eligible released games—genuinely boosting `reviewTotal`, `reviewGrafik`, and `reviewSound` nomination/winning weights during `Menu_Awards.Init()` (restored immediately afterward).
   - **Real Bribery Backlash**: Lobbying a low-scoring title (`< 80%`) carries a **52%–88% scandal risk** (`+15%` higher if it actually wins an award!)—leaking the payoff triggers **`-8%` to `-20%` fan loss**, **`-40` to `-100` IP prestige damage**, **`-20` respect from Prestige Auteur & Indie Purist rivals**, a red HUD scandal alert, and a viral community roast thread!
5. **11-Language Pack Sync & Technical Polish**
   - Added **+39 new UI terms** across all 10 language packs (`587` UI entries × 10 languages + Chinese native), fixed `Menu_IpHandelMain.Start` native button injection (`12/12` hooks active), added `SafeAddFans` bounds protection, and verified full `VER 2` backward-compatible save/load round-trips with zero errors and intact `[StockSyncFix] READY version=0.5.4 hooks=28`.

### 中文

#### 系统深度联动升级（`MGT2_SiliconEraWorld.dll` v1.1.1）
1. **全局悬浮 HUD 事件推送横幅 + 待处理胶囊提示（`WorldAlertHud`）**
   - 无需手动打开 `Ctrl + Shift + W`，每当爆发**动态行业事件、宿敌销量狙击、口碑反杀、引擎精通突破或评奖丑闻**，屏幕上方都会弹出非侵入式悬浮通知条；点击横幅或常驻待处理胶囊即可直达对应标签页（可在 `F1` 中随时开关 `EnableFloatingHudAlerts`）。
2. **宿敌狙击全面重做：真实 8 周销量乘区 + 口碑反杀 + 双通道新闻播报**
   - 宿敌（关系 ≤ -30）不再只是象征性扣 8 点热度，而是直接接入原版 `gameScript.SellGame()` 销量链路，对你在售大作发动 **8 周真实周销量压制（-22% ~ -32%，热度 -12）**（销量、营收、榜单与库存完全一致，零重复记账）。
   - **口碑反杀机制**：若你的作品媒体评分高于宿敌质量标杆 **≥ 4 分**，对方狙击将彻底反噬——触发持续 **8 周的周销量暴涨（+22% ~ +35%）**、热度 +15、跨圈层增粉并震荡对手营销部门！
   - 狙击与反杀将同时推送**原版左侧头条新闻**（`「【宿敌狙击】<宿敌> 正在狙击你的《<游戏>》！」`）与**顶部悬浮 HUD 横幅**，并在「行业宿敌与狙击」页顶部实时展示战况倍率。
3. **自研引擎权衡：前期磨合代价 vs 后期私有精通护城河**
   - **私有不对外出售的自研引擎**（`ownerID == myID && !sellEngine`）现在具备真实研发权衡：
     - **第 0~1 作（磨合期 / 成长期）**：团队尚在摸索新架构，开发速度变慢（`-14%` / `-7%`）、Bug 产生变多（`+28%` / `+14%`）；
     - **第 2 作（稳定期）**：惩罚归零，解锁 `+2%` 品质上限；
     - **第 3~5+ 作（精通期 / 护城河）**：研发提速（`+6% ~ +15%`）、Bug 骤减（`-15% ~ -22%`），并获得 **`+4% ~ +10%` 独家品质上限加成**！
   - **第三方商用引擎**与**你公开对外出售的自研引擎**（`sellEngine == true`）保持完全中性（无磨合惩罚，也无私有护城河加成）。旧存档会自动统计已发售作品数来无缝衔接熟练度！
4. **年度游戏大赏公关游说与贿赂丑闻反噬**
   - 在 `Ctrl + Shift + W` →「专利、引擎与评奖」页中，可为本年度待参评作品投入公关经费，在 `Menu_Awards.Init()` 年度评奖结算瞬间真实提升提名与夺奖权重（结算后立即还原原始评分）。
   - **真实贿赂反噬**：口碑过硬（≥ 85%）稳健造势零反噬；但若给低分作品（< 80%）强行花钱买奖，将面临 **52% ~ 88%（夺奖更 +15%）**的黑幕曝光风险——一旦实锤将引爆**掉粉 -8% ~ -20%、IP 声望受损 -40 ~ -100、匠心口碑派与独立硬核派大厂关系暴跌 -20**，并触发红色丑闻弹窗与全网炎上热帖！
5. **11 国语言同步与细节加固**
   - 10 套翻译包同步新增 **39 条 v1.1.1 界面词条**（每套达 587 条 + 原生简体中文），补齐 `Menu_IpHandelMain.Start` 原生入口注入（12/12 Hook 全激活），加固 `SafeAddFans` 边界保护，存档格式升级至向下兼容的 `VER 2`，实机 QA 全链路 0 报错、`[StockSyncFix] READY version=0.5.4 hooks=28` 完整无损。

---

## v1.1.0 (2026-12-08) — Living World Expansion: Game Patents, IP Crossovers, Dynamic Events & Living Rivals / Community
## v1.1.0 (2026-12-08) — 行业生态大扩展：游戏专利局、IP 跨厂联动、抉择型随机事件与鲜活宿敌/玩家社区

### English

#### New Expansion — Silicon Era Living World Hub (`MGT2_SiliconEraWorld.dll` · `Ctrl + Shift + W`)
Built in 100% Native Unity UGUI with native entry buttons inside vanilla Publisher & IP windows, per-save persistence (`BepInEx/config/SiliconEraWorld_Saves/`), full 11-language localization, and zero per-frame scene scans:

1. **Game Patent Office (Open Licensing vs. Exclusive Quality Moats & Disputes)**
   - File original patents across **4 strategic domains** (Gameplay Mechanics, Graphics Rendering, Online/AI Middleware, Hardware Controls; 12-year term).
   - Switch any patent anytime between **Open Licensing** (earn recurring weekly royalties as rival studios adopt your tech) and **Exclusive Moat** (gives your own games up to **+14% quality edge** and unlocks **Patent Enforcement Lawsuits** for multi-million settlements—with real rival-hostility & community backlash tradeoffs!).
2. **IP Licensing & Cross-Studio Crossovers**
   - Leverage flagship IPs (`IP Prestige >= 80`) across **3 strategic deal tracks**:
     - **Cross-Studio Crossover (16 Weeks)**: Pitch joint collaborations to real rival studios—**rivals with hostile relations (`< -20`) publicly reject your pitch**, while friendly/neutral partners sign for upfront fees, weekly revenue share, IP prestige (`+28`), and cross-genre fans!
     - **Anime / Film Adaptation (20 Weeks)**: High upfront fees & royalties with real adaptation-quality risk/reward.
     - **Hardware & Global Merch Co-Brand (24 Weeks)**: Steady long-term licensing income & IP growth.
3. **Choice-Driven Dynamic Industry Random Events**
   - Every 9–15 weeks, executive dilemmas erupt (*Viral Streamer Craze*, *Rival Talent Poaching Raid*, *Antitrust Inquiry*, *Leaked Gameplay Build*, *Patent Troll Ambush*, *Rival CEO Public Taunt*, *Retro Revival Boom*, *Indie Showcase Sponsorship*)—each with **3 strategic choices** affecting cash, fans, hype, IP prestige, and rival relations.
4. **Living Rival Studios (Distinct Personalities, Tastes & Agendas)**
   - Up to 20 major unlocked rival studios receive persistent **Personalities** (*Prestige Auteur*, *Blockbuster Titan*, *Hardware Warlord*, *Live-Service Mogul*, *Indie Purist*), live **Agendas**, and **Relations (`-100..+100`)**.
   - Rivals genuinely judge and react to your launches, launch autonomous counter-marketing blitzes when hostile (`<= -35`), endorse your studio when allied (`>= +45`), and make **independent headlines** when *they* ship hits or flops so the world no longer revolves solely around the player!
   - Includes **Executive Diplomacy** (*Friendly Summit* / *Public Rivalry*).
5. **Live Player Community, Press Reviews & Optional Async LLM Integration (BYOK)**
   - Every major launch generates instant, zero-latency **Press Verdicts**, **Rival Executive Reactions**, and **Player Community Forum Threads** offline out of the box.
   - **Optional Live LLM Mode (`F1` -> `mgt2.siliconeraworld.cfg`)**: Enable `EnableLiveLlmReviews = true` and point `ApiEndpoint` to any **OpenAI-compatible API** or **local Ollama** (`http://localhost:11434/v1/chat/completions`) to receive live AI-generated press & community commentary in your active language—running strictly asynchronously on background threads so FPS is never impacted!

### 中文

#### 重磅扩展 —— 行业生态中心（`MGT2_SiliconEraWorld.dll` · `Ctrl + Shift + W`）
100% 原生 Unity UGUI（同时在原版「发行商列表」与「我的 IP / IP 交易」界面内置入口按钮），分槽位独立存档（`BepInEx/config/SiliconEraWorld_Saves/`），11 国语言全覆盖，零每帧全场景扫描：

1. **游戏专利局（开放授权版税 vs 独家封锁护城河 & 专利诉讼）**
   - 可在**玩法机制 / 图形渲染 / 联机与 AI / 硬件交互**四大领域申请原创游戏专利（有效期 12 年）。
   - 支持随时切换**「开放授权」**（按周收取全行业授权版税）与**「独家封锁护城河」**（为自家新作提供最高 **+14% 品质加成**，并可发起**专利维权诉讼**赢取巨额赔偿——同时需权衡大厂敌意与社区争议！）。
2. **IP 授权与跨厂联动合作**
   - 旗下旗舰 IP（声望 ≥ 80）可开展三大商业合作：
     - **跨厂联动企划（16 周）**：向外部大厂发起联动——**敌对宿敌（关系 < -20）会公开拒绝你的提案**；友好/中立大厂签约后立即支付首付 + 持续分成，并提升 IP 声望（+28）与跨圈层粉丝！
     - **影视动画改编授权（20 周）**：高额版权首付与周版税，伴随改编爆红或口碑遇冷的真实博弈。
     - **硬件与周边全球联名（24 周）**：稳定长线版税收入与品牌溢价。
3. **抉择型动态行业随机事件**
   - 每 9~15 周触发行业风波（头部主播爆红、大厂高薪挖角、反垄断听证、实机演示泄露、专利流氓勒索、大厂 CEO 公开阴阳、经典怀旧热潮、独立游戏节赞助等），每起事件均提供 **3 套战略抉择**，全面影响资金、粉丝、热度、IP 声望与大厂关系。
4. **鲜活行业宿敌（独立性格、审美偏好与战略野心）**
   - 多达 20 家主要大厂拥有持久化**性格阵营**（匠心口碑派 / 3A 商业巨头 / 平台霸权派 / 长线运营大亨 / 独立硬核派）、实时**战略野心**与**关系度（-100 ~ +100）**。
   - 大厂会对你的新作做出符合性格的真实锐评并调整立场；关系恶化（≤ -35）将主动发动**竞品宣发狙击**，关系友好（≥ +45）则会**公开力荐你的工作室**；大厂自身发售神作或翻车也会登上业界头条，游戏世界不再只围绕玩家运转！支持**「高层友好互访」**与**「公开行业叫板」**外交博弈。
5. **动态玩家社区、媒体热评与可选异步 LLM 大模型接口（BYOK）**
   - 默认开箱即用：离线动态引擎零延迟生成**媒体评鉴、大厂高管锐评、玩家论坛热帖**。
   - **可选实时 AI 大模型评测（`F1` → `mgt2.siliconeraworld.cfg`）**：开启 `EnableLiveLlmReviews = true` 并填写任意 **OpenAI 兼容接口**或**本地 Ollama**（`http://localhost:11434/v1/chat/completions`），即可异步生成对应当前游戏语言的实时 AI 媒体与玩家评论（后台线程异步请求，绝不卡帧！）。

---

## v1.0.3 (2026-12-07) — Currency Formatting Fix, Active Subsidiary Operations & Custom Crowdfunding Backlash
## v1.0.3 (2026-12-07) — 货币三位分隔修复、子公司主动运营系统与自定义众筹反噬机制

### English

#### Bug Fix — Standard 3-Digit Currency Formatting (`1,000,000` instead of `100,0000`)
- **Fixed Forced 4-Digit Chinese Currency Grouping**: Disabled `钱四位显示逗号` by default under `[文本修改]` in `BepInEx/config/MGT2.plugin.modification.cfg`, and added an automatic runtime safeguard in `MGT2_SiliconEraBalance.dll` (`AutoStandardCurrencyForNonChinese = true`) so international players upgrading over older configs automatically get standard 3-digit grouping (`1,000,000` / `1.000.000`) everywhere in the game.

#### New Management System — Active Subsidiary Operations (`MGT2_SiliconEraOps.dll` · `Ctrl + Shift + S`)
- Turns acquired subsidiaries from passive payout accounts into active operational partners, accessible via **`Ctrl + Shift + S`** or the native **"Subsidiary Ops"** button injected directly into vanilla Subsidiary windows:
  - **4 Executive Directives per Subsidiary** (saved per save slot): **Full Autonomy & Support**, **Legacy Patch & IP Care**, **Autonomous Dev Focus**, or **Passive Only**.
  - **Legacy Game Auto-Patching & Live Support**: Subsidiaries periodically patch your older released games (fixing 40%–55% of remaining bugs, incrementing update count, reviving tail hype & sales).
  - **IP Stewardship & Cultivation**: Subsidiaries actively maintain your owned IPs (`ipPunkte` growth + loyal genre fans) so franchises grow between mainline sequels.
  - **Autonomous Project Initiation & Executive Greenlight**: Speeds up subsidiary dev cycles and lets you greenlight independent subsidiary projects in one click.

#### New Management System — Custom Crowdfunding Goals & Public Backlash (`Ctrl + Shift + C`)
- Accessible via **`Ctrl + Shift + C`** or the native **"Crowdfunding"** button injected directly into the vanilla Marketing menu:
  - **Set Your Own Custom Fundraising Goal**: Adjust freely (`0.6x Safe`, `1.0x Fair`, `1.6x Bold`, `2.5x Greedy`, `4.0x Moonshot`, or `-10% / +10%`) relative to your studio's **Fair Trust Baseline** (computed from fans, hype, IP prestige, and game size).
  - **Live Risk Dashboard**: Displays **Success Chance %**, **Immediate Over-Promise Backlash Risk %**, and **Required Launch Review Bar (`60%–94%`)**.
  - **Real Public Backlash ("Crowdfunding Rebound")**: Over-promising risks immediate community backlash (fan loss, hype drop, IP damage). At launch, shipping below the review score promised by your funding goal triggers severe **Fan Loss & IP Reputation Damage**—while exceeding expectations earns a **"Crowdfunding Legend"** trust bonus!
- **100% Native Unity UGUI + Full 11-Language Support** (54 new UI terms added across all 10 language `.tsv` packs), per-save persistence (`BepInEx/config/SiliconEraOps_Saves/`), zero per-frame scans, and full `[StockSyncFix] READY` integrity.

### 中文

#### Bug 修复 —— 货币显示恢复标准三位分隔（修复海外版显示 `100,0000`）
- **修复强制四位万进制逗号显示**：将 `BepInEx/config/MGT2.plugin.modification.cfg` 中 `[文本修改]` 下的 `钱四位显示逗号` 默认关闭，并在 `MGT2_SiliconEraBalance.dll` 新增非中文语言自动保护（`AutoStandardCurrencyForNonChinese = true`），即使旧版升级未覆盖配置，国际玩家也能自动恢复标准三位分隔（`1,000,000`）；中文玩家仍可随时在 `F1` 中开启四位分隔。

#### 全新经营玩法 —— 子公司主动运营系统（`MGT2_SiliconEraOps.dll` · `Ctrl + Shift + S`）
- 让已收购的子公司不再只是“被动收钱账户”，通过 **`Ctrl + Shift + S`** 或原版子公司窗口内置的**「子公司主动运营」**按钮即可管理：
  - **4 种子公司运营指令（按存档独立保存）**：**全权协同运营**、**老游戏与 IP 维护**、**专注自主立项**、**仅被动分红**。
  - **自动维护老游戏**：定期为已发售作品推送维护更新（修复 40%~55% 残余缺陷、增加更新次数、回血热度与长尾销量）。
  - **IP 声望培育**：通过社区活动与衍生企划持续维护旗下 IP（提升 `ipPunkte` 声望并吸引对应类型粉丝）。
  - **自主立项与一键批准**：大幅缩短子公司立项等待周期，并支持在运营中心一键**「立即批准立项」**启动新作研发。

#### 全新经营玩法 —— 自定义众筹目标与舆论反噬机制（`Ctrl + Shift + C`）
- 通过 **`Ctrl + Shift + C`** 或原版市场部界面内置的**「自定义众筹」**按钮打开：
  - **自由设定众筹目标金额**：基于工作室粉丝、热度、IP 与规模计算「信任安全基准」，支持 `0.6x 稳健` ~ `4.0x 豪赌` 档位与 `±10%` 微调。
  - **实时风险仪表盘**：动态显示**筹款成功率**、**过度画饼即时反噬风险**及**发售达标评分线（60%~94%）**。
  - **真实舆论反噬与口碑封神**：设定过高目标可能当场触发玩家声讨（掉粉、IP 受损、热度骤降）；游戏正式发售时若评分低于众筹承诺线，将引发**大规模掉粉与 IP 声望重创**；若超额兑现高目标，则赢得**「众筹传奇口碑」**（额外粉丝与 IP 声望奖励）！
- **100% 原生 Unity UGUI + 11 国语言全覆盖**（全部 10 个语言包新增 54 条双语词条），独立分槽位存档，零每帧全场景扫描，完整保留 v1.0.1 帧率优化与联机同步校验。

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
