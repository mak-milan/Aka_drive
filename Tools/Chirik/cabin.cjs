const {body:B,joint,paint,chrome,steel,trim,black,rubber,sides,
  face,box,strip,rod,pipe,lathe,add,mix}=require('./mesh.cjs');
const {sin,cos,PI}=Math;
const hide=0x8e4a36,leather=0x80402f,stitch=0x572a22,ivory=0xeedbc0;
box(B,[0,273,120],1450,51,1470,trim,20);
box(B,[0,336,50],161,100,1700,rubber,35);
box(B,[0,514,883],1424,474,100,trim);
box(B,[0,589,-1006],1100,461,136,trim);
box(B,[0,819,-1086],1410,44,355,0x44332f,24);
box(B,[0,447,-726],1090,137,460,hide,61);
box(B,[0,357,-725],1090,85,398,stitch,37);
function seat(x,z,w,h,back){
  const at=(u,v,d=0)=>[x+u,488+v,z-v*.196+d];
  const rows=[[0,.94],[35,1],[h-76,1],[h-27,.94],[h,.85]];
  const front=rows.map(([y,f])=>[-1,-.82,0,.82,1].map(a=>at(a*f*w/2,y,Math.abs(a)===1?-32:0)));
  const rear=front.map(row=>row.map(p=>add(p,[0,0,-94])));
  for(let i=1;i<rows.length;i++){
    strip(B,front[i-1],front[i],hide);strip(B,rear[i-1],rear[i],leather);
    for(const j of [0,4])strip(B,[front[i-1][j],front[i][j]],[rear[i-1][j],rear[i][j]],leather);
  }
  strip(B,front.at(-1),rear.at(-1),leather);
  for(const s of sides)pipe(B,front.map(row=>row[s<0?0:4]),4,stitch);
  const mid=back?[-318,318]:[0];
  for(const m of mid){
    for(let i=0;i<9;i++){
      const u=m+(i-4)*43;
      rod(B,at(u,48,3),at(u,h-76,3),3,stitch,5);
      rod(B,[x+u,516,z+16],[x+u,516,z+350],3,stitch,5);
    }
    for(const v of [45,h-75])rod(B,at(m-192,v,2),at(m+192,v,2),4,stitch);
  }
}
seat(0,-900,1090,372,true);
for(const s of sides){
  const x=s*352;
  box(B,[x,377,88],444,145,389,trim,22);
  box(B,[x,456,66],524,119,486,hide,51);
  seat(x,-146,531,463,false);
  for(let i=-6;i<=6;i++)box(B,[x+i*36,304,520],11,7,441,black);
  box(B,[s*627,688,-878],155,102,366,leather,32);
}
for(let i=0;i<3;i++)box(B,[-524+i*123,420,679],65,108,29,black,7);
box(B,[104,493,-31],31,88,36,trim);box(B,[104,538,-31],32,12,34,0xb32c1c);
lathe(B,[0,385,332],[0,1,0],[[0,90],[21,75,black],[32,86,trim],[39,63,black],[50,74,trim],[68,39,black],[83,1,trim]],12);
rod(B,[0,439,332],[0,619,261],11,chrome);
rod(B,[0,605,267],[0,655,247],30,black,12);
rod(B,[24,393,24],[24,438,158],13,trim);
rod(B,[24,438,158],[24,461,223],17,black);

// Horizontal instruments, thin chrome dash strip and the two-spoke steering wheel.
box(B,[0,693,768],1418,291,299,trim,43);
box(B,[0,817,756],1428,65,338,0x303038,42);
box(B,[0,711,614],1353,78,26,steel,10);
box(B,[0,642,612],1360,39,22,black);
box(B,[369,765,593],474,98,36,trim,12);
box(B,[369,719,571],441,9,10,chrome);
box(B,[367,768,569],101,13,9,steel);
for(let i=-1;i<=1;i++)rod(B,[i*66,844,792],[i*66,856,792],29,black,12);
box(B,[5,697,585],245,110,56,black,14);
box(B,[5,713,555],148,29,6,0x785442);
for(let i=-4;i<=4;i++)box(B,[5+16*i,715,549],4,13,6,ivory);
for(const s of sides){
  rod(B,[5+96*s,704,568],[5+96*s,704,530],17,chrome,10);
  box(B,[s*583,705,585],117,42,38,black,8);
  for(let i=-1;i<=1;i++)box(B,[s*583+i*34,705,561],19,29,21,0x484645);
}
const hub=[-352,793,309];
rod(B,[-352,699,631],hub,43,black,12);
rod(B,[-352,755,434],[-560,815,429],7,steel);
rod(B,[-560,815,429],[-604,829,429],13,black);
const steer=joint('Steering',hub,B);
const wheel=(x,y,d=0)=>add(hub,[x,.939*y-.345*d,.345*y+.939*d]);
for(const r of [193,118]){
  const points=Array.from({length:28},(_,i)=>wheel(r*cos(i*PI/14),r*sin(i*PI/14),r===193?0:-20));
  pipe(steer,points,r===193?13:5,r===193?black:chrome,7,true);
}
for(const s of sides){
  rod(steer,hub,wheel(s*191,17),17,trim);
  rod(steer,wheel(s*33,0,-14),wheel(s*184,18,-14),8,chrome);
}
rod(steer,wheel(0,0,-27),wheel(0,0,9),58,trim,16);
rod(steer,wheel(0,0,-29),wheel(0,0,-28),41,black,16);
box(B,[-352,831,659],402,159,204,trim,23);
box(B,[-352,831,551],365,133,19,chrome,8);
box(B,[-352,831,538],352,124,11,black);
box(B,[-352,818,530],327,54,5,0xbdb7a5);
box(B,[-352,813,526],78,19,4,0x35312d);
for(let i=0;i<=32;i++)box(B,[-496+9*i,849,528],2,i%4?9:19,4,ivory);
// Seven-segment strokes across the original 0–160 scale.
const digits=['abcdef','bc','abdeg','abcdg','bcfg','acdfg','acdefg','abc','abcdefg','abcdfg'];
for(let i=0;i<=8;i++){
  const label=String(20*i);
  [...label].forEach((digit,j)=>{
    const x=-496+36*i+(j-(label.length-1)/2)*10;
    for(const seg of digits[digit]){
      const k='abcdefg'.indexOf(seg);
      box(B,[x+[0,3,3,0,-3,-3,0][k],871+[6,3,-3,-6,-3,3,0][k],528],
        'adg'.includes(seg)?7:1.6,'adg'.includes(seg)?1.6:6,2,ivory);
    }
  });
}
for(let i=0;i<6;i++)box(B,[-484+i*53,782,529],25,12,5,[0x741d21,0x57181c,0x393733,0x32473e,0x304f70,0x6a4830][i]);
const needle=joint('Needle1',[-352,729,523],B);
face(needle,[[-356,792,523],[-348,792,523],[-352,900,523]],['lamp',0xb52c14]);
rod(B,[0,1302,520],[0,1218,474],9,trim);
box(B,[0,1192,470],235,78,31,trim,13);
face(B,[[-109,1161,451],[-109,1223,451],[109,1223,451],[109,1161,451]],['mirror',0x81909b],[[1,0],[1,1],[0,1],[0,0]]);
