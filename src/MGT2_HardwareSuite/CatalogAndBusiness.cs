using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Mgt2HardwareSuite
{
    public static class HardwareCatalog
    {
        public static readonly PartReference[] AllReferences;

        static HardwareCatalog()
        {
            var list = new List<PartReference>();

            // ===================== CPU (1976 - 2034) =====================
            Add(list, PartCategory.Cpu, "cpu_76", "8位微处理器 (8080/Z80 级)", 1976, 0, "8-bit 单核", 2.5f, 0.90f, 3, 18, 45);
            Add(list, PartCategory.Cpu, "cpu_79", "16位微处理器 (8086/68000 级)", 1979, 0, "16-bit 单核", 5.5f, 0.95f, 4, 38, 95);
            Add(list, PartCategory.Cpu, "cpu_83", "保护模式处理器 (286 级)", 1983, 1, "16-bit 高频", 9.0f, 1.00f, 5, 58, 145);
            Add(list, PartCategory.Cpu, "cpu_86", "32位先驱处理器 (386DX 级)", 1986, 1, "32-bit 单核", 14.0f, 1.00f, 6, 95, 230);
            Add(list, PartCategory.Cpu, "cpu_89", "流水线处理器 (486DX 级)", 1989, 2, "32-bit FPU", 20.0f, 1.02f, 8, 130, 310);
            Add(list, PartCategory.Cpu, "cpu_93", "超标量处理器 (Pentium 级)", 1993, 2, "超标量 32-bit", 28.0f, 1.04f, 12, 165, 390);
            Add(list, PartCategory.Cpu, "cpu_98", "多媒体指令处理器 (PIII/Athlon 级)", 1998, 3, "SSE 架构", 39.0f, 1.05f, 22, 185, 430);
            Add(list, PartCategory.Cpu, "cpu_03", "64位高能效处理器 (Athlon64/Pentium M 级)", 2003, 4, "64-bit 单/双核", 52.0f, 1.08f, 30, 200, 470);
            Add(list, PartCategory.Cpu, "cpu_07", "多核酷睿架构 (Core 2/Phenom 级)", 2007, 5, "双核/四核", 64.0f, 1.10f, 38, 215, 510);
            Add(list, PartCategory.Cpu, "cpu_11", "环形总线处理器 (Sandy Bridge 级)", 2011, 5, "4核8线程", 75.0f, 1.12f, 45, 230, 540);
            Add(list, PartCategory.Cpu, "cpu_17", "模块化多核架构 (Zen/Coffee Lake 级)", 2017, 6, "8核16线程", 86.0f, 1.15f, 50, 260, 620);
            Add(list, PartCategory.Cpu, "cpu_21", "先进制程混合架构 (M1/Alder Lake 级)", 2021, 7, "12~16核 异构", 94.0f, 1.22f, 48, 290, 690);
            Add(list, PartCategory.Cpu, "cpu_25", "3D大缓存/2nm 旗舰处理器 (X3D/M4 Max 级)", 2025, 8, "16~24核 3D缓存", 102.0f, 1.28f, 52, 330, 790);
            Add(list, PartCategory.Cpu, "cpu_27", "堆叠缓存多芯粒处理器", 2027, 8, "32C/64T · 3D SRAM", 108.0f, 1.34f, 51, 350, 830);
            Add(list, PartCategory.Cpu, "cpu_30", "异构混合键合处理器", 2030, 8, "48C/96T · 2.5D", 120.0f, 1.43f, 50, 380, 890);
            Add(list, PartCategory.Cpu, "cpu_34", "三维堆叠异构处理器", 2034, 8, "64C/128T · 3D SoC", 137.0f, 1.53f, 49, 420, 980);

            // ===================== 内存 RAM (1976 - 2034) =====================
            Add(list, PartCategory.Ram, "ram_76", "64KB 动态内存模组", 1976, 0, "64KB DRAM", 2.0f, 0.95f, 1, 14, 35);
            Add(list, PartCategory.Ram, "ram_82", "512KB~1MB SIMM 内存", 1982, 1, "1MB SIMM", 9.0f, 1.00f, 2, 28, 68);
            Add(list, PartCategory.Ram, "ram_88", "4MB~8MB FPM 内存", 1988, 2, "8MB FPM", 18.0f, 1.00f, 2, 42, 100);
            Add(list, PartCategory.Ram, "ram_94", "32MB EDO 内存", 1994, 3, "32MB EDO", 30.0f, 1.02f, 2, 52, 125);
            Add(list, PartCategory.Ram, "ram_98", "128MB SDRAM", 1998, 3, "128MB PC133", 42.0f, 1.05f, 3, 55, 130);
            Add(list, PartCategory.Ram, "ram_02", "512MB~1GB DDR 内存", 2002, 4, "1GB DDR-400", 54.0f, 1.08f, 3, 58, 140);
            Add(list, PartCategory.Ram, "ram_06", "4GB DDR2 内存", 2006, 5, "4GB DDR2-800", 65.0f, 1.10f, 3, 62, 150);
            Add(list, PartCategory.Ram, "ram_10", "8GB DDR3 内存", 2010, 5, "8GB DDR3-1600", 74.0f, 1.12f, 2, 65, 158);
            Add(list, PartCategory.Ram, "ram_15", "16GB DDR4 内存", 2015, 6, "16GB DDR4-3200", 84.0f, 1.16f, 2, 72, 175);
            Add(list, PartCategory.Ram, "ram_21", "32GB DDR5 / LPDDR5 内存", 2021, 7, "32GB DDR5-6000", 94.0f, 1.22f, 2, 95, 230);
            Add(list, PartCategory.Ram, "ram_25", "64GB LPDDR5X / DDR5-8000", 2025, 8, "64GB 高频低延迟", 102.0f, 1.28f, 2, 125, 295);
            Add(list, PartCategory.Ram, "ram_27", "低压宽通道内存", 2027, 8, "96 GB · LPDDR6", 108.0f, 1.35f, 2, 131, 310);
            Add(list, PartCategory.Ram, "ram_30", "高密度 DDR6 内存", 2030, 8, "128 GB · DDR6", 120.0f, 1.44f, 2, 146, 340);
            Add(list, PartCategory.Ram, "ram_34", "堆叠式统一内存", 2034, 8, "192 GB · 3D DRAM", 137.0f, 1.56f, 2, 160, 370);

            // ===================== 硬盘 Storage (1976 - 2034) =====================
            Add(list, PartCategory.Storage, "sto_76", "磁带/软盘存储系统", 1976, 0, "360KB 软驱", 2.0f, 0.90f, 2, 20, 48);
            Add(list, PartCategory.Storage, "sto_82", "10MB~20MB 机械硬盘", 1982, 1, "20MB HDD", 10.0f, 0.95f, 4, 48, 115);
            Add(list, PartCategory.Storage, "sto_89", "120MB IDE 硬盘", 1989, 2, "120MB IDE", 20.0f, 1.00f, 4, 58, 138);
            Add(list, PartCategory.Storage, "sto_95", "2GB~4GB EIDE 硬盘", 1995, 3, "4GB HDD", 33.0f, 1.02f, 4, 62, 148);
            Add(list, PartCategory.Storage, "sto_00", "40GB 7200转 硬盘", 2000, 4, "40GB ATA", 46.0f, 1.04f, 4, 65, 155);
            Add(list, PartCategory.Storage, "sto_05", "250GB SATA 硬盘", 2005, 4, "250GB SATA", 58.0f, 1.06f, 4, 68, 165);
            Add(list, PartCategory.Storage, "sto_10", "256GB SATA 固态硬盘", 2010, 5, "256GB SATA SSD", 72.0f, 1.14f, 2, 85, 205);
            Add(list, PartCategory.Storage, "sto_15", "512GB NVMe Gen3 SSD", 2015, 6, "512GB PCIe 3.0", 83.0f, 1.18f, 3, 90, 220);
            Add(list, PartCategory.Storage, "sto_20", "1TB NVMe Gen4 SSD", 2020, 7, "1TB PCIe 4.0", 93.0f, 1.22f, 3, 100, 245);
            Add(list, PartCategory.Storage, "sto_24", "2TB~4TB NVMe Gen5 旗舰固态", 2024, 8, "4TB PCIe 5.0", 102.0f, 1.26f, 4, 135, 320);
            Add(list, PartCategory.Storage, "sto_27", "直连式 NVMe 旗舰固态", 2027, 8, "8 TB · PCIe 6.0", 110.0f, 1.33f, 4, 141, 335);
            Add(list, PartCategory.Storage, "sto_30", "高层堆叠 NAND 固态", 2030, 8, "16 TB · PCIe 7.0", 123.0f, 1.42f, 4, 154, 360);
            Add(list, PartCategory.Storage, "sto_34", "分区式大容量固态", 2034, 8, "32 TB · NVMe/ZNS", 141.0f, 1.55f, 4, 172, 410);

            // ===================== 屏幕 Screen (1976 - 2034) =====================
            Add(list, PartCategory.Screen, "scr_76", "单色 CRT 显示屏", 1976, 0, "单色 CRT", 2.5f, 0.90f, 12, 28, 68);
            Add(list, PartCategory.Screen, "scr_84", "彩色 CGA/EGA 显示屏", 1984, 1, "彩色 EGA", 10.0f, 0.95f, 14, 48, 115);
            Add(list, PartCategory.Screen, "scr_90", "被动矩阵 VGA 液晶屏", 1990, 2, "VGA STN-LCD", 20.0f, 1.00f, 10, 68, 165);
            Add(list, PartCategory.Screen, "scr_96", "有源矩阵 TFT XGA 屏", 1996, 3, "XGA TFT", 34.0f, 1.04f, 11, 88, 210);
            Add(list, PartCategory.Screen, "scr_02", "宽屏 WXGA 液晶屏", 2002, 4, "WXGA LCD", 48.0f, 1.08f, 12, 95, 228);
            Add(list, PartCategory.Screen, "scr_08", "1080p LED 背光屏", 2008, 5, "FHD LED", 64.0f, 1.12f, 10, 105, 255);
            Add(list, PartCategory.Screen, "scr_14", "高色域 1080p/2K IPS 屏", 2014, 6, "2K 100%sRGB IPS", 79.0f, 1.16f, 10, 120, 290);
            Add(list, PartCategory.Screen, "scr_19", "2K 165Hz 电竞高刷屏", 2019, 7, "2K 165Hz IPS", 90.0f, 1.20f, 12, 145, 348);
            Add(list, PartCategory.Screen, "scr_23", "4K MiniLED / Tandem OLED 屏", 2023, 8, "4K 240Hz OLED", 102.0f, 1.25f, 11, 185, 440);
            Add(list, PartCategory.Screen, "scr_27", "高刷双层 OLED 面板", 2027, 8, "4K · 360 Hz · OLED", 113.0f, 1.32f, 11, 196, 465);
            Add(list, PartCategory.Screen, "scr_30", "高亮 MicroLED 面板", 2030, 8, "5K · 240 Hz · MicroLED", 126.0f, 1.43f, 10, 219, 510);
            Add(list, PartCategory.Screen, "scr_34", "自适应高密度 MicroLED 面板", 2034, 8, "6K · 360 Hz · MicroLED", 145.0f, 1.57f, 10, 247, 570);

            // ===================== 电池 Battery (1976 - 2034) =====================
            Add(list, PartCategory.Battery, "bat_76", "基础直流供电/镍镉电池", 1976, 0, "NiCd 早期电芯", 8.0f, 0.90f, 0, 15, 38);
            Add(list, PartCategory.Battery, "bat_86", "高容量镍镉电池包", 1986, 1, "NiCd 3h 级", 18.0f, 0.95f, 0, 22, 55);
            Add(list, PartCategory.Battery, "bat_92", "镍氢环保电池", 1992, 2, "NiMH 4h 级", 30.0f, 1.00f, 0, 28, 68);
            Add(list, PartCategory.Battery, "bat_97", "早期锂离子电池", 1997, 3, "Li-Ion 45Wh", 44.0f, 1.05f, 0, 35, 85);
            Add(list, PartCategory.Battery, "bat_04", "轻薄锂聚合物电池", 2004, 4, "Li-Po 55Wh", 58.0f, 1.10f, 0, 42, 102);
            Add(list, PartCategory.Battery, "bat_11", "高密度快充锂电", 2011, 5, "Li-Po 70Wh", 73.0f, 1.15f, 0, 50, 120);
            Add(list, PartCategory.Battery, "bat_18", "高倍率快充电芯", 2018, 6, "85Wh 快充", 86.0f, 1.20f, 0, 62, 148);
            Add(list, PartCategory.Battery, "bat_23", "硅碳负极超长续航电池", 2023, 7, "99Wh 硅碳负极", 96.0f, 1.25f, 0, 78, 188);
            Add(list, PartCategory.Battery, "bat_26", "次世代全固态电池", 2026, 8, "120Wh 固态电池", 104.0f, 1.32f, 0, 105, 250);
            Add(list, PartCategory.Battery, "bat_27", "锂金属固态电池", 2027, 8, "130 Wh · Li-metal", 109.0f, 1.36f, 0, 110, 262);
            Add(list, PartCategory.Battery, "bat_30", "薄层固态复合电芯", 2030, 8, "155 Wh · Li-metal", 122.0f, 1.47f, 0, 123, 292);
            Add(list, PartCategory.Battery, "bat_34", "多层长寿命固态电池", 2034, 8, "180 Wh · Li-metal", 139.0f, 1.60f, 0, 140, 330);

            AllReferences = list.ToArray();
        }

        private static void Add(List<PartReference> list, PartCategory cat, string id, string name, int year, int tier, string spec, float perf, float eff, int power, long cost, long price)
        {
            list.Add(new PartReference
            {
                Category = cat,
                Id = id,
                Name = name,
                Year = year,
                Tier = tier,
                SpecLabel = spec,
                Perf = perf,
                Efficiency = eff,
                PowerWatts = power,
                UnitCost = cost,
                BasePrice = price
            });
        }

        public static string CategoryName(PartCategory cat)
        {
            switch (cat)
            {
                case PartCategory.Cpu: return HardwareText.Get("CPU 处理器");
                case PartCategory.Ram: return HardwareText.Get("内存 RAM");
                case PartCategory.Storage: return HardwareText.Get("硬盘存储");
                case PartCategory.Screen: return HardwareText.Get("显示屏幕");
                case PartCategory.Battery: return HardwareText.Get("电池模块");
                default: return HardwareText.Get("硬件配件");
            }
        }

        public static string CategoryShort(PartCategory cat)
        {
            switch (cat)
            {
                case PartCategory.Cpu: return "CPU";
                case PartCategory.Ram: return HardwareText.Get("内存");
                case PartCategory.Storage: return HardwareText.Get("硬盘");
                case PartCategory.Screen: return HardwareText.Get("屏幕");
                case PartCategory.Battery: return HardwareText.Get("电池");
                default: return HardwareText.Get("配件");
            }
        }

        public static string ArchName(PartCategory cat, ArchStyle arch)
        {
            switch (cat)
            {
                case PartCategory.Cpu:
                    if (arch == ArchStyle.HighPerf) return HardwareText.Get("x86 极致高频");
                    if (arch == ArchStyle.LowPower) return HardwareText.Get("低功耗精简(ARM/RISC)");
                    return HardwareText.Get("多核均衡架构");
                case PartCategory.Ram:
                    if (arch == ArchStyle.HighPerf) return HardwareText.Get("高频超频颗粒");
                    if (arch == ArchStyle.LowPower) return HardwareText.Get("低电压 LPDDR");
                    return HardwareText.Get("标准 JEDEC 稳定");
                case PartCategory.Storage:
                    if (arch == ArchStyle.HighPerf) return HardwareText.Get("旗舰高速主控/SLC");
                    if (arch == ArchStyle.LowPower) return HardwareText.Get("高容节能型");
                    return HardwareText.Get("均衡主流 TLC/HDD");
                case PartCategory.Screen:
                    if (arch == ArchStyle.HighPerf) return HardwareText.Get("高刷广色域/OLED");
                    if (arch == ArchStyle.LowPower) return HardwareText.Get("护眼低功耗面板");
                    return HardwareText.Get("标准均衡显示");
                case PartCategory.Battery:
                    if (arch == ArchStyle.HighPerf) return HardwareText.Get("高密度超长续航");
                    if (arch == ArchStyle.LowPower) return HardwareText.Get("安全长寿低返修");
                    return HardwareText.Get("标准经济电芯");
                default:
                    return HardwareText.Get("标准路线");
            }
        }

        public static string MarketName(PartCategory cat, PartMarket m)
        {
            if (m == PartMarket.Consumer) return HardwareText.Get("消费/笔记本级");
            switch (cat)
            {
                case PartCategory.Cpu: return HardwareText.Get("服务器/工作站级");
                case PartCategory.Ram: return HardwareText.Get("服务器 ECC 级");
                case PartCategory.Storage: return HardwareText.Get("企业级存储");
                case PartCategory.Screen: return HardwareText.Get("专业色准/电竞级");
                case PartCategory.Battery: return HardwareText.Get("工业级高密电芯");
                default: return HardwareText.Get("企业级");
            }
        }

        public static string TierName(int tier)
        {
            switch (tier)
            {
                case 1: return HardwareText.Get("入门级 (T1)");
                case 2: return HardwareText.Get("主流级 (T2)");
                case 3: return HardwareText.Get("高端级 (T3)");
                default: return HardwareText.Get("旗舰级 (T4)");
            }
        }

        public static PartReference BestReferenceForYear(PartCategory cat, int year)
        {
            PartReference best = null;
            for (int i = 0; i < AllReferences.Length; i++)
            {
                var r = AllReferences[i];
                if (r.Category != cat) continue;
                if (r.Year <= year)
                {
                    if (best == null || r.Year > best.Year || (r.Year == best.Year && r.Perf > best.Perf))
                        best = r;
                }
            }
            if (best == null)
            {
                for (int i = 0; i < AllReferences.Length; i++)
                {
                    if (AllReferences[i].Category == cat) { best = AllReferences[i]; break; }
                }
            }
            return best;
        }
    }

    public static class HardwareBusiness
    {
        public const int MaxProductsPerCategory = 10;
        public const int MaxCapacityLevel = 10;
        public const int MaxStockPerProduct = 5000000;

        // Reflection cache for checking IndustryBusiness / LaptopBiz room reservation
        private static bool _roomCheckBound;
        private static MethodInfo _industryIsReserved;

        private static void BindExternalRoomCheck()
        {
            if (_roomCheckBound) return;
            _roomCheckBound = true;
            try
            {
                var asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length; i++)
                {
                    var t = asms[i].GetType("Mgt2Industry.HardwareDepartment");
                    if (t != null)
                    {
                        _industryIsReserved = t.GetMethod("IsReserved", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(mainScript), typeof(int) }, null);
                        break;
                    }
                }
            }
            catch { }
        }

        public static bool IsRoomUsedBySuite(HardwareSuiteState state, int roomId, HardwareProduct ignoreProduct = null)
        {
            if (state == null || roomId < 0) return false;
            for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
            {
                var st = state.GetCategory(HardwareSuiteState.AllCategories[c]);
                for (int i = 0; i < st.products.Count; i++)
                {
                    var p = st.products[i];
                    if (p == null || p == ignoreProduct) continue;
                    if (p.roomId == roomId && (p.researchWeeksLeft > 0 || p.refreshWeeksLeft > 0))
                        return true;
                }
            }
            return false;
        }

        public static bool IsRoomReservedExternally(mainScript main, int roomId)
        {
            BindExternalRoomCheck();
            if (_industryIsReserved == null || main == null) return false;
            try
            {
                object res = _industryIsReserved.Invoke(null, new object[] { main, roomId });
                return res is bool && (bool)res;
            }
            catch { return false; }
        }

        public static float ComputeRoomWork(mainScript main, roomScript room, out string reason)
        {
            int technicians;
            return GetRoomResearchWork(main, room, out technicians, out reason);
        }

        internal const float FourExpertResearchWork = 5.6f;

        internal static float GetRoomResearchWork(mainScript main, roomScript room, out int technicians, out string reason)
        {
            technicians = 0;
            reason = "";
            if (room == null) { reason = HardwareText.Get("硬件工程部不存在"); return 0f; }
            if (room.taskID != -1) { reason = HardwareText.Get("硬件工程部正在处理原版任务"); return 0f; }
            if (room.pause) { reason = HardwareText.Get("硬件工程部已暂停"); return 0f; }

            float expertEquivalent = 0f;
            if (main != null && main.arrayCharactersScripts != null)
            {
                var chars = main.arrayCharactersScripts;
                for (int i = 0; i < chars.Length; i++)
                {
                    var ch = chars[i];
                    if (ch == null || ch.mS_ != main) continue;
                    if (ch.roomID != room.myID || ch.picked || ch.krank > 0) continue;
                    float tech = ch.s_technik;
                    if (float.IsNaN(tech) || float.IsInfinity(tech)) continue;
                    technicians++;
                    expertEquivalent += Mathf.Clamp01(tech / 100f);
                }
            }
            if (technicians == 0) reason = HardwareText.Get("硬件工程部无在岗员工");
            return 0.45f * ScaleResearchTeam(technicians) + 0.95f * ScaleResearchTeam(expertEquivalent);
        }

        private static float ScaleResearchTeam(float staff)
        {
            if (staff <= 6f) return staff;
            float extra = staff - 6f;
            // The marginal gain starts at one and decreases smoothly after the first six.
            return 6f + 0.55f * (1f - Mathf.Exp(-extra)) +
                1.8f * (Mathf.Sqrt(1f + extra / 2f) - 1f);
        }

        internal static int EstimateResearchWeeks(float points, float weeklyWork)
        {
            return weeklyWork > 0f ? Mathf.Max(1, Mathf.CeilToInt((points - 0.01f) / weeklyWork)) : 0;
        }

        public static int FindAvailableHardwareRoom(mainScript main, HardwareSuiteState state, out string reason)
        {
            reason = "";
            if (main == null || main.arrayRoomScripts == null)
            {
                reason = HardwareText.Get("未找到房间列表");
                return -1;
            }

            bool foundAnyHwRoom = false;
            string lastErr = HardwareText.Get("没有空闲的硬件工程部");
            for (int i = 0; i < main.arrayRoomScripts.Length; i++)
            {
                var r = main.arrayRoomScripts[i];
                if (r == null || r.typ != 8) continue; // typ 8 = 硬件工程部
                foundAnyHwRoom = true;

                if (IsRoomUsedBySuite(state, r.myID) || IsRoomReservedExternally(main, r.myID))
                {
                    lastErr = HardwareText.Get("所有硬件工程部均有研发任务（可多建一间硬件工程部并行研发）");
                    continue;
                }

                string workErr;
                float w = ComputeRoomWork(main, r, out workErr);
                if (w > 0f) return r.myID;
                if (!string.IsNullOrEmpty(workErr)) lastErr = workErr;
            }

            reason = foundAnyHwRoom ? lastErr : HardwareText.Get("请先建造一间「硬件工程部」并安排技术人员");
            return -1;
        }

        public static roomScript FindRoomById(mainScript main, int roomId)
        {
            if (main == null || main.arrayRoomScripts == null || roomId < 0) return null;
            for (int i = 0; i < main.arrayRoomScripts.Length; i++)
            {
                var r = main.arrayRoomScripts[i];
                if (r != null && r.myID == roomId) return r;
            }
            return null;
        }

        public static HardwareDesign CreateDesign(PartCategory cat, PartMarket market, ArchStyle arch, int year, int tier, string customName)
        {
            year = Math.Max(1976, year);
            tier = Mathf.Clamp(tier, 1, 4);
            var r = HardwareCatalog.BestReferenceForYear(cat, year);

            // Tier multipliers: T1=0.76, T2=0.94, T3=1.12, T4=1.30
            float tierPerfMul = 0.58f + tier * 0.18f;
            float tierCostMul = 0.62f + tier * 0.28f;
            float tierPowMul = 0.72f + tier * 0.14f;

            // Market multipliers (Enterprise has higher perf/cost/price, slightly higher power)
            float mktPerf = market == PartMarket.Enterprise ? 1.12f : 1.0f;
            float mktCost = market == PartMarket.Enterprise ? 1.55f : 1.0f;
            float mktPrice = market == PartMarket.Enterprise ? 1.80f : 1.0f;
            float mktPow = market == PartMarket.Enterprise ? 1.15f : 1.0f;

            // Architecture style trade-offs
            float archPerf = 1.0f, archEff = 1.0f, archPow = 1.0f, archCost = 1.0f, archEco = 1.0f;
            if (arch == ArchStyle.HighPerf)
            {
                archPerf = 1.14f;
                archEff = 0.92f;
                archPow = 1.22f;
                archCost = 1.18f;
                archEco = 1.05f;
            }
            else if (arch == ArchStyle.LowPower)
            {
                archPerf = 0.95f;
                archEff = 1.22f;
                archPow = 0.72f;
                archCost = 1.08f;
                archEco = 1.08f;
            }

            float perf = ReferencePerformance(r, year) * tierPerfMul * mktPerf * archPerf;
            float eff = Mathf.Clamp(r.Efficiency * archEff, 0.55f, 1.8f);
            int power = r.PowerWatts <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(r.PowerWatts * tierPowMul * mktPow * archPow));
            long cost = Math.Max(5L, (long)Math.Round(r.UnitCost * tierCostMul * mktCost * archCost));
            long price = Math.Max(cost + 10L, (long)Math.Round(r.BasePrice * tierCostMul * mktPrice * archCost * (0.95f + tier * 0.05f)));

            string defaultName = string.IsNullOrEmpty(customName)
                ? string.Format("{0}-{1} {2}", HardwareCatalog.CategoryShort(cat), year % 100, TierShort(tier))
                : customName.Trim();

            return new HardwareDesign
            {
                category = cat,
                market = market,
                archStyle = arch,
                name = defaultName,
                referenceId = r.Id,
                specLabel = r.SpecLabel,
                year = year,
                tier = tier,
                performance = (float)Math.Round(perf, 1),
                efficiency = (float)Math.Round(eff, 2),
                ecosystem = (float)Math.Round(Mathf.Clamp(0.85f + tier * 0.05f, 0.8f, 1.15f) * archEco, 2),
                powerWatts = power,
                unitCost = cost,
                price = price
            };
        }

        private static float ReferencePerformance(PartReference reference, int year)
        {
            long elapsed = Math.Max(0L, (long)year - reference.Year);
            if (year <= 2034)
                return reference.Perf * (1f + Math.Min(6L, elapsed) * 0.025f);

            // Continue from the final reference at roughly 2.5% initially, then
            // ease toward a ceiling so a long-running save retains finite values.
            return reference.Perf * (float)(1d + 0.75d * elapsed / (30d + elapsed));
        }

        private static string TierShort(int tier)
        {
            switch (tier)
            {
                case 1: return "Lite";
                case 2: return "Pro";
                case 3: return "Ultra";
                default: return "Max";
            }
        }

        public static long ResearchCost(HardwareDesign d)
        {
            float eraScale = 1f + Mathf.Clamp((d.year - 1976) / 6f, 0f, 9f);
            float catScale = d.category == PartCategory.Cpu ? 1.55f
                : d.category == PartCategory.Screen ? 1.25f
                : d.category == PartCategory.Storage ? 1.10f
                : d.category == PartCategory.Ram ? 1.00f : 0.90f;
            float tierScale = 0.55f + d.tier * 0.45f;
            float mktScale = d.market == PartMarket.Enterprise ? 1.45f : 1.0f;
            long raw = (long)Math.Round(85000.0 * eraScale * catScale * tierScale * mktScale / 5000.0) * 5000L;
            return Math.Max(25000L, raw);
        }

        public static float ResearchDevPoints(HardwareDesign d)
        {
            float catMul = d.category == PartCategory.Cpu ? 1.25f : 1.0f;
            return (14f + d.tier * 6f + (d.market == PartMarket.Enterprise ? 5f : 0f)) * catMul;
        }

        public static int CapacityPerWeek(int level, int year)
        {
            level = Mathf.Clamp(level, 1, MaxCapacityLevel);
            float eraMul = 1f + Mathf.Clamp((year - 1976) / 7f, 0f, 8f);
            return Mathf.RoundToInt((4500f * level * (0.85f + level * 0.15f)) * eraMul);
        }

        public static long CapacityUpgradeCost(int currentLevel, int year)
        {
            float eraMul = 1f + Mathf.Clamp((year - 1976) / 7f, 0f, 8f);
            long raw = (long)Math.Round(120000.0 * currentLevel * (1.0 + currentLevel * 0.35) * eraMul / 10000.0) * 10000L;
            return Math.Max(50000L, raw);
        }

        public static float EffectivePerformance(HardwareProduct p)
        {
            if (p == null || p.design == null) return 0f;
            float perf = p.design.performance;
            if (p.refreshed) perf *= 1.06f;
            if (p.firmwareOptimized) perf *= 1.03f;
            return perf;
        }

        public static int EffectivePowerWatts(HardwareProduct p)
        {
            if (p == null || p.design == null || p.design.powerWatts <= 0) return 0;
            float w = p.design.powerWatts;
            if (p.refreshed) w /= 1.06f;
            return Mathf.Max(1, Mathf.RoundToInt(w));
        }

        public static float RelativePerfForLaptop(HardwareProduct p, int year)
        {
            if (p == null || p.design == null) return 1f;
            var r = HardwareCatalog.BestReferenceForYear(p.design.category, year);
            float baseRef = r != null ? Mathf.Max(1f, year > 2034 ? ReferencePerformance(r, year) : r.Perf) : 10f;
            float ratio = EffectivePerformance(p) / baseRef;
            return Mathf.Clamp(ratio, 0.55f, 1.65f);
        }

        public static bool IsEligibleForLaptop(HardwareProduct p, int year)
        {
            if (p == null || p.design == null) return false;
            if (p.researchWeeksLeft > 0 || p.discontinued) return false;
            if (p.design.market != PartMarket.Consumer) return false;
            if ((long)year - p.design.year > 6) return false;
            return true;
        }

        private static long AddToLedger(long total, long amount)
        {
            amount = Math.Max(0L, amount);
            return total > long.MaxValue - amount ? long.MaxValue : total + amount;
        }

        private static bool CanWrite(mainScript main)
        {
            return main && !main.multiplayer && !main.mpLobbyOpen;
        }

        public static bool StartResearch(mainScript main, HardwareSuiteState state, HardwareDesign design, out string message)
        {
            message = "";
            if (!CanWrite(main) || state == null || design == null) { message = HardwareText.Get("游戏未就绪"); return false; }
            var catSt = state.GetCategory(design.category);
            if (catSt.products.Count >= MaxProductsPerCategory)
            {
                message = HardwareText.Get("该品类产品槽位已满（最多 ") + MaxProductsPerCategory + HardwareText.Get(" 款，请先归档停产旧产品）");
                return false;
            }

            string roomErr;
            int roomId = FindAvailableHardwareRoom(main, state, out roomErr);
            if (roomId < 0)
            {
                message = roomErr;
                return false;
            }

            long cost = ResearchCost(design);
            if (main.money < cost)
            {
                message = HardwareText.Get("资金不足（需要 ") + main.GetMoney(cost, true) + "）";
                return false;
            }

            main.Pay(cost, 11);
            float pts = ResearchDevPoints(design);
            float weeklyWork = ComputeRoomWork(main, FindRoomById(main, roomId), out roomErr);
            int estWeeks = EstimateResearchWeeks(pts, weeklyWork);
            var prod = new HardwareProduct
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 10),
                design = design,
                researchWeeksLeft = estWeeks,
                devPointsTotal = pts,
                devPointsDone = 0f,
                roomId = roomId,
                researchPaid = cost,
                onMarket = false,
                discontinued = false,
                autoProduce = false,
                autoProduceTarget = 20000,
                weeklySalesHistory = new int[24]
            };
            catSt.products.Insert(0, prod);
            catSt.totalCost = AddToLedger(catSt.totalCost, cost);
            message = HardwareText.Get("已立项研发「") + design.name + HardwareText.Get("」（研发费 ") + main.GetMoney(cost, true) + HardwareText.Get("，硬件工程部开始推进）");
            return true;
        }

        public static bool CancelResearch(mainScript main, HardwareSuiteState state, HardwareProduct prod, out string message)
        {
            message = "";
            if (!CanWrite(main) || state == null || prod == null || prod.design == null || prod.researchWeeksLeft <= 0)
            {
                message = HardwareText.Get("该产品当前不在研发中");
                return false;
            }
            var catSt = state.GetCategory(prod.design.category);
            long refund = Math.Min(prod.researchPaid / 2L, long.MaxValue - Math.Max(0L, main.money));
            if (refund > 0) main.Earn(refund, 11);
            catSt.products.Remove(prod);
            message = HardwareText.Get("已取消研发，退还 50% 研发费 ") + main.GetMoney(refund, true);
            return true;
        }

        public static bool Produce(mainScript main, HardwareSuiteState state, HardwareProduct prod, int requestedUnits, out string message)
        {
            message = "";
            if (!CanWrite(main) || state == null || prod == null || prod.design == null) { message = HardwareText.Get("无效产品"); return false; }
            if (prod.researchWeeksLeft > 0) { message = HardwareText.Get("尚未研发完成"); return false; }
            if (prod.discontinued) { message = HardwareText.Get("已停产，请先恢复发售"); return false; }

            var catSt = state.GetCategory(prod.design.category);
            int cap = CapacityPerWeek(catSt.capacityLevel, main.year);
            int remainCap = Math.Max(0, cap - catSt.producedThisWeek);
            if (remainCap <= 0) { message = HardwareText.Get("本周产能已用完，请下周再生产或升级产能"); return false; }

            int maxRoomStock = Math.Max(0, MaxStockPerProduct - prod.stock);
            int units = Math.Min(Math.Min(requestedUnits, remainCap), maxRoomStock);
            if (units <= 0) { message = HardwareText.Get("库存已达上限"); return false; }

            long unitCost = Math.Max(1L, prod.design.unitCost);
            long affordable = Math.Max(0L, main.money) / unitCost;
            units = (int)Math.Min((long)units, affordable);
            if (units <= 0) { message = HardwareText.Get("资金不足以生产"); return false; }

            long cost = units * unitCost;
            main.Pay(cost, 11);
            prod.stock += units;
            prod.productionCost = AddToLedger(prod.productionCost, cost);
            catSt.producedThisWeek += units;
            catSt.totalCost = AddToLedger(catSt.totalCost, cost);
            catSt.lastWeekCost = AddToLedger(catSt.lastWeekCost, cost);
            message = HardwareText.Get("已排产 ") + units.ToString("N0") + HardwareText.Get(" 件「") + prod.design.name + HardwareText.Get("」（支出 ") + main.GetMoney(cost, true) + "）";
            return true;
        }

        public static bool UpgradeCapacity(mainScript main, HardwareSuiteState state, PartCategory cat, out string message)
        {
            message = "";
            if (!CanWrite(main) || state == null) { message = HardwareText.Get("游戏未就绪"); return false; }
            var catSt = state.GetCategory(cat);
            if (catSt.capacityLevel >= MaxCapacityLevel) { message = HardwareText.Get("产能已满级"); return false; }
            long cost = CapacityUpgradeCost(catSt.capacityLevel, main.year);
            if (main.money < cost) { message = HardwareText.Get("资金不足（需要 ") + main.GetMoney(cost, true) + "）"; return false; }
            main.Pay(cost, 11);
            catSt.capacityLevel++;
            catSt.totalCost = AddToLedger(catSt.totalCost, cost);
            message = HardwareCatalog.CategoryShort(cat) + HardwareText.Get(" 产线升级至 Lv.") + catSt.capacityLevel + HardwareText.Get("（周产能 ") + CapacityPerWeek(catSt.capacityLevel, main.year).ToString("N0") + "）";
            return true;
        }

        public static bool StartRefresh(mainScript main, HardwareSuiteState state, HardwareProduct prod, out string message)
        {
            message = "";
            if (!CanWrite(main) || state == null || prod == null || prod.design == null || prod.researchWeeksLeft > 0 || prod.refreshed || prod.refreshWeeksLeft > 0)
            {
                message = HardwareText.Get("该产品无法改款");
                return false;
            }
            string roomErr;
            int roomId = FindAvailableHardwareRoom(main, state, out roomErr);
            if (roomId < 0) { message = roomErr; return false; }

            long cost = ResearchCost(prod.design) / 3L;
            if (main.money < cost) { message = HardwareText.Get("资金不足（改款需 ") + main.GetMoney(cost, true) + "）"; return false; }

            main.Pay(cost, 11);
            prod.roomId = roomId;
            prod.refreshWeeksLeft = 5;
            var category = state.GetCategory(prod.design.category);
            category.totalCost = AddToLedger(category.totalCost, cost);
            message = HardwareText.Get("已启动「") + prod.design.name + HardwareText.Get("」Super/工艺改款（预计 5 周，完成后性能与能效 +6%）");
            return true;
        }

        public static bool OptimizeFirmware(mainScript main, HardwareSuiteState state, HardwareProduct prod, out string message)
        {
            message = "";
            if (!CanWrite(main) || state == null || prod == null || prod.design == null || prod.researchWeeksLeft > 0 || prod.firmwareOptimized)
            {
                message = HardwareText.Get("该产品无法进行固件优化");
                return false;
            }
            long cost = Math.Max(20000L, ResearchCost(prod.design) / 5L);
            if (main.money < cost) { message = HardwareText.Get("资金不足（优化需 ") + main.GetMoney(cost, true) + "）"; return false; }

            main.Pay(cost, 11);
            prod.firmwareOptimized = true;
            var category = state.GetCategory(prod.design.category);
            category.totalCost = AddToLedger(category.totalCost, cost);
            message = "「" + prod.design.name + HardwareText.Get("」微码/固件优化完成（性能 +3%，售后返修率降低 35%）");
            return true;
        }

        private static float WorkInAssignedRoom(mainScript main, HardwareSuiteState state, HardwareProduct product, out string reason)
        {
            var room = FindRoomById(main, product.roomId);
            if (room == null || room.typ != 8)
            {
                product.roomId = FindAvailableHardwareRoom(main, state, out reason);
                if (product.roomId < 0) return 0f;
                room = FindRoomById(main, product.roomId);
            }
            return ComputeRoomWork(main, room, out reason);
        }

        public static void TickWeekly(mainScript main, HardwareSuiteState state)
        {
            if (!CanWrite(main) || state == null) return;
            int absWeek = (main.year - 1976) * 48 + (main.month - 1) * 4 + (main.week - 1);
            if (state.lastTickWeek == absWeek) return;
            state.lastTickWeek = absWeek;

            for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
            {
                var cat = HardwareSuiteState.AllCategories[c];
                var catSt = state.GetCategory(cat);
                catSt.producedThisWeek = 0;
                catSt.lastWeekRevenue = 0;
                catSt.lastWeekCost = 0;
                catSt.lastWeekRmaCost = 0;
                catSt.lastWeekChannelCost = 0;

                var eraRef = HardwareCatalog.BestReferenceForYear(cat, main.year);
                float eraPerf = eraRef != null ? Mathf.Max(1f, main.year > 2034 ? ReferencePerformance(eraRef, main.year) : eraRef.Perf) : 10f;
                long eraBasePrice = eraRef != null ? Math.Max(20L, eraRef.BasePrice) : 100L;

                for (int i = 0; i < catSt.products.Count; i++)
                {
                    var p = catSt.products[i];
                    if (p == null || p.design == null) continue;
                    if (p.weeklySalesHistory == null || p.weeklySalesHistory.Length != 24)
                        p.weeklySalesHistory = new int[24];

                    // 1. Research progress
                    if (p.researchWeeksLeft > 0)
                    {
                        string err;
                        float work = WorkInAssignedRoom(main, state, p, out err);
                        p.pauseReason = err;
                        if (work > 0f)
                        {
                            p.devPointsDone = Mathf.Min(p.devPointsTotal, p.devPointsDone + work);
                            float rem = p.devPointsTotal - p.devPointsDone;
                            p.researchWeeksLeft = rem <= 0.01f ? 0 : EstimateResearchWeeks(rem, work);
                            if (p.researchWeeksLeft == 0)
                            {
                                p.onMarket = true;
                                p.launchWeek = absWeek;
                                p.roomId = -1;
                                p.pauseReason = "";
                                HardwareSuitePlugin.Notify(HardwareText.Get("硬件研发完成：「") + p.design.name + HardwareText.Get("」已上市，可排产售卖或装配到自研笔记本！"));
                            }
                        }
                        continue;
                    }

                    // 2. Refresh progress
                    if (p.refreshWeeksLeft > 0)
                    {
                        string err;
                        float work = WorkInAssignedRoom(main, state, p, out err);
                        p.pauseReason = err;
                        if (work > 0f)
                        {
                            p.refreshWeeksLeft = Math.Max(0, p.refreshWeeksLeft - 1);
                            if (p.refreshWeeksLeft == 0)
                            {
                                p.refreshed = true;
                                p.roomId = -1;
                                p.pauseReason = "";
                                HardwareSuitePlugin.Notify(HardwareText.Get("改款完成：「") + p.design.name + HardwareText.Get("」性能与能效 +6%！"));
                            }
                        }
                    }

                    if (!p.onMarket || p.discontinued)
                    {
                        p.lastWeekSales = 0;
                        PushHistory(p.weeklySalesHistory, 0);
                        continue;
                    }

                    // 3. Auto-produce if enabled
                    if (p.autoProduce && p.stock < p.autoProduceTarget)
                    {
                        int need = p.autoProduceTarget - p.stock;
                        string dummyMsg;
                        Produce(main, state, p, need, out dummyMsg);
                    }

                    // 4. Market demand & sales
                    if (p.stock <= 0)
                    {
                        p.lastWeekSales = 0;
                        PushHistory(p.weeklySalesHistory, 0);
                        continue;
                    }

                    int ageWeeks = Math.Max(0, absWeek - p.launchWeek);
                    float lifeFactor = ageWeeks < 16 ? (0.85f + ageWeeks * 0.015f)
                        : Mathf.Clamp(1.09f - (ageWeeks - 16) * 0.0055f, 0.12f, 1.09f);

                    float effPerf = EffectivePerformance(p);
                    float perfRatio = Mathf.Clamp(effPerf / eraPerf, 0.25f, 1.85f);

                    float refPrice = eraBasePrice * (p.design.market == PartMarket.Enterprise ? 1.8f : 1.0f);
                    float priceRatio = Mathf.Max(0.40f, p.design.price / Mathf.Max(10f, refPrice));
                    float valueScore = Mathf.Pow(perfRatio, 1.35f) * p.design.efficiency * p.design.ecosystem / Mathf.Pow(priceRatio, 1.45f);

                    // Base weekly market size scales with year & category
                    float eraScale = 1f + Mathf.Clamp((main.year - 1976) / 6f, 0f, 9f);
                    float catDemandBase = cat == PartCategory.Cpu ? 3200f
                        : cat == PartCategory.Ram ? 4600f
                        : cat == PartCategory.Storage ? 4200f
                        : cat == PartCategory.Screen ? 2600f : 3400f;
                    if (p.design.market == PartMarket.Enterprise) catDemandBase *= 0.42f;

                    float repMul = 0.65f + Mathf.Clamp01(catSt.brandReputation) * 0.85f;
                    float demandF = catDemandBase * eraScale * valueScore * lifeFactor * repMul;
                    int sold = Mathf.Clamp(Mathf.RoundToInt(demandF), 0, p.stock);
                    if (p.design.price <= 0L) sold = 0;
                    else
                    {
                        long cashHeadroom = long.MaxValue - Math.Max(0L, main.money);
                        long revenueHeadroom = long.MaxValue - Math.Max(0L, catSt.totalRevenue);
                        long productHeadroom = long.MaxValue - Math.Max(0L, p.revenue);
                        long saleLimit = Math.Min(cashHeadroom, Math.Min(revenueHeadroom, productHeadroom)) / p.design.price;
                        sold = (int)Math.Min(sold, saleLimit);
                    }

                    if (sold > 0)
                    {
                        p.stock -= sold;
                        p.unitsSold = AddToLedger(p.unitsSold, sold);
                        p.installedUnits = AddToLedger(p.installedUnits, sold);
                        p.lastWeekSales = sold;
                        catSt.lifetimeSales = AddToLedger(catSt.lifetimeSales, sold);

                        long grossRev = sold * p.design.price;
                        long channelCost = (long)Math.Round(grossRev * 0.085); // 8.5% channel fee
                        float rmaRate = p.design.archStyle == ArchStyle.HighPerf ? 0.022f
                            : p.design.archStyle == ArchStyle.LowPower ? 0.010f : 0.015f;
                        if (p.firmwareOptimized) rmaRate *= 0.65f;
                        double expectedRma = (double)sold * Math.Max(0L, p.design.unitCost) * rmaRate;
                        long rmaBudget = grossRev - channelCost;
                        long rmaCost = expectedRma >= rmaBudget ? rmaBudget : (long)Math.Round(expectedRma);
                        long netEarn = Math.Max(0L, grossRev - channelCost - rmaCost);

                        main.Earn(netEarn, 11);

                        p.revenue += grossRev;
                        catSt.totalRevenue += grossRev;
                        catSt.lastWeekRevenue = AddToLedger(catSt.lastWeekRevenue, grossRev);
                        catSt.totalCost = AddToLedger(catSt.totalCost, channelCost + rmaCost);
                        catSt.lastWeekChannelCost = AddToLedger(catSt.lastWeekChannelCost, channelCost);
                        catSt.lastWeekRmaCost = AddToLedger(catSt.lastWeekRmaCost, rmaCost);
                        catSt.lastWeekCost = AddToLedger(catSt.lastWeekCost, channelCost + rmaCost);

                        // Grow brand reputation slowly
                        float repGain = Mathf.Clamp(sold / (250000f * eraScale), 0.0002f, 0.015f) * (perfRatio >= 0.85f ? 1f : 0.35f);
                        catSt.brandReputation = Mathf.Clamp01(catSt.brandReputation + repGain);
                    }
                    else
                    {
                        p.lastWeekSales = 0;
                    }

                    PushHistory(p.weeklySalesHistory, (int)p.lastWeekSales);
                }
            }
        }

        private static void PushHistory(int[] hist, int value)
        {
            for (int i = 0; i < hist.Length - 1; i++)
                hist[i] = hist[i + 1];
            hist[hist.Length - 1] = value;
        }

        public static float TotalPcGameEcosystemBonus(HardwareSuiteState state)
        {
            if (state == null) return 0f;
            long totalInstalled = 0;
            for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
            {
                var st = state.GetCategory(HardwareSuiteState.AllCategories[c]);
                totalInstalled = AddToLedger(totalInstalled, st.lifetimeSales);
            }
            if (totalInstalled <= 0) return 0f;
            // Smooth log curve up to +15% demand bonus for PC games
            double bonus = Math.Log10(1.0 + totalInstalled / 80000.0) * 0.048;
            return Mathf.Clamp((float)bonus, 0f, 0.15f);
        }
    }
}
