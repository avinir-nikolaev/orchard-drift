Shader "Drift/Shoal" {
SubShader { Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
struct Vertex { float4 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
float4 vert(Vertex v):SV_POSITION {
    UNITY_SETUP_INSTANCE_ID(v);
    return UnityObjectToClipPos(v.pos);
}
fixed4 frag():SV_Target { return fixed4(.38,.86,.89,1); }
ENDCG
} } }
