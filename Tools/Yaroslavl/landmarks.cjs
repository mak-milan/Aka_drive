const {move,up,wall,face,box,lathe}=require('./mesh.cjs');
const {arch,column,ivory,slate,ochre}=require('./blocks.cjs');
const {PI,atan2,hypot}=Math;
const gold=0xfbb439, bronze=0x415856, cream=0xffecbd, green=0x21877e, brick=0xbb503d;
function cross(p,y,size) {
  box(p,y,.12,size,.12,gold);
  box(p,y+.62*size,size*.65,.12,.12,gold);
}
function dome(p,y,r,c) {
  lathe(p,[[y,.72*r],[y+.62*r,r],[y+r,r*.95],[y+1.52*r,.46*r],[y+2*r,.08*r],[y+2.2*r,0]],c,12);
  cross(p,y+2*r,r);
}
function cathedral(p,t,c,cap) {
  const pos=(x,z)=>move(p,t,x,z);
  box(p,0,20,16,19,c,t);
  for(const y of [1,9.5,15.7])box(p,y,20.8,.58,19.7,ivory,t);
  box(p,16.3,20,1.35,19,green,t);
  for(let i=0;i<4;i++) {
    const a=t+PI*i/2;
    for(let j=-2;j<=2;j++) {
      const q=move(p,a,j*3.85,-(i%2?9.6:10.1));
      box(q,3,1.55,5,.2,ivory,a);
      box(move(q,a,0,-.12),3.2,1.16,4.6,.18,slate,a);
      arch(q,a,16,1.9,c);
      box(q,11,1.26,3,.2,ivory,a);
    }
  }
  for(const [u,v] of [[-6,-6],[6,6],[-6,6],[6,-6],[0,0]]) {
    const q=pos(u,v),r=u?2.45:3.85,y=u?21:24;
    lathe(q,[[17,r],[y-.6,r],[y-.5,r+.32],[y,r+.32]],ivory);
    for(let j=0;j<10;j++)box(move(q,j*PI/5,0,r-.09),18,.54,y-19,.18,slate,j*PI/5);
    dome(q,y,r,cap);
  }
  const b=pos(-15,0);
  box(b,0,8,19,8,c,t);
  for(const y of [12,18.6,23.5])box(b,y,8.75,.65,8.75,ivory,t);
  for(let i=0;i<8;i++)column(move(b,i*PI/4,3.8),19,5);
  lathe(b,[[24,5.6],[34,.35],[34.6,0]],green,8,t+PI/8);
  dome(b,34,1.05,gold);
}
function monastery() {
  cathedral([27,-486],.1,brick,0x297363);
  cathedral([70,248],-.69,ivory,0x497b94);
  for(const [a,b] of [[[83,-441],[168,-414]],[[168,-414],[200,-376]],[[84,-443],[84,-550]]]) {
    const t=atan2(a[1]-b[1],b[0]-a[0]), w=hypot(a[0]-b[0],a[1]-b[1]),m=move(a,t,w/2);
    box(m,0,w,8,3,ivory,t);box(m,8,w+.2,.94,3.65,0x594643,t);
    for(let j=2;j<w;j+=4)box(move(a,t,j),6.6,.48,.85,3.05,slate,t);
  }
  for(const [p,t] of [[[81,-441],-.14],[[200,-376],.82]]) {
    box(p,0,12,16,12,ivory,t);box(p,13.7,12.95,2.4,12.95,0xfff9e3,t);
    for(let j=0;j<4;j++)for(let u=-4;u<=4;u+=2) {
      const a=t+j*PI/2;
      box(move(p,a,u,6.51),14.45,.31,1,.12,slate,a);
    }
    lathe(p,[[16,10],[22,5.8],[22.3,6.3],[28,.15]],0x594343,4,t+PI/4);
    cross(p,28,2);
  }
}
function tower() {
  // Znamenskaya gate, stepped battlements, paired church and turret.
  const p=[-61,-71], t=-.35;
  box(p,0,12,20,12,ivory,t);
  for(const y of [2,15,17,19.5])box(p,y,12.85,.56,12.85,cream,t);
  for(let j=0;j<4;j++) {
    const a=t+j*PI/2;
    for(let i=-5;i<=5;i+=2) {
      box(move(p,a,i,-5.7),19.8,1.25,2.3,.96,ivory,a);
      box(move(p,a,i,-6.05),15.6,.38,1.08,.14,slate,a);
    }
    if(j%2)continue;
    const m=move(p,a,0,-6.45);
    box(m,0,5.8,5.5,.1,slate,a);arch(m,a,5.5,2.9,slate);
  }
  box([-46,-65],0,16,12,13,cream,t);
  box([-46,-65],12,16.8,1.5,13.7,green,t);
  for(let i=0;i<4;i++) {
    const a=t+PI*i/2;
    for(let j=-1;j<=1;j++) {
      const q=move([-46,-65],a,j*4,-(i%2?8.1:6.6));
      box(q,.5,3.8,10.7,.32,ivory,a);
      arch(q,a,11,1.9,ivory);
      box(move(q,a,0,-.25),3.7,1.55,4,.2,slate,a);
      arch(move(q,a,0,-.37),a,7.7,.78,slate);
    }
  }
  lathe([-45,-65],[[13,3],[18,3],[18.4,3.38]],ivory);
  dome([-45,-65],18.4,3,gold);
  lathe([-65,-74],[[20,2.6],[24,2.6],[24,3],[29,0]],green,8);
}
function rotunda() {
  const p=[67,-229], t=.89;
  lathe(p,[[0,14],[.46,14],[.6,13],[.61,0]],0xb5a490,24);
  lathe(p,[[.5,9],[8,9]],ochre,24);
  for(let j=0;j<18;j++) {
    const a=t+j*PI/9;
    column(move(p,a,0,-12.1),.6,7.6,.61);
    const q=move(p,a,0,-9.1);
    box(q,.6,1.85,3.7,.12,slate,a);
    arch(q,a,5.1,.94,slate);
  }
  lathe(p,[[8,12.8],[8.95,12.8],[9.2,13.1],[9.5,13.1],[11.3,8.7,slate],[13,0,slate]],ivory,24);
  box(p,12,.2,4,.2,gold);
  for(const s of [-1,1]) {
    const a=t+s*PI/2;
    const q=(u,v)=>move(p,a,u,-13.1+v);
    for(let i=-2;i<=2;i++)column(q(i*3.9,.7),.26,8,.67);
    box(q(0,2),8,20,1.35,5,ivory,a);
    face([up(q(-10,0),9.35),up(q(10,0),9.35),up(q(0,0),12.65)],ochre);
    for(const k of [-1,1])face([up(q(0,0),12.65),up(q(k*10,0),9.35),
      up(q(k*10,6),9.35),up(q(0,6),12.65)],slate);
  }
}
function theatre() {
  // Volkov Theatre faces south-south-west, between the two carriageways.
  const p=[-85,86], t=.324, q=(x,z)=>move(p,t,x,z);
  const sand=0xf6cf88;
  box(q(0,42),0,35,16.5,78,sand,t);
  box(q(0,42),16.5,35.6,1.25,78.6,slate,t);
  box(q(0,53),17,26,13,21,cream,t);
  box(q(0,53),30,27,1.2,22,slate,t);
  for(let i=-1;i<=1;i++)box(q(i*8,41.9),22,4.8,5,.3,ivory,t);
  for(const y of [1,5,15.5])box(q(0,42),y,35.7,.63,78,ivory,t);
  for(const s of [-1,1]) {
    for(let j=0;j<17;j++) {
      const z=5.5+j*4.4;
      box(q(s*17.53,z),5.2,.46,10,.63,ivory,t);
      for(const y of [1.4,7.5])box(q(s*17.55,z+1.96),y,.24,y>5?5:2.6,1.95,slate,t);
    }
    const b=q(s*11,5.2);
    lathe(b,[[0,6.3],[4.8,6.3],[5,6.6,ivory],[5.5,6.6,ivory],[5.6,5.4],[14,5.4],[14,6.6,ivory],[14.8,6.6,ivory],[16,0,slate]],sand,16);
    for(let i=-3;i<=3;i++)column(move(b,t+i*.4,0,-6),5.5,8.5);
  }
  box(q(0,2.2),0,20,18,5,cream,t);
  for(let i=-2;i<=2;i++) {
    box(q(i*3.25,-.4),.25,2.25,4,.16,slate,t);
    box(q(i*3.25,-.4),5.1,2.1,8.5,.16,slate,t);
    column(q(i*3.25,-1.15),4.6,9.5,.56);
  }
  for(const y of [4.25,13.9,17.8])box(q(0,.3),y,21,.58,5.4,ivory,t);
  for(const [r,v,c] of [[8.9,-.31,cream],[6.8,-.4,ivory],[5.7,-.5,slate]])arch(q(0,v),t,14.4,r,c);
  for(let i=-1;i<=1;i++) {
    const b=q(i*2,-1);
    lathe(b,[[14.4,1],[16,.5],[17.45-i*i,.69],[18.45-i*i,.16]],ivory,7);
  }
  for(let j=0;j<4;j++)box(q(0,-2.8+j*.56),0,19,.16*(j+1),.6,ivory,t);
}
function monument() {
  const p=[59,-395];
  // The landscaped island is centred on the smoothed turning arc.
  lathe([62,-397],[[0,10],[.38,10],[.39,0]],0x84a640,32);
  box([61,-396],.4,5.5,.09,14.4,ivory,-.6);
  for(let i=0;i<12;i++) {
    const a=PI*i/6;
    for(const j of [0,1])box(move(p,a,j*1.1-.55,4.45),.51,.94,.52,1,j?gold:0xe04436,a);
  }
  lathe(p,[[.24,5.5],[.32,5.5],[.32,2.5],[.85,2.5],[1,1.7],[4.5,1.3],[4.8,1.52],[5,0]],0x887366,12);
  lathe(p,[[5,1.17],[6,.94],[7,.73],[8.23,.86],[8.45,.42],[8.65,.32],
    [8.98,.49],[9.36,.45],[9.42,.59],[9.72,.4],[9.94,0]],bronze,9);
  box([59.89,-395],7.68,1.82,.48,.58,bronze);
  box([60.52,-395],8.13,.77,.71,.75,bronze);
  lathe([60.52,-395],[[8.48,.46],[9.12,0]],bronze,6);
  box([58.15,-395.36],5.3,.13,2.8,.18,bronze);
  box([58.15,-395.36],7.64,.94,.13,.18,bronze);
  box([58.3,-395.2],7.84,.5,.49,.59,bronze);
  // Fire watchtower at Red Square.
  const b=[-4,633];
  lathe(b,[[0,6],[13,6],[14,5.3,ivory],[31,4],[32,5.5,ivory],[33,5.5],[33,3],[37,3],[37,4,slate],[40,0,slate]],brick,8);
  for(let i=0;i<8;i++)for(let y of [17,23,28])box(move(b,i*PI/4,0,4.8-(y-17)*.055),y,1.45,2.6,.3,slate,i*PI/4);
}
module.exports=()=>{monastery();tower();rotunda();theatre();monument();};
