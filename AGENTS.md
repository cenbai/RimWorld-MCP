# RimWorld MCP

让 ClaudeCode / Codex 等 Agent 框架通过 MCP 协议控制 RimWorld 的小人。

## 架构

```
ClaudeCode → MCP Server (stdio JSON-RPC) → HTTP (localhost:5199) → RimWorld Mod
```

## MCP 工具 (12 个)

| 工具 | 说明 |
|------|------|
| **`list_pawns`** | 列出殖民地所有可控制小人（id/昵称/工作/位置/健康/心情） |
| **`get_pawn_state`** | 指定小人的详细状态（含技能等级、装备、负重、征召状态） |
| **`pawn_goto`** | 让小人移动到指定坐标 (x, z) |
| **`pawn_job`** | **通用工作接口** — type 支持全部 287 种 JobDef，见 `search_jobs` |
| `pawn_haul` | 搬运指定物品到最近的存储区 |
| `pawn_mine` | 开采指定矿物 |
| `pawn_cut` | 砍树或割植物 |
| `pawn_wait` | 原地等待 5 秒 |
| `pawn_deconstruct` | 拆除指定建筑 |
| `pawn_attack` | 近战攻击指定目标 |
| **`scan_map`** | 扫描当前地图（返回所有 Pawn 和物品的 id/坐标/堆叠数） |
| **`search_jobs`** | 搜索可用工作类型（`q=plant` → 返回 CutPlant, PlantSeed 等） |

## 典型工作流

```
1. scan_map                     → 看地图上有什么（敌人、资源、位置）
2. list_pawns                   → 看殖民地里有哪些小人
3. get_pawn_state id=Pepper     → 看 Peper 的技能（ Shooting 11, Melee 13...）
4. search_jobs q=tend           → 搜索"治疗"相关的工作
5. pawn_job id=Pepper type=tendpatient thingId=Human824  → 让 Pepper 给 Nathaniel 治疗
6. pawn_goto id=Pepper x=50 z=50  → 让 Pepper 移动到 (50, 50)
```

## `pawn_job` 通用接口

type 不区分大小写，通过反射自动映射到 `RimWorld.JobDefOf.<type>`。支持任意 JobDef 名。

核心分类：

**战斗** — `attackmelee`, `hunt`, `manurret`, `capture`, `arrest`, `predatorhunt`
**医疗** — `tendpatient`, `tendentity`, `rescue`, `feedpatient`, `deliverfood`
**建造** — `deconstruct`, `uninstall`, `buildroof`, `smoothfloor`, `smoothwall`, `repair`, `fixbrokendownbuilding`
**采集** — `mine`, `cutplant`, `harvest`, `sow`, `plantseed`, `forage`, `chop`
**搬运** — `haul`, `haultocell`, `haultocontainer`, `unloadinventory`, `equip`, `drop`
**制作** — `research`, `dobill`, `refuel`, `rearmurret`, `operatedeepdrill`
**社交** — `tame`, `train`, `tradewithpawn`, `prisonerattemptrecruit`, `prisonerconvert`
**杂项** — `clean`, `clearsnow`, `flick`, `strip`, `beatifire`, `read`, `meditate`

## HTTP API

| 方法 | 端点 | 说明 |
|------|------|------|
| GET | `/api/health` | 健康检查 |
| GET | `/api/pawns` | 小人列表 |
| GET | `/api/pawns/{id}/state` | 详细状态（技能/装备） |
| POST | `/api/pawns/{id}/jobs` | 指派工作，body: `{"type":"...", "targetThingId":"...", "targetX":N, "targetZ":N}` |
| GET | `/api/map` | 地图扫描 |
| GET | `/api/jobs?q=xxx` | 搜索工作类型 |
| POST | `/api/debug/load-save` | 加载存档（主菜单，实验性） |
| POST | `/api/debug/restart` | 重启 HTTP 服务 |

`{id}` 支持 ThingID（`Human821`）、全名（`Rin 'Pepper' Wu`）、昵称（`Pepper`）、First名（`Rin`）、Last名（`Wu`）。

## 快速开发

```powershell
.\build.ps1 -Install   # 编译 + 部署到 Mods 目录
.\debug.ps1            # 全自动：Kill RimWorld → Build → Deploy → Start → 等存档加载
```

## 连接方式

**ClaudeCode:**
```bash
claude code --mcp "rimworld-mcp: node E:\Project\RimWorld-MCP\mcp-server\src\index.js"
```

**opencode.json:**
```json
{ "mcp": {
    "rimworld-mcp": {
      "type": "local",
      "command": ["node","E:\\Project\\RimWorld-MCP\\mcp-server\\src\\index.js"],
      "enabled": true
    }
  }
}
```
