// Run node Tools/Chirik/bake.cjs. Wheelbase 2424, track 1345/1306, height 1382.
const fs=require('node:fs'),path=require('node:path');
const {root,body:B,joint,paint,chrome,steel,trim,black,rubber,sides,
  face,box,strip,rod,pipe,lathe,add,mix,archive}=require('./mesh.cjs');
const {front,rear}=require('./shell.cjs');
const {sin,cos,PI}=Math;
const ivory=['lamp',0xe8dfce],amber=['lamp',0xf8730e],red=['brake',0xbe1421];
const alloy=['metal',0xb7b9b8];
face(root,[[-1320,18,-2640],[-1320,18,2640],[1320,18,2640],[1320,18,-2640]],['Contact',0],
  [[0,0],[0,1],[1,1],[1,0]]);
box(B,[0,230,92],1130,77,3360,trim,85);
function wheel(part,p,s,spare=false){
  const axis=[s,0,0],n=24;
  lathe(part,p,axis,[[-75,1],[-75,190,black],[-84,224,rubber],[-78,263,rubber],[-58,284,black],
    [58,284,black],[78,263,rubber],[84,218,rubber],[77,201,rubber],[82,194,trim],
    [80,182,black],[82,177,chrome],[82,167,alloy],[59,157,steel],[62,131,trim],
    [75,117,alloy],[76,1,steel]],n);
  for(let i=0;i<12;i++){
    const t=i*PI/6;
    const a=add(p,[64*s,145*cos(t),145*sin(t)]);
    rod(part,a,add(a,[s*7,0,0]),11,black,8);
  }
  if(!spare){
    lathe(part,p,axis,[[73,109],[83,118,chrome],[87,113,steel],[99,101,chrome],
      [111,69,chrome],[115,24,chrome],[114,1,alloy]],n);
    lathe(part,p,axis,[[84,230],[85,233,0x35373d]],n);
  }
}
for(const s of sides)for(const z of [front,rear]){
  const p=[s*(z===front?672.5:653),284,z];
  const hub=joint('Wheel.'+(z===front?'F':'R')+(s<0?'L':'R'),p,root);
  wheel(hub,p,s);
  rod(B,[s*485,284,z],[s*651,284,z],65,trim);
  if(z===rear)box(B,[s*661,226,z-358],152,251,14,black);
}
// Brightwork and fluted lights.
for(const s of sides){
  const front=s>0;
  box(B,[0,499,s*1883],1390,474,119,paint,44);
  box(B,[0,316,s*1843],1330,108,148,paint,50);
  box(B,[0,381,s*1982],1446,76,89,chrome,36);
  box(B,[0,409,s*1984],1416,18,78,alloy,24);
  for(const k of sides){
    const wrap=[[675,1982,0],[730,1972,.49],[771,1939,1.10],[778,1909,PI/2],[778,1776,PI/2]];
    const profile=[[-32,36],[23,36],[43,22],[43,-24],[28,-39],[-32,-39]];
    const bends=wrap.map(([x,z,a])=>profile.map(([r,y])=>[k*(x+r*sin(a)),381+y,s*(z+r*cos(a))]));
    for(let i=1;i<bends.length;i++)strip(B,bends[i-1],bends[i],chrome,true);
    face(B,bends.at(-1),chrome);
    box(B,[k*438,385,s*2003],63,184,55,chrome,16);
    box(B,[k*438,385,s*2020],43,169,33,trim,15);
    box(B,[k*430,375,s*1936],74,52,111,steel);
  }
  const y=front?298:562,z=front?1999:1953;
  box(B,[0,y,s*z],513,127,23,trim,8);
  box(B,[0,y,s*(z+12)],498,110,5,0xf5ebd7);
  for(const k of sides)rod(B,[k*226,y,s*(z+14)],[k*226,y,s*(z+18)],6,steel);
  // Raised Cyrillic lettering, readable on either face.
  const glyphs={
    'Ч':[[[-22,32],[-22,3],[-13,-3],[22,-3]],[[22,32],[22,-32]]],
    'И':[[[-22,32],[-22,-32],[22,32],[22,-32]]],
    'Р':[[[-22,-32],[-22,32],[11,32],[22,22],[22,9],[11,0],[-22,0]]],
    'К':[[[-22,-32],[-22,32]],[[22,32],[-12,0],[22,-32]],[[-22,0],[-12,0]]]
  };
  [...'ЧИРИК'].forEach((letter,i)=>{
    for(const line of glyphs[letter])pipe(B,line.map(([x,h])=>[-s*((i-2)*71+x),y+h,s*(z+16)]),6,black,6);
  });
}
box(B,[0,609,1942],1220,220,15,chrome,5);
box(B,[0,610,1953],1170,198,16,black);
for(let i=-9;i<=9;i++)box(B,[i*61,610,1963],5,189,6,steel);
for(let i=-4;i<=4;i++)box(B,[0,610+i*23,1965],1168,7,9,chrome);
box(B,[0,613,1970],66,92,12,chrome,5);
box(B,[0,613,1978],53,79,6,0x7d1b25);
pipe(B,[[-14,590,1984],[15,590,1984],[4,605,1984],[4,640,1984],[-14,616,1984],[4,616,1984]],4,chrome);
for(const s of sides){
  const x=s*570;
  lathe(B,[x,610,1947],[0,0,1],[[0,125],[12,123,trim],[15,115,chrome],[27,109,chrome],
    [31,96,alloy],[29,91,black],[36,82,ivory],[42,50,ivory],[44,1,ivory]],20);
  for(let i=-4;i<=4;i++){
    const len=Math.sqrt(85**2-(i*17)**2);
    rod(B,[x+i*17,610-len,1986],[x+i*17,610+len,1986],2,['lamp',0xc6c7bd],4);
  }
  box(B,[x,462,1950],130,60,25,chrome,7);
  box(B,[x,462,1966],117,47,14,ivory);
  box(B,[x,462,1975],49,31,9,amber);
  box(B,[x,603,-1948],296,109,25,trim,6);
  box(B,[x,603,-1960],285,102,19,chrome,7);
  box(B,[x+s*72,603,-1973],128,85,18,amber,7);
  box(B,[x-s*67,603,-1973],133,85,18,red,7);
  for(let y of [577,593,609,625])box(B,[x,y,-1983],261,3,2,0x902f22);
  box(B,[x,486,-1952],123,47,16,chrome,5);
  box(B,[x,486,-1962],110,35,10,0x911928);
}
box(B,[0,433,-1969],171,32,55,chrome,12);
rod(B,[322,202,-1670],[322,202,-1970],32,steel,12);
rod(B,[322,202,-1970],[322,202,-1973],24,black,12);

// Front-hinged bonnet, separate boot lid and stamped ribs on their undersides.
let bonnet;
for(const sign of sides){
  const hood=sign>0;
  const stations=hood?[[1012,860],[1160,855],[1480,835],[1770,806],[1895,777],[1926,753],[1945,737]]:
    [[-1356,848],[-1510,831],[-1785,805],[-1892,779],[-1944,757],[-1949,687]];
  const hinge=joint(hood?'Bonnet.Hinge':'Hatch.Hinge',hood?[0,744,1910]:[0,837,-1356],B);
  if(hood)bonnet=hinge;
  const frame=joint('Inner frame',hinge.origin,hinge);
  const rows=stations.map(([z,y])=>[-616,-542,-312,-286,0,286,312,542,616].map(x=>
    [x,y+(Math.abs(x)<300?17:Math.abs(x)<545?9:0),z]));
  for(let i=1;i<rows.length;i++)strip(hinge,rows[hood?i:i-1],rows[hood?i-1:i],paint);
  const outline=rows[0].concat(rows.slice(1,-1).map(r=>r.at(-1)),rows.at(-1).slice().reverse(),rows.slice(1,-1).reverse().map(r=>r[0]));
  const lip=outline.map(p=>add(p,[0,-17,0]));
  strip(hinge,outline,lip,paint,true);
  pipe(hinge,lip,5,paint,5,true);
  for(const s of sides){
    const rib=stations.slice(0,-1).map(([z,y])=>[s*552,y-23,z]);
    pipe(frame,rib,14,paint);
    pipe(frame,[rib[0],[0,hood?803:782,hood?1500:-1630],rib.at(-1)],13,paint);
    box(hinge,[s*475,hood?742:812,hood?1880:-1393],54,34,80,steel);
    if(hood){
      for(let j=0;j<12;j++){
        const x=s*(76+j*18);
        rod(hinge,[x,879,1042],[x,876,1112],3.2,trim,5);
      }
    }else{
      pipe(hinge,[[s*493,820,-1430],[s*493,753,-1407],[s*493,747,-1334],[s*493,798,-1309]],10,paint);
    }
  }
  if(!hood){
    rod(hinge,[0,733,-1945],[0,733,-1961],18,chrome,12);
    rod(hinge,[0,733,-1961],[0,733,-1964],7,trim);
    box(B,[0,681,-1944],1233,10,7,trim);
  }
}
joint('Bonnet stay foot',[558,734,1576],B);
joint('Bonnet stay upper',[533,838,1190],bonnet);
require('./cabin.cjs');
require('./bays.cjs')(wheel);
fs.writeFileSync(path.resolve(__dirname,'../../Assets/Resources/Chirik.oka'),archive());
