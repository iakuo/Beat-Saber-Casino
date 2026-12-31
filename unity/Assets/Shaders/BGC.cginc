// Beat Saber renders with single pass instanced stereo, and reads bloom strength from alpha.
#include "UnityCG.cginc"
#define BGC_LIGHTS 16
float4 _BGC_LPos[BGC_LIGHTS]; // xyz, 1/range^2
float4 _BGC_LCol[BGC_LIGHTS];
float4 _BGC_Sky, _BGC_Ground;
UNITY_DECLARE_TEXCUBE(_BGC_Env);
float4 _BGC_A, _BGC_B; // the player's note colours
float4 _BGC_Party; // strength of the party lights, and their clock
float _BGC_Nice; // 0 plain, 1 with the finishing touches below
float4 _BGC_Gfx; // the graphics options: shadows, deeper lighting, light beams, mist
float4 _BGC_LHall[BGC_LIGHTS]; // the lights in casino space
float4 _BGC_Lamp[20]; float _BGC_Lamps; // hanging lamps; w is the radius of the shade
#define BGC_SPREAD 3.2
#define BGC_NEAR .3
Texture2DArray _BGC_Shadow; SamplerComparisonState sampler_BGC_Shadow; // one depth picture looking down from every light
float4 _BGC_BoxMin, _BGC_BoxMax, _BGC_BoxPos; float4x4 _BGC_W2C; // world to casino space

float3 BgcReflect(float3 wp, float3 r, float gloss)
{
    float3 p = mul(_BGC_W2C, float4(wp, 1)).xyz, d = mul((float3x3)_BGC_W2C, r);
    float3 a = (_BGC_BoxMax.xyz - p) / d, b = (_BGC_BoxMin.xyz - p) / d, m = max(a, b);
    if (p.y > -14) d = p + d * min(min(m.x, m.y), m.z) - _BGC_BoxPos.xyz; // the forest is nowhere near the box, so there only the direction counts
    return UNITY_SAMPLE_TEXCUBE_LOD(_BGC_Env, d, (1 - gloss) * 6).rgb;
}
float BgcHash(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float BgcNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(BgcHash(i), BgcHash(i + float2(1, 0)), f.x), lerp(BgcHash(i + float2(0, 1)), BgcHash(i + 1), f.x), f.y); }
// Draws wood, padded velvet or marble. Fades out with distance, where the pattern would only shimmer.
void BgcPattern(float kind, float3 wp, inout float3 n, inout float3 alb, inout float gloss)
{
    float3 p = mul(_BGC_W2C, float4(wp, 1)).xyz, cn = mul((float3x3)_BGC_W2C, n), an = abs(cn); float2 q = an.y > .6 ? p.zx : an.x > an.z ? p.zy : p.xy; float near = saturate(1.25 - distance(_WorldSpaceCameraPos, wp) / 11); if (near <= 0) return;
    if (kind < 1.5) { float bend = BgcNoise(q * float2(5, .9)) * 5, ring = .5 + .5 * sin(q.x * 46 + bend * 2.2), fine = BgcNoise(q * float2(210, 7)); alb *= lerp(1, .55 + .5 * ring + .35 * fine, near); gloss *= lerp(1, .82 + .22 * fine, near); }
    else if (kind < 2.5)
    {
        { float top = max(an.x, max(an.y, an.z)), low = min(an.x, min(an.y, an.z)); near *= smoothstep(.12, .5, top - (an.x + an.y + an.z - top - low)); if (near <= 0) return; } // a rolled edge is plain, or the stitching would jump where the surface turns away
        // Diamond tufting: every cell is a cushion that swells between its seams, with a round brass button where four seams meet.
        float3 u = an.y > .6 ? float3(0, 0, 1) : an.x > an.z ? float3(0, 0, 1) : float3(1, 0, 0), w = an.y > .6 ? float3(1, 0, 0) : float3(0, 1, 0), eye = _WorldSpaceCameraPos - wp; float px = length(eye) * .0042 / max(.2, abs(dot(normalize(eye), n))); // how much of a cell one pixel covers
        float2 d = frac(float2(q.x + q.y, q.x - q.y) * 2.1) - .5, a = abs(d) * 2, a2 = a * a; float2 tilt = d * 2 * a2 * (1 - .75 * a2.yx * a2.yx) * .85; tilt *= smoothstep(0, max(px, .03), 1 - a); float2 t = float2(tilt.x + tilt.y, tilt.x - tilt.y);
        float2 c = (.5 - abs(d)) * sign(d) / 2.1 * .5; float2 r = -float2(c.x + c.y, c.x - c.y); float rad = length(r), R = .017, m = px * .12, stud = 1 - smoothstep(R - m, R + m, rad), dip = 1 - smoothstep(R, R * 4.5, rad), seam = smoothstep(1 - .05 - px, 1, max(a.x, a.y));
        t = lerp(t * (1 + dip), r / R * .95, stud); cn = normalize(cn + (u * t.x + w * t.y) * near); n = normalize(mul(cn, (float3x3)_BGC_W2C)); alb *= lerp(1, (1.12 - .5 * seam) * (1 - .42 * dip), near); alb = lerp(alb, float3(.75, .45, .12), stud * near); gloss = lerp(gloss, .8, stud * near); if (stud > .5) return;
        float e = 1 - saturate(dot(n, normalize(_WorldSpaceCameraPos - wp))); alb *= 1 + 1.4 * e * e; // velvet lights up at a slant
    }
    else if (kind > 3.5) { float2 g = abs(frac(q / .2) - .5) * .2; float px = distance(_WorldSpaceCameraPos, wp) * .0016, line_ = 1 - smoothstep(.0965 - px, .0985, max(g.x, g.y)); alb *= lerp(1, lerp(.42, .93 + .14 * BgcHash(floor(q / .2) + 3), line_), near); gloss *= lerp(1, line_, near); }
    else { float2 m = q * 1.7 + BgcNoise(q * 2.3) * 1.6; float v = abs(BgcNoise(m + BgcNoise(m * 3) * .5) - .5) * 2, f = abs(BgcNoise(m * 2.7 + 9) - .5) * 2; float vein = pow(1 - v, 14) * .85 + pow(1 - f, 22) * .4, dark = step(alb.r, .3); alb = lerp(alb, lerp(alb * .45, float3(.62, .5, .36), dark), saturate(vein) * near); }
}
// How much of light i reaches a point, 0 to 1. p and n are in casino space.
float BgcShadow(int i, float3 p, float3 n)
{
    float3 d = p + n * .03 - _BGC_LHall[i].xyz; float w = -d.y; if (w < BGC_NEAR + .1) return 1; float2 c = d.xz / (w * BGC_SPREAD); float edge = smoothstep(1, .86, max(abs(c.x), abs(c.y))); if (edge <= 0) return 1;
    float3 uv = float3(c.x * .5 + .5, .5 - c.y * .5, i); float z = BGC_NEAR / (w - .02), r = .0016 + .0012 * w / 3, s = 0;
    s += _BGC_Shadow.SampleCmpLevelZero(sampler_BGC_Shadow, uv, z) * 2; s += _BGC_Shadow.SampleCmpLevelZero(sampler_BGC_Shadow, uv + float3(r, r * .4, 0), z); s += _BGC_Shadow.SampleCmpLevelZero(sampler_BGC_Shadow, uv + float3(-r * .4, r, 0), z); s += _BGC_Shadow.SampleCmpLevelZero(sampler_BGC_Shadow, uv + float3(-r, -r * .4, 0), z); s += _BGC_Shadow.SampleCmpLevelZero(sampler_BGC_Shadow, uv + float3(r * .4, -r, 0), z);
    return lerp(1, s / 6, edge);
}
#define BGC_MIRROR 20.05
bool BgcRestLight(float3 l) { return l.x > 14.43 || l.y < -14 && l.y > -100; }
bool BgcRestroom(float3 p) { return p.x > 14.43 || p.y < -3; } // the restroom lies behind the right hand wall and has its own light, and so does the room below
float3 BgcLight(float3 alb, float3 wp, float3 n, float gloss, float metal)
{
    gloss *= lerp(.58, .74, metal); // satin rather than polished
    float3 v = normalize(_WorldSpaceCameraPos - wp); float3 mp = mul(_BGC_W2C, float4(wp, 1)).xyz; float behind = mp.x - BGC_MIRROR; if (behind > .02 && mp.y > -3) { float3 ax = normalize(_BGC_W2C[0].xyz); wp -= ax * (2 * behind); n -= ax * (2 * dot(n, ax)); v -= ax * (2 * dot(v, ax)); } // the room in the restroom mirror is lit like the real one
    float3 dif = lerp(_BGC_Ground.rgb, _BGC_Sky.rgb, n.y * .5 + .5), spec = 0;
    float sp = exp2(gloss * 9 + 1), sk = (sp + 8) * .004;
    float3 hp = mul(_BGC_W2C, float4(wp, 1)).xyz, hn = mul((float3x3)_BGC_W2C, n); bool rest = BgcRestroom(hp - hn * .02); if (_BGC_Gfx.y > 0) dif *= rest ? .8 : .62;
    float lit = .02, seen = .02; // how much of the lamp light arriving here is blocked, so that the glow of the room darkens with it
    UNITY_LOOP for (int i = 0; i < BGC_LIGHTS; i++)
    {
        if (rest != BgcRestLight(_BGC_LHall[i].xyz)) continue; float3 l = _BGC_LPos[i].xyz - wp; float d2 = dot(l, l), at = saturate(1 - d2 * _BGC_LPos[i].w); at *= at; l *= rsqrt(d2 + 1e-4);
        float3 c = _BGC_LCol[i].rgb * at; float nl = saturate(dot(n, l)); if (_BGC_Gfx.y > 0) c *= 1.38; if (_BGC_Gfx.x > 0 && nl * at > .004) { float s = BgcShadow(i, hp, hn), q = dot(c, 1) * nl; lit += q; seen += q * s; c *= lerp(1, s * 1.18, _BGC_Gfx.x); }
        dif += c * nl; spec += c * (nl * pow(saturate(dot(n, normalize(l + v))), sp) * sk);
    }
    float3 f0 = lerp(.04, alb, metal), fr = f0 + (max(gloss, f0) - f0) * pow(1 - saturate(dot(n, v)), 5);
    float3 rim = 0, shine = 0, warm = 1;
    if (_BGC_Nice > 0 && !rest)
    {
        float3 p = hp, cn = hn; float e = 1 - saturate(dot(n, v));
        float low = saturate(1 - p.y / .7); dif *= 1 - .4 * (1 - saturate(abs(cn.y))) * low * low; // things darken softly where they meet the floor
        float wave = .5 + .5 * sin(p.z * .55 - _Time.y * .55); wave *= wave * wave; // slow bands of light drifting down the hall
        float3 side = _BGC_A.rgb * exp((-14.4 - p.x) * .17) + _BGC_B.rgb * exp((p.x - 14.4) * .17);
        bool floor_ = cn.y > .5 && p.y < .06;
        if (floor_) dif += side * (1.5 + 1.3 * wave) + (_BGC_A.rgb + _BGC_B.rgb) * float3(.13, .07, .15) + float3(1, .56, .2) * (.46 * exp(-p.x * p.x * .016)); // left hand colour from the left, right hand colour from the right, gold down the middle
        else { side *= side * 1.6 / (dot(side, 1) + .05); dif = dif * float3(1.12, 1, .84) + side * (.45 + .5 * wave) + float3(.4, .25, .115) * (1 + .5 * saturate(p.y / 4)) * lerp(.55, 1, exp(-p.x * p.x * .012));
            if (p.y > 4.9 && cn.y < -.5) dif += float3(.85, .52, .22) * (.12 + .95 * exp(-abs(abs(p.x) - 8.8) * .5) + .5 * exp(-p.x * p.x * .12)); } // the hidden lamps wash the amber ceiling // everything else stands in warm lamp light, so white stays white and brass stays brass, with the note colours close to the walls
        rim = lerp(_BGC_A.rgb, _BGC_B.rgb, smoothstep(-.7, .7, cn.x)) * (e * e * e * .28); // two-tone neon edge
        if (floor_) { float hard = smoothstep(.3, .6, gloss); if (hard > 0) shine = BgcReflect(wp, reflect(-v, n), .6) * (side * 1.2 + .1) * (.06 + .22 * e * e * e) * hard; rim = 0; } // only the walkways mirror the neon, carpet does not
    }
    if (_BGC_Gfx.x > 0) dif *= lerp(1, .3 + .7 * seen / lit, _BGC_Gfx.x);
    if (_BGC_Gfx.y > 0)
    {   // light creeps out of the corners, and the neon lines in the floor colour whatever stands next to them
        float low = saturate(1 - (hp.y < -14 ? hp.y + 60 : hp.y) / .35); /* the forest floor lies 60 m down */ dif *= 1 - .38 * (1 - saturate(abs(hn.y))) * low * low;
        if (hp.y < -14) dif *= 1; else if (rest) dif *= .72 + .28 * smoothstep(0, .5, min(min(hp.z - 23.05, 30.05 - hp.z), 20.05 - hp.x)); else { dif *= .7 + .3 * smoothstep(0, .7, 14.4 - abs(hp.x)); float line_ = min(abs(abs(hp.x) - 6.43), abs(abs(hp.x) - 7.97)); dif += (hp.x < 0 ? _BGC_A.rgb : _BGC_B.rgb) * (1.5 * exp(-line_ * 4.5 - hp.y * 2.6) * step(3.8, hp.z) * step(hp.z, 23.4)); }
    }
    float3 env = BgcReflect(wp, reflect(-v, n), gloss) * (rest ? .55 : 1);
    return alb * dif * (1 - metal * .85) + spec * lerp(1, alb, metal) * gloss + env * fr * (.1 + gloss) + (rim * (.3 + alb) + shine) * _BGC_Nice;
}
// Coloured haze with distance, then richer colour and contrast.
float3 BgcFinish(float3 c, float3 wp, float glow)
{
    if (_BGC_Nice <= 0) return c;
    float3 p = mul(_BGC_W2C, float4(wp, 1)).xyz; if (BgcRestroom(p)) return c; float far = 1 - exp(-max(0, distance(_WorldSpaceCameraPos, wp) - 3) * .05);
    float3 haze = lerp(_BGC_A.rgb, _BGC_B.rgb, smoothstep(-9, 9, p.x)) * (p.y < .06 ? .13 : .06) + lerp(float3(.03, .012, .04), float3(.2, .105, .04), exp(-p.x * p.x * .02)); haze *= lerp(1.3, .55, saturate(p.y / 5));
    float3 r = lerp(c, haze, far * .42 * (1 - glow * .9)); float l = dot(r, float3(.2126, .7152, .0722)); r = max(0, lerp(l.xxx, r, p.y < .06 ? 1.28 : 1.14)); r *= lerp(.9, 1.12, saturate(l * 5));
    return lerp(c, r, _BGC_Nice);
}

// Light in the air between the eye and a surface, worked out exactly instead of in steps: beams under the lamps, and a drifting mist on the floor.
float3 BgcAir(float3 c, float3 wp)
{
    if (_BGC_Gfx.z + _BGC_Gfx.w <= 0) return c;
    float3 o = mul(_BGC_W2C, float4(_WorldSpaceCameraPos, 1)).xyz, e = mul(_BGC_W2C, float4(wp, 1)).xyz, d = e - o; float L = length(d); d /= max(L, 1e-4); bool rest = BgcRestroom(e);
    if (_BGC_Gfx.w > 0)
    {
        const float K = 2.4; float oy = o.y < -14 ? o.y + 60 : o.y, slope = d.y * K, run = abs(slope) < 1e-3 ? L : (1 - exp(-slope * L)) / slope, far = max(0, L - 2.5); float2 m = lerp(o.xz, e.xz, .8); float drift = BgcNoise(m * .55 + float2(_Time.y * .06, -_Time.y * .045)) * .65 + BgcNoise(m * 1.5 - float2(_Time.y * .09, _Time.y * .05)) * .35;
        float mist = 1 - exp(-exp(-oy * K) * run * (.12 + 1.1 * drift * drift) * (rest ? .3 : .8)), haze = 1 - exp(-far * .032); float3 tone = lerp(_BGC_A.rgb, _BGC_B.rgb, smoothstep(-7, 7, e.x)), warm = float3(.34, .2, .12);
        c = lerp(c, tone * .17 + warm * .2, saturate(mist) * .7); if (!rest) c = lerp(c, tone * .1 + warm * .3, haze * .42);
    }
    if (_BGC_Gfx.z > 0)
    {
        float3 sum = 0;
        UNITY_LOOP for (int i = 0; i < BGC_LIGHTS; i++)
        {
            float3 l = _BGC_LHall[i].xyz; if (rest != BgcRestLight(l)) continue; float3 r = o - l; float b = -dot(r, d), h = sqrt(max(dot(r, r) - b * b, .03)); float glow = (atan((L - b) / h) + atan(b / h)) / h; sum += _BGC_LCol[i].rgb * glow * .0075;
        }
        if (!rest) UNITY_LOOP for (int j = 0; j < (int)_BGC_Lamps; j++)
        {
            float3 l = _BGC_Lamp[j].xyz; const float k = .5, kk = k * k; float lip = _BGC_Lamp[j].w / k; float3 r = o - l; r.y -= lip; // the beam is a cone that just fits through the lamp shade
            float A = d.x * d.x + d.z * d.z - kk * d.y * d.y, B = r.x * d.x + r.z * d.z - kk * r.y * d.y, C = r.x * r.x + r.z * r.z - kk * r.y * r.y, D = B * B - A * C; if (D <= 0) continue;
            D = sqrt(D); A = abs(A) < 1e-4 ? 1e-4 : A; float t0 = (-B - D) / A, t1 = (-B + D) / A; if (A < 0) { float lo = min(t0, t1), hi = max(t0, t1); if (d.y < 0) { t0 = hi; t1 = 1e3; } else { t0 = -1e3; t1 = lo; } }
            float cutoff = (-lip - r.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y); if (d.y < 0) t0 = max(t0, cutoff); else if (d.y > 0) t1 = min(t1, cutoff); t0 = max(t0, 0); t1 = min(t1, L); if (t1 <= t0) continue;
            float3 m = r + d * ((t0 + t1) * .5); float down = -m.y; if (down <= .05) continue; float core = saturate(1 - dot(m.xz, m.xz) / (kk * down * down)), dust = .65 + .7 * BgcNoise((m.xz + l.xz) * 1.7 + float2(_Time.y * .1, down * 1.4 - _Time.y * .07)); sum += float3(1, .74, .42) * (min(t1 - t0, 2.2) * core * exp(-(down - lip) * .7) * dust * .15);
        }
        c += sum * (1 - .5 * saturate(c));
    }
    return c;
}

// Party lights: rainbow neon and coloured spots gliding over the floor. Everything moves smoothly, nothing flashes.
float3 BgcHue(float h) { return saturate(abs(frac(h + float3(0, 2 / 3., 1 / 3.)) * 6 - 3) - 1); }
float3 BgcPartyNeon(float3 wp) { float3 p = mul(_BGC_W2C, float4(wp, 1)).xyz; return BgcHue(p.z * .06 + p.x * .035 + p.y * .08 - _BGC_Party.y * .22) * 1.25 + .06; }
float3 BgcPartySpots(float3 wp, float3 n)
{
    float3 p = mul(_BGC_W2C, float4(wp, 1)).xyz; float up = saturate(mul((float3x3)_BGC_W2C, n).y * 2 - .6) * saturate(2.2 - p.y); if (up <= 0) return 0; float3 c = 0; float t = _BGC_Party.y;
    UNITY_LOOP for (int i = 0; i < 7; i++) { float2 at = float2(9.5 * sin(t * .62 + i * 1.9), 14 + 11.5 * sin(t * .47 + i * 2.6)); c += BgcHue(i / 7. + t * .07) * smoothstep(1.9, 1.15, distance(p.xz, at)); }
    return c * up;
}
