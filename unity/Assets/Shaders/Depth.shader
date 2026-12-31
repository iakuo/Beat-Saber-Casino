// Draws the casino as one of its lights sees it, looking straight down. Used for shadows.
Shader "BGC/Depth"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual ColorMask 0
            CGPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11
            #pragma vertex vert
            #pragma fragment frag
            #include "BGC.cginc"
            float4 _BGC_From;
            float4 vert (float4 p : POSITION) : SV_POSITION { float3 d = mul(_BGC_W2C, float4(mul(unity_ObjectToWorld, float4(p.xyz, 1)).xyz, 1)).xyz - _BGC_From.xyz; return float4(d.x / BGC_SPREAD, d.z / BGC_SPREAD, BGC_NEAR, -d.y); }
            float4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
