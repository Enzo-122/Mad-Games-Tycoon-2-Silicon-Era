# NPC 网游活跃数据接入

硅谷纪元 World 2.1.0 自带模拟，标准整合包可独立运行。数据为随存档重建的周快照，沿用原版作品 ID。游戏第 5 周结算对应下一月第 1 周，过年时同样归一。切档、新局和离开场景会清理缓存。

```csharp
using Mgt2SiliconEraWorld;

NpcOnlineSnapshot snapshot = NpcOnlineMarket.GetSnapshot();
if (snapshot.IsAvailable)
{
    NpcOnlineTitle row;
    if (snapshot.TryGetNpcActivity(gameId, out row))
    {
        long active = row.ActivePlayers;
        double share = row.MarketShare;
    }
}
```

`Titles` 是只读的 NPC 网游排行榜，按活跃人数降序排列，并以作品 ID 打破并列。每行包含 `GameId`、`Name`、`BusinessModel`（1 为 MMO，2 为 F2P）、`GenreId`、`Review`、`WeeksOnMarket`、`NativeActivePlayers`、`ActivePlayers` 和 `MarketShare`。市场份额以该周合资格网游总活跃人数为分母，含玩家网游汇总。除非市场总活跃为零，份额为 0–1 的比例。玩家经营资料不会作为排行行公开。模拟不可用时 `IsAvailable` 为 false。已建立的快照为空时，表示当周暂无符合条件的网游。

仅统计已发售且在营的 MMO／F2P 主游戏。资料片、独立资料片、合辑、年度版、廉价版、合同项目、未开卖及下架作品均排除。已发行主游戏的活跃人数以原版订阅／活跃账号为下限，暂无订阅时使用当周原版销量作为基线。模型以内生销量、成绩和年龄估计留存，按同商业模式和同主类型、同商业模式、全体玩家网游的顺序选择有效活跃参考。估算增量受该作实际累计受众限制。模拟用途为行业数据，原版销量、订阅、收益、服务器占用和存档格式均由原逻辑管理。

## 可选 LiveOps

对于有 `Mgt2LiveOps.CashShopEngine.GetActivePlayerBase(gameScript)` 且返回 `long` 的版本，World 会在单机使用现有 NPC 记录给读取接口提供一个下限。若没有该签名、没有当周记录、游戏已下架或正在读档，继续使用 LiveOps 返回值。若 BepInEx 已载入外置 A（`mgt2.liveops.npcactive`），或该 ID 已挂同一个方法，World 不安装第二个钩子。若 LiveOps 玩家档案提供有效 `lastWeekActivePlayers`，优先读取该值作为周参考。适配只读取现有档案，不创建或修改任何 `gameProfiles` 条目。

单机兼容已有存档，无需迁移。多人局由主机生成本地只读排行，原版销量同步不包含该派生快照。客户端不会独立模拟，`IsAvailable` 为 false，`IsMultiplayer` 为 true。可选 LiveOps 返回值只在单机覆盖，联机也不会读取各端的本地 LiveOps 档案。主机和客户端均无需额外保存文件或网络握手。
