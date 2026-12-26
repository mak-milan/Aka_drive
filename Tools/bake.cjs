// Offline conversion of the original project. The Unity player contains no JS runtime.
const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib');
const source=path.resolve(__dirname,'../../oka-sprint');
const out=path.resolve(__dirname,'../Assets/Art');
fs.mkdirSync(out,{recursive:true});
const read=file=>fs.readFileSync(path.join(source,file+'.js'),'utf8');
const THREE=require(path.join(source,'vendor/three.min.js'));
const scene=new THREE.Scene();
let asphalt;
function canvas(){
  const target={width:0,height:0};
  target.getContext=()=>new Proxy({
    createImageData:(w,h)=>({data:new Uint8ClampedArray(w*h*4)}),
    putImageData:im=>{asphalt=im.data}
  },{get:(x,k)=>x[k]||(()=>{})});
  return target;
}
const document={createElement:canvas};
// Run the original generators at build time, retaining names for articulated nodes.
const carCode=read('src/car')
  .replace('const rods=[];', 'const rods=[]; body.name="Body"; needles.forEach((v,i)=>v.name="Needle"+i); for(const [k,v] of Object.entries(materials))v.name=k; for(const [k,v] of stays)v.name=k;')
  .replace('body.add(rod);','rod.name="Support";body.add(rod);');
const signs=read('src/signs').replace('scene.add(sign);','sign.material.name=key;scene.add(sign);');
const world=read('src/world')
  // The distant skyline has no individual moving pieces. Share a draw call.
  .replace("const key=kind+'_'", "const key=kind===2?'Horizon':kind+'_'")
  .replace('scene.add(water);','water.material.name="lake";scene.add(water);')
  .replace('scene.add(asphalt);','asphalt.material.name="asphalt";scene.add(asphalt);')
  .replace('scene.add(ob);','ob.name=["Roadside","Ground","Horizon"][a.kind];scene.add(ob);');
const build=new Function('THREE','document','scene',[
  read('assets/oka'),read('src/route'),carCode,signs,world,
  'for(let i=0;i<520;i++)rand(); const oka=makeOka();const sky=makeWorld();scene.remove(sky);return {oka,nodes,lengthM};'
].join('\n'));
const {oka,nodes,lengthM}=build(THREE,document,scene);
const track=new Float32Array(2+nodes.length*6);
track.set([lengthM,nodes.length]);
nodes.forEach((p,i)=>track.set([p.x,p.y,-p.z,p.rx,-p.rz,p.grade],2+i*6));
fs.writeFileSync(out+'/Track.bytes',Buffer.from(track.buffer));
const tga=Buffer.alloc(18+1024*1024*3);
tga[2]=2;tga.writeUInt16LE(1024,12);tga.writeUInt16LE(1024,14);tga[16]=24;
for(let i=0;i<1024*1024;i++){
  const j=18+i*3;tga[j]=asphalt[4*i+2];tga[j+1]=asphalt[4*i+1];tga[j+2]=asphalt[4*i];
}
fs.writeFileSync(out+'/asphalt.tga',tga);
function serialize(file,root){
  const blocks=[], ids=new Map(),color=new THREE.Color();
  function num(v){const b=Buffer.alloc(4);b.writeInt32LE(v);blocks.push(b)}
  function floats(...a){blocks.push(Buffer.from(new Float32Array(a).buffer))}
  function str(v){const b=Buffer.from(v);num(b.length);blocks.push(b)}
  root.traverse(obj=>{
    if(obj.name==='Support')return;
    let mat=obj.material?.name||obj.name;
    if(obj.isMesh&&!mat)mat='Contact';
    ids.set(obj,ids.size);
    num(ids.get(obj.parent)??-1);str(obj.name||mat||file);
    floats(obj.position.x,obj.position.y,-obj.position.z);
    const q=obj.quaternion;floats(-q.x,-q.y,q.z,q.w);
    if(!obj.isMesh){str('');return}
    str(mat);
    const g=obj.geometry;
    const {position:p,normal:n,color:c,uv}=g.attributes;
    const buf=Buffer.alloc(p.count*36);
    num(p.count);
    for(let i=0;i<p.count;i++){
      let j=i*36;
      for(const a of [p,n]){
        buf.writeFloatLE(a.getX(i),j);buf.writeFloatLE(a.getY(i),j+4);
        buf.writeFloatLE(-a.getZ(i),j+8);j+=12;
      }
      buf.writeFloatLE(uv?.getX(i)||0,j);buf.writeFloatLE(uv?.getY(i)||0,j+4);
      if(c) color.fromBufferAttribute(c,i);else color.copy(obj.material.color);
      color.convertLinearToSRGB();
      j+=8;for(const v of [color.r,color.g,color.b,1])buf[j++]=Math.min(255,Math.round(v*255));
    }
    blocks.push(buf);
    const indices=new Uint32Array(g.index?.count||p.count);
    for(let i=0;i<indices.length;i+=3)for(let k=0;k<3;k++){
      const index=i+2-k;indices[i+k]=g.index?g.index.getX(index):index;
    }
    num(indices.length);blocks.push(Buffer.from(indices.buffer));
  });
  const count=Buffer.alloc(4);count.writeInt32LE(ids.size);
  fs.writeFileSync(out+'/'+file+'.oka',zlib.gzipSync(Buffer.concat([count,...blocks])));
  console.log(file,ids.size);
}
serialize('Oka',oka.car);
serialize('Pass',scene);
console.log(lengthM,nodes.length);
