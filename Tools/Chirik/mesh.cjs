// Coordinates are in millimetres, nose +Z. One mesh per material per moving part.
const {gzipSync}=require('node:zlib');
const {sin,cos,hypot,PI}=Math;
const nodes=[];
function joint(name,origin=[0,0,0],parent=null){
  const node={name,origin,parent,groups:new Map(),id:nodes.length};
  nodes.push(node);return node;
}
const root=joint('Чирик'),body=joint('Body',[0,0,0],root);
const add=(a,b)=>a.map((v,i)=>v+b[i]), sub=(a,b)=>a.map((v,i)=>v-b[i]);
const mul=(a,s)=>a.map(v=>v*s);
const mix=(a,b,t)=>add(a,mul(sub(b,a),t));
const unit=a=>mul(a,1/hypot(...a));
const cross=([x,y,z],[a,b,c])=>[y*c-z*b,z*a-x*c,x*b-y*a];
const paint=['shell',0xceb997],chrome=['metal',0xd3d6d4],steel=['metal',0x898c92];
const trim=0x202129, black=0x12141a, rubber=0x24252a, glass=['front',0x657785],rearGlass=['tint',0x354956];
const sides=[-1,1];
function face(part,points,material,uv){
  const [key,color]=Array.isArray(material)?material:['plastic',material];
  if(!part.groups.has(key))part.groups.set(key,{vertices:[],indices:[]});
  const {vertices,indices}=part.groups.get(key);
  const a=points[0],n=cross(sub(points[1],a),sub(points[2],a));
  if(hypot(...n)<.001){
    if(points.length===4)face(part,[a,points[2],points[3]],material);
    return;
  }
  const normal=unit(n),offset=vertices.length;
  points.forEach((v,i)=>{
    const p=mul(sub(v,part.origin),.001);
    if(!p.every(Number.isFinite))throw Error('Invalid point on '+part.name);
    vertices.push([...p,...normal,...(uv?.[i]||[0,0]),color]);
    if(i>1)indices.push(offset,offset+i-1,offset+i);
  });
}
function strip(part,a,b,m,loop=false){
  for(let i=0;i<a.length-(loop?0:1);i++){
    const j=(i+1)%a.length;
    face(part,[a[i],a[j],b[j],b[i]],m);
  }
}
function solid(part,a,b,m){
  face(part,a,m);strip(part,a,b,m,true);face(part,b.slice().reverse(),m);
}
function box(part,p,w,h,d,m,bevel=0){
  const x=w/2,y=h/2,z=d/2,r=Math.min(bevel,x*.9,z*.9);
  const outline=r?[[-x+r,-z],[x-r,-z],[x,-z+r],[x,z-r],[x-r,z],[-x+r,z],[-x,z-r],[-x,-z+r]]:
    [[-x,-z],[x,-z],[x,z],[-x,z]];
  const end=t=>outline.map(([a,b])=>add(p,[a,t*y,b]));
  solid(part,end(-1),end(1),m);
}
// Circular profile in a plane perpendicular to the shaft.
function ring(p,axis,r,n,angle=0){
  const dir=unit(axis),u=unit(cross(dir,Math.abs(dir[1])<.9?[0,1,0]:[0,0,1])),v=cross(dir,u);
  return Array.from({length:n},(_,i)=>{
    const t=angle+2*PI*i/n;
    return add(p,add(mul(u,r*cos(t)),mul(v,r*sin(t))));
  });
}
function rod(part,a,b,r,m,n=8){
  const axis=sub(b,a);
  if(hypot(...axis)<.01)return;
  solid(part,ring(a,axis,r,n),ring(b,axis,r,n),m);
}
function pipe(part,points,r,m,n=6,loop=false){
  for(let i=1;i<points.length;i++)rod(part,points[i-1],points[i],r,m,n);
  if(loop)rod(part,points.at(-1),points[0],r,m,n);
}
function lathe(part,p,axis,profile,n=20){
  let prev;
  for(const [z,r,m] of profile){
    const row=ring(add(p,mul(axis,z)),axis,r,n);
    if(prev)strip(part,prev,row,m,true);
    prev=row;
  }
}
function archive(){
  const blocks=[];
  const ints=(...v)=>blocks.push(Buffer.from(new Int32Array(v).buffer));
  function str(s){const b=Buffer.from(s);ints(b.length);blocks.push(b);}
  function header(parent,name,pos,key){
    ints(parent);str(name);
    blocks.push(Buffer.from(new Float32Array([...mul(pos,.001),0,0,0,1]).buffer));str(key);
  }
  ints(nodes.length+nodes.reduce((n,p)=>n+p.groups.size,0));
  for(const p of nodes)header(p.parent?.id??-1,p.name,sub(p.origin,p.parent?.origin||[0,0,0]),'');
  let total=0;
  for(const part of nodes)for(const [key,{vertices,indices}] of part.groups){
    header(part.id,key,[0,0,0],key);
    ints(vertices.length);
    const buf=Buffer.alloc(vertices.length*36);
    vertices.forEach((v,i)=>{
      for(let j=0;j<8;j++)buf.writeFloatLE(v[j],i*36+j*4);
      buf.writeUInt32BE(v[8]*256+255,i*36+32);
    });
    blocks.push(buf);ints(indices.length);blocks.push(Buffer.from(new Uint32Array(indices).buffer));
    total+=indices.length/3;
  }
  console.log(nodes.length+' pivots, '+total+' triangles');
  return gzipSync(Buffer.concat(blocks));
}
module.exports={root,body,joint,paint,chrome,steel,trim,black,rubber,glass,rearGlass,sides,
  face,box,strip,solid,rod,pipe,lathe,add,mix,mul,sub,archive};
