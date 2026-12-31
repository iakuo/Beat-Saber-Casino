Shader "BGC/Fade"
{
    // Drawn on a small sphere around the head: full fade plus a comfort vignette while moving.
    Properties { _Fade ("Fade", Range(0,1)) = 0 _Vig ("Vignette", Range(0,1)) = 0 _Color ("Colour", Color) = (0,0,0,1) }
    SubShader
    {
        Tags { "Queue"="Overlay+100" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float _Fade, _Vig; float4 _Color;
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert (A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = UnityObjectToClipPos(i.p); o.d = i.p.xyz; return o; }
            float4 frag (V i) : SV_Target { float ang = acos(saturate(normalize(i.d).z)); return float4(_Color.rgb, max(_Fade, _Vig * smoothstep(.45, .85, ang))); }
            ENDCG
        }
    }
}
