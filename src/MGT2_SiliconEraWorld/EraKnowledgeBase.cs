using System;
using System.Collections.Generic;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    // Era-Accurate Gaming History & Tech Benchmark Knowledge Base (1952 - 2035+)
    // Adapted and curated from the AI Review Bridge prototype by NexusMods: shiqian114.
    // Strictly filters by releaseYear so era-locked critics NEVER reference future games or anachronistic tech!
    internal static class EraKnowledgeBase
    {
        internal struct Milestone
        {
            public int Year;
            public string Summary;
            public Milestone(int y, string s) { Year = y; Summary = s; }
        }

        private static readonly Dictionary<int, string> TechByYear = new Dictionary<int, string>
        {
            { 1976, "2D点阵/方块图形（约128×64、4-8色）；Fairchild Channel F首款卡匣主机、Pong类街机、大型机" },
            { 1977, "2D点阵（160×192、同屏4-8色）；Atari 2600称霸、Apple II个人电脑起步" },
            { 1978, "2D点阵与早期纵向卷轴；街机黄金时代开启、Atari 2600热卖" },
            { 1979, "更精细2D精灵图（16色同屏）；Intellivision、Atari 400/800家用电脑" },
            { 1980, "2D精灵图成熟与迷宫图形；街机巅峰、Atari 2600统治家用机" },
            { 1981, "2D平台跳跃与多屏卷轴；街机鼎盛、PC DOS初兴" },
            { 1982, "2D等距伪3D萌芽与矢量线框；ColecoVision、Commodore 64登场" },
            { 1983, "2D卷轴成熟（256×224、52色调色板）；FC/NES日本发售、北美雅达利大萧条" },
            { 1984, "精致2D像素美术与PC EGA 16色；Commodore 64黄金期、PC崛起" },
            { 1985, "256×240像素美术与Amiga 4096色；NES登陆北美复兴市场" },
            { 1986, "多层视差卷轴与精致像素；NES垄断北美、Sega Master System" },
            { 1987, "2D画面巅峰与PC 256色VGA；AdLib声卡掀起PC音效革命、PC Engine登场" },
            { 1988, "16位色彩爆发（64-256同屏）与缩放旋转；Mega Drive/Genesis与首款CD-ROM主机" },
            { 1989, "宽幅卷轴与掌机4阶灰；Game Boy开启掌机革命、16位主机大战升温" },
            { 1990, "16位2D极盛（256色、回旋缩放）；SFC/SNES日本发售、Neo Geo街机家用化" },
            { 1991, "Mode 7伪3D缩放与精细像素动画；SNES vs Genesis主机大战白热化" },
            { 1992, "2D巅峰向3D萌芽（光线投射FPS初现）；PC VGA 256色普及" },
            { 1993, "早期低面数3D多边形出现，2D仍为主力；PC CD-ROM游戏兴起" },
            { 1994, "3D多边形平坦/Gouraud着色；PlayStation与Sega Saturn开启32位时代" },
            { 1995, "PC 3D加速卡（Voodoo）革命与PS预渲染背景+3D角色" },
            { 1996, "真3D多边形纹理贴图与光照；N64发售、PS全球称霸、PC 3D游戏爆发" },
            { 1997, "硬件3D加速成熟、彩色光照与CG过场；PS统治市场、Voodoo2登场" },
            { 1998, "高面数3D与半透明粒子特效；Dreamcast日本首发、PC DirectX普及" },
            { 1999, "硬件T&L与动态光影（GeForce 256确立GPU概念）；Dreamcast全球铺货" },
            { 2000, "PS2级3D高面数与粒子光影；PS2（DVD）发售、DirectX 8时代开启" },
            { 2001, "法线贴图与可编程Shader萌芽；Xbox入场、GameCube、GBA 32位掌机" },
            { 2002, "细腻大场景3D与DX9 Shader Model 2.0；PS2统治、Xbox Live上线" },
            { 2003, "可编程Shader普及（法线贴图、镜面高光）；3D真实感大幅跃升" },
            { 2004, "HDR早期、Havok物理引擎与细腻表情动画；NDS双屏与PSP高性能掌机登场" },
            { 2005, "720p高清HD、法线贴图与物理引擎普及；Xbox 360拉开高清世代" },
            { 2006, "HD级复杂Shader与1080p萌芽；PS3蓝光、Wii体感革命、GeForce 8800统一着色器" },
            { 2007, "环境光遮蔽与景深后处理；PC照片级画质标杆、Wii体感爆发、iPhone问世" },
            { 2008, "运动模糊与成熟后处理管线；App Store引爆移动游戏、Steam数字发行崛起" },
            { 2009, "精细化HD 3D与移动端3D初兴；Unity 3.0普及、主机中期精品井喷" },
            { 2010, "DX11曲面细分与体感外设深化；主机成熟期、平板移动游戏起飞" },
            { 2011, "PBR材质萌芽与全局光照实验；3DS裸眼3D、PS Vita、手游爆发" },
            { 2012, "HD世代末期榨干机能；Wii U登场、开普勒架构高效GPU、手游主流化" },
            { 2013, "1080p与PBR基于物理渲染成为标准；PS4与Xbox One次世代发售" },
            { 2014, "PBR普及、动态天气与大世界LOD；主机世代确立、手游全面工业化" },
            { 2015, "1080p成熟、HDR萌芽与60fps追求；开放世界RPG工业化巅峰" },
            { 2016, "HDR高帧率、消费级VR（90fps立体）与4K升频；PS4 Pro登场" },
            { 2017, "1080p向4K过渡与混合形态主机；Nintendo Switch重新定义掌机/主机" },
            { 2018, "4K HDR成熟与初代实时光追（RTX 20系、DLSS）；跨平台竞技风靡" },
            { 2019, "4K HDR、实时光追落地与云游戏试水；本世代主机末期巅峰之作频出" },
            { 2020, "4K光追、高速SSD无缝流加载与DLSS 2.0；PS5与XSX/S次世代发售" },
            { 2021, "4K光追+120fps性能模式与虚幻5初秀；Steam Deck开启PC掌机潮" },
            { 2022, "UE5 Lumen/Nanite与帧生成技术（DLSS 3）；PC掌机与VR一体机普及" },
            { 2023, "4K光追与UE5大型作品成熟；AI辅助管线萌芽、空间计算设备亮相" },
            { 2024, "4K光追、AI超分（PSSR/DLSS/FSR）与120Hz普及；高性能掌机与AI PC兴起" },
            { 2025, "4K+全路径光追、神经渲染与实时全局光照；云游戏与跨端生态高度成熟" },
            // 2026 onward describes the simulation's technology scenario.
            { 2026, "重建式实时光追与 AI 着色器试点、工具链引入生成式资产校验 / Reconstructed real-time ray tracing and experimental AI shaders, with generative-asset validation in toolchains" },
            { 2027, "全路径神经渲染进入高端作品，端侧模型开始分担材质和动画推理 / Full-path neural rendering in high-end games, with on-device material and animation inference" },
            { 2028, "AI 实时资产管线串联生成、验证与流式加载，交互式角色具有受控的本地推理 / Real-time AI asset pipelines link generation, validation and streaming, with bounded local inference for characters" },
            { 2029, "路径追踪和神经缓存并行，统一引擎支持空间计算与跨设备界面 / Path tracing works alongside neural caches, with spatial computing and cross-device interfaces in unified engines" },
            { 2030, "主流机型采用混合神经渲染，空间计算/XR 在多人社交与创作游戏中普及 / Hybrid neural rendering reaches mainstream hardware, with spatial computing and XR popular in social and creation games" },
            { 2031, "云端原生游戏架构分离模拟节点、资产服务与按需渲染 / Cloud-native games split simulation, asset services and on-demand rendering" },
            { 2032, "全路径神经渲染覆盖动态光照、反射与透明介质，XR 使用区域自适应连帧 / Full-path neural rendering covers dynamic lights, reflections and transparent media, while XR uses region-adaptive frame synthesis" },
            { 2033, "实时资产管线支持 AI 生成内容的来源追溯、版本控制和人工审核 / Real-time AI asset pipelines support provenance, versioning and human review" },
            { 2034, "空间计算/XR 设备跨端共享持久世界，云边协同降低大规模场景的同步延迟 / Spatial and XR devices share persistent worlds across platforms, with cloud and edge computing lowering simulation latency" },
            { 2035, "端侧神经渲染与云端原生模拟协作，AI 实时资产管线与空间交互成为成熟能力 / On-device neural rendering works with cloud-native simulation, with mature real-time AI pipelines and spatial interactions" }
        };

        private static readonly Milestone[] Milestones = new Milestone[]
        {
            new Milestone(1972, "《Pong》(1972)：雅达利首款商业成功街机，电子游戏产业起点"),
            new Milestone(1976, "《巨洞冒险》(1976)：文字交互叙事鼻祖"),
            new Milestone(1978, "《太空侵略者》(1978)：引入高分榜，点燃街机黄金时代"),
            new Milestone(1980, "《吃豆人》(1980)：现象级IP形象与迷宫玩法；《Rogue》(1980)开创随机地牢"),
            new Milestone(1981, "《大金刚》(1981)：早期叙事框架与平台跳跃先驱"),
            new Milestone(1982, "《陷阱!》(1982)：多屏横版卷轴冒险；《微软模拟飞行》(1982)硬核模拟先河"),
            new Milestone(1984, "《精英 Elite》(1984)：8位机3D线框与开放宇宙非线性探索"),
            new Milestone(1985, "《超级马力欧兄弟》(1985)：定义横版平台标准；《俄罗斯方块》(1985)极简益智神作"),
            new Milestone(1986, "《塞尔达传说》(1986)：开放探索与电池存档；《勇者斗恶龙》(1986)确立JRPG；《密特罗德》(1986)探索地图"),
            new Milestone(1988, "《超级马力欧兄弟3》(1988)：2D平台创意巅峰；《洛克人2》(1988)动作循环典范"),
            new Milestone(1989, "《模拟城市》(1989)：无胜利条件建造沙盒鼻祖；《波斯王子》(1989)流畅转描动画"),
            new Milestone(1990, "《猴岛的秘密》(1990)：点击冒险幽默巅峰；《超级马力欧世界》(1990)16位标杆"),
            new Milestone(1991, "《街头霸王II》(1991)：定义现代格斗；《文明》(1991)确立4X策略；《索尼克》(1991)高速平台"),
            new Milestone(1992, "《德军总部3D》(1992)：FPS主流化；《沙丘II》(1992)现代RTS始祖；《马力欧卡丁车》(1992)派对竞速"),
            new Milestone(1993, "《DOOM》(1993)：FPS爆发、联机对战与MOD生态先河；《VR战士》(1993)全3D格斗；《神秘岛》(1993)CD-ROM沉浸"),
            new Milestone(1994, "《超级密特罗德》(1994)：氛围与地图设计巅峰；《最终幻想VI》(1994)歌剧叙事；《魔兽争霸》(1994)奇幻RTS"),
            new Milestone(1995, "《时空之轮》(1995)：多结局与无缝战斗革新JRPG"),
            new Milestone(1996, "《超级马力欧64》(1996)：3D动作与镜头蓝图；《生化危机》(1996)生存恐怖；《雷神之锤》(1996)真3D联机；《暗黑破坏神》(1996)刷宝ARPG"),
            new Milestone(1997, "《最终幻想VII》(1997)：3D CG电影化叙事震撼全球；《恶魔城：月下夜想曲》(1997)银河城成型；《黄金眼007》(1997)主机FPS突破"),
            new Milestone(1998, "《塞尔达传说：时之笛》(1998)：3D锁定战斗标杆；《半衰期》(1998)无剪辑第一人称叙事；《星际争霸》(1998)电竞RTS巅峰；《合金装备》(1998)电影潜行"),
            new Milestone(1999, "《异域镇魂曲》(1999)：文学深度CRPG巅峰；《莎木》(1999)细节开放世界先驱；《帝国时代II》(1999)历史RTS经典"),
            new Milestone(2000, "《暗黑破坏神II》(2000)：刷宝ARPG模板；《反恐精英》(2000)战术射击；《杀出重围》(2000)沉浸式模拟巅峰；《模拟人生》(2000)生活沙盒"),
            new Milestone(2001, "《GTA III》(2001)：3D都市开放世界定义者；《光环》(2001)现代主机FPS；《鬼泣》(2001)华丽动作；《寂静岭2》(2001)心理恐怖艺术"),
            new Milestone(2002, "《上古卷轴III：晨风》(2002)：高自由度异世界RPG；《密特罗德 究极》(2002)第一人称探索典范"),
            new Milestone(2003, "《魔兽争霸III》(2003)：英雄RTS与地图编辑器催生MOBA；《旧共和国武士》(2003)叙事RPG巅峰"),
            new Milestone(2004, "《魔兽世界》(2004)：全球现象级MMORPG；《半衰期2》(2004)物理交互与表情动画；《GTA圣安地列斯》(2004)宏大沙盒"),
            new Milestone(2005, "《生化危机4》(2005)：越肩视角革新TPS；《旺达与巨像》(2005)极简艺术巨像战"),
            new Milestone(2006, "《战争机器》(2006)：掩体射击与虚幻3标杆；《Wii Sports》(2006)体感全民破圈"),
            new Milestone(2007, "《生化奇兵》(2007)：海底乌托邦哲学叙事；《使命召唤4》(2007)电影化现代战争；《传送门》(2007)空间解谜神作；《质量效应》(2007)太空歌剧"),
            new Milestone(2008, "《GTA IV》(2008)：写实物理与成人叙事；《时空幻境》(2008)点燃独立游戏文艺复兴"),
            new Milestone(2009, "《神秘海域2》(2009)：好莱坞大片级演出；《恶魔之魂》(2009)魂系雏形；《英雄联盟》(2009)免费MOBA电竞生态"),
            new Milestone(2010, "《荒野大镖客：救赎》(2010)：西部开放世界叙事高峰；《质量效应2》(2010)角色驱动巅峰"),
            new Milestone(2011, "《黑暗之魂》(2011)：立体箱庭与魂系确立；《我的世界》(2011)方块沙盒奇迹；《上古卷轴V：天际》(2011)文化级开放RPG"),
            new Milestone(2012, "《风之旅人》(2012)：无言匿名共鸣艺术游戏；《行尸走肉》(2012)章节选择叙事"),
            new Milestone(2013, "《最后生还者》(2013)：电影级表演捕捉与情感叙事；《GTA V》(2013)三主角超级沙盒；《请出示文件》(2013)严肃独立神作"),
            new Milestone(2015, "《巫师3：狂猎》(2015)：支线媲美主线的开放RPG新标杆；《血源诅咒》(2015)快节奏哥特魂系；《传说之下》(2015)元叙事独立奇迹"),
            new Milestone(2016, "《星露谷物语》(2016)：单人种田神作；《守望先锋》(2016)英雄射击热潮；《毁灭战士2016》(2016)高速推前战斗"),
            new Milestone(2017, "《塞尔达传说：旷野之息》(2017)：化学引擎与开放空气革新；《空洞骑士》(2017)独立银河城巅峰；《绝地求生》(2017)大逃杀狂潮；《尼尔：机械纪元》(2017)存在主义多周目"),
            new Milestone(2018, "《荒野大镖客2》(2018)：开放世界细节密度天花板；《战神》(2018)一镜到底叙事；《奥伯拉丁的回归》(2018)推理革新"),
            new Milestone(2019, "《极乐迪斯科》(2019)：无战斗文学对话RPG巅峰；《星际拓荒》(2019)知识驱动时间循环探索"),
            new Milestone(2020, "《半衰期：爱莉克斯》(2020)：VR 3A标杆；《哈迪斯》(2020)肉鸽叙事完美融合；《原神》(2020)跨平台服务型开放世界全球破圈"),
            new Milestone(2021, "《吸血鬼幸存者》(2021)：极简反向弹幕开启全新品类"),
            new Milestone(2022, "《艾尔登法环》(2022)：开放世界魂系现象级大作"),
            new Milestone(2023, "《博德之门3》(2023)：极高自由度CRPG席卷大奖；《王国之泪》(2023)物理建造创造力巅峰"),
            new Milestone(2024, "《小丑牌 Balatro》(2024)：扑克构筑肉鸽现象级独立爆款")
        };

        internal static string GetEraTechLine(int year)
        {
            if (year < 1976) return TechByYear[1976];
            string line;
            if (TechByYear.TryGetValue(year, out line)) return line;
            return TechByYear[2035];
        }

        // Returns contemporary real-world milestones STRICTLY <= releaseYear so critics never break era immersion!
        internal static string GetContemporaryMilestones(int releaseYear, int maxCount)
        {
            var picked = new List<Milestone>();
            for (int i = Milestones.Length - 1; i >= 0 && picked.Count < maxCount; i--)
            {
                if (Milestones[i].Year <= releaseYear)
                    picked.Add(Milestones[i]);
            }
            if (picked.Count == 0) return "";
            picked.Reverse();
            var sb = new StringBuilder();
            for (int i = 0; i < picked.Count; i++)
                sb.Append("  - ").AppendLine(picked[i].Summary);
            return sb.ToString();
        }

        // Era-authentic fictional press names for offline mode (never uses real-world magazine names!)
        internal static void GetEraFictionalOutlets(int year, out string tabloid, out string magazine, out string forum)
        {
            if (year <= 1987)
            {
                tabloid = "《电子火花小报》";
                magazine = "《像素与电流月刊》";
                forum = "街机厅玩家留言板";
            }
            else if (year <= 1995)
            {
                tabloid = "《毒舌卡匣周报》";
                magazine = "《16位电玩评论》";
                forum = "拨号BBS游戏版";
            }
            else if (year <= 2004)
            {
                tabloid = "《尖锐多边形》";
                magazine = "《光盘时代评鉴》";
                forum = "次世代玩家论坛";
            }
            else if (year <= 2012)
            {
                tabloid = "《硬核挑刺客》";
                magazine = "《高清电玩权威志》";
                forum = "全球核心玩家社区";
            }
            else if (year <= 2019)
            {
                tabloid = "《毒舌帧率快报》";
                magazine = "《互动艺术评论》";
                forum = "玩家热议主贴吧";
            }
            else if (year <= 2025)
            {
                tabloid = "《尖刻游评台》";
                magazine = "《硅谷游研社》";
                forum = "全球玩家实机社区";
            }
            else if (year <= 2030)
            {
                tabloid = "《空间交互快报》";
                magazine = "《神经渲染评论》";
                forum = "跨端与空间游戏社区";
            }
            else
            {
                tabloid = "《云游评测台》";
                magazine = "《云端世界观测志》";
                forum = "云端原生游戏社区";
            }
        }
    }
}
