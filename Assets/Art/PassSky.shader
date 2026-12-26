Shader "Oka/Pass sky" {
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Pass {
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct data { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
   data vert(float4 p:POSITION) {data o;o.pos=UnityObjectToClipPos(p);o.ray=p.xyz;return o;}
   fixed4 frag(data i):SV_Target {
    float3 r=normalize(i.ray);
    float u=saturate(dot(r,normalize(float3(.25,.33,-.92))));
    float3 sky=lerp(float3(.92,.9,.72),float3(.058,.392,.77),pow(smoothstep(-.05,.64,r.y),.53));
    sky+=float3(.66,.38,.16)*pow(u,15)+float3(1,.82,.48)*pow(u,280);
    return fixed4(sqrt(sky),1);
   }
   ENDCG
  }
 }
}
