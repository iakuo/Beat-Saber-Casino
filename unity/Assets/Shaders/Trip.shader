// The restroom party items: bends the finished picture. Sits on a sphere round the head and reads what is already on screen.
Shader "BGC/Trip"
{
    SubShader
    {
        Tags { "Queue"="Overlay+10" "RenderType"="Transparent" }
        GrabPass { "_BGC_Grab" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            UNITY_DECLARE_SCREENSPACE_TEXTURE(_BGC_Grab);
            float4 _BGC_Trip; // strength of: rainbow, wobble, double vision, kaleidoscope
            float _BGC_TripT;
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 g : TEXCOORD0; float3 d : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert (A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = UnityObjectToClipPos(i.p); o.g = ComputeGrabScreenPos(o.p); o.d = i.p.xyz; return o; }
            float4 Get(float2 uv) { return UNITY_SAMPLE_SCREENSPACE_TEXTURE(_BGC_Grab, clamp(uv, .002, .998)); }
            float3 Turn(float3 c, float a) { const float3 k = .57735; return c * cos(a) + cross(k, c) * sin(a) + k * dot(k, c) * (1 - cos(a)); }
            float4 frag (V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 uv = i.g.xy / i.g.w; float3 d = normalize(i.d); float t = _BGC_TripT; float2 a = d.xy / max(.35, d.z); // the same direction for both eyes, so the picture still fuses in a headset
                float2 off = _BGC_Trip.y * .011 * float2(sin(a.y * 7 + t * 1.7) + .5 * sin(a.y * 13 - t * 1.1), sin(a.x * 6 - t * 1.4) + .5 * sin(a.x * 11 + t * .9));
                if (_BGC_Trip.w > 0) { float r = length(a), k = .7854, n = floor((atan2(a.y, a.x) + t * .12) / k); float edge = smoothstep(.28, .75, r); off += _BGC_Trip.w * edge * .05 * float2(cos(n * k * 3 + t * .5), sin(n * k * 3 + t * .5)); }
                float4 c = Get(uv + off);
                if (_BGC_Trip.z > 0) { float s = _BGC_Trip.z * (.016 + .006 * sin(t * 1.3)); float4 e = Get(uv + off + float2(s, s * .35)); c = lerp(c, e, .5 * saturate(_BGC_Trip.z * 2)); }
                if (_BGC_Trip.x > 0) { float3 q = max(0, Turn(c.rgb, t * .55 + a.x * 1.1 + a.y * .7)); c.rgb = lerp(c.rgb, q * 1.05, _BGC_Trip.x); }
                return c;
            }
            ENDCG
        }
    }
}
