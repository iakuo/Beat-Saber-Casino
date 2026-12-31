// Test only: shows which object's inside is visible anywhere, by painting back faces in that object's number.
Shader "Hidden/BGC Holes"
{
    CGINCLUDE
        #pragma target 3.5
        #include "UnityCG.cginc"
        float4 _HoleId; float4 vert (float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p); }
        float4 front () : SV_Target { return 0; } float4 back () : SV_Target { return float4(_HoleId.rgb, 1); }
    ENDCG
    SubShader { Tags { "RenderType"="Opaque" }
        Pass { Cull Back Offset -1, -2 CGPROGRAM
        #pragma vertex vert
        #pragma fragment front
        ENDCG }
        Pass { Cull Front CGPROGRAM
        #pragma vertex vert
        #pragma fragment back
        ENDCG } }
}
