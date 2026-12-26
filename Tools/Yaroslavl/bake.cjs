// Run with Node.js. The .oka model and .bytes centreline ship in the player.
const fs=require('node:fs'),path=require('node:path');
const {nodes,length,step,at,offset,yaw,track,dist,nearest}=require('./road.cjs');
const {move,up,wall,face,box,lathe,board,archive,rand,pick,checkClearance}=require('./mesh.cjs');
const {blocks}=require('./blocks.cjs');
const landmarks=require('./landmarks.cjs');
const {abs,sign,PI,sin,cos,atan2,min,max}=Math;
const {streets,houses}=require('./map.json');
const ink=0x202c3d, white=0xfff5dc, gold=0xffca18, red=0xe04436;
const bend=s=>{const a=yaw(s+15)-yaw(s-15);return atan2(sin(a),cos(a));};
const safe=(p,r)=>dist(nodes[nearest(p)],p)>r;
const gates=[.12,.25,.375,.5,.625,.75,.875,1];
const nearGate=(s,r)=>s<r || gates.some(f=>abs(f*length-s)<r);
function neighbourhood() {
  face([[-1600,-.27,-1500],[-1600,-.27,1600],[1600,-.27,1600],[1600,-.27,-1500]],0xb9afa1,'Ground');
  // Side streets continue past the temporary barriers at the junctions.
  const edges=[];
  for(const {points,width:w} of streets)for(let i=1;i<points.length;i++) {
    const a=points[i-1],b=points[i], d=dist(a,b);
    if(d<.1)continue;
    const t=atan2(b[0]-a[0],b[1]-a[1]);
    edges.push([a,b,d,w]);
    const p=(u,v)=>up(move(a,t,u,v),-.18);
    face([p(-w/2,-.8),p(w/2,-.8),p(w/2,d+.8),p(-w/2,d+.8)],0x767578,'Ground');
    if(d>15)for(let j=2;j<d-3;j+=6)box(move(a,t,0,j),-.165,.14,.01,2.4,white,t);
  }
  function occupied([x,z]) {
    for(const [a,b,d,w] of edges) {
      const u=b[0]-a[0],v=b[1]-a[1];
      const k=max(0,min(1,((x-a[0])*u+(z-a[1])*v)/(d*d)));
      if((x-a[0]-k*u)**2+(z-a[1]-k*v)**2<(w/2+1.6)**2)return true;
    }
    return houses.some(({points})=>{
      let inside=false;
      for(let j=0;j<points.length;j++) {
        const [u,v]=points[j],[a,b]=points.at(j-1);
        if((v>z)!==(b>z) && x<(a-u)*(z-v)/(b-v)+u)inside=!inside;
      }
      return inside;
    });
  }
  for(let s=0;s<length;s+=11)for(const d of [-1,1]) {
    for(let i=0;i<3;i++) {
      const p=offset(s,d*(18+rand()*123));
      if(!safe(p,16) || occupied(p))continue;
      if(p[1]<-359 && p[0]>28 && p[0]<172 && p[1]>-451)continue;
      const r=2+rand()*3.5;
      lathe(p,[[-.25,r],[-.1,r],[-.08,0]],0x819849,9);
      tree(p,8+rand()*6.5);
    }
  }
  // Planted islands in the squares with benches.
  for(const [p,t,w,l] of [[[-91,8],.05,28,95],[[102,610],.37,30,58],[[28,641],.34,25,48],[[120,-407],1.22,18,59]]) {
    box(p,-.25,w,.21,l,0x829e4a,t);
    box(p,-.04,3.8,.06,l,0xd4c4a6,t);
    for(let i=-l/2+4;i<l/2;i+=8)for(const d of [-1,1]) {
      const b=move(p,t,d*(w/2-2),i);
      if(safe(b,11) && !(b[0]<-64 && b[1]>21 && b[1]<68))tree(b,8+rand()*5);
      const q=move(p,t,d*3.1,i);
      box(q,.32,.6,.18,2.5,0xa35b34,t);
      box(move(q,t,d*.31),.45,.09,.63,2.5,0x9d522c,t);
      for(const v of [-1,1])box(move(q,t,0,v),0,.41,.42,.18,ink,t);
    }
  }
}
function street() {
  for(let i=0;i<nodes.length;i++) {
    const s=i*step,t=s+step,a=yaw(s),k=bend(s);
    function strip(l,r,h,c,key,uv) {
      face([up(offset(s,l),h),up(offset(t,l),h),up(offset(t,r),h),up(offset(s,r),h)],c,key,uv);
    }
    strip(-7.2,7.2,0,0xffffff,'asphalt',[[0,s/12],[0,t/12],[1,t/12],[1,s/12]]);
    if(i%6<2)strip(-.075,.075,.012,white);
    for(const d of [-1,1]) {
      strip(d*5.2,d*5.34,.012,white);
      strip(d*6.67,d*6.81,.012,gold);
      strip(d*7.2,d*11.5,.075,i%4===0?0xc2b7aa:0xcec4b8,'Ground');
      const p=offset(s,d*7.15),q=offset(t,d*7.15);
      const turn=abs(k)>.31, col=turn?(i%4<2?red:white):(i%8<4?0xd4d8cf:0x788793);
      wall(p,q,0,.54,col);
      strip(d*7.15,d*7.56,.54,col);
      wall(offset(s,d*7.56),offset(t,d*7.56),0,.54,col);
      if(!turn && i%4===0)box(offset(s,d*7.1),.23,.1,.15,.4,gold,a);
      if(d*k<0 && turn && i%7===0 && !nearGate(s,5)) {
        const m=offset(s,d*8.46);
        box(m,.08,.12,2.25,.12,ink);
        board(move(m,a,0,-.14),1.37,a-sign(k)*.4,2.2,1.4,'arrow'+(-sign(k)));
      }
    }
  }
  for(const s of [112,228,551,841,1038,1350,1610,1760,2040,2260,2395]) {
    for(let i=-6;i<=6;i++)box(offset(s,i*.84),.009,.42,.012,3.8,0xe3decd,yaw(s));
  }
  for(let row=0;row<3;row++)for(let j=-15;j<15;j++)
    box(offset(row*.345,j*.345+.1725),.016,.345,.013,.345,(j+row)%2?white:ink,yaw(0));
}
function signage() {
  gates.forEach((f,i)=>{
    const s=f*length, a=yaw(s), p=at(s);
    for(const d of [-1,1]) {
      const q=offset(s,d*6.05);
      box(q,0,.79,5.9,.8,ink,a);
      box(q,0,1.08,.91,1.09,ink,a);
      box(q,2.38,.86,2.76,.86,gold,a);
      for(let j=0;j<3;j++)box(q,1.16+j*.36,.84,.16,.85,white,a);
    }
    box(p,5,13,1.3,1,ink,a);
    const q=move(p,a,0,-.528);
    board(q,5,a,13,1.3,'gate'+i,i===7?'finish':undefined);
    if(i===7)board(q,5,a,13,1.3,'gateStart','start');
  });
  for(let s of [-42,-30,-12,9,21,33])for(let d of [-1,1]) {
    const p=offset(s,d*7.88),a=yaw(s)+d*.34;
    box(p,0,.08,5,.08,ink);
    board(move(p,a,-d*.39,-.07),1.41,a,.87,3.52,'rally'+(s%3===0 && s%2===0));
  }
}
function tree(p,h) {
  const r=h*.31;
  lathe(p,[[0,.27],[h*.72,.14]],0x684d41,6);
  const c=pick([0x56834b,0x538748,0x799a39,0x40704f,0x78a749,0x388164]);
  for(let j=0;j<3;j++) {
    const b=move(p,j*2.35,(rand()+.17)*r*.57),y=max(3.2,h*(.34+rand()*.16));
    lathe(b,[[y,r*.29],[y+.56*r,.85*r],[y+1.26*r,r*.81],[y+r*1.83,.41*r],[y+1.95*r,0]],j===0?0x729f48:c,6,j);
  }
}
function avenue() {
  // A double linden avenue between Ushinskogo and Pervomayskaya.
  const a=[-56,181], b=[97,586], t=atan2(b[0]-a[0],b[1]-a[1]);
  const m=move(a,t,0,210);
  box(m,-.16,42,.19,420,0x92ad55,t);
  box(m,.035,6,.01,420,0xd7bf99,t);
  for(let s=5;s<425;s+=9)for(let d of [-1,1]) {
    for(let w of [6,16]) {
      const p=move(a,t,d*(w+rand()*1.8),s+rand()*3);
      if(safe(p,12.5))tree(p,8+rand()*6.5);
    }
    if(s%3===2 && s<310)box(move(a,t,d*4.1,s),0,1.3,1.08,8.85,0x45723d,t);
  }
  for(let s=12;s<length;s+=28)for(let d of [-1,1]) {
    if(nearGate(s,9))continue;
    const q=offset(s,d*8.46),a=yaw(s);
    lathe(q,[[0,.24],[1,.24],[1.3,.105],[7.54,.085]],0x384554,6);
    box(move(q,a,-d*.97),7.42,2.23,.12,.12,ink,a);
    box(move(q,a,-d*2),7.25,1.22,.21,.54,0x475465,a);
    box(move(q,a,-d*2),7.2,1,.05,.43,white,a);
    if(s%84<28)box(move(q,a,-d*.5),3.7,.89,2.34,.08,d>0?0xb33536:0x197e96,a);
  }
  for(let s=6;s<length;s+=14) {
    if(nearGate(s,10) || abs(bend(s))>.34)continue;
    const d=s>323&&s<830?-1:s>1070&&s<1590?-1:pick([-1,1]);
    if(s>1630&&s<1970&&d===-1)continue;
    if(s>length-54 || s>2110 && s<2205 || s>230 && s<300)continue;
    const p=offset(s,d*9.15);
    if(safe(p,8.8) && rand()<.69) {
      box(p,.08,1.7,.16,2.4,0x807467,yaw(s));tree(p,6.6+rand()*3.2);
    }
  }
  for(let i=0;i<13;i++)tree([95+i*6,-428+i*1.85],9+rand()*4);
  for(let i=0;i<20;i++)tree([5+rand()*52,-452-rand()*12],9+rand()*6);
}
street();blocks();landmarks();avenue();neighbourhood();
checkClearance(nodes);
signage();
const dir=path.join(__dirname,'../../Assets/Resources');
fs.writeFileSync(path.join(dir,'Yaroslavl.oka'),archive());
fs.writeFileSync(path.join(dir,'YaroslavlTrack.bytes'),track());
console.log('Circuit: '+length.toFixed(2)+' m, '+nodes.length+' samples');
