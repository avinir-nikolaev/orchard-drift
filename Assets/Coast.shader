Shader "Drift/Coast" {
Properties { _Color("Tint",Color)=(1,1,1,1) _Water("Water",Float)=0 }
SubShader { Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Color;
float _Water;
struct v2f {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1;};
v2f vert(appdata_base v){
 v2f o;
 o.pos=UnityObjectToClipPos(v.vertex);
 o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.normal=UnityObjectToWorldNormal(v.normal);
 return o;
}
fixed4 frag(v2f i):SV_Target {
 float3 p=i.world;
 if(_Water>.5){
  float d=length(p.xz);
  float t=_Time.y;
  float w=sin(p.x*3+p.z*5+t)+sin(p.z*12-t*1.4)+sin(p.x*2-p.z*7+t*2);
  float3 sea=lerp(float3(.13,.79,.78),float3(.027,.19,.34),smoothstep(4,14,d+.15*w));
  sea+=.33*smoothstep(2.48,2.95,w)+.22*(1-smoothstep(.02,.13,abs(d-5.65+.09*w)));
  return float4(sea,1);
 }
 float light=saturate(dot(normalize(i.normal),normalize(float3(-.45,.85,-.34))));
 float3 col=_Color.rgb*(float3(.55,.61,.76)+float3(.57,.48,.32)*light);
 return float4(col,1);
}
ENDCG
} } }
