// Stylised perimeter blocks from OSM building outlines. No imagery is embedded.
const {move,up,wall,face,box,lathe,rand,pick}=require('./mesh.cjs');
const {nodes,dist,nearest}=require('./road.cjs');
const {houses}=require('./map.json');
const {floor,abs,cos,sin,PI,atan2}=Math;
const ivory=0xfff1d2, slate=0x455462, stone=0x91857a, ochre=0xf2bd69;
const custom=new Set([125448768,136184765,118266355,45014991,99952807,45013541,45013550,
  241530568,241644630,617223488,239220537,239220538,19695691]);
const paint=new Map([[45013525,0xffe6bd],[83226184,0xc97954],[82251177,0x82b4d7],
  [150355208,ochre],[150355229,ochre],[82251196,0x78a9cc],[80494079,0xfff3d9]]);
const cross=([x,z],[a,b],[u,v])=>(a-x)*(v-z)-(b-z)*(u-x);
const mid=([x,z],[a,b])=>[(x+a)/2,(z+b)/2];
function setback(p) {
  const q=nodes[nearest(p)], d=dist(q,p);
  return d>=10.8?p:move(q,atan2(p[0]-q[0],p[1]-q[1]),0,10.8);
}
// Ear clipping keeps roofs inside concave courtyards.
function roof(points,h,c) {
  const loop=points.slice();
  while(loop.length>2) {
    const i=loop.findIndex((b,j)=>{
      const a=loop.at(j-1),d=loop[(j+1)%loop.length];
      return cross(a,b,d)>0 && !loop.some(p=>p!==a && p!==b && p!==d &&
        cross(a,b,p)>=0 && cross(b,d,p)>=0 && cross(d,a,p)>=0);
    });
    if(i===-1)break;
    face([loop.at(i-1),loop[i],loop[(i+1)%loop.length]].map(q=>up(q,h)),c);
    loop.splice(i,1);
  }
}
function arch(p,t,y,r,c) {
  const arc=[up(p,y)];
  for(let i=0;i<=8;i++)arc.push(up(move(p,t,r*cos(i*PI/8)),y+r*sin(i*PI/8)));
  face(arc,c);
}
function column(p,y,h,r=.45) {
  lathe(p,[[y,r*1.35],[y+.34,r*1.35],[y+.52,r],[y+h-.54,r*.85],
    [y+h-.38,1.3*r],[y+h,r*1.3]],ivory,8);
}
function facade(a,b,floors,c,detail,arcade) {
  const w=dist(a,b), h=4*floors+.7, t=atan2(a[1]-b[1],b[0]-a[0]);
  const p=(u,v)=>move(a,t,u,v);
  // Traversal is counterclockwise, so negative local depth faces the street.
  const strip=(y,size,color,v)=>wall(p(0,v),p(w,v),y,size,color);
  wall(a,b,-.3,h+.3,c);
  if(w<1 || detail>148)return;
  strip(.03,.73,stone,-.08);
  strip(h-.44,.38,ivory,-.1);
  if(detail<42) {
    for(let i=1;i<floors;i++)strip(i*4+.24,.2,ivory,-.09);
    box(p(w/2,-.08),h-.23,w+.18,.36,.48,ivory,t);
    if(w>5)for(const u of [.32,w-.32])box(p(u,-.09),.72,.5,h-.9,.24,ivory,t);
  }
  const n=floor(w/(arcade?4:2.9));
  for(let j=0;j<n;j++) {
    const u=w*(j+.5)/n;
    for(let i=0;i<floors;i++) {
      const door=!i && (arcade || (w>8 && j===floor(n/2)));
      const r=door?1.06:.68, y=door?.24:1.28+4*i, top=3.45+4*i;
      const glass=door?0x493d39:pick([0x425569,0x698295,0x384556,0x536d78,0x8eabb6]);
      const pane=(r,y,h,c,v)=>wall(p(u-r,v),p(u+r,v),y,h,c);
      if(detail<56)pane(r+.15,y-.13,top-y+.32,ivory,-.12);
      pane(r,y,top-y,glass,-.16);
      if(detail>37)continue;
      if(door || (i===1 && floors===3)) {
        arch(p(u,-.14),t,top,r+.15,ivory);
        arch(p(u,-.18),t,top,r,glass);
      }
      pane(.036,y,top-y,ivory,-.19);
      pane(r,top-.62,.074,ivory,-.2);
      box(p(u,-.17),y-.18,2*r+.4,.14,.4,ivory,t);
      if(door && !arcade)box(p(u,-.58),top+.66,2.95,.22,1.25,pick([slate,0x963839,0x196854]),t);
    }
    if(arcade && detail<34)column(p(w*j/n,-1.2),.12,h-.15);
  }
  if(arcade && detail<34)box(p(w/2,-.8),h-.3,w,.6,2,ivory,t);
}
function blocks() {
  for(const house of houses) {
    const {id}=house;
    if(custom.has(id))continue;
    const points=house.points.map(setback).filter((q,i,a)=>dist(q,a.at(i-1))>.08);
    const area=points.reduce((s,p,i)=>s+cross([0,0],points.at(i-1),p),0);
    if(abs(area)<24)continue;
    if(area<0)points.reverse();
    const arcade=id===150355208 || id===150355229;
    const c=paint.get(id)||pick([0xf0be82,0xf5dfb2,0xd78c72,0xf6c7ad,0xe3aa72,
      0xbaccc0,0xb0ccdc,0xf2eddd,0xf7d396,0xb66b51,0xf5ddbd]);
    const levels=arcade?2:house.floors||(abs(area)<210?1:pick([2,2,3]));
    const h=4*levels+.7;
    const tiles=id===45013525?0x649b88:pick([0x53636b,0x755653,0x547977,0x748591,0x914f40]);
    roof(points,h,tiles);
    for(let j=0;j<points.length;j++) {
      const a=points.at(j-1),b=points[j],p=mid(a,b),q=nodes[nearest(p)];
      const detail=dist(p,q)+(cross(a,b,q)>0?38:0);
      facade(a,b,levels,c,detail,arcade);
      if(detail<95 && dist(a,b)>2) {
        const t=atan2(a[1]-b[1],b[0]-a[0]);
        face([up(a,h),up(b,h),up(move(b,t,-.85,2),h+1.4),up(move(a,t,.85,2),h+1.4)],tiles);
        if(dist(a,b)>16)box(move(p,t,3,1.8),h,1.1,2.45,.95,stone,t);
      }
    }
  }
}
module.exports={blocks,arch,column,ivory,slate,ochre};
