// Write native editable material assets referencing the textures by project GUID.
const path=require('node:path'),fs=require('node:fs');
const out=path.resolve(__dirname,'../Assets/Art');
const guid=name=>fs.readFileSync(path.join(out,name+'.meta'),'utf8').match(/^guid: (\w+)/m)[1];
fs.mkdirSync(path.join(out,'Materials'),{recursive:true});
const signs=fs.readdirSync(out).filter(f=>/^(gate|rally|arrow).*png$/.test(f)).map(f=>f.slice(0,-4));
for(const key of [...signs,'asphalt','Ground','Roadside','Horizon','lake','Contact','front','tint','strip','shell','metal','brake','lamp','plastic','mirror']){
  const sign=signs.includes(key), glass=['front','tint','strip'].includes(key), blob=key==='Contact';
  const tex=sign?key+'.png':key==='asphalt'?'asphalt.tga':null;
  const gloss=key==='metal'?.42:(glass||key==='shell'||key==='mirror')?.63:0;
  fs.writeFileSync(path.join(out,'Materials',key+'.mat'),`%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: ${key}
  m_Shader: {fileID: 4800000, guid: ${guid('Sprint.shader')}, type: 3}
  m_Parent: {fileID: 0}
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: ${blob?2999:glass?(key==='front'?3003:3001):-1}
  stringTagMap: ${glass||blob?'{RenderType: Transparent}':'{}'}
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: ${tex?'{fileID: 2800000, guid: '+guid(tex)+', type: 3}':'{fileID: 0}'}
        m_Scale: {x: 1, y: 1}
        m_Offset: {x: 0, y: 0}
    m_Ints: []
    m_Floats:
    - _Unlit: ${sign||key==='lake'||key==='Horizon'?1:0}
    - _Far: ${key==='Horizon'?1:0}
    - _Blob: ${blob?1:0}
    - _ZWrite: ${glass||blob?0:1}
    - _Gloss: ${gloss}
    - _Cull: ${key.startsWith('rally')?2:0}
    - _Alpha: ${glass?(key==='front'?.36:key==='tint'?.58:.72):1}
    m_Colors:
    - _Glow: ${key==='lamp'?'{r: 0.14, g: 0.12, b: 0.09, a: 1}':'{r: 0, g: 0, b: 0, a: 1}'}
    - _Tint: {r: 1, g: 1, b: 1, a: 0}
  m_BuildTextureStacks: []
`);
}
