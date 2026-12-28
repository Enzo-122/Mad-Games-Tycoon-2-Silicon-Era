using System;
using System.Collections.Generic;
using System.Reflection;

namespace Mgt2HardwareSuite
{
    public enum PartCategory
    {
        Cpu = 0,
        Ram = 2,
        Storage = 3,
        Screen = 4,
        Battery = 5
    }

    public enum PartMarket
    {
        Consumer = 0,
        Enterprise = 1
    }

    public enum ArchStyle
    {
        Balanced = 0,
        HighPerf = 1,
        LowPower = 2
    }

    public sealed class PartReference
    {
        public PartCategory Category;
        public string Id;
        public string Name;
        public int Year;
        public int Tier; // 0..8
        public string SpecLabel;
        public float Perf;       // Era-scaled benchmark performance
        public float Efficiency; // 0.6..1.5
        public int PowerWatts;
        public long UnitCost;
        public long BasePrice;
    }

    [Serializable]
    public sealed class HardwareDesign
    {
        public PartCategory category;
        public PartMarket market;
        public ArchStyle archStyle;
        public string name = "";
        public string referenceId = "";
        public string specLabel = "";
        public int year;
        public int tier; // 1..4 (入门/主流/高端/旗舰)
        public float performance;
        public float efficiency;
        public float ecosystem;
        public int powerWatts;
        public long unitCost;
        public long price;
    }

    [Serializable]
    public sealed class HardwareProduct
    {
        public string id = "";
        public HardwareDesign design = new HardwareDesign();
        public int researchWeeksLeft;
        public float devPointsTotal;
        public float devPointsDone;
        public int roomId = -1;
        public string pauseReason = "";
        public long researchPaid;

        public int stock;
        public bool onMarket;
        public bool discontinued;
        public bool autoProduce;
        public int autoProduceTarget = 20000;

        public long unitsSold;
        public long revenue;
        public long productionCost;
        public long lastWeekSales;
        public long installedUnits;
        public int launchWeek;

        public int refreshWeeksLeft;
        public bool refreshed;
        public bool firmwareOptimized;
        public int[] weeklySalesHistory = new int[24];

        // Injected slot index in vanilla Assembly-CSharp `hardware` arrays (-1 = not yet injected)
        public int nativeHardwareId = -1;
    }

    [Serializable]
    public sealed class CategoryState
    {
        public PartCategory category;
        public List<HardwareProduct> products = new List<HardwareProduct>();
        public int capacityLevel = 1;
        public long totalRevenue;
        public long totalCost;
        public long lastWeekRevenue;
        public long lastWeekCost;
        public long lastWeekRmaCost;
        public long lastWeekChannelCost;
        public int producedThisWeek;
        public float brandReputation = 0.25f;
        public long lifetimeSales;
    }

    [Serializable]
    public sealed class LaptopPartLinks
    {
        public int laptopId;
        public string laptopName = "";
        public string cpuProductId = "";
        public string ramProductId = "";
        public string storageProductId = "";
        public string screenProductId = "";
        public string batteryProductId = "";

        public string Get(PartCategory cat)
        {
            switch (cat)
            {
                case PartCategory.Cpu: return cpuProductId ?? "";
                case PartCategory.Ram: return ramProductId ?? "";
                case PartCategory.Storage: return storageProductId ?? "";
                case PartCategory.Screen: return screenProductId ?? "";
                case PartCategory.Battery: return batteryProductId ?? "";
                default: return "";
            }
        }

        public void Set(PartCategory cat, string prodId)
        {
            string val = prodId ?? "";
            switch (cat)
            {
                case PartCategory.Cpu: cpuProductId = val; break;
                case PartCategory.Ram: ramProductId = val; break;
                case PartCategory.Storage: storageProductId = val; break;
                case PartCategory.Screen: screenProductId = val; break;
                case PartCategory.Battery: batteryProductId = val; break;
            }
        }

        public bool AnyLinked()
        {
            return !string.IsNullOrEmpty(cpuProductId)
                || !string.IsNullOrEmpty(ramProductId)
                || !string.IsNullOrEmpty(storageProductId)
                || !string.IsNullOrEmpty(screenProductId)
                || !string.IsNullOrEmpty(batteryProductId);
        }
    }

    [Serializable]
    public sealed class HardwareSuiteState
    {
        public int version = 2;
        public int lastTickWeek = -1;
        public Dictionary<int, CategoryState> categories = new Dictionary<int, CategoryState>();
        public Dictionary<int, LaptopPartLinks> laptopLinks = new Dictionary<int, LaptopPartLinks>();
        public List<string> gpuAutoRestock = new List<string>();
        public Dictionary<string, int> gpuNativeHardwareIds = new Dictionary<string, int>();

        public static readonly PartCategory[] AllCategories = new[]
        {
            PartCategory.Cpu,
            PartCategory.Ram,
            PartCategory.Storage,
            PartCategory.Screen,
            PartCategory.Battery
        };

        public CategoryState GetCategory(PartCategory cat)
        {
            int key = (int)cat;
            CategoryState st;
            if (!categories.TryGetValue(key, out st) || st == null)
            {
                st = new CategoryState { category = cat, capacityLevel = 1, brandReputation = 0.25f };
                categories[key] = st;
            }
            if (st.products == null) st.products = new List<HardwareProduct>();
            st.category = cat;
            return st;
        }

        public HardwareProduct FindProduct(PartCategory cat, string prodId)
        {
            if (string.IsNullOrEmpty(prodId)) return null;
            var st = GetCategory(cat);
            for (int i = 0; i < st.products.Count; i++)
            {
                var p = st.products[i];
                if (p != null && string.Equals(p.id, prodId, StringComparison.Ordinal))
                    return p;
            }
            return null;
        }

        public LaptopPartLinks GetLaptopLinks(int laptopId, bool create = false)
        {
            if (laptopLinks == null) laptopLinks = new Dictionary<int, LaptopPartLinks>();
            LaptopPartLinks lk;
            if (!laptopLinks.TryGetValue(laptopId, out lk) && create)
            {
                lk = new LaptopPartLinks { laptopId = laptopId };
                laptopLinks[laptopId] = lk;
            }
            return lk;
        }

        public void EnsureInitialized()
        {
            if (gpuAutoRestock == null) gpuAutoRestock = new List<string>();
            if (categories == null) categories = new Dictionary<int, CategoryState>();
            if (laptopLinks == null) laptopLinks = new Dictionary<int, LaptopPartLinks>();
            if (gpuNativeHardwareIds == null) gpuNativeHardwareIds = new Dictionary<string, int>();
            for (int i = 0; i < AllCategories.Length; i++)
            {
                GetCategory(AllCategories[i]);
            }
        }
    }

    public static class HardwareText
    {
        private sealed class Label
        {
            internal readonly string Key;
            internal readonly string English;

            internal Label(string key, string english)
            {
                Key = key;
                English = english;
            }
        }

        private static readonly Dictionary<string, Label> Labels = new Dictionary<string, Label>(StringComparer.Ordinal)
        {
            { "8位微处理器 (8080/Z80 级)", new Label("硬件套件·001", "8-bit microprocessor (8080/Z80 class)") },
            { "8-bit 单核", new Label("硬件套件·002", "8-bit single core") },
            { "16位微处理器 (8086/68000 级)", new Label("硬件套件·003", "16-bit microprocessor (8086/68000 class)") },
            { "16-bit 单核", new Label("硬件套件·004", "16-bit single core") },
            { "保护模式处理器 (286 级)", new Label("硬件套件·005", "Protected-mode CPU (286 class)") },
            { "16-bit 高频", new Label("硬件套件·006", "High-clock 16-bit CPU") },
            { "32位先驱处理器 (386DX 级)", new Label("硬件套件·007", "Early 32-bit CPU (386DX class)") },
            { "32-bit 单核", new Label("硬件套件·008", "32-bit single core") },
            { "流水线处理器 (486DX 级)", new Label("硬件套件·009", "Pipelined CPU (486DX class)") },
            { "超标量处理器 (Pentium 级)", new Label("硬件套件·010", "Superscalar CPU (Pentium class)") },
            { "超标量 32-bit", new Label("硬件套件·011", "32-bit superscalar") },
            { "多媒体指令处理器 (PIII/Athlon 级)", new Label("硬件套件·012", "Multimedia CPU (PIII/Athlon class)") },
            { "SSE 架构", new Label("硬件套件·013", "SSE architecture") },
            { "64位高能效处理器 (Athlon64/Pentium M 级)", new Label("硬件套件·014", "Efficient 64-bit CPU (Athlon 64/Pentium M class)") },
            { "64-bit 单/双核", new Label("硬件套件·015", "64-bit single/dual core") },
            { "多核酷睿架构 (Core 2/Phenom 级)", new Label("硬件套件·016", "Multicore CPU (Core 2/Phenom class)") },
            { "双核/四核", new Label("硬件套件·017", "Dual/quad core") },
            { "环形总线处理器 (Sandy Bridge 级)", new Label("硬件套件·018", "Ring-bus CPU (Sandy Bridge class)") },
            { "4核8线程", new Label("硬件套件·019", "4 cores / 8 threads") },
            { "模块化多核架构 (Zen/Coffee Lake 级)", new Label("硬件套件·020", "Modular multicore CPU (Zen/Coffee Lake class)") },
            { "8核16线程", new Label("硬件套件·021", "8 cores / 16 threads") },
            { "先进制程混合架构 (M1/Alder Lake 级)", new Label("硬件套件·022", "Hybrid CPU (M1/Alder Lake class)") },
            { "12~16核 异构", new Label("硬件套件·023", "12–16 hybrid cores") },
            { "3D大缓存/2nm 旗舰处理器 (X3D/M4 Max 级)", new Label("硬件套件·024", "3D cache / 2 nm flagship CPU (X3D/M4 Max class)") },
            { "16~24核 3D缓存", new Label("硬件套件·025", "16–24 cores with 3D cache") },
            { "64KB 动态内存模组", new Label("硬件套件·026", "64KB DRAM module") },
            { "512KB~1MB SIMM 内存", new Label("硬件套件·027", "512KB–1MB SIMM") },
            { "4MB~8MB FPM 内存", new Label("硬件套件·028", "4MB–8MB FPM RAM") },
            { "32MB EDO 内存", new Label("硬件套件·029", "32MB EDO RAM") },
            { "512MB~1GB DDR 内存", new Label("硬件套件·030", "512MB–1GB DDR RAM") },
            { "4GB DDR2 内存", new Label("硬件套件·031", "4GB DDR2 RAM") },
            { "8GB DDR3 内存", new Label("硬件套件·032", "8GB DDR3 RAM") },
            { "16GB DDR4 内存", new Label("硬件套件·033", "16GB DDR4 RAM") },
            { "32GB DDR5 / LPDDR5 内存", new Label("硬件套件·034", "32GB DDR5 / LPDDR5 RAM") },
            { "64GB 高频低延迟", new Label("硬件套件·035", "64GB high-speed low-latency RAM") },
            { "磁带/软盘存储系统", new Label("硬件套件·036", "Tape / floppy storage") },
            { "360KB 软驱", new Label("硬件套件·037", "360KB floppy drive") },
            { "10MB~20MB 机械硬盘", new Label("硬件套件·038", "10MB–20MB mechanical HDD") },
            { "120MB IDE 硬盘", new Label("硬件套件·039", "120MB IDE HDD") },
            { "2GB~4GB EIDE 硬盘", new Label("硬件套件·040", "2GB–4GB EIDE HDD") },
            { "40GB 7200转 硬盘", new Label("硬件套件·041", "40GB 7200 RPM HDD") },
            { "250GB SATA 硬盘", new Label("硬件套件·042", "250GB SATA HDD") },
            { "256GB SATA 固态硬盘", new Label("硬件套件·043", "256GB SATA SSD") },
            { "2TB~4TB NVMe Gen5 旗舰固态", new Label("硬件套件·044", "2TB–4TB flagship NVMe Gen5 SSD") },
            { "单色 CRT 显示屏", new Label("硬件套件·045", "Monochrome CRT display") },
            { "单色 CRT", new Label("硬件套件·046", "Monochrome CRT") },
            { "彩色 CGA/EGA 显示屏", new Label("硬件套件·047", "Color CGA/EGA display") },
            { "彩色 EGA", new Label("硬件套件·048", "Color EGA") },
            { "被动矩阵 VGA 液晶屏", new Label("硬件套件·049", "Passive-matrix VGA LCD") },
            { "有源矩阵 TFT XGA 屏", new Label("硬件套件·050", "Active-matrix XGA TFT") },
            { "宽屏 WXGA 液晶屏", new Label("硬件套件·051", "Widescreen WXGA LCD") },
            { "1080p LED 背光屏", new Label("硬件套件·052", "1080p LED-backlit display") },
            { "高色域 1080p/2K IPS 屏", new Label("硬件套件·053", "Wide-gamut 1080p/2K IPS") },
            { "2K 165Hz 电竞高刷屏", new Label("硬件套件·054", "2K 165Hz gaming display") },
            { "4K MiniLED / Tandem OLED 屏", new Label("硬件套件·055", "4K MiniLED / Tandem OLED") },
            { "基础直流供电/镍镉电池", new Label("硬件套件·056", "Basic DC / NiCd battery") },
            { "NiCd 早期电芯", new Label("硬件套件·057", "Early NiCd cell") },
            { "高容量镍镉电池包", new Label("硬件套件·058", "High-capacity NiCd pack") },
            { "NiCd 3h 级", new Label("硬件套件·059", "3h NiCd class") },
            { "镍氢环保电池", new Label("硬件套件·060", "NiMH battery") },
            { "NiMH 4h 级", new Label("硬件套件·061", "4h NiMH class") },
            { "早期锂离子电池", new Label("硬件套件·062", "Early Li-ion battery") },
            { "轻薄锂聚合物电池", new Label("硬件套件·063", "Slim Li-polymer battery") },
            { "高密度快充锂电", new Label("硬件套件·064", "High-density fast-charge Li-ion") },
            { "高倍率快充电芯", new Label("硬件套件·065", "High-rate fast-charge cell") },
            { "85Wh 快充", new Label("硬件套件·066", "85Wh fast charge") },
            { "硅碳负极超长续航电池", new Label("硬件套件·067", "Long-life silicon-carbon battery") },
            { "99Wh 硅碳负极", new Label("硬件套件·068", "99Wh silicon-carbon") },
            { "次世代全固态电池", new Label("硬件套件·069", "Next-gen solid-state battery") },
            { "120Wh 固态电池", new Label("硬件套件·070", "120Wh solid-state battery") },
            { "CPU 处理器", new Label("硬件套件·071", "Processor (CPU)") },
            { "内存 RAM", new Label("硬件套件·072", "Memory (RAM)") },
            { "硬盘存储", new Label("硬件套件·073", "Storage") },
            { "显示屏幕", new Label("硬件套件·074", "Displays") },
            { "电池模块", new Label("硬件套件·075", "Battery Packs") },
            { "硬件配件", new Label("硬件套件·076", "Components") },
            { "内存", new Label("硬件套件·077", "Memory") },
            { "硬盘", new Label("硬件套件·078", "Storage") },
            { "屏幕", new Label("硬件套件·079", "Display") },
            { "电池", new Label("硬件套件·080", "Battery") },
            { "配件", new Label("硬件套件·081", "Component") },
            { "x86 极致高频", new Label("硬件套件·082", "High-clock x86") },
            { "低功耗精简(ARM/RISC)", new Label("硬件套件·083", "Low-power ARM/RISC") },
            { "多核均衡架构", new Label("硬件套件·084", "Balanced multicore") },
            { "高频超频颗粒", new Label("硬件套件·085", "High-frequency overclocked RAM") },
            { "低电压 LPDDR", new Label("硬件套件·086", "Low-voltage LPDDR") },
            { "标准 JEDEC 稳定", new Label("硬件套件·087", "Stable JEDEC standard") },
            { "旗舰高速主控/SLC", new Label("硬件套件·088", "Flagship controller / SLC") },
            { "高容节能型", new Label("硬件套件·089", "Efficient high capacity") },
            { "均衡主流 TLC/HDD", new Label("硬件套件·090", "Balanced TLC/HDD") },
            { "高刷广色域/OLED", new Label("硬件套件·091", "Wide-gamut high-refresh OLED") },
            { "护眼低功耗面板", new Label("硬件套件·092", "Low-power eye-care panel") },
            { "标准均衡显示", new Label("硬件套件·093", "Balanced standard display") },
            { "高密度超长续航", new Label("硬件套件·094", "High-density extended life") },
            { "安全长寿低返修", new Label("硬件套件·095", "Long-life low-failure cell") },
            { "标准经济电芯", new Label("硬件套件·096", "Standard budget cell") },
            { "标准路线", new Label("硬件套件·097", "Standard design") },
            { "消费/笔记本级", new Label("硬件套件·098", "Consumer / Laptop") },
            { "服务器/工作站级", new Label("硬件套件·099", "Server / Workstation") },
            { "服务器 ECC 级", new Label("硬件套件·100", "ECC Server") },
            { "企业级存储", new Label("硬件套件·101", "Enterprise Storage") },
            { "专业色准/电竞级", new Label("硬件套件·102", "Professional Color / Gaming") },
            { "工业级高密电芯", new Label("硬件套件·103", "Industrial High-Density Cell") },
            { "企业级", new Label("硬件套件·104", "Enterprise") },
            { "入门级 (T1)", new Label("硬件套件·105", "Entry (T1)") },
            { "主流级 (T2)", new Label("硬件套件·106", "Mainstream (T2)") },
            { "高端级 (T3)", new Label("硬件套件·107", "High-End (T3)") },
            { "旗舰级 (T4)", new Label("硬件套件·108", "Flagship (T4)") },
            { "硬件工程部不存在", new Label("硬件套件·109", "Console Development room missing. Build one under Research → Miscellaneous.") },
            { "硬件工程部正在处理原版任务", new Label("硬件套件·110", "Hardware engineering room is busy") },
            { "硬件工程部已暂停", new Label("硬件套件·111", "Hardware engineering room is paused") },
            { "硬件工程部无在岗员工", new Label("硬件套件·112", "Assign at least 1 idle Technician to the Console Development room.") },
            { "未找到房间列表", new Label("硬件套件·113", "Room list unavailable") },
            { "没有空闲的硬件工程部", new Label("硬件套件·114", "No idle Console Development room. Wait for the current task or build one under Research → Miscellaneous.") },
            { "所有硬件工程部均有研发任务（可多建一间硬件工程部并行研发）", new Label("硬件套件·115", "All hardware engineering rooms are busy. Build another to run parallel projects.") },
            { "请先建造一间「硬件工程部」并安排技术人员", new Label("硬件套件·116", "Hardware Lab (Console Development room) not ready. Build a Console Development room (Research → Miscellaneous) and assign at least 1 idle Technician.") },
            { "游戏未就绪", new Label("硬件套件·117", "Game is loading") },
            { "该品类产品槽位已满（最多 ", new Label("硬件套件·118", "This category is full (maximum ") },
            { " 款，请先归档停产旧产品）", new Label("硬件套件·119", " models). Archive an older discontinued product.") },
            { "资金不足（需要 ", new Label("硬件套件·120", "Insufficient funds (requires ") },
            { "已立项研发「", new Label("硬件套件·121", "Started R&D on “") },
            { "」（研发费 ", new Label("硬件套件·122", "” (research cost ") },
            { "，硬件工程部开始推进）", new Label("硬件套件·123", "). Hardware engineering has begun.") },
            { "该产品当前不在研发中", new Label("硬件套件·124", "This product is not in development") },
            { "已取消研发，退还 50% 研发费 ", new Label("硬件套件·125", "Canceled R&D and refunded 50% of the cost: ") },
            { "无效产品", new Label("硬件套件·126", "Invalid product") },
            { "尚未研发完成", new Label("硬件套件·127", "Research is still in progress") },
            { "已停产，请先恢复发售", new Label("硬件套件·128", "Resume sales before producing this discontinued model") },
            { "本周产能已用完，请下周再生产或升级产能", new Label("硬件套件·129", "Weekly capacity exhausted. Wait until next week or upgrade capacity.") },
            { "库存已达上限", new Label("硬件套件·130", "Stock limit reached") },
            { "资金不足以生产", new Label("硬件套件·131", "Insufficient funds for production") },
            { "已排产 ", new Label("硬件套件·132", "Scheduled ") },
            { " 件「", new Label("硬件套件·133", " units of “") },
            { "」（支出 ", new Label("硬件套件·134", "” (cost ") },
            { "产能已满级", new Label("硬件套件·135", "Capacity at maximum level") },
            { " 产线升级至 Lv.", new Label("硬件套件·136", " production line upgraded to Lv. ") },
            { "（周产能 ", new Label("硬件套件·137", " (weekly capacity ") },
            { "该产品无法改款", new Label("硬件套件·138", "This product cannot be refreshed") },
            { "资金不足（改款需 ", new Label("硬件套件·139", "Insufficient funds (refresh cost ") },
            { "已启动「", new Label("硬件套件·140", "Started the “") },
            { "」Super/工艺改款（预计 5 周，完成后性能与能效 +6%）", new Label("硬件套件·141", "” Super refresh (5 weeks, +6% performance and efficiency).") },
            { "该产品无法进行固件优化", new Label("硬件套件·142", "This product cannot receive firmware optimization") },
            { "资金不足（优化需 ", new Label("硬件套件·143", "Insufficient funds (optimization cost ") },
            { "」微码/固件优化完成（性能 +3%，售后返修率降低 35%）", new Label("硬件套件·144", "” microcode and firmware optimized (+3% performance, 35% fewer returns).") },
            { "硬件研发完成：「", new Label("硬件套件·145", "Hardware ready: “") },
            { "」已上市，可排产售卖或装配到自研笔记本！", new Label("硬件套件·146", "” has launched. Produce units or equip a custom laptop.") },
            { "改款完成：「", new Label("硬件套件·147", "Refresh complete: “") },
            { "」性能与能效 +6%！", new Label("硬件套件·148", "” gains +6% performance and efficiency.") },
            { "总览与生态", new Label("硬件套件·149", "Overview & Ecosystem") },
            { "笔记本联动装配", new Label("硬件套件·150", "Laptop Integration") },
            { "硬件全家桶 [关闭]", new Label("硬件套件·151", "Hardware Suite [Close]") },
            { "硬件全家桶 (", new Label("硬件套件·152", "Hardware Suite (") },
            { "硬件全家桶研发中心 · CPU / 内存 / 硬盘 / 屏幕 / 电池（", new Label("硬件套件·153", "Hardware Suite R&D · CPU / RAM / Storage / Display / Battery (") },
            { " 开关）", new Label("硬件套件·154", " to toggle)") },
            { "<b>当前年份：</b>{0}年 {1}月 第{2}周  |  <b>公司资金：</b><color=#7CE89B>{3}</color>  |  <b>PC游戏生态加成：</b><color=#7CC4FF>+{4:0.0}%</color>", new Label("硬件套件·155", "<b>Date:</b> {0}/{1}, Week {2} | <b>Funds:</b> <color=#7CE89B>{3}</color> | <b>PC ecosystem bonus:</b> <color=#7CC4FF>+{4:0.0}%</color>") },
            { "清除", new Label("硬件套件·156", "Clear") },
            { "五大自研配件经营总览", new Label("硬件套件·157", "Component Business Overview") },
            { "<b>品类</b>", new Label("硬件套件·158", "<b>Category</b>") },
            { "<b>产能等级</b>", new Label("硬件套件·159", "<b>Capacity</b>") },
            { "<b>产品数</b>", new Label("硬件套件·160", "<b>Products</b>") },
            { "<b>品牌声望</b>", new Label("硬件套件·161", "<b>Brand Reputation</b>") },
            { "<b>累计装机量</b>", new Label("硬件套件·162", "<b>Installed Units</b>") },
            { "<b>总营收</b>", new Label("硬件套件·163", "<b>Total Revenue</b>") },
            { "<b>总投入</b>", new Label("硬件套件·164", "<b>Total Investment</b>") },
            { "<b>净收益</b>", new Label("硬件套件·165", "<b>Net Profit</b>") },
            { "<b>全家桶合计：</b>累计出货/装机 <b>{0:N0}</b> 件  |  上周总营收 <b>{1}</b>  |  累计净利润 <color={2}><b>{3}</b></color>", new Label("硬件套件·166", "<b>Hardware Suite total:</b> <b>{0:N0}</b> units shipped or installed | Last week <b>{1}</b> | Total profit <color={2}><b>{3}</b></color>") },
            { "玩法说明与生态联动", new Label("硬件套件·167", "Hardware R&D and Ecosystem Guide") },
            { "1. <b>还原显卡研发模式</b>：需要「硬件工程部」在岗技术人员推进研发；可从硬件工程部原生菜单、商业中心 Hub 或快捷键（默认 F11）打开。\n", new Label("硬件套件·168", "1. <b>Hardware engineering</b>: Staff a room to advance R&D. Open from the room menu, business hub, or F11.\n") },
            { "2. <b>笔记本设计界面直接装配</b>：在原版「自研笔记本」设计页里即可直接选用自研 CPU/内存/硬盘/屏幕/电池（实时预览性能/功耗/续航/成本），立项研发自动绑定，无需再去其他窗口手动关联。\n", new Label("硬件套件·169", "2. <b>Laptop design</b>: Preview performance, power, battery life, and cost as you select components. Development binds selected parts automatically.\n") },
            { "3. <b>无缝融入原版主机/掌机配件池</b>：自研完工的 CPU / 显卡(自动同步) / 内存 / 硬盘 / 掌机屏幕 会以原版分类图标和自定义名称自动出现在游戏原版主机研发选件列表中，与原版年份解锁硬件<b>同屏共存对比</b>（绝不屏蔽原版硬件！），且自研配件自带更低研发集成费用与更高性能上限。\n", new Label("硬件套件·170", "3. <b>Console components</b>: Completed CPUs, GPUs, RAM, storage and handheld displays become selectable alongside standard parts.\n") },
            { "4. <b>自定义命名与生态反哺</b>：立项前可自由命名，完工后仍可随时点击「改名」即时同步到原版主机列表；累计装机量同时反哺 PC 游戏生态（最高 +15%）。\n", new Label("硬件套件·171", "4. <b>Product names and ecosystem</b>: Rename models at any time. Installed units contribute up to +15% to PC game demand.\n") },
            { "5. <b>存档</b>：硬件业务状态与配件索引随当前游戏存档一起保存。", new Label("硬件套件·172", "5. <b>Saving</b>: Hardware Suite business data and native component indices are stored in the current game save.") },
            { "【立项研发】", new Label("硬件套件·173", "[Start R&D]") },
            { "  （当代基准参考：", new Label("硬件套件·174", "  (Reference: ") },
            { "目标市场：", new Label("硬件套件·175", "Target Market:") },
            { "规格档位：", new Label("硬件套件·176", "Specification Tier:") },
            { "架构路线：", new Label("硬件套件·177", "Architecture:") },
            { "产品型号：", new Label("硬件套件·178", "Model Name:") },
            { "（留空自动命名为 ", new Label("硬件套件·179", " (Default name: ") },
            { "<b>预估指标：</b>性能 <color=#7CC4FF>{0:0.0}</color>（当代基准 {1:0.0}） · 功耗 <b>{2}W</b> · 能效 <b>{3:0.00}</b> · 单件成本 <b>{4}</b> · 建议售价 <b>{5}</b> · 研发费 <color=#FFD166>{6}</color>（约 {7} 周）", new Label("硬件套件·180", "<b>Estimate:</b> Performance <color=#7CC4FF>{0:0.0}</color> (reference {1:0.0}) · Power <b>{2}W</b> · Efficiency <b>{3:0.00}</b> · Unit Cost <b>{4}</b> · Price <b>{5}</b> · R&D <color=#FFD166>{6}</color> (~{7} wk)") },
            { "立项研发", new Label("硬件套件·181", "Start R&D") },
            { "<color=#B0BEC5>提示：企业级产品单价与利润更高，但仅「消费/笔记本级」产品可用于挂载到自研笔记本。</color>", new Label("硬件套件·182", "<color=#B0BEC5>Enterprise models earn higher margins. Consumer models can also be equipped in custom laptops.</color>") },
            { "<b>{0} 产线：</b>Lv.{1}/{2}  |  本周剩余产能 <b>{3:N0} / {4:N0}</b>  |  品牌声望 <b>{5:0}%</b>  |  上周营收 <b>{6}</b>", new Label("硬件套件·183", "<b>{0} Line:</b> Lv.{1}/{2} | Capacity left <b>{3:N0}/{4:N0}</b> | Reputation <b>{5:0}%</b> | Last week <b>{6}</b>") },
            { "升级产能 (", new Label("硬件套件·184", "Upgrade Capacity (") },
            { "<color=#7CE89B><b>产能已满级</b></color>", new Label("硬件套件·185", "<color=#7CE89B><b>Capacity Maxed</b></color>") },
            { "已立项 / 在售产品列表（", new Label("硬件套件·186", "Products Under Development or on Sale (") },
            { "暂无该品类自研产品，请在上方立项研发第一款产品。", new Label("硬件套件·187", "No products in this category. Start R&D above.") },
            { "<color=#FFD166>[研发中 {0:0}% · 约剩 {1} 周{2}]</color>", new Label("硬件套件·188", "<color=#FFD166>[R&D {0:0}% · ~{1} wk left{2}]</color>") },
            { "<color=#9E9E9E>[已停产]</color>", new Label("硬件套件·189", "<color=#9E9E9E>[Discontinued]</color>") },
            { " · 改款剩", new Label("硬件套件·190", " · Refresh: ") },
            { "周", new Label("硬件套件·191", " wk") },
            { " · Super改款", new Label("硬件套件·192", " · Super Refresh") },
            { " · 固件已优", new Label("硬件套件·193", " · Firmware Optimized") },
            { "<color=#7CE89B>[在售", new Label("硬件套件·194", "<color=#7CE89B>[On Sale") },
            { "新名称：", new Label("硬件套件·195", "New Name:") },
            { "保存改名", new Label("硬件套件·196", "Save Name") },
            { "已重命名为「", new Label("硬件套件·197", "Renamed to “") },
            { "」，原版主机/笔记本选件名已同步更新。", new Label("硬件套件·198", "”. Console and laptop component names updated.") },
            { "取消", new Label("硬件套件·199", "Cancel") },
            { " <color=#7CC4FF>[原版主机池·Tech {0}/性能 {1}]</color>", new Label("硬件套件·200", " <color=#7CC4FF>[Console Part · Tech {0} / Perf {1}]</color>") },
            { " <color=#7CC4FF>[原版主机池可用]</color>", new Label("硬件套件·201", " <color=#7CC4FF>[Console Part Available]</color>") },
            { "改名", new Label("硬件套件·202", "Rename") },
            { "有效性能 <b>{0:0.0}</b>  ·  功耗 <b>{1}W</b>  ·  成本 <b>{2}</b>  ·  售价 <b>{3}</b>  ·  库存 <color=#7CC4FF><b>{4:N0}</b></color>  ·  上周销量 <b>{5:N0}</b>  ·  累计出货 <b>{6:N0}</b>  ·  累计营收 <b>{7}</b>", new Label("硬件套件·203", "Performance <b>{0:0.0}</b> · Power <b>{1}W</b> · Unit Cost <b>{2}</b> · Price <b>{3}</b> · Stock <color=#7CC4FF><b>{4:N0}</b></color> · Last Week <b>{5:N0}</b> · Shipped <b>{6:N0}</b> · Revenue <b>{7}</b>") },
            { "取消研发 (退50%)", new Label("硬件套件·204", "Cancel R&D (50% refund)") },
            { "+5千", new Label("硬件套件·205", "+5K") },
            { "+2万", new Label("硬件套件·206", "+20K") },
            { "+10万", new Label("硬件套件·207", "+100K") },
            { "拉满产能", new Label("硬件套件·208", "Max Capacity") },
            { "自动补货", new Label("硬件套件·209", "Auto Restock") },
            { "降价10%", new Label("硬件套件·210", "−10% Price") },
            { "涨价10%", new Label("硬件套件·211", "+10% Price") },
            { "Super改款(+6%)", new Label("硬件套件·212", "Super Refresh (+6%)") },
            { "固件优化(+3%)", new Label("硬件套件·213", "Firmware (+3%)") },
            { "停产", new Label("硬件套件·214", "Discontinue") },
            { "已停产「", new Label("硬件套件·215", "Discontinued “") },
            { "恢复发售", new Label("硬件套件·216", "Resume Sales") },
            { "已恢复发售「", new Label("硬件套件·217", "Resumed sales of “") },
            { "归档删除", new Label("硬件套件·218", "Archive") },
            { "已归档移除「", new Label("硬件套件·219", "Archived “") },
            { "自研配件 × 自研笔记本 深度联动装配中心", new Label("硬件套件·220", "Custom Laptop Component Integration") },
            { "在这里可以把你自研的 <b>CPU / 内存 / 硬盘 / 屏幕 / 电池</b>（消费/笔记本级且已研发完成）直接装配到你的自研笔记本上（与原有自研 GPU 完美共存！）。\n", new Label("硬件套件·221", "Equip your custom laptops with completed consumer <b>CPUs, RAM, storage, displays, and batteries</b> alongside a custom GPU.\n") },
            { "装配后立即生效：<b>提升笔记本综合性能与原生平台等级 + 替换功耗与续航 + 免除对应配件外购 BOM 费用</b>，出货时自动消耗本仓库库存（缺货部分自动按外购价补齐，不会卡死生产）。", new Label("硬件套件·222", "Equipping components changes performance, power, battery life, and cash BOM. Shipments consume local stock and buy any shortfall externally.") },
            { "<color=#FF8A80>未检测到 MGT2_LaptopBiz 插件，笔记本联动不可用。</color>", new Label("硬件套件·223", "<color=#FF8A80>Laptop integration requires MGT2_LaptopBiz.</color>") },
            { "你还没有研发任何笔记本电脑。先按 <b>F9</b> 打开笔记本业务立项/发售一台笔记本后，即可在这里装配全家桶自研配件！", new Label("硬件套件·224", "Open laptop development with <b>F9</b> and develop a laptop before equipping its components.") },
            { "<color=#FFD166>[研发中]</color>", new Label("硬件套件·225", "<color=#FFD166>[In R&D]</color>") },
            { "<color=#7CE89B>[在售]</color>", new Label("硬件套件·226", "<color=#7CE89B>[On Sale]</color>") },
            { "原厂GPU", new Label("硬件套件·227", "Stock GPU") },
            { "自研GPU:", new Label("硬件套件·228", "Custom GPU:") },
            { "<b>{0}</b> ({1}年) {2}  |  当前综合性能 <color=#7CC4FF><b>{3:0.0}</b></color>  |  功耗 <b>{4:0}W / {5:0}W</b>（散热 {6:0}%）  |  续航 <b>{7:0.0}h</b>  |  组装现金BOM <b>${8}</b>（已省 <color=#7CE89B>${9}</color>）  |  {10}", new Label("硬件套件·229", "<b>{0}</b> ({1}) {2} | Perf <color=#7CC4FF><b>{3:0.0}</b></color> | Power <b>{4:0}W / {5:0}W</b> (thermal load {6:0}%) | Battery <b>{7:0.0}h</b> | Cash BOM <b>${8}</b> (saved <color=#7CE89B>${9}</color>) | {10}") },
            { "{0}（性能{1:0.0} · {2}W · 库存{3:N0}）", new Label("硬件套件·230", "{0} (perf {1:0.0} · {2}W · stock {3:N0})") },
            { "原厂外购件（未挂载自研）", new Label("硬件套件·231", "Stock Component") },
            { "<color=#9E9E9E>暂无可用自研", new Label("硬件套件·232", "<color=#9E9E9E>No custom ") },
            { "（需消费级且已研发完成）</color>", new Label("硬件套件·233", " (completed consumer model required)</color>") },
            { "切换自研型号 (", new Label("硬件套件·234", "Switch Component (") },
            { "款可选)", new Label("硬件套件·235", " available)") },
            { "已将「", new Label("硬件套件·236", "Changed “") },
            { "」的 ", new Label("硬件套件·237", "” ") },
            { " 恢复为原厂外购件", new Label("硬件套件·238", " to a stock component") },
            { "已将自研「", new Label("硬件套件·239", "Equipped custom “") },
            { "」装配到「", new Label("硬件套件·240", "” on “") },
            { "卸下", new Label("硬件套件·241", "Remove") },
            { "已卸下「", new Label("硬件套件·242", "Removed the custom component from “") },
            { "」的自研 ", new Label("硬件套件·243", "” (") },
            { "笔记本 #", new Label("硬件套件·244", "Laptop #") },
            { "【自研配件】", new Label("硬件套件·245", "[Custom Component]") },
            { "★[自研] ", new Label("硬件套件·246", "★ ") },
            { "[自研]", new Label("硬件套件·247", "[Custom]") },
            { "{0} {1} · {2} · {3} · 功耗 {4}W{5}{6}", new Label("硬件套件·248", "{0} {1} · {2} · {3} · Power {4}W{5}{6}") },
            { " · 固件优化", new Label("硬件套件·249", " · Firmware Optimized") },
            { "{0} 自研显卡 · {1} · 功耗 {2}W{3}{4}", new Label("硬件套件·250", "{0} Custom GPU · {1} · Power {2}W{3}{4}") },
            { " · 驱动优化", new Label("硬件套件·251", " · Driver Optimized") },
            { "笔记本装配", new Label("硬件套件·252", "Laptop Parts") },
            { "硬件工程部 · 核心配件研发与制造中心", new Label("硬件套件·253", "Hardware Engineering · Component R&D and Manufacturing") },
            { "正在读取硬件工程部状态...", new Label("硬件套件·254", "Loading hardware engineering...") },
            { "关闭提示", new Label("硬件套件·255", "Dismiss") },
            { "<b>{0}年 {1}月 第{2}周</b>   ·   公司资金 <b>{3}</b>   ·   空闲硬件工程部 <b>{4}</b> 间   ·   PC/笔记本游戏生态需求加成 <b>+{5:0.0}%</b>", new Label("硬件套件·256", "<b>{0}/{1}, Week {2}</b> · Funds <b>{3}</b> · Free Hardware Rooms <b>{4}</b> · PC Ecosystem Bonus <b>+{5:0.0}%</b>") },
            { "累计出货 / 装机", new Label("硬件套件·257", "Shipped / Installed") },
            { " 件", new Label("硬件套件·258", " units") },
            { "上周五大品类营收", new Label("硬件套件·259", "Last Week’s Revenue") },
            { "累计净收益", new Label("硬件套件·260", "Total Net Profit") },
            { "PC 游戏生态加成", new Label("硬件套件·261", "PC Ecosystem Bonus") },
            { "<b>五大自研核心配件经营总览</b>", new Label("硬件套件·262", "<b>Component Business Overview</b>") },
            { "<b>产线等级</b>", new Label("硬件套件·263", "<b>Line Level</b>") },
            { "<b>累计装机</b>", new Label("硬件套件·264", "<b>Installed Units</b>") },
            { "<b>生态联动与无缝融合说明</b>", new Label("硬件套件·265", "<b>Hardware and Ecosystem Guide</b>") },
            { "1. <b>还原硬件工程部研发体验</b>：每个在研项目占用 1 间硬件工程部，由在岗技术人员推进研发；可多建工程部同时研发 CPU / 内存 / 硬盘 / 屏幕 / 电池。\n", new Label("硬件套件·266", "1. <b>Hardware R&D</b>: Each active project takes one staffed hardware engineering room. Build more rooms to develop multiple components.\n") },
            { "2. <b>笔记本设计界面直接选配</b>：在「开发笔记本电脑」设计页里即可直接选用已完工的消费级自研配件（实时预览性能/功耗/续航/成本），立项自动绑定，无需再去单独窗口装配。\n", new Label("硬件套件·267", "2. <b>Laptop components</b>: Choose completed consumer parts in laptop design, preview their effects and equip them by starting development.\n") },
            { "3. <b>无缝融入原版主机 / 掌机硬件池</b>：已完工的自研 CPU / 显卡(自动同步) / 内存 / 硬盘 / 掌机屏幕会以<b>原版分类图标与你的自定义名称</b>出现在原版主机研发选件列表中，与原版年份解锁硬件<b>同屏共存对比</b>（绝不屏蔽原版硬件！），且自研配件自带更低研发集成费用与更高性能上限。\n", new Label("硬件套件·268", "3. <b>Console components</b>: Completed custom CPUs, GPUs, RAM, storage and handheld displays appear alongside standard parts with their category icons and custom names.\n") },
            { "4. <b>命名与存档</b>：点「改名」会同步主机配件列表中的型号名称，硬件业务状态随当前游戏存档一起保存。", new Label("硬件套件·269", "4. <b>Model names and saves</b>: Renaming updates the console picker. Hardware Suite data is stored with the current game save.") },
            { "<b>{0} 产线 Lv.{1}/{2}</b>   ·   本周剩余产能 <b>{3:N0} / {4:N0}</b>   ·   品牌声望 <b>{5:0}%</b>   ·   上周营收 <b>{6}</b>", new Label("硬件套件·270", "<b>{0} Line Lv.{1}/{2}</b> · Capacity Left <b>{3:N0}/{4:N0}</b> · Reputation <b>{5:0}%</b> · Last Week <b>{6}</b>") },
            { "升级产线 (", new Label("硬件套件·271", "Upgrade Line (") },
            { "<b>产线已满级</b>", new Label("硬件套件·272", "<b>Line Maxed</b>") },
            { "<b>立项研发新 {0}</b>   <color=#5A6577>（当代基准：{1} · {2}）</color>", new Label("硬件套件·273", "<b>Develop New {0}</b> <color=#5A6577>(Reference: {1} · {2})</color>") },
            { "<b>目标市场</b>", new Label("硬件套件·274", "<b>Market</b>") },
            { "<b>规格档位</b>", new Label("硬件套件·275", "<b>Tier</b>") },
            { "<b>架构路线</b>", new Label("硬件套件·276", "<b>Architecture</b>") },
            { "<b>自定义名称</b>", new Label("硬件套件·277", "<b>Model Name</b>") },
            { "留空自动命名：", new Label("硬件套件·278", "Default name: ") },
            { "提示：企业级利润更高且可注入原版主机池；消费级还可直接装入自研笔记本。", new Label("硬件套件·279", "Enterprise models can be used in consoles and offer higher margins. Consumer models can also be equipped in laptops.") },
            { "完工后将同时自动进入「笔记本直选」与「原版主机/掌机选件池」！", new Label("硬件套件·280", "Completed components enter the console or handheld picker and can be selected in eligible laptops.") },
            { "完工后可在「开发笔记本电脑」设计界面中直接选用，大幅拉长续航！", new Label("硬件套件·281", "Equip this battery in laptop design to extend battery life.") },
            { "<b>预估性能：</b>{0:0.0}（当代基准 {1:0.0}）  ·  <b>功耗：</b>{2}W  ·  <b>能效：</b>{3:0.00}\n", new Label("硬件套件·282", "<b>Performance:</b> {0:0.0} (reference {1:0.0}) · <b>Power:</b> {2}W · <b>Efficiency:</b> {3:0.00}\n") },
            { "<b>单件成本：</b>{4}  ·  <b>建议售价：</b>{5}  ·  <b>预计研发周期：</b>约 {6} 周", new Label("硬件套件·283", "<b>Unit Cost:</b> {4} · <b>Price:</b> {5} · <b>R&D Duration:</b> ~{6} wk") },
            { "启动研发 · 支付 ", new Label("硬件套件·284", "Start R&D · Pay ") },
            { "<b>已立项 / 在售 {0} 列表（{1} / {2}）</b>", new Label("硬件套件·285", "<b>{0} Projects and Products ({1}/{2})</b>") },
            { "暂无该品类自研产品，请在上方配置参数并点击「启动研发」。", new Label("硬件套件·286", "No models in this category. Configure one above and start R&D.") },
            { "<b>新名称</b>", new Label("硬件套件·287", "<b>New Name</b>") },
            { "输入自定义配件名...", new Label("硬件套件·288", "Enter a model name...") },
            { "」，原版主机/笔记本选件名已即时同步。", new Label("硬件套件·289", "”. Console and laptop component names updated.") },
            { "<color=#B45309>[研发中 {0:0}% · 约剩 {1} 周{2}]</color>", new Label("硬件套件·290", "<color=#B45309>[R&D {0:0}% · ~{1} wk left{2}]</color>") },
            { "<color=#6B7280>[已停产]</color>", new Label("硬件套件·291", "<color=#6B7280>[Discontinued]</color>") },
            { "<color=#0F6E3C>[在售", new Label("硬件套件·292", "<color=#0F6E3C>[On Sale") },
            { "  <color=#1A56DB>[原版主机池 · Tech {0} / 性能 {1}]</color>", new Label("硬件套件·293", "  <color=#1A56DB>[Console Part · Tech {0} / Perf {1}]</color>") },
            { "  <color=#1A56DB>[原版主机池可用]</color>", new Label("硬件套件·294", "  <color=#1A56DB>[Console Part Available]</color>") },
            { "有效性能 <b>{0:0.0}</b>  ·  功耗 <b>{1}W</b>  ·  成本 <b>{2}</b>  ·  售价 <b>{3}</b>  ·  库存 <b>{4:N0}</b>  ·  上周销量 <b>{5:N0}</b>  ·  累计出货 <b>{6:N0}</b>  ·  累计营收 <b>{7}</b>", new Label("硬件套件·295", "Performance <b>{0:0.0}</b> · Power <b>{1}W</b> · Unit Cost <b>{2}</b> · Price <b>{3}</b> · Stock <color=#4E9CEF><b>{4:N0}</b></color> · Last Week <b>{5:N0}</b> · Shipped <b>{6:N0}</b> · Revenue <b>{7}</b>") },
            { "取消研发（退回50%经费）", new Label("硬件套件·296", "Cancel R&D (50% refund)") },
            { "自动补货:开", new Label("硬件套件·297", "Restock: On") },
            { "自动补货:关", new Label("硬件套件·298", "Restock: Off") },
            { "<b>自研笔记本 · 既有型号配件换装中心</b>", new Label("硬件套件·299", "<b>Custom Laptop Parts · Existing Models</b>") },
            { "新立项笔记本可以直接在「开发笔记本电脑」设计界面中选配自研配件；对于<b>已经立项或在售的笔记本</b>，也可在此随时更换或升级你的自研 CPU / 内存 / 硬盘 / 屏幕 / 电池，立即免除外购 BOM 成本并提升性能与续航。", new Label("硬件套件·300", "Select parts for new laptop projects in laptop design. Replace or upgrade CPU, RAM, storage, display and battery for existing projects and released laptops here.") },
            { "未检测到 MGT2_LaptopBiz 插件，无法读取笔记本列表。", new Label("硬件套件·301", "Laptop integration requires MGT2_LaptopBiz.") },
            { "目前还没有已立项的自研笔记本。请前往硬件工程部「开发笔记本电脑」中设计你的第一台笔记本（设计界面内即可直接选配自研全家桶配件）。", new Label("硬件套件·302", "No custom laptops yet. Open Develop Laptop from Hardware Engineering and select custom components in the design tab.") },
            { "<color=#B45309>[研发中]</color>", new Label("硬件套件·303", "<color=#B45309>[In R&D]</color>") },
            { "<color=#0F6E3C>[在售]</color>", new Label("硬件套件·304", "<color=#0F6E3C>[On Sale]</color>") },
            { "<color=#6B7280>[未发售]</color>", new Label("硬件套件·305", "<color=#6B7280>[Unreleased]</color>") },
            { "<b>{0}</b>  ({1}年立项)  {2}   ·   已关联自研显卡：{3}", new Label("硬件套件·306", "<b>{0}</b> ({1}) {2} · Custom GPU: {3}") },
            { "无", new Label("硬件套件·307", "None") },
            { "综合性能 <b>{0:0.0}</b>  ·  功耗 <b>{1:0}W</b> / 散热上限 <b>{2:0}W</b>  ·  续航 <b>{3:0.0}h</b>  ·  原BOM <b>${4:N0}</b> → 实际组装支出 <color=#0F6E3C><b>${5:N0}</b></color>  ·  累计销量 <b>{6:N0}</b>", new Label("硬件套件·308", "Performance <b>{0:0.0}</b> · Power <b>{1:0}W</b> / Thermal Limit <b>{2:0}W</b> · Battery <b>{3:0.0}h</b> · Original BOM <b>${4:N0}</b> → Cash BOM <color=#0F6E3C><b>${5:N0}</b></color> · Total Sales <b>{6:N0}</b>") },
            { "★ {0}  (性能 {1:0.0} · {2}W · 库存 {3:N0})", new Label("硬件套件·309", "★ {0} (perf {1:0.0} · {2}W · stock {3:N0})") },
            { "外购原厂件（暂无已完工消费级自研", new Label("硬件套件·310", "Stock part (no completed consumer ") },
            { "外购原厂件（可选 ", new Label("硬件套件·311", "Stock part (") },
            { " 款自研配件）", new Label("硬件套件·312", " custom options)") },
            { "切换自研", new Label("硬件套件·313", "Switch Part") },
            { "装配自研", new Label("硬件套件·314", "Equip Custom") },
            { "已更新「", new Label("硬件套件·315", "Updated “") },
            { "」的自研", new Label("硬件套件·316", "” custom ") },
            { "装配。", new Label("硬件套件·317", ".") },
            { "拆下", new Label("硬件套件·318", "Remove") },
            { "已恢复「", new Label("硬件套件·319", "Restored “") },
            { "」使用外购", new Label("硬件套件·320", "” to stock ") },
            { "新笔记本立项成功，已自动装配 ", new Label("硬件套件·321", "Laptop development started with ") },
            { " 项自研全家桶配件！", new Label("硬件套件·322", " custom components equipped.") },
            { "<b>★ 自研全家桶核心配件直选</b>（与上方自研显卡叠加，立项自动装配并实时预览）", new Label("硬件套件·323", "<b>★ Select Custom Components</b> (compatible with custom GPUs; preview updates live)") },
            { "一键选最强", new Label("硬件套件·324", "Select Best") },
            { "恢复全外购", new Label("硬件套件·325", "Use Stock Parts") },
            { "配件研发中心", new Label("硬件套件·326", "Component R&D") },
            { "★ {0}  (性能 {1:0.0} · {2}W · 库存 {3:N0} · 免外购BOM)", new Label("硬件套件·327", "★ {0} (perf {1:0.0} · {2}W · stock {3:N0} · no purchased BOM)") },
            { "外购原厂件（有 ", new Label("硬件套件·328", "Stock part (") },
            { " 款自研", new Label("硬件套件·329", " custom ") },
            { "可选）", new Label("硬件套件·330", " available)") },
            { "选用自研", new Label("硬件套件·331", "Select Custom") },
            { "外购", new Label("硬件套件·332", "Use Stock") },
            { "提示：点击右上角「配件研发中心」立项并完成消费级 CPU/内存/硬盘/屏幕/电池后，即可在此处直接选用。", new Label("硬件套件·333", "Develop consumer-grade CPUs, RAM, storage, displays and batteries in Component R&D to equip them here.") },
            { "开发核心配件", new Label("硬件套件·334", "Develop Components") },
            { "硬件全家桶 · CPU/内存/硬盘/屏幕/电池", new Label("硬件套件·335", "Hardware Suite · CPU / RAM / Storage / Display / Battery") },
            { "启用硬件全家桶研发业务（CPU/内存/硬盘/屏幕/电池）", new Label("硬件套件·336", "Enable the Hardware Suite business (CPU, RAM, storage, display, battery).") },
            { "打开/关闭硬件全家桶研发窗口的快捷键（默认 F11，避开二手市场 F10）", new Label("硬件套件·337", "Hotkey to toggle Hardware Suite (default F11).") },
            { "在屏幕右上侧显示旧版悬浮快捷按钮（默认关闭，改用原生菜单入口）", new Label("硬件套件·338", "Show an optional floating shortcut alongside the native menu entry.") },
            { "硬件工程部未就绪，请建造硬件工程部并安排至少 1 名空闲技术人员。", new Label("硬件套件·339", "Hardware Lab (Console Development room) not ready. Build a Console Development room (Research → Miscellaneous) and assign at least 1 idle Technician.") },
            { "组装已停止", new Label("硬件套件·340", "Assembly stopped") },
            { "清仓期间暂停组装", new Label("硬件套件·341", "Assembly paused during clearance") },
            { "组装产线已启用", new Label("硬件套件·342", "Assembly line active") },
            { "联动显卡 {0} · 库存 {1:N0} 张", new Label("硬件套件·343", "Linked GPU {0} · {1:N0} in stock") },
            { "上周因显卡缺货少组装 {0:N0} 台。", new Label("硬件套件·344", "GPU shortage prevented assembly of {0:N0} laptops last week.") },
            { "联动显卡暂无库存，组装需要补货。", new Label("硬件套件·345", "The linked GPU is out of stock. Replenish it to resume assembly.") },
            { "自动补货已开启，请检查共享产能和资金。", new Label("硬件套件·346", "Auto-restock is on. Check shared capacity and available cash.") },
            { "联动显卡未自动补货，请手动生产或开启自动补货。", new Label("硬件套件·347", "The linked GPU has no active auto-restock. Produce a batch or enable auto-restock.") },
            { "前往显卡产线", new Label("硬件套件·348", "Open GPU production") },
            { "显示停售卡 ({0})", new Label("硬件套件·349", "Show Paused ({0})") },
            { "隐藏停售卡 ({0})", new Label("硬件套件·350", "Hide Paused ({0})") },
            { "[停售] ", new Label("硬件套件·351", "[Paused] ") },
            { "当前无在售同年代游戏显卡（有 {0} 张已停售显卡已折叠，点击右侧可展开）", new Label("硬件套件·352", "No active gaming GPUs for this era ({0} paused hidden; click toggle to show)") },
            { "显示停售/停产 ({0})", new Label("硬件套件·353", "Show Inactive ({0})") },
            { "隐藏停售/停产 ({0})", new Label("硬件套件·354", "Hide Inactive ({0})") },
            { "<color=#64748B>[已停产]</color>", new Label("硬件套件·355", "<color=#64748B>[Discontinued]</color>") },
            { "<color=#64748B>[已停售]</color>", new Label("硬件套件·357", "<color=#64748B>[Paused]</color>") },
            { "当前没有研发中或在售的自研显卡（另有 {0} 张已停售/停产显卡已折叠，点击上方按钮可展开查看或恢复销售）。", new Label("硬件套件·358", "No active or in-development GPUs ({0} paused/discontinued hidden; click above to show or resume sales).") },
            { "堆叠缓存多芯粒处理器", new Label("硬件套件·359", "Stacked-cache chiplet processor") },
            { "异构混合键合处理器", new Label("硬件套件·360", "Hybrid-bonded heterogeneous processor") },
            { "三维堆叠异构处理器", new Label("硬件套件·361", "3D-stacked heterogeneous processor") },
            { "低压宽通道内存", new Label("硬件套件·362", "Low-voltage wide-channel memory") },
            { "高密度 DDR6 内存", new Label("硬件套件·363", "High-density DDR6 memory") },
            { "堆叠式统一内存", new Label("硬件套件·364", "Stacked unified memory") },
            { "直连式 NVMe 旗舰固态", new Label("硬件套件·365", "Direct-attached flagship NVMe SSD") },
            { "高层堆叠 NAND 固态", new Label("硬件套件·366", "High-layer 3D NAND SSD") },
            { "分区式大容量固态", new Label("硬件套件·367", "High-capacity zoned SSD") },
            { "高刷双层 OLED 面板", new Label("硬件套件·368", "High-refresh tandem OLED panel") },
            { "高亮 MicroLED 面板", new Label("硬件套件·369", "High-brightness MicroLED panel") },
            { "自适应高密度 MicroLED 面板", new Label("硬件套件·370", "Adaptive high-density MicroLED panel") },
            { "锂金属固态电池", new Label("硬件套件·371", "Solid-state lithium-metal battery") },
            { "薄层固态复合电芯", new Label("硬件套件·372", "Thin-layer solid-state composite cell") },
            { "多层长寿命固态电池", new Label("硬件套件·373", "Long-life multilayer solid-state battery") },
            { "生产 {0:N0} 张", new Label("硬件套件·374", "Produce {0:N0}") },
            { "调拨 {0:N0} 张至 AI 机房", new Label("硬件套件·375", "Transfer {0:N0} to AI fleet") },
            { "批量调拨 {0:N0} 张至 AI 机房", new Label("硬件套件·376", "Transfer a batch of {0:N0} to AI") },
            { "调拨最大批次（{0:N0} 张）", new Label("硬件套件·377", "Transfer max batch ({0:N0})") },
            { "已将 {0:N0} 张算力卡转入自用 AI 机房。", new Label("硬件套件·378", "Transferred {0:N0} compute cards to the AI fleet.") },
            { "AI 机房没有可接收的算力容量。", new Label("硬件套件·379", "The AI fleet has no capacity for another compute card.") },
        };

        private static Func<string, string> _translate;
        private static FieldInfo _activeLanguage;

        public static string Get(string source)
        {
            Label label;
            if (string.IsNullOrEmpty(source) || !Labels.TryGetValue(source, out label)) return source;
            if (_translate == null)
            {
                var engine = HardwareSuitePlugin.FindType("Mgt2Localization.LocalizationEngine");
                if (engine == null) return label.English;
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var method = engine.GetMethod("Translate", flags);
                if (method == null) return label.English;
                _activeLanguage = engine.GetField("ActiveLang", flags);
                _translate = (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>), method);
            }
            string language = _activeLanguage == null ? "en" : (string)_activeLanguage.GetValue(null);
            if (language == "zh-CN") return source;
            string translated = _translate(label.Key);
            return translated == label.Key || translated.EndsWith(label.Key.Substring(4), StringComparison.Ordinal) ? label.English : translated;
        }

        internal static string GetEnglish(string source)
        {
            Label label;
            return !string.IsNullOrEmpty(source) && Labels.TryGetValue(source, out label) ? label.English : source;
        }
    }
}
