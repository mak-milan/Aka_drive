// Optional refresh: node extract.cjs <Overpass JSON> <building relations JSON>
// Data © OpenStreetMap contributors, ODbL 1.0. See README.md in this directory.
const fs = require('node:fs');
const map = JSON.parse(fs.readFileSync(process.argv[2]));
const relations = JSON.parse(fs.readFileSync(process.argv[3]));
const ways = new Map(map.elements.filter(w => w.type === 'way').map(w => [w.id, w]));
const sections = [
  ['Первомайская', 23559691,588459423,142334496,585506249,665146717,45014977,127497306,1265240149,1229167767,637289287],
  ['Красная площадь',23559819,637289289,1234858112,637289290,129115571,981866402,129115570,747915600,76180158],
  ['Ушинского',944856023,1229167766,142495757,665146719,665146718,123936943,600437351],
  ['Комсомольская',665146708,129115572,142334495,99952620,71079937,71079939,588459422,1231068101],
  ['Богоявленская площадь',1373316513,129115133,126204506,1030731686,76179087,142611361,600443579]
];
const round = v => Math.round(v*10)/10;
const point = p => [round((p.lon-39.886)*59750),round((p.lat-57.626)*111370)];
const road = [];
let last;
for (const [street,...ids] of sections) for (const id of ids) {
  const way = ways.get(id);
  if (last && last !== way.nodes[0]) throw Error('Disconnected way '+id);
  last = way.nodes.at(-1);
  road.push({street, id, points:way.geometry.slice(0,-1).map(point)});
}
if (last !== ways.get(road[0].id).nodes[0]) throw Error('Open circuit');
const line = road.flatMap(w => w.points);
const houses = [], streets=[];
const close = ([x,z]) => line.some(([a,b]) => (x-a)**2+(z-b)**2<190**2);
const circuit = new Set(road.map(w=>w.id));
for(const w of ways.values()) {
  const type=w.tags?.highway;
  if(circuit.has(w.id) || !/^(primary|secondary|tertiary|residential|unclassified|pedestrian)(_link)?$/.test(type))continue;
  const points=w.geometry.map(point);
  if(points.some(close))streets.push({id:w.id,width:type==='pedestrian'?5:3.3*(Number(w.tags.lanes)||2),points});
}
function add(w, geometry) {
  const points = geometry.map(point).slice(0,-1);
  if (points.length<3 || !points.some(close)) return;
  houses.push({id:w.id, floors:parseInt(w.tags['building:levels'])||0, points});
}
for(const w of ways.values()) if(w.tags?.building && w.nodes[0]===w.nodes.at(-1)) add(w,w.geometry);
for(const w of relations.elements) if(w.tags?.building && w.members) {
  for(const m of w.members) if(m.role==='outer' && m.geometry && m.geometry[0].lat===m.geometry.at(-1).lat) add(w,m.geometry);
}
const rows = records => '[\n'+records.map(r=>'  '+JSON.stringify(r)).join(',\n')+'\n]';
fs.writeFileSync(__dirname+'/map.json','{\n"source":"© OpenStreetMap contributors, ODbL 1.0, '+map.osm3s.timestamp_osm_base+'",\n"road":'+rows(road)+',\n"streets":'+rows(streets)+',\n"houses":'+rows(houses)+'\n}\n');
