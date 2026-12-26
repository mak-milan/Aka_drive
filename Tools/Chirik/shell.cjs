const {body:B,joint,paint,chrome,steel,trim,black,rubber,glass,rearGlass,sides,
  face,box,strip,solid,rod,pipe,lathe,add,mix}=require('./mesh.cjs');
const {abs,min,max}=Math;
const brown=0x713b2c;
const front=1424,rear=-1000;
const X=(z,y)=>795-max(0,y-715)*.22-max(0,490-y)*.115-max(0,abs(z)-1550)*.112;
const side=(s,z,y,d=0)=>[s*(X(z,y)+d),y,z];
const windowPoint=(s,z,y,d=0)=>[s*(724-(y-865)*.199+d),y,z];
// Stations of the wheel cutout and of the rear door's curved trailing edge.
const levels=[257,309,400,462,495,538,575,602,621,632,677,716,780,810,836];
const gap=[362,356,334,304,285,249,199,147,85,0,0,0,0,0,0];
const tail=[-540,-553,-585,-622,-643,-686,-741,-819,-874,-899,-901,-901,-901,-901,-901];
function flank(part,s,low,high,from,to,offset=0){
  for(let i=low;i<high;i++){
    const row=j=>[side(s,from(j),levels[j],offset),side(s,to(j),levels[j],offset)];
    strip(part,row(i),row(i+1),paint);
  }
}
function wheelArch(s,z){
  const edge=[],rim=[],inside=[],back=[];
  for(const sign of [-1,1])for(let i=0;i<10;i++){
    if(i===0 && sign>0)continue;
    const k=sign<0?i:9-i;
    const y=levels[k],u=z+sign*gap[k],t=(y-257)/375;
    edge.push(side(s,u,y,9));
    rim.push(side(s,u+sign*gap[k]*.056,y+21*t,1));
    inside.push([s*561,y,u]);
    back.push([s*561,256,u]);
  }
  strip(B,edge,rim,paint);strip(B,edge,inside,black);strip(B,inside,back,trim);
  pipe(B,edge,3.8,paint);
}
function door(s,isRear){
  const a=isRear?-55:863,b=isRear?-901:-46;
  const part=joint((isRear?'RearDoor.':'Door.')+(s<0?'L':'R'),[s*775,640,a],B);
  const end=i=>isRear?tail[i]:b;
  flank(part,s,1,levels.length-1,end,()=>a);
  // Return flanges around the aperture; nothing spans the open doorway.
  const path=levels.slice(1).map((y,i)=>side(s,end(i+1),y));
  path.push(...levels.slice(1).reverse().map(y=>side(s,a,y)));
  const inner=path.map(([x,y,z])=>[s*713,y,z]);
  strip(part,path,inner,paint,true);
  pipe(part,path,3.6,trim,5,true);
  for(let i=0;i<levels.length-2;i++){
    const row=k=>[inner[k],inner[inner.length-1-k]];
    strip(part,row(i),row(i+1),brown);
  }
  const sill=[side(s,a,836),side(s,b,836)];
  const win=(z,y,d=0)=>windowPoint(s,z,y,d);
  const section=isRear?[[a,862],[a,1276],[-568,1271],[-624,1261],[-670,1224],[b,862]]:
    [[a,862],[580,1244],[550,1268],[490,1282],[b,1280],[b,862]];
  const outline=section.map(([z,y])=>win(z,y));
  strip(part,sill,[outline[0],outline.at(-1)],paint);
  strip(part,[outline[0],outline.at(-1)],[win(a,862,-19),win(b,862,-19)],trim);
  face(part,outline,isRear?rearGlass:glass);
  pipe(part,outline,17,paint,6,true);
  pipe(part,section.map(([z,y])=>win(z,y,11)),10,rubber,6,true);
  pipe(part,section.map(([z,y])=>win(z,y,19)),6.5,chrome,6,true);
  const vent=isRear?-620:516;
  rod(part,win(vent,866),win(vent,isRear?1259:1277),11,trim);
  rod(part,win(vent,865,10),win(vent,isRear?1259:1277,10),5,chrome);
  const h=b+125;
  box(part,[s*796,735,h],12,57,148,trim,5);
  box(part,[s*805,741,h],15,38,151,chrome,5);
  box(part,[s*813,736,h],5,13,112,steel);
  box(part,[s*820,746,h],15,17,127,chrome,6);
  if(!isRear){
    rod(part,[s*793,674,h-35],[s*805,674,h-35],13,chrome,10);
    rod(part,[s*805,674,h-35],[s*807,674,h-35],6,black);
  }
  const mid=(a+b)/2;
  for(const y of [790,544,387])box(part,[s*710,y,mid+45],9,6,abs(a-b)-(y<600?346:125),chrome);
  box(part,[s*682,507,mid+45],65,31,266,trim,10);
  box(part,[s*706,715,mid-130],15,43,78,black);
  box(part,[s*695,715,mid-130],13,20,61,chrome);
  rod(part,[s*691,626,a-160],[s*687,572,a-212],9,chrome);
  rod(part,[s*687,572,a-212],[s*660,572,a-212],14,black);
  for(const y of [400,668])box(part,[s*750,y,a],48,60,21,steel);
  if(!isRear && s<0){
    rod(part,win(739,884),[-849,977,713],11,chrome);
    lathe(part,[-855,1002,711],[0,0,1],[[-9,1],[-9,58,chrome],[2,64,chrome],[24,48,chrome],[32,1,chrome]],16);
    rod(part,[-855,1002,701],[-855,1002,697],53,glass,16);
  }
}
for(const s of sides){
  // The door surrounds, B-pillar and sills stay fixed when the four doors move.
  box(B,[s*728,272,169],91,73,1458,paint,7);
  box(B,[s*775,282,172],11,16,1463,chrome);
  box(B,[s*718,570,-50],87,550,70,paint);
  pipe(B,[windowPoint(s,-50,840,-14),windowPoint(s,-50,1310,-14)],29,trim,6);
  box(B,[s*714,578,890],105,550,71,paint);
  for(const z of [front,rear]){
    wheelArch(s,z);
    const isFront=z===front;
    const tip=i=>isFront?1921-max(0,420-levels[i])*.21:-1917+max(0,390-levels[i])*.17;
    flank(B,s,0,9,i=>z-gap[i],isFront?()=>872:tip);
    flank(B,s,0,9,i=>z+gap[i],isFront?tip:i=>tail[i]-9);
    const belt=isFront?[872,1040,1450,1775,1892,1921]:[-910,-1240,-1530,-1785,-1890,-1917];
    const heights=isFront?[836,831,810,780,752,723]:[836,829,802,779,756,731];
    for(let i=0;i<belt.length-1;i++){
      const row=k=>{
        const u=belt[k],y=heights[k];
        return [side(s,u,levels[9]),side(s,u,710),side(s,u,y),[s*(X(u,y)-37),y+22,u],[s*621,y+26,u]];
      };
      strip(B,row(i),row(i+1),paint);
    }
    const lower=[0,1,2,3,9].map(k=>side(s,tip(k),levels[k]));
    lower.push(side(s,tip(9),heights.at(-1)));
    strip(B,lower,lower.map(([x,y,u])=>[s*677,y,u+(isFront?23:-23)]),paint);
    const hoodSide=belt.map((u,k)=>[s*621,heights[k]+26,u]);
    strip(B,hoodSide,hoodSide.map(([x,y,u])=>[x,649,u]),paint);
    strip(B,hoodSide.map(([x,y,u])=>[x,649,u]),hoodSide.map(([x,y,u])=>[s*551,624,u]),trim);
    pipe(B,hoodSide,5,trim);
  }
  // Bodywork below the curved rear door and wheelhouse.
  const jamb=levels.map((y,i)=>side(s,tail[i]-9,y));
  strip(B,jamb,jamb.map(([x,y,z])=>[s*575,y,z]),paint);
  const c=[[-912,836],[-1240,829],[-1274,870],[-937,1294],[-871,1315],[-594,1301],[-672,1260]];
  const outer=c.map(([z,y])=>windowPoint(s,z,y,0));
  face(B,outer,paint);strip(B,outer,outer.map(p=>add(p,[-s*45,0,0])),paint,true);
  face(B,outer.map(p=>add(p,[-s*45,0,0])),0xa6967f);
  pipe(B,[windowPoint(s,879,850),windowPoint(s,574,1284),windowPoint(s,505,1308)],27,paint,6);
  pipe(B,[windowPoint(s,879,850,-22),windowPoint(s,574,1284,-22)],19,trim,6);
  const pillar=(z,y)=>windowPoint(s,z,y,26);
  pipe(B,[pillar(873,854),pillar(571,1286),pillar(492,1312),pillar(-853,1312),pillar(-938,1298),pillar(-1266,873)],7,chrome);
  door(s,false);door(s,true);
  rod(B,[s*755,695,1800],[s*774,695,1800],29,chrome,12);
  rod(B,[s*774,695,1800],[s*781,695,1800],21,['lamp',0xe55d0b],12);
}
const fuel=[[-1278,712],[-1429,712],[-1429,799],[-1278,799]].map(([z,y])=>side(1,z,y,2));
pipe(B,fuel,3,trim,5,true);

// A slight crown across the roof and the wrap at the corners of both windows.
const cuts=[-1,-.94,-.77,0,.77,.94,1];
const roof=(z,h,w)=>cuts.map(u=>[u*w,h-48*Math.pow(abs(u),5)-10*u*u,z]);
const rows=[roof(579,1354,641),roof(497,1373,648),roof(249,1382,651),roof(-456,1382,651),roof(-835,1369,648),roof(-934,1350,641)];
for(let i=1;i<rows.length;i++){
  strip(B,rows[i-1],rows[i],paint);
  const inside=row=>row.map(p=>add(p,[0,-17,0]));
  strip(B,inside(rows[i-1]),inside(rows[i]),0x82766a);
  for(const s of sides){
    const j=s<0?0:6;
    rod(B,rows[i-1][j],rows[i][j],18,paint);
  }
}
for(const f of sides){
  const fore=f>0;
  const screen=(u,t)=>{
    const bend=1-u*u;
    const p=[u*698,866+9*bend,fore?889+94*bend:-1254-64*bend];
    return mix(p,[u*603,1280+33*bend,fore?604+39*bend:-932-42*bend],t);
  };
  const lower=cuts.map(u=>screen(u,0)),upper=cuts.map(u=>screen(u,1));
  strip(B,lower,upper,fore?glass:rearGlass);
  strip(B,upper,fore?rows[0]:rows.at(-1),paint);
  const edge=cuts.map(u=>[u*621,fore?859:849,fore?1010:-1352]);
  strip(B,lower,edge,paint);
  const seal=lower.concat(upper.slice().reverse());
  pipe(B,seal,16,trim,7,true);
  pipe(B,seal.map(p=>add(p,[0,8,f*9])),6,chrome,6,true);
  for(const j of [0,6]){
    const s=j===0?-1:1;
    const edge=[windowPoint(s,fore?875:-1265,854),windowPoint(s,fore?574:-937,1293)];
    strip(B,[lower[j],upper[j]],edge,paint);
    face(B,[lower[j],edge[0],[s*621,fore?859:849,fore?1010:-1352]],paint);
    face(B,[lower[j],[s*621,fore?859:849,fore?1010:-1352],[s*621,862,fore?872:-910]],paint);
  }
  if(fore)for(const u of [-.78,.06]){
    const base=screen(u,0);
    const blade=[u+.08,u+.31,u+.55].map(v=>add(screen(v,.074),[0,6,10]));
    pipe(B,[base,blade[1]],6,trim);pipe(B,blade,8,trim);
    pipe(B,blade.map(p=>add(p,[0,5,6])),3,steel);
  }
}
module.exports={front,rear};
