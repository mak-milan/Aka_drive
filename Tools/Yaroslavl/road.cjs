// X east, Z north. Work in metres and sample again after rounding junctions.
const {road} = require('./map.json');
const {hypot, floor, round, exp, atan2, cos, sin} = Math;
const wrap = (i,n) => ((i%n)+n)%n;
const dist = ([x,z],[a,b]) => hypot(x-a,z-b);
function uniform(points,spacing) {
  const edges = points.map((p,i) => dist(p,points[(i+1)%points.length]));
  const length = edges.reduce((a,b)=>a+b);
  const step = length/round(length/spacing);
  let start=0, k=0;
  const nodes = Array.from({length:round(length/step)},(_,i)=>{
    const s=i*step;
    while(start+edges[k]<=s) start+=edges[k++];
    const [x,z]=points[k], [a,b]=points[(k+1)%points.length], t=(s-start)/edges[k];
    return [x+t*(a-x),z+t*(b-z)];
  });
  return {length,step,nodes};
}
const raw=uniform(road.flatMap(w=>w.points),1).nodes;
// Smooth the centreline without cutting across the roundabout islands.
const smooth=raw.map((_,i)=>{
  let x=0,z=0,total=0;
  for(let j=-23;j<=23;j++) {
    const w=exp(-j*j/110), [a,b]=raw[wrap(i+j,raw.length)];
    x+=w*a; z+=w*b; total+=w;
  }
  return [x/total,z/total];
});
const {length,step,nodes}=uniform(smooth,1.5);
const nearest = p => nodes.reduce((hit,q,i)=>dist(q,p)<dist(nodes[hit],p)?i:hit,0);
const first=nearest([68,-195]);
nodes.push(...nodes.splice(0,first));
function at(s) {
  const u=wrap(s,length)/step, i=floor(u), t=u-i;
  const [x,z]=nodes[i], [a,b]=nodes[(i+1)%nodes.length];
  return [x+t*(a-x),z+t*(b-z)];
}
function yaw(s) {
  const [x,z]=at(s-1.6),[a,b]=at(s+1.6);
  return atan2(a-x,b-z);
}
function offset(s,w=0) {
  const [x,z]=at(s), t=yaw(s);
  return [x+w*cos(t),z-w*sin(t)];
}
function track() {
  const data = new Float32Array(2+nodes.length*6);
  data.set([length,nodes.length]);
  nodes.forEach(([x,z],i)=>{
    const t=yaw(i*step);
    data.set([x,0,z,cos(t),-sin(t),0],2+i*6);
  });
  return Buffer.from(data.buffer);
}
module.exports={nodes,length,step,at,offset,yaw,nearest,dist,track};
