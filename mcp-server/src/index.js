import { Server } from '@modelcontextprotocol/sdk/server/index.js';
import { StdioServerTransport } from '@modelcontextprotocol/sdk/server/stdio.js';
import {
  CallToolRequestSchema,
  ListToolsRequestSchema,
} from '@modelcontextprotocol/sdk/types.js';

const MOD = 'http://localhost:5199';
const apiGet = async p => (await fetch(`${MOD}/${p}`)).json();
const apiPost = async (p, b) => (await fetch(`${MOD}/${p}`, { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(b) })).json();

const server = new Server(
  { name: 'rimworld-mcp', version: '0.3.0' },
  { capabilities: { tools: {} } }
);

const tools = [
  {
    name: 'list_pawns',
    description: '列出殖民地所有可控制的小人（含昵称、工作、位置、健康、心情）',
    inputSchema: { type: 'object', properties: {} },
  },
  {
    name: 'get_pawn_state',
    description: '获取指定小人的详细状态（含技能等级、装备、负重、征召状态）',
    inputSchema: { type:'object', properties: {
      id: { type:'string', description:'ThingID / 全名 / 昵称 / First名 / Last名' }
    }, required:['id'] },
  },
  {
    name: 'pawn_goto',
    description: '让小人移动到指定坐标 (x, z)',
    inputSchema: { type:'object', properties: {
      id: { type:'string' }, x: { type:'number' }, z: { type:'number' }
    }, required:['id','x','z'] },
  },
  {
    name: 'pawn_job',
    description: `让小人执行任意工作类型。type 支持 RimWorld 所有 JobDef 名（case-insensitive）。

常用值: hunt(狩猎), tendpatient(治疗), rescue(营救), harvest(收获), sow(种植), clean(清洁), repair(维修), smoothfloor(打磨地面), flick(扳开关), research(研究), refuel(加油), manureturret(操作炮塔), doctoremergency(紧急医护), tame(驯服), slaughter(屠宰), strip(剥光), capture(抓捕), arrest(逮捕), uninstall(拆除), equip(装备), drop(丢弃装备), removefloor(拆除地板), removeroof(拆除屋顶)`,
    inputSchema: { type:'object', properties: {
      id: { type:'string' },
      type: { type:'string', description:'JobDef 名称（如 hunt, tendpatient, rescue, harvest, sow, clean 等）' },
      thingId: { type:'string', description:'可选：目标物体的 ThingID' },
      x: { type:'number', description:'可选：目标 X 坐标' },
      z: { type:'number', description:'可选：目标 Z 坐标' },
    }, required:['id','type'] },
  },
  {
    name: 'pawn_haul',
    description: '让小人搬运指定物品到最近的存储区',
    inputSchema: { type:'object', properties: {
      id: { type:'string' }, thingId: { type:'string' }
    }, required:['id','thingId'] },
  },
  {
    name: 'pawn_mine',
    description: '让小人开采指定矿物',
    inputSchema: { type:'object', properties: {
      id: { type:'string' }, thingId: { type:'string' }
    }, required:['id','thingId'] },
  },
  {
    name: 'pawn_cut',
    description: '让小人割植物或砍树',
    inputSchema: { type:'object', properties: {
      id: { type:'string' }, thingId: { type:'string' }
    }, required:['id','thingId'] },
  },
  {
    name: 'pawn_wait',
    description: '让小人原地等待 5 秒',
    inputSchema: { type:'object', properties: { id:{ type:'string' } }, required:['id'] },
  },
  {
    name: 'pawn_deconstruct',
    description: '让小人拆除指定建筑',
    inputSchema: { type:'object', properties: {
      id:{ type:'string' }, thingId:{ type:'string' }
    }, required:['id','thingId'] },
  },
  {
    name: 'pawn_attack',
    description: '让小人近战攻击指定目标',
    inputSchema: { type:'object', properties: {
      id:{ type:'string' }, thingId:{ type:'string' }
    }, required:['id','thingId'] },
  },
  {
    name: 'scan_map',
    description: '扫描当前地图，列出所有小人和物品（含坐标和堆叠数）',
    inputSchema: { type:'object', properties: {} },
  },
  {
    name: 'search_jobs',
    description: '搜索可用的工作类型（JobDef）。不传 q 则列出所有。支持模糊搜索，如 search_jobs q=plant 返回所有植物相关的工作',
    inputSchema: { type:'object', properties: {
      q: { type:'string', description:'搜索关键词（可空）' }
    } },
  },
];

server.setRequestHandler(ListToolsRequestSchema, async () => ({ tools }));

server.setRequestHandler(CallToolRequestSchema, async (request) => {
  const { name, arguments: a } = request.params;

  const routes = {
    list_pawns:        () => apiGet('api/pawns'),
    get_pawn_state:    () => apiGet(`api/pawns/${a.id}/state`),
    pawn_goto:         () => apiPost(`api/pawns/${a.id}/jobs`, { type:'goto', targetX:a.x, targetZ:a.z }),
    pawn_haul:         () => apiPost(`api/pawns/${a.id}/jobs`, { type:'haul', targetThingId:a.thingId }),
    pawn_mine:         () => apiPost(`api/pawns/${a.id}/jobs`, { type:'mine', targetThingId:a.thingId }),
    pawn_cut:          () => apiPost(`api/pawns/${a.id}/jobs`, { type:'cut', targetThingId:a.thingId }),
    pawn_wait:         () => apiPost(`api/pawns/${a.id}/jobs`, { type:'wait' }),
    pawn_deconstruct:  () => apiPost(`api/pawns/${a.id}/jobs`, { type:'deconstruct', targetThingId:a.thingId }),
    pawn_attack:       () => apiPost(`api/pawns/${a.id}/jobs`, { type:'attack', targetThingId:a.thingId }),
    pawn_job:          () => apiPost(`api/pawns/${a.id}/jobs`, { type:a.type, targetThingId:a.thingId, targetX:a.x, targetZ:a.z }),
    scan_map:          () => apiGet('api/map'),
    search_jobs:       () => apiGet(`api/jobs${a.q ? '?q='+a.q : ''}`),
  };

  const h = routes[name];
  if (!h) throw new Error(`Unknown tool: ${name}`);

  try {
    const r = await h();
    return { content: [{ type:'text', text: JSON.stringify(r, null, 2) }] };
  } catch (e) {
    return { content: [{ type:'text', text: `Error: ${e.message}` }], isError: true };
  }
});

async function main() {
  await server.connect(new StdioServerTransport());
  console.error('[RimWorld-MCP] Server running on stdio');
}

main().catch(e => { console.error('[RimWorld-MCP] Fatal:', e); process.exit(1); });
