Shader "BGC/Lit"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} [Normal] _Bump ("Carpet normal map", 2D) = "bump" {} _Color ("Tint", Color) = (1,1,1,1) _Glow ("Extra glow", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull [_Cull]
            CGPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local_fragment _ BGC_CARPET
            #include "BGC.cginc"
            sampler2D _MainTex, _Bump; float4 _MainTex_ST;
            UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4, _Color) UNITY_DEFINE_INSTANCED_PROP(float, _Glow) UNITY_INSTANCING_BUFFER_END(P)
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; float2 gm : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 n : NORMAL; float4 c : COLOR; float4 uv : TEXCOORD0; float3 w : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert (A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = UnityObjectToClipPos(i.p); o.w = mul(unity_ObjectToWorld, i.p).xyz; o.n = UnityObjectToWorldNormal(i.n); o.c = i.c; o.uv = float4(TRANSFORM_TEX(i.uv, _MainTex), i.gm); return o;
            }
            float4 frag (V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(P, _Color); float glow = saturate(i.c.a + UNITY_ACCESS_INSTANCED_PROP(P, _Glow));
                float3 alb = tex2D(_MainTex, i.uv.xy).rgb * i.c.rgb * tint.rgb;
                float3 n = normalize(i.n); if (i.uv.x > 16.5 && i.uv.y < .01) BgcPattern(i.uv.x - 16, i.w, n, alb, i.uv.z);
                #ifdef BGC_CARPET // lies flat, so the texture's axes are the hall's x and z
                float3 t = UnpackNormal(tex2D(_Bump, i.uv.xy)); n = normalize(mul(normalize(float3(t.x, t.z, t.y)), (float3x3)_BGC_W2C)); float3 eye = normalize(_WorldSpaceCameraPos - i.w); alb *= .62 + .8 * saturate(t.z * t.z) + .4 * pow(1 - saturate(dot(n, eye)), 3); // yarn is darker between the tufts and catches light at a slant
                #endif
                float3 lit = BgcLight(alb, i.w, n, i.uv.z, i.uv.w);
                float3 v = normalize(_WorldSpaceCameraPos - i.w); float core = saturate(dot(normalize(i.n), v)); core = core * core * glow * glow * _BGC_Nice; // neon runs hotter towards the middle
                float3 neon = alb * (1.25 + .45 * core) + glow * .12 + core * .16;
                if (_BGC_Party.x > 0) { neon = lerp(neon, BgcPartyNeon(i.w), _BGC_Party.x * .9 * smoothstep(.6, .9, glow)); lit += BgcPartySpots(i.w, normalize(i.n)) * (alb * 2.2 + .1) * _BGC_Party.x; }
                return float4(BgcAir(BgcFinish(lerp(lit, neon, glow), i.w, glow), i.w), glow * (.55 + .25 * _BGC_Nice));
            }
            ENDCG
        }
    }
}
