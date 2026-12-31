Shader "BGC/Soft"
{
    // Soft round gradients: light pools and halos (additive) and contact shadows (blend).
    Properties { _Color ("Tint", Color) = (1,1,1,1) [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 5 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Blend [_Src] [_Dst], Zero One ZWrite Off Cull Off Offset -1, -1
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _Color;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert (A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = UnityObjectToClipPos(i.p); o.c = i.c * _Color; o.uv = i.uv * 2 - 1; return o; }
            float4 frag (V i) : SV_Target { float a = saturate(1 - length(i.uv)); return float4(i.c.rgb, i.c.a * a * a * (3 - 2 * a)); }
            ENDCG
        }
    }
}
