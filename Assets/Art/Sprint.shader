Shader "Oka/Sprint" {
 Properties {
  _MainTex("Texture",2D)="white"{}
  _Tint("Paint",Color)=(1,1,1,0)
  _Glow("Glow",Color)=(0,0,0,1)
  _Alpha("Opacity",Float)=1
  _Gloss("Gloss",Float)=0
  _Unlit("Unlit",Float)=0
  _Far("Backdrop",Float)=0
  _Blob("Contact shadow",Float)=0
  _ZWrite("Depth",Float)=1
  _Cull("Cull",Float)=0
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   Cull [_Cull]
   ZWrite [_ZWrite]
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   struct v2f {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    half3 n:TEXCOORD1;
    half4 col:COLOR;
    float2 uv:TEXCOORD2;
    SHADOW_COORDS(3)
   };
   sampler2D _MainTex;
   float4 _Tint, _Glow;
   float _Alpha, _Gloss, _Unlit, _Far, _Blob;
   v2f vert(appdata_full v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.col=v.color; o.uv=v.texcoord;
    TRANSFER_SHADOW(o)
    return o;
   }
   fixed4 frag(v2f i,fixed facing:VFACE):SV_Target {
    if(_Blob>.5) {
     float2 q=abs(i.uv-.5)*2;
     float f=length(max(q-float2(.54,.65),0));
     return fixed4(.04,.035,.067,.78*(1-smoothstep(0,.39,f)));
    }
    float3 V=_WorldSpaceCameraPos-i.world;
    float dist=length(V); V=normalize(V);
    float3 n=normalize(i.n)*(facing>0?1:-1);
    float3 l=normalize(float3(28,41,31));
    half shade=SHADOW_ATTENUATION(i);
    half3 base=lerp(i.col.rgb,_Tint.rgb,_Tint.a)*tex2D(_MainTex,i.uv).rgb;
    float3 hemi=lerp(float3(.49,.44,.49),float3(.75,.78,.85),saturate(.5+.5*n.y));
    float3 lighting=sqrt(hemi*hemi+float3(.81,.66,.48)*saturate(dot(l,n))*shade);
    float3 rgb=base*lerp(lighting,1,_Unlit)+_Glow.rgb;
    if(_Gloss>.01) {
     float3 r=reflect(-V,n);
     float fres=pow(1-saturate(dot(n,V)),3);
     float3 env=lerp(float3(.19,.16,.17),float3(.82,.89,.97),smoothstep(-.19,.13,r.y));
     env=lerp(env,float3(.34,.6,.92),saturate(r.y*1.1));
     rgb=lerp(rgb,env,_Gloss*(.14+.52*fres));
     rgb+=_Gloss*shade*pow(saturate(dot(r,l)),85);
    }
    float fog=1-exp(-dist*dist*.00001406);
    return fixed4(lerp(rgb,float3(.765,.87,.917),fog*(1-_Far)),_Alpha);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
