// Small flat-shaded mesh builder for the project's OkaImporter. Group nearby
// primitives so Unity can frustum-cull whole blocks without a draw per window.
const {gzipSync}=require('node:zlib');
const {cos,sin,PI,hypot,floor}=Math;
const groups=new Map();
let seed=1213;
function rand(){ seed=(Math.imul(seed,1664525)+1013904223)>>>0; return seed/4294967296; }
const pick=a=>a[floor(rand()*a.length)];
const move=([x,z],t,u,v=0)=>[x+cos(t)*u+sin(t)*v,z-sin(t)*u+cos(t)*v];
const up=([x,z],y)=>[x,y,z];
function face(vertices,c,key='Roadside',uv,name=key) {
  const [[x,y,z],[a,b,d],[e,f,g]]=vertices;
  const nx=(b-y)*(g-z)-(d-z)*(f-y), ny=(d-z)*(e-x)-(a-x)*(g-z), nz=(a-x)*(f-y)-(b-y)*(e-x);
  const size=hypot(nx,ny,nz);
  if(size<1e-7)return;
  const id=name==='start'||name==='finish'?name:key+' '+floor(x/96)+' '+floor(z/96);
  if(!groups.has(id))groups.set(id,{key,name,v:[],indices:[]});
  const m=groups.get(id), k=m.v.length/9;
  for(let i=0;i<vertices.length;i++) {
    m.v.push(...vertices[i],nx/size,ny/size,nz/size,...(uv?.[i]||[0,0]),c);
    if(i>1)m.indices.push(k,k+i-1,k+i);
  }
}
function wall(p,q,y,h,c,key) {
  face([up(p,y),up(q,y),up(q,y+h),up(p,y+h)],c,key);
}
function box(p,y,w,h,d,c,t=0) {
  const corners=[[-1,-1],[1,-1],[1,1],[-1,1]].map(([u,v])=>move(p,t,u*w/2,v*d/2));
  for(let j=0;j<4;j++)wall(corners[j],corners[(j+1)%4],y,h,c);
  face(corners.map(q=>up(q,y+h)),c);
  if(y>.2)face(corners.map(q=>up(q,y)),c);
}
// Horizontal rings form trunks, lanterns, domes, columns and polygonal crowns.
function lathe([x,z],profile,c,n=10,t=0) {
  let prev;
  for(const [y,r,col] of profile) {
    const ring=Array.from({length:n},(_,i)=>[x+cos(t+2*PI*i/n)*r,y,z+sin(t+2*PI*i/n)*r]);
    if(prev)for(let i=0;i<n;i++) {
      const j=(i+1)%n;
      face(r===0?[prev[i],prev[j],ring[i]]:[prev[i],prev[j],ring[j],ring[i]],col||c);
    }
    prev=ring;
  }
}
function board(p,y,t,w,h,material,name) {
  const a=move(p,t,-w/2), b=move(p,t,w/2);
  face([up(a,y),up(a,y+h),up(b,y+h),up(b,y)],0xffffff,material,[[0,0],[0,1],[1,1],[1,0]],name);
}
function archive() {
  const blocks=[];
  const int=i=>blocks.push(Buffer.from(new Int32Array([i]).buffer));
  function str(s){const b=Buffer.from(s);int(b.length);blocks.push(b);}
  function node(parent,name,key) {
    int(parent);str(name);
    blocks.push(Buffer.from(new Float32Array([0,0,0,0,0,0,1]).buffer));str(key);
  }
  int(groups.size+1);
  node(-1,'Ярославль','');
  let total=0;
  for(const {key,name,v,indices} of groups.values()) {
    node(0,name,key);
    const n=v.length/9, data=Buffer.alloc(n*36);
    int(n);total+=n;
    for(let i=0;i<n;i++) {
      for(let j=0;j<8;j++){
        const f=v[i*9+j];
        if(!Number.isFinite(f))throw Error('Non-finite vertex in '+name);
        data.writeFloatLE(f,i*36+j*4);
      }
      const c=v[i*9+8];
      data.writeUInt32BE(c*256+255,i*36+32);
    }
    blocks.push(data);int(indices.length);blocks.push(Buffer.from(new Uint32Array(indices).buffer));
  }
  console.log(groups.size+' meshes, '+total+' vertices');
  return gzipSync(Buffer.concat(blocks));
}
// Check scenery vertices at vehicle height before adding the gate posts,
// which have their own narrower collision bounds in Drive.Step.
function checkClearance(nodes) {
  const cells=new Map();
  for(const [x,z] of nodes) {
    for(let i=-1;i<=1;i++)for(let j=-1;j<=1;j++) {
      const id=(floor(x/9)+i)*10000+floor(z/9)+j;
      if(!cells.has(id))cells.set(id,[]);
      cells.get(id).push([x,z]);
    }
  }
  for(const {v} of groups.values())for(let i=0;i<v.length;i+=9) {
    const x=v[i],y=v[i+1],z=v[i+2];
    if(y<.08 || y>2.8)continue;
    const near=cells.get(floor(x/9)*10000+floor(z/9));
    if(near?.some(([u,w])=>(x-u)**2+(z-w)**2<6.95**2))
      throw Error('Scenery on racing surface at '+[x,y,z].join(', '));
  }
}
module.exports={move,up,face,wall,box,lathe,board,archive,rand,pick,checkClearance};
