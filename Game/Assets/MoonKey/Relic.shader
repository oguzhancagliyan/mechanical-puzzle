Shader "Gecme/MoonRelic"
{
    Properties {
        _Color ("Enamel", Color) = (1,1,1,1)
        _Lock ("Lock", Float) = 3
        _Kind ("Piece", Float) = 0
        _Mat ("Material Class", Float) = 1
        _Light ("Selection", Float) = 0
        _Flash ("Contact", Float) = 0
        _UnlockGlow ("Unlock Glow", Float) = 0
        _BoxCenter ("Box Center", Vector) = (0,0,0,0)
        _BoxHalf ("Box Half", Vector) = (1,1,1,0)
        _MoveAxis ("Move Axis", Vector) = (1,0,0,0)
        _TintKey ("Key Light Tint", Color) = (1.22,0.98,0.75,1)
        _TintRim ("Rim Light Tint", Color) = (0.14,0.34,0.68,1)
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _Color, _TintKey, _TintRim;
            float _Lock, _Kind, _Mat, _Light, _Flash, _UnlockGlow;
            float4 _BoxCenter, _BoxHalf, _MoveAxis;
            float4 _LockVolumes[32], _LockExtents[32];
            int _LockCount;

            struct V {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 p : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            V vert(appdata_base v) {
                V o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.vertex.xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float frame(float2 p, float2 size, float radius) {
                float2 d = abs(p) - size + radius;
                return length(max(d, 0)) + min(max(d.x, d.y), 0) - radius;
            }
            float fill(float d) {
                float width = max(.004, .55 * fwidth(d));
                return 1 - smoothstep(-width, width, d);
            }
            float engrave(float d, float r) { return fill(abs(d) - r); }
            float star(float2 p, float size) {
                float2 q = sqrt(abs(p));
                return fill((q.x + q.y) * (q.x + q.y) - size);
            }
            float grainHash(float2 p) {
                float3 a = frac(float3(p.xyx) * float3(.1031, .103, .0973));
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }

            // Smooth value noise for organic hammered metal / brushed grain / micro-roughness (game-studio 3D Craft Palette).
            float valueNoise(float2 p) {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = grainHash(i);
                float b = grainHash(i + float2(1, 0));
                float c = grainHash(i + float2(0, 1));
                float d = grainHash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Calibrated ACES Filmic Tone Mapping (prevents clipped brass/jewel highlights).
            float3 acesFilmic(float3 x) {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            // Dual-horizon studio observatory IBL reflection environment (zenith + warm lantern horizon + softbox card).
            float3 studioIbl(float3 r, float rough) {
                float3 zenith = float3(.08, .14, .34);
                float3 horizon = float3(.68, .50, .30);
                float3 nadir = float3(.05, .04, .12);
                float hBand = exp2(-14.0 * r.y * r.y);
                float3 env = lerp(nadir, zenith, saturate(r.y * .5 + .5)) + horizon * hBand * .62;
                // Overhead softbox key card & cool moonlit rim card
                float3 cardDir = normalize(float3(-.36, .82, -.45));
                float3 rimDir = normalize(float3(.78, .44, .36));
                float tight = lerp(64.0, 6.0, rough);
                env += float3(1.55, 1.32, .96) * pow(saturate(dot(r, cardDir)), tight);
                env += float3(.45, .82, 1.25) * pow(saturate(dot(r, rimDir)), max(5.0, tight * .45)) * .65;
                return env;
            }

            // Real-time soft-penumbra shadows and contact AO across up to 32 auto-merged sub-volumes.
            float2 shadows(float3 pos, float3 n, float3 sun) {
                float ambient = 0, shade = 0;
                float3 origin = pos + .045 * n;
                for (int j = 0; j < 32; j++) {
                    if (j >= _LockCount) break;
                    float3 v = _LockVolumes[j].xyz - origin;
                    float3 b = _LockExtents[j].xyz - .024;
                    float3 contact = v - clamp(v, -b, b);
                    float front = saturate((dot(v, n) + dot(b, abs(n))) * 5);
                    front *= smoothstep(-.045, .01, dot(contact, n));
                    ambient += front * exp2(-4.4 * length(contact));
                    float3 t = v / sun, dt = b / abs(sun);
                    float3 lo = t - dt, hi = t + dt;
                    float nearT = max(0, max(lo.x, max(lo.y, lo.z)));
                    float farT = min(hi.x, min(hi.y, hi.z));
                    float blur = .09 + .26 * nearT;
                    shade = max(shade, front * smoothstep(-blur, blur, farT - nearT));
                }
                return float2(exp2(-1.18 * ambient), 1 - shade * .82);
            }

            float3 setting(float3 col, float2 q, float3 metal, float warm) {
                float r = length(q);
                float3 seat = metal * (.64 + .38 * sin(28 * r) + q.y);
                seat = lerp(seat, float3(.01, .006, .014), fill(r - .118));
                float3 coolGem = float3(.006, .062, .18) + float3(.05, .64, 1.25) * saturate(.52 - 5 * q.y);
                float3 warmGem = float3(.28, .04, .015) + float3(1.25, .42, .18) * saturate(.54 - 5 * q.y);
                float3 gem = lerp(coolGem, warmGem, warm);
                gem += float3(1, .99, .95) * fill(length(q - float2(-.035, .04)) - .025);
                seat = lerp(seat, gem, fill(r - .092));
                return lerp(col, seat, fill(r - .178));
            }

            // Engraved brass/silver grip bars aligned perpendicular to movement axis.
            float3 applyGrip(float3 col, float3 metal, float2 q, float2 halfSz, float horizontalSlide) {
                float2 g = horizontalSlide > .5 ? q.yx : q;
                float spanX = min(.22, (horizontalSlide > .5 ? halfSz.y : halfSz.x) - .24);
                if (spanX < .08) return col;
                float2 bar = g;
                bar.y -= clamp(round(bar.y / .168), -1, 1) * .168;
                float d = frame(bar, float2(spanX, .056), .044);
                float inside = step(abs(g.y), .29);
                col *= 1 - .82 * fill(d - .016) * inside;
                col = lerp(col, metal * (.84 + bar.y * 9), fill(d + .009) * inside);
                return col;
            }

            // Key bow + shaft + celestial star pin engraving for Piece 0 across L03-L15.
            float3 keyFace(float3 col, float3 gold, float2 p, float z) {
                float bowX = abs(_Lock - 10) < .5 ? -5.0 : -3.0;
                float2 q = p - float2(bowX, 0);
                // Bow double groove & recessed star crests
                if (p.x < bowX + 1.55) {
                    float outer = frame(q, float2(1.31, 1.31), .17);
                    float inner = frame(q, float2(.67, .67), .15);
                    float groove = min(abs(outer), abs(inner));
                    col *= 1 - .74 * engrave(groove, .024);
                    col += gold * .50 * engrave(groove - .042, .013);
                    float2 a = float2(q.x, abs(q.y) - 1.0);
                    float cut = abs(a.x) + abs(a.y);
                    col = lerp(col, float3(.006, .016, .058), fill(cut - .25));
                    col = lerp(col, gold * 1.65, max(star(a, .225), engrave(length(a) - .145, .014)));
                    float2 jewel = q + float2(1.0, 0);
                    col = lerp(col, gold * 1.60, engrave(length(jewel) - .292, .019));
                    col *= 1 - .67 * engrave(length(jewel) - .252, .018);
                    col = setting(col, jewel, gold, 0.0);
                } else {
                    // Machined shaft groove
                    float shaftLen = max(.6, _BoxHalf.x - 1.75);
                    float shaftMid = _BoxCenter.x + 1.35;
                    float s = frame(p - float2(shaftMid, 0), float2(shaftLen, .25), .11);
                    col *= 1 - .66 * engrave(s, .022);
                    col += gold * .38 * engrave(s - .04, .011);
                }
                // Front-facing exposed star pins (L04-L15 & L19, L23, L25, L28, L29, L30)
                if (z < -1.35) {
                    float starX = abs(_Lock - 10) < .5 ? 1.0 :
                        abs(_Lock - 11) < .5 ? 5.0 :
                        (abs(_Lock - 9) < .5 || abs(_Lock - 23) < .5) ? 3.0 :
                        (abs(_Lock - 7) < .5 || abs(_Lock - 8) < .5 || abs(_Lock - 13) < .5 || abs(_Lock - 28) < .5) ? 2.0 : 4.0;
                    float starY = abs(_Lock - 15) < .5 ? sign(p.y) * 3.0 :
                        abs(_Lock - 29) < .5 ? sign(p.y) * 2.0 : 0.0;
                    float2 sp = p - float2(starX, starY);
                    float sr = length(sp);
                    col = lerp(col, float3(.008, .018, .062), fill(sr - .36));
                    col = lerp(col, gold * 1.75, max(engrave(sr - .36, .024), star(sp, .34)));
                }
                return col;
            }

            // L03 Shadow (Ayın Arka Yüzü) full front lunar crest medallion.
            float3 shadowCrest(float3 col, float3 gold, float2 p) {
                float2 q = p + float2(0, .5);
                float r = length(q);
                float a = atan2(q.y, q.x);
                float outer = frame(q, float2(2.30, 2.80), .18);
                float trim = engrave(outer, .028) + .45 * engrave(outer - .08, .012);
                trim += engrave(r - 1.96, .036) + engrave(r - 1.78, .016) + engrave(r - 1.48, .018);
                trim += engrave(sin(a * 24), .14) * fill(abs(r - 1.63) - .072);
                col = lerp(col, float3(.005, .008, .036), fill(r - 1.88));
                float moon = fill(length(q + float2(.18, 0)) - 1.06) *
                    (1 - fill(length(q - float2(.24, .34)) - .96));
                float glint = star(q - float2(.56, .34), .42);
                trim += moon + glint;
                col = lerp(col, gold * 1.42, saturate(trim));
                col = setting(col, abs(q) - float2(1.94, 2.42), gold, 0.0);
                return col;
            }

            // Generic ornate back-face celestial observatory dial for closed housing backs.
            float3 housingBackSeal(float3 col, float3 gold, float2 p, float2 c, float2 h) {
                float2 q = p - c;
                float2 inner = max(float2(.35, .35), h - float2(.20, .20));
                float outer = frame(q, inner, .15);
                float trim = engrave(outer, .026) + .42 * engrave(outer - .072, .012);
                float minH = min(inner.x, inner.y);
                if (minH > 1.05) {
                    float r = length(q);
                    float a = atan2(q.y, q.x);
                    float rOut = min(1.35, minH * .68);
                    float rIn = rOut * .72;
                    col = lerp(col, float3(.004, .009, .038), fill(r - rOut));
                    trim += engrave(r - rOut, .028) + engrave(r - rIn, .018);
                    trim += engrave(sin(a * 16), .12) * fill(abs(r - (rOut + rIn) * .5) - (rOut - rIn) * .36);
                    trim += star(q, rIn * .55);
                    if (inner.x > 1.2 && inner.y > 1.2)
                        col = setting(col, abs(q) - (inner - float2(.32, .32)), gold, 0.0);
                }
                col = lerp(col, gold * 1.38, saturate(trim));
                return col;
            }

            float4 frag(V i) : SV_Target {
                float3 p = i.p, n = normalize(i.n);
                float3 localN = normalize(mul(n, (float3x3)unity_ObjectToWorld));
                float3 eye = UNITY_MATRIX_V[2].xyz;
                float3 sun = normalize(float3(-.56, .89, -.50));
                float2 uv = abs(localN.z) > .7 ? p.xy : abs(localN.x) > .7 ? p.zy : p.xz;

                // game-studio 3D Rendering Craft Palette (L101+):
                // 1. Analytic micro-normal relief + 2. Bevel-edge roughness polishing + 3. Studio IBL + 4. Jewel SSS + 5. ACES Filmic!
                bool craftV2 = _Lock > 100.5;
                float bevelMask = saturate((1.0 - max(abs(localN.x), max(abs(localN.y), abs(localN.z)))) * 3.4);
                float microNoise = valueNoise(uv * 11.0) * .65 + valueNoise(uv * 27.0) * .35;
                if (craftV2) {
                    float hSurf = 0.0;
                    if (_Mat < .5) {
                        // Anisotropic brushed brass micro-grooves
                        hSurf = valueNoise(uv * float2(6.0, 58.0)) * .018 + valueNoise(uv * 22.0) * .008;
                    } else if (_Mat < 1.5) {
                        // Hand-hammered obsidian housing dimples
                        hSurf = (valueNoise(uv * 7.5) * .6 + valueNoise(uv * 18.0) * .4) * .036;
                    } else {
                        // Subtle polished enamel / cut crystal micro-facet variation
                        hSurf = valueNoise(uv * 14.0) * .012;
                    }
                    float3 dpdx = ddx(i.world);
                    float3 dpdy = ddy(i.world);
                    float3 bumpGrad = dpdx * ddx(hSurf) + dpdy * ddy(hSurf);
                    n = normalize(n - bumpGrad * 18.0 * (1.0 - .65 * bevelMask));
                }

                float2 shadow = shadows(i.world, n, sun);
                float3 r = reflect(-eye, n);
                float ndotv = saturate(dot(n, eye));
                float grazing = pow(1 - ndotv, 3);
                float fresnel5 = pow(1 - ndotv, 5);
                float diffuse = saturate(dot(n, sun)) * shadow.y;
                float skylight = saturate(n.y * .5 + .5);
                float edge = saturate(dot(n, normalize(float3(.86, .38, .42))));
                float bounce = saturate(-n.y * .45 + .22);
                float warmBoost = 1 + .24 * _UnlockGlow;

                float3 light = float3(.18, .21, .40)
                    + skylight * float3(.36, .42, .68)
                    + diffuse * _TintKey.rgb * warmBoost
                    + edge * _TintRim.rgb
                    + bounce * float3(.14, .11, .16);

                // Sliding softbox strips & dual specular lobes
                float sweep = .065 * sin(_Time.y * .86);
                float u = r.x + .52 * r.y + .156 * i.world.x + .112 * i.world.y + sweep;
                float strip = exp2(-52 * (u + .58) * (u + .58))
                    + .67 * exp2(-140 * (u - .24) * (u - .24))
                    + .58 * exp2(-144 * (u + 1.25) * (u + 1.25));
                float3 keyRefDir = normalize(float3(-.38, .84, -.48));
                float3 coolRefDir = normalize(float3(.82, .50, .34));
                float specWide = pow(saturate(dot(r, keyRefDir)), 14);
                float specTight = pow(saturate(dot(r, keyRefDir)), 44);
                float coolRim = pow(saturate(dot(r, coolRefDir)), 18);

                float brush = grainHash(floor(uv * float2(8, 145))) - .5;
                float grain = grainHash(floor(uv * 108)) - .5;
                float peb = grainHash(floor(uv * 64)) - .5;

                // Brushed antique brass
                float luster = .49 + .23 * n.y + .22 * diffuse + .15 * edge + .20 * sin(u * 8.3) + .068 * brush + .048 * grain;
                float3 gold = float3(1, .47, .072) * luster * warmBoost
                    + float3(1, .76, .31) * (strip * .82 + specWide * 1.28)
                    + float3(.44, .38, .26) * (coolRim + grazing);

                // Burnished Lunar Silver-Platinum (for L08 Twins silver key & silver accents)
                float3 silver = float3(.62, .72, .88) * (.56 + .22 * n.y + .22 * diffuse + .18 * edge + .18 * sin(u * 9.1) + .06 * brush)
                    + float3(.94, .98, 1.0) * (strip * .95 + specTight * 1.55)
                    + float3(.36, .66, 1.0) * (coolRim + grazing * .8);

                float3 base = _Color.rgb;
                float3 col;

                // 1. Choose distinct optical material class
                if (_Mat < .5) {
                    // Class 0: Anisotropic brushed gold key
                    col = gold;
                    if (abs(localN.z) > .965) col = keyFace(col, gold, p.xy, p.z);
                    // L14 Auger helical flutes along rotary shaft
                    if (abs(_Lock - 14) < .5 && abs(localN.z) < .5 && p.x > -1.5) {
                        float helix = engrave(sin(p.x * 3.14159 + atan2(p.y, p.z) * 2.0), .12);
                        col *= 1 - .38 * helix;
                    }
                } else if (_Mat < 1.5) {
                    // Class 1: Matte-satin hammered astronomical housing (deepened for maximum jewel contrast!)
                    float3 housingBase = base * float3(.32, .34, .46) + float3(.006, .012, .055);
                    float3 matteSpec = (specWide * .30 + strip * .026) * float3(1, .90, .74) * shadow.y
                        + (coolRim * .54 + .30 * grazing) * float3(.38, .68, 1.06);
                    col = housingBase * light * (1 + .15 * peb + .14 * sin(2.0 * p.y + 1.4 * p.x)) + matteSpec;

                    // Darken recessed star channels in Maze, Duet, Pusula, Mercan, Firtina, Saat, Safak, Mercek, Cini, Terazi, Dolunay
                    bool milledMaze = abs(_Lock - 5) < .5 || abs(_Lock - 15) < .5 || abs(_Lock - 19) < .5
                        || abs(_Lock - 23) < .5 || abs(_Lock - 25) < .5 || abs(_Lock - 29) < .5 || abs(_Lock - 30) < .5
                        || abs(_Lock - 32) < .5 || abs(_Lock - 36) < .5 || abs(_Lock - 38) < .5 || abs(_Lock - 40) < .5;
                    if (milledMaze && localN.z < -.94 && p.z > -.1) {
                        col *= .24;
                        float rail = engrave(frac(p.x + .5) - .5, .025) + engrave(frac(p.y + .5) - .5, .025);
                        col = lerp(col, gold * .55, saturate(rail) * .35);
                    }
                    // L03 Shadow, L26 Buzul & L34 Mahzen front full lunar crest
                    bool sealedFront = abs(_Lock - 3) < .5 || abs(_Lock - 26) < .5 || abs(_Lock - 34) < .5;
                    if (sealedFront && localN.z < -.94 && p.z < -1.43) {
                        float2 crestP = abs(_Lock - 26) < .5 ? (p.xy - float2(.5, .5)) : abs(_Lock - 34) < .5 ? (p.xy - float2(.5, -.5)) : p.xy;
                        col = shadowCrest(col, gold, crestP);
                    } else if (localN.z > .965 && p.z > _BoxCenter.z + _BoxHalf.z - .08 && !sealedFront) {
                        // Ornate back-face observatory dial on closed housing backs
                        col = housingBackSeal(col, gold, p.xy, _BoxCenter.xy, _BoxHalf.xy);
                    } else if (localN.z < -.965 && p.z < _BoxCenter.z - _BoxHalf.z + .08) {
                        // Front outer housing face gold border trim
                        float2 fsz = max(float2(.28, .28), _BoxHalf.xy - float2(.19, .19));
                        float f = frame(p.xy - _BoxCenter.xy, fsz, .13);
                        col = lerp(col, gold * 1.28, saturate(engrave(f, .024) + .4 * engrave(f - .068, .010)));
                    }
                    // Top & side housing face gold architectural borders
                    if (localN.y > .965 && p.y > _BoxCenter.y + _BoxHalf.y - .08) {
                        float2 tsz = max(float2(.28, .28), _BoxHalf.xz - float2(.19, .19));
                        float tf = frame(p.xz - _BoxCenter.xz, tsz, .12);
                        col = lerp(col, gold * 1.25, saturate(engrave(tf, .024) + star(p.xz - _BoxCenter.xz, .18)));
                    }
                    if (abs(localN.x) > .965 && abs(p.x - _BoxCenter.x) > _BoxHalf.x - .08) {
                        float2 ssz = max(float2(.26, .26), _BoxHalf.zy - float2(.19, .19));
                        float sf = frame(p.zy - _BoxCenter.zy, ssz, .12);
                        col = lerp(col, gold * 1.22, engrave(sf, .022));
                    }
                    // L15 Duet, L29 Saat & L38 Terazi central gold guide seam
                    if ((abs(_Lock - 15) < .5 || abs(_Lock - 29) < .5 || abs(_Lock - 38) < .5) && localN.z < -.94 && p.z < -1.43 && abs(p.y) < .45)
                        col = lerp(col, gold * 1.35, engrave(abs(p.y) - .14, .024));
                } else if (_Mat > 6.5) {
                    // Class 7: Mirror-polished Lunar Silver-Platinum (L08 Twins, L30 Safak, L37 Kama, L39 Kule, L40 Dolunay)
                    col = silver;
                    if (abs(localN.z) > .965) {
                        if (abs(_Lock - 30) < .5 || abs(_Lock - 40) < .5) {
                            float sx = abs(_Lock - 40) < .5 ? 2.0 : 0.0;
                            float2 dq = p.xy - float2(sx + .5, 3.5);
                            if (p.y > 2.45) {
                                float outer = frame(dq, float2(.82, .82), .14);
                                col *= 1 - .70 * engrave(outer, .024);
                                col = lerp(col, float3(.02, .05, .14), fill(length(dq) - .38));
                                col = lerp(col, gold * 1.65, max(engrave(length(dq) - .38, .022), star(dq, .34)));
                            } else {
                                float sg = frame(p.xy - float2(sx, 1.0), float2(.24, 1.45), .10);
                                col *= 1 - .62 * engrave(sg, .022);
                            }
                        } else if (abs(_Lock - 37) < .5 || abs(_Lock - 39) < .5) {
                            float2 wq = p.xy - float2(0.0, 3.5);
                            float sg = frame(p.xy - float2(0.0, 2.5), float2(.24, 1.75), .10);
                            col *= 1 - .62 * engrave(sg, .022);
                            col = lerp(col, gold * 1.55, star(wq, .26));
                        } else {
                            float2 bq = p.xy - float2(1.0, 4.0);
                            if (p.y > 2.45) {
                                float outer = frame(bq, float2(1.31, 1.31), .17);
                                float inner = frame(bq, float2(.67, .67), .15);
                                col *= 1 - .72 * engrave(min(abs(outer), abs(inner)), .024);
                                float2 a = float2(abs(bq.x) - 1.0, bq.y);
                                col = lerp(col, float3(.02, .05, .14), fill(abs(a.x) + abs(a.y) - .24));
                                col = lerp(col, silver * 1.45, star(a, .22));
                                col = setting(col, bq - float2(0, 1.0), gold, 1.0);
                            } else {
                                float sg = frame(p.xy - float2(1.0, .25), float2(.24, 2.10), .10);
                                col *= 1 - .62 * engrave(sg, .022);
                            }
                        }
                    }
                } else {
                    // Classes 2..6: Distinct jewel/enamel optical materials for all sliders, rings, tiles, chimes, cabins
                    float3 gemBase = base;
                    float3 gemSpec;
                    if (_Mat < 2.5) {
                        // Class 2: Glossy lacquered Ruby / Rose-Coral (tight clearcoat highlight)
                        gemBase = base * float3(.92, .45, .52) + float3(.08, 0, .01);
                        gemSpec = (specTight * 2.20 + strip * .11) * float3(1, .88, .84) * shadow.y
                            + (coolRim * 1.15 + .56 * grazing) * float3(.96, .48, .66);
                        col = gemBase * light * (1.04 + .05 * grain + .20 * cos(p.y * 2.0)) + gemSpec;
                    } else if (_Mat < 3.5) {
                        // Class 3: Lapis-Sapphire with golden pyrite flecks
                        float fleck = step(.982, grainHash(floor(uv * 54)));
                        gemBase = base * float3(.48, .72, .98);
                        gemSpec = (specTight * 2.05 + strip * .12) * float3(.86, .95, 1.0) * shadow.y
                            + (coolRim * 1.42 + .60 * grazing) * float3(.36, .82, 1.32);
                        col = gemBase * light * (1.02 + .08 * grain + .16 * sin(p.y * 2.2 + p.x * 1.4)) + gemSpec;
                        col = lerp(col, gold * 1.35, fleck * .46);
                    } else if (_Mat < 4.5) {
                        // Class 4: Veined Imperial Emerald-Jade / Peridot satin-glass
                        float vein = .5 + .5 * sin(p.x * 3.5 + sin(p.z * 2.7 + p.y * 2.2) * 1.3);
                        gemBase = lerp(base * float3(.34, .52, .46), base * float3(.62, .84, .70), vein);
                        gemSpec = (specWide * .76 + specTight * 1.02 + strip * .07) * float3(.82, 1.0, .88) * shadow.y
                            + (coolRim * 1.05 + .46 * grazing) * float3(.26, .88, .76);
                        col = gemBase * light * (1.02 + .06 * grain) + gemSpec;
                    } else if (_Mat < 5.5) {
                        // Class 5: Luminous Amethyst / Imperial Violet enamel
                        gemBase = base * float3(.68, .48, .92);
                        gemSpec = (specTight * 1.85 + strip * .10) * float3(.94, .86, 1.0) * shadow.y
                            + (coolRim * 1.32 + .55 * grazing) * float3(.72, .54, 1.25);
                        col = gemBase * light * (1.04 + .08 * peb + .18 * sin(p.y * 2.4)) + gemSpec;
                    } else {
                        // Class 6: Warm Amber-Topaz / Copper Crystal
                        gemBase = base * float3(.96, .66, .34);
                        gemSpec = (specTight * 2.10 + strip * .12) * float3(1.0, .92, .76) * shadow.y
                            + (coolRim * 1.10 + .54 * grazing) * float3(1.0, .74, .42);
                        col = gemBase * light * (1.05 + .06 * grain + .20 * cos(p.x * 2.3)) + gemSpec;
                    }

                    // Lock-specific jewel piece artistry!
                    if (abs(_Lock - 10) < .5) {
                        // L10 Orbit: 3 Concentric Gilded Astrolabe Orrery Rings!
                        float2 oq = p.xy - float2(1.0, 0.0);
                        float rad = length(oq) - _Kind;
                        float ang = atan2(oq.y, oq.x);
                        if (abs(localN.z) > .94) {
                            float ticks = engrave(sin(ang * 12), .08) * fill(abs(rad - .14) - .10);
                            float rims = engrave(rad - .30, .026) + engrave(rad + .27, .024);
                            float ptr = star(float2(rad, oq.y), .18) * step(0, oq.x);
                            col *= 1 - .38 * engrave(rad + .24, .036);
                            col = lerp(col, gold * 1.45, saturate(ticks + rims + ptr));
                        }
                    } else if (abs(_Lock - 14) < .5) {
                        // L14 Auger: Fixed Gilded Ring Gates with notched passage highlights!
                        if (abs(localN.x) > .94) {
                            float2 aq = p.zy;
                            float af = frame(aq, float2(2.30, 2.30), .20);
                            float inner = frame(aq, float2(1.66, 1.66), .16);
                            col = lerp(col, gold * 1.38, saturate(engrave(af, .028) + engrave(inner, .024)));
                            col = setting(col, abs(aq) - float2(2.0, 2.0), gold, 0.0);
                        }
                    } else {
                        // General gold-framed jewel piece + directional brass grip ribs!
                        bool backFace = abs(_Lock - 3) < .5 || abs(_Lock - 26) < .5;
                        bool activeZ = backFace ? (localN.z > .965 && p.z > _BoxCenter.z + _BoxHalf.z - .08)
                                                : (localN.z < -.965 && p.z < _BoxCenter.z - _BoxHalf.z + .08);
                        if (activeZ) {
                            float2 q = p.xy - _BoxCenter.xy;
                            float2 fsz = max(float2(.26, .26), _BoxHalf.xy - float2(.17, .17));
                            float f = frame(q, fsz, .12);
                            col *= 1 - .52 * engrave(f, .042);
                            col = lerp(col, gold * 1.35, engrave(f, .020));

                            if (abs(_Lock - 11) < .5) {
                                // L11 Echo: Engraved golden musical eighth-note chime emblems with dark recessed shadow!
                                float2 nq = p.xy - float2(_Kind - 3.0, (_Kind == 2 || _Kind == 5 || _Kind == 6) ? 2.0 : 1.0);
                                float note = fill(length(nq - float2(-.06, -.16)) - .135);
                                note = max(note, fill(max(abs(nq.x - .05) - .033, abs(nq.y - .12) - .29)));
                                note = max(note, fill(max(abs(nq.y + .46 * nq.x - .44) - .054, abs(nq.x - .15) - .14)));
                                float noteBg = fill(length(nq - float2(-.06, -.16)) - .185);
                                noteBg = max(noteBg, fill(max(abs(nq.x - .05) - .072, abs(nq.y - .12) - .33)));
                                noteBg = max(noteBg, fill(max(abs(nq.y + .46 * nq.x - .44) - .095, abs(nq.x - .15) - .18)));
                                col *= 1 - .62 * noteBg;
                                col = lerp(col, gold * 1.65, note);
                                col *= 1 - .45 * step(abs(nq.x), .25) * engrave(abs(nq.y) - 1.18, .025);
                            } else if (_MoveAxis.z > .5) {
                                // Depth-axis push button / pin (L07 Düğme, L13 Pim): concentric astrolabe push rings!
                                float r = length(q);
                                col = lerp(col, float3(.006, .016, .048), fill(r - .26));
                                col = lerp(col, gold * 1.50, saturate(engrave(r - .29, .024) + engrave(r - .16, .018) + star(q, .11)));
                            } else if ((abs(_Lock - 7) < .5 && abs(_Kind - 2) < .5) || (abs(_Lock - 13) < .5 && abs(_Kind - 5) < .5)) {
                                // L-notched latches (L07 Kanca, L13 Mandal): clean centered crest on solid vertical bar
                                float2 lq = p.xy - (abs(_Lock - 7) < .5 ? float2(1.0, .5) : float2(2.0, 1.5));
                                col = applyGrip(col, gold, lq, float2(.46, .96), 0.0);
                            } else {
                                // Directional brass grip bars (perpendicular to slide axis!)
                                col = applyGrip(col, gold, q, _BoxHalf.xy, _MoveAxis.x);
                                // Decorative stars/diamonds on tall/wide bars
                                if (_BoxHalf.y > 1.35) {
                                    float topOff = _BoxHalf.y - .68;
                                    col = lerp(col, gold * 1.48, star(q - float2(0, topOff), .21));
                                    col = lerp(col, gold * 1.32, engrave(abs(q.y + topOff) + 1.55 * abs(q.x) - .20, .030));
                                } else if (_BoxHalf.x > 1.35) {
                                    float sideOff = _BoxHalf.x - .64;
                                    col = lerp(col, gold * 1.42, star(float2(abs(q.x) - sideOff, q.y), .15));
                                }
                            }
                        }
                        // Crisp gold trim on top & side bevels of movable jewel pieces
                        if (localN.y > .965 && p.y > _BoxCenter.y + _BoxHalf.y - .08) {
                            float2 tq = p.xz - _BoxCenter.xz;
                            float2 tsz = max(float2(.24, .24), _BoxHalf.xz - float2(.17, .17));
                            col = lerp(col, gold * 1.30, engrave(frame(tq, tsz, .10), .022));
                        }
                        if (abs(localN.x) > .965 && abs(p.x - _BoxCenter.x) > _BoxHalf.x - .08) {
                            float2 sq = p.zy - _BoxCenter.zy;
                            float2 ssz = max(float2(.24, .24), _BoxHalf.zy - float2(.17, .17));
                            col = lerp(col, gold * 1.25, engrave(frame(sq, ssz, .10), .022));
                        }
                    }
                }

                // Apply dynamic soft-penumbra shadow & tight contact AO
                if (craftV2) {
                    // Spatially varying roughness (burnished bevel edges vs satin flat faces) + Studio IBL + Jewel SSS + ACES Filmic!
                    float baseRough = _Mat < .5 ? lerp(.34, .14, bevelMask)
                        : _Mat < 1.5 ? lerp(.64, .32, bevelMask)
                        : lerp(.22, .09, bevelMask);
                    float rough = saturate(baseRough + (microNoise - .5) * .16);
                    float3 envIbl = studioIbl(r, rough);

                    if (_Mat < .5) {
                        // Brushed antique gold: metallic tinted IBL + crisp burnished bevel glint
                        float3 fGold = lerp(float3(1.0, .74, .28), float3(1.0, .96, .84), fresnel5);
                        col = col * .58 + envIbl * fGold * (.68 + .32 * shadow.y) + bevelMask * float3(1.0, .88, .55) * (.22 * diffuse + .14);
                    } else if (_Mat < 1.5) {
                        // Hammered obsidian housing: deep velvet shadow + visible hammered grain + crisp chamfer rim
                        float3 fObs = lerp(float3(.05, .08, .16), float3(.40, .64, .98), fresnel5);
                        col = col * .86 + float3(.022, .034, .078) * (.55 + .45 * microNoise) + envIbl * fObs * (.58 + .42 * shadow.y) + bevelMask * float3(.56, .74, 1.0) * (.22 * skylight + .14 * diffuse);
                    } else {
                        // Cut translucent gemstones: clearcoat IBL + backlit Subsurface Scattering (SSS) + bevel sparkle!
                        float3 fGem = lerp(float3(.06, .06, .06), float3(.95, .97, 1.0), fresnel5);
                        float sss = pow(saturate(dot(-eye, sun + n * .45)), 2.4) * (.35 + .65 * shadow.x);
                        float wrapDiff = saturate((dot(n, sun) + .45) / 1.45);
                        col = col * .76 + envIbl * fGem * (.60 + .40 * shadow.y)
                            + base * (sss * .52 + wrapDiff * .14)
                            + bevelMask * float3(1.0, .96, .88) * (.24 * diffuse + .10);
                    }

                    // Deepened multi-scale contact AO with subtle warm observatory bounce (prevents muddy black holes)
                    float ao = pow(shadow.x, 1.32);
                    col *= lerp(float3(.09, .08, .18), float3(1, 1, 1), ao) * (.62 + .38 * shadow.y);

                    // Selection focus, restrained golden unlock rim, and collision flash
                    col *= 1 + min(0, _Light) * .24;
                    col += max(0, _Light) * (.12 * col + (.02 + .44 * grazing) * float3(1, .76, .38));
                    col += _UnlockGlow * grazing * float3(.52, .36, .14);
                    col = lerp(col, float3(1, .42, .22), .6 * _Flash);

                    // Calibrated ACES Filmic Tone Mapping for smooth luxury highlight roll-off!
                    col = acesFilmic(col * 1.08);
                    return float4(col, 1);
                }

                col *= shadow.x * (.65 + .35 * shadow.y);
                // Selection focus, unlock golden rim bloom, and collision flash
                col *= 1 + min(0, _Light) * .24;
                col += max(0, _Light) * (.11 * col + (.018 + .42 * grazing) * float3(1, .72, .34));
                col += _UnlockGlow * grazing * float3(.48, .32, .12);
                col = lerp(col, float3(1, .42, .22), .6 * _Flash);
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
