Shader "Gecme/MoonEclipse"
{
    Properties {
        _Color ("Enamel", Color) = (1,1,1,1)
        _Lock ("Lock", Float) = 2
        _Kind ("Piece", Float) = 0
        _Light ("Selection", Float) = 0
        _Flash ("Contact", Float) = 0
        _EclipseGlow ("Eclipse Glow", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Kind, _Light, _Flash, _EclipseGlow;
            float4 _LockVolumes[18], _LockExtents[18];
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

            // Crisp scale-invariant SDF engraving primitives in machined face units.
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

            // Real-time soft-penumbra shadows and tight contact AO across all 18 moving sub-volumes.
            float2 shadows(float3 pos, float3 n, float3 sun) {
                float ambient = 0, shade = 0;
                float3 origin = pos + .045 * n;
                for (int j = 0; j < 18; j++) {
                    if (j >= _LockCount) break;
                    float3 v = _LockVolumes[j].xyz - origin;
                    float3 b = _LockExtents[j].xyz - .024;
                    float3 contact = v - clamp(v, -b, b);
                    float front = saturate((dot(v, n) + dot(b, abs(n))) * 5);
                    front *= smoothstep(-.045, .01, dot(contact, n));
                    ambient += front * exp2(-4.5 * length(contact));
                    float3 t = v / sun, dt = b / abs(sun);
                    float3 lo = t - dt, hi = t + dt;
                    float nearT = max(0, max(lo.x, max(lo.y, lo.z)));
                    float farT = min(hi.x, min(hi.y, hi.z));
                    float blur = .085 + .26 * nearT;
                    shade = max(shade, front * smoothstep(-blur, blur, farT - nearT));
                }
                return float2(exp2(-1.25 * ambient), 1 - shade * .84);
            }

            // Bezel-set gemstone rivet (sapphire-cyan or warm amber cabochon).
            float3 setting(float3 col, float2 q, float3 gold, float amber) {
                float r = length(q);
                float3 seat = gold * (.64 + .38 * sin(28 * r) + q.y);
                seat = lerp(seat, float3(.01, .006, .014), fill(r - .118));
                float3 coolGem = float3(.005, .065, .18) + float3(.04, .62, 1.25) * saturate(.52 - 5 * q.y);
                float3 warmGem = float3(.24, .055, .006) + float3(1.18, .66, .14) * saturate(.54 - 5 * q.y);
                float3 gem = lerp(coolGem, warmGem, amber);
                gem += float3(1, .99, .95) * fill(length(q - float2(-.035, .04)) - .025);
                seat = lerp(seat, gem, fill(r - .092));
                return lerp(col, seat, fill(r - .178));
            }

            // Piece 0: Golden Key front/back face — seamless L-grooved shaft+tooth + solar-eclipse bow crests.
            float3 keyFace(float3 col, float3 gold, float2 p) {
                float2 q = p + float2(3, 0);
                float outer = frame(q, float2(1.31, 1.31), .17);
                float inner = frame(q, float2(.67, .67), .15);
                float groove = min(abs(outer), abs(inner));
                float shaftSdf = frame(p - float2(.36, 0), float2(1.88, .254), .118);
                float toothSdf = frame(p - float2(2.0, -.52), float2(.24, .76), .11);
                float blade = engrave(min(shaftSdf, toothSdf), .022);
                col *= 1 - .74 * max(engrave(groove, .024), blade);
                col += gold * .52 * max(engrave(groove - .042, .013), .65 * engrave(min(shaftSdf, toothSdf) - .040, .011));
                // Top and bottom bow eclipse emblems
                float2 a = float2(q.x, abs(q.y) - 1);
                float cut = abs(a.x) + abs(a.y);
                col = lerp(col, float3(.006, .016, .058), fill(cut - .255));
                col = lerp(col, gold * 1.65, max(star(a, .225), engrave(length(a) - .145, .014)));
                // Left bow bezel jewel
                float2 jewel = q + float2(1, 0);
                col = lerp(col, gold * 1.62, engrave(length(jewel) - .295, .019));
                col *= 1 - .67 * engrave(length(jewel) - .254, .018);
                col = setting(col, jewel, gold, 0.0);
                return col;
            }

            // Piece 1: Back face (z = +1.5) — 360-degree discovery Solar Eclipse Armillary Dial!
            float3 caseBack(float3 col, float3 gold, float2 p) {
                // Main 3x5 upright wall: x in [-1.5, 1.5], y in [-3.5, 1.5], center (0, -1)
                if (p.x > -1.46 && p.x < 1.46) {
                    float2 c = p + float2(0, 1);
                    float radius = length(c);
                    float theta = atan2(c.y, c.x);
                    float outer = frame(c, float2(1.31, 2.31), .16);
                    float dial = engrave(outer, .026) + .45 * engrave(outer - .072, .012);
                    // Concentric armillary rings + 24 solar-corona rays
                    dial += engrave(radius - 1.12, .028) + engrave(radius - .83, .019);
                    dial += engrave(sin(theta * 12), .11) * fill(abs(radius - .975) - .095);
                    dial += engrave(sin(theta * 24), .09) * fill(abs(radius - .70) - .075);
                    // Eclipsed moon disc with blazing diamond-ring golden rim
                    col = lerp(col, float3(.004, .008, .035), fill(radius - .81));
                    col = lerp(col, float3(.002, .003, .012), fill(radius - .55));
                    float corona = engrave(radius - .575, .034) + .65 * engrave(radius - .625, .014);
                    float diamond = star(c - float2(-.40, .40), .255);
                    dial += corona + diamond;
                    // Top & bottom celestial stars
                    dial += star(float2(c.x, abs(c.y) - 1.78), .34);
                    col = lerp(col, gold * 1.42, saturate(dial));
                    col = setting(col, abs(c) - float2(1.0, 2.0), gold, 0.0);
                }
                // Left back wing (-2, -3..-2)
                if (p.x < -1.52) {
                    float2 lq = p - float2(-2.0, -2.5);
                    float lf = frame(lq, float2(.31, .80), .11);
                    col = lerp(col, gold, engrave(lf, .022));
                    col = setting(col, lq, gold, 1.0);
                }
                // Right back wing (2..3, -2)
                if (p.x > 1.52) {
                    float2 rq = p - float2(2.5, -2.0);
                    float rf = frame(rq, float2(.80, .31), .11);
                    col = lerp(col, gold, engrave(rf, .022));
                    col = setting(col, p - float2(3.0, -2.0), gold, 1.0);
                }
                return col;
            }

            // Piece 1: Front plinth face under green slider (z = -1.5, y in [-3.5, -2.5], x in [-2.5, 1.5])
            float3 casePlinthFront(float3 col, float3 gold, float2 p) {
                float2 c = p - float2(-.5, -3.0);
                float f = frame(c, float2(1.81, .31), .12);
                col *= 1 - .45 * engrave(f, .048);
                col = lerp(col, gold, saturate(engrave(f, .023) + .45 * engrave(f - .068, .010)));
                // Central mini eclipse medallion
                float r = length(c);
                col = lerp(col, float3(.004, .009, .036), fill(r - .22));
                float ring = engrave(r - .21, .022) + star(c - float2(.15, .13), .085);
                col = lerp(col, gold * 1.55, saturate(ring));
                // Flanking horizontal accent lines + bezel-set rivets
                float lineMask = engrave(c.y, .011) * step(.32, abs(c.x)) * step(abs(c.x), 1.15);
                col = lerp(col, gold * 1.2, lineMask);
                col = setting(col, float2(abs(c.x) - 1.44, c.y), gold, 0.0);
                return col;
            }

            // Piece 1: Exposed top crown (y = +1.5, x in [-1.5, 1.5], z in [-0.5, 1.5])
            float3 caseTopCrown(float3 col, float3 gold, float2 xz) {
                float2 c = xz - float2(0.0, 0.5);
                float f = frame(c, float2(1.31, .81), .13);
                col *= 1 - .45 * engrave(f, .045);
                float trim = engrave(f, .024) + .42 * engrave(f - .072, .011);
                // Central eclipse halo & star
                float r = length(c);
                col = lerp(col, float3(.004, .009, .036), fill(r - .46));
                trim = max(trim, engrave(r - .46, .024) + engrave(r - .30, .016) + star(c, .22));
                // Side bars
                trim = max(trim, engrave(c.y, .012) * step(.56, abs(c.x)) * step(abs(c.x), 1.02));
                col = lerp(col, gold * 1.42, saturate(trim));
                col = setting(col, abs(c) - float2(1.04, .54), gold, 1.0);
                return col;
            }

            // Piece 1: Left & right lower wing terraces (y = -1.5, x around -2 or +3, z in [-2.5, 1.5])
            float3 caseWingTop(float3 col, float3 gold, float2 xz, float sideX) {
                float2 c = xz - float2(sideX, -0.5);
                float f = frame(c, float2(.32, 1.81), .12);
                col *= 1 - .46 * engrave(f, .045);
                float trim = engrave(f, .023) + .42 * engrave(f - .068, .010);
                // Center geometric compass diamond + spine line
                float kite = abs(c.x) * 1.85 + abs(c.y);
                trim = max(trim, engrave(kite - .31, .022) + star(c, .16));
                trim = max(trim, engrave(c.x, .011) * step(.42, abs(c.y)) * step(abs(c.y), 1.20));
                col = lerp(col, gold * 1.38, saturate(trim));
                col = setting(col, float2(c.x, abs(c.y) - 1.48), gold, 0.0);
                return col;
            }

            // Piece 2: Glossy Ruby Vertical Slider (front face at z = -1.5, centered at (1, 0.5))
            float3 rubyFace(float3 col, float3 gold, float2 q) {
                float f = frame(q, float2(.33, 1.81), .13);
                col *= 1 - .55 * engrave(f, .044);
                col = lerp(col, gold, engrave(f, .020));
                // 3 recessed horizontal brass grip bars (vertical drag affordance)
                float2 grip = q - float2(0, .14);
                grip.y -= clamp(round(grip.y / .168), -1, 1) * .168;
                float d = frame(grip, float2(.217, .059), .046);
                col *= 1 - .82 * fill(d - .016);
                col = lerp(col, gold * (.84 + grip.y * 10), fill(d + .009));
                // Solar star crest at top, diamond at bottom
                float2 topCrest = q - float2(0, 1.18);
                col = lerp(col, gold * 1.52, max(star(topCrest * float2(1.15, .78), .27), engrave(length(topCrest) - .24, .014)));
                float kite = abs(q.y + 1.10) + 1.65 * abs(q.x);
                col = lerp(col, gold * 1.25, engrave(kite - .21, .036));
                return col;
            }

            // Piece 3: Lapis-Sapphire Vertical Slider (front face at z = -1.5, centered at (-1, 0.5))
            float3 sapphireFace(float3 col, float3 gold, float2 q) {
                float f = frame(q, float2(.33, 1.81), .13);
                col *= 1 - .55 * engrave(f, .044);
                col = lerp(col, gold, engrave(f, .020));
                // 3 recessed horizontal brass grip bars (vertical drag affordance)
                float2 grip = q - float2(0, .14);
                grip.y -= clamp(round(grip.y / .168), -1, 1) * .168;
                float d = frame(grip, float2(.217, .059), .046);
                col *= 1 - .82 * fill(d - .016);
                col = lerp(col, gold * (.84 + grip.y * 10), fill(d + .009));
                // Crescent moon crest at top (counterpart to Ruby's solar star!), star at bottom
                float2 mc = q - float2(0, 1.18);
                float r = length(mc);
                col = lerp(col, float3(.004, .018, .072), fill(r - .255));
                float crescent = fill(length(mc + float2(.036, 0)) - .185) *
                    (1 - fill(length(mc - float2(.062, .048)) - .168));
                float crest = max(engrave(r - .25, .017), max(crescent, star(mc - float2(.095, .048), .085)));
                col = lerp(col, gold * 1.55, crest);
                col = lerp(col, gold * 1.40, star((q + float2(0, 1.10)) * float2(1.15, .85), .23));
                return col;
            }

            // Piece 4: Imperial Emerald-Jade Horizontal Slider (front face at z = -2.5, centered at (0, -2))
            float3 emeraldFront(float3 col, float3 gold, float2 q) {
                float f = frame(q, float2(1.31, .32), .12);
                col *= 1 - .54 * engrave(f, .044);
                col = lerp(col, gold, engrave(f, .020));
                // 3 recessed VERTICAL brass grip bars (horizontal X-drag affordance!)
                float2 grip = q;
                grip.x -= clamp(round(grip.x / .168), -1, 1) * .168;
                float d = frame(grip, float2(.059, .215), .046);
                col *= 1 - .82 * fill(d - .016);
                col = lerp(col, gold * (.84 + grip.y * 5.0), fill(d + .009));
                // Flanking engraved stars + diamonds
                float2 wing = float2(abs(q.x) - .84, q.y);
                float diamond = abs(wing.x) + 1.55 * abs(wing.y);
                col = lerp(col, gold * 1.42, max(engrave(diamond - .21, .026), star(wing, .135)));
                return col;
            }

            // Piece 4: L-shaped top face (y = -1.5)
            float3 emeraldTop(float3 col, float3 gold, float2 xz) {
                float bar = frame(xz - float2(0.0, -2.0), float2(1.31, .31), .11);
                float shelf = frame(xz - float2(-0.5, -1.5), float2(.81, .81), .11);
                float border = min(bar, shelf);
                col *= 1 - .48 * engrave(border, .042);
                col = lerp(col, gold * 1.32, engrave(border, .020));
                // Small star accent on the exposed right terrace (x=+0.88, z=-2.0)
                col = lerp(col, gold * 1.45, star(xz - float2(.88, -2.0), .15));
                return col;
            }

            float4 frag(V i) : SV_Target {
                float3 p = i.p, n = normalize(i.n);
                float3 localN = normalize(mul(n, (float3x3)unity_ObjectToWorld));
                float3 eye = UNITY_MATRIX_V[2].xyz;
                // Warm solar-eclipse key light from upper-left-front, cool twilight rim from right-back.
                float3 sun = normalize(float3(-.58, .88, -.52));
                float2 shadow = shadows(i.world, n, sun);
                float3 r = reflect(-eye, n);
                float grazing = pow(1 - saturate(dot(n, eye)), 3);
                float diffuse = saturate(dot(n, sun)) * shadow.y;
                float skylight = saturate(n.y * .5 + .5);
                float edge = saturate(dot(n, normalize(float3(.86, .35, .44))));
                float bounce = saturate(-n.y * .45 + .22);
                float warmBoost = 1 + .26 * _EclipseGlow;

                float3 light = float3(.17, .20, .38)
                    + skylight * float3(.36, .40, .66)
                    + diffuse * float3(1.26, .98, .72) * warmBoost
                    + edge * float3(.14, .30, .64)
                    + bounce * float3(.16, .10, .14);

                // Sliding studio softbox strips & dual-temperature speculars
                float sweep = .065 * sin(_Time.y * .86);
                float u = r.x + .52 * r.y + .156 * i.world.x + .112 * i.world.y + sweep;
                float strip = exp2(-52 * (u + .58) * (u + .58))
                    + .67 * exp2(-140 * (u - .24) * (u - .24))
                    + .58 * exp2(-144 * (u + 1.25) * (u + 1.25));
                float3 keyRefDir = normalize(float3(-.38, .84, -.48));
                float3 coolRefDir = normalize(float3(.82, .50, .34));
                float highlightWide = pow(saturate(dot(r, keyRefDir)), 14);
                float highlightTight = pow(saturate(dot(r, keyRefDir)), 44);
                float coolRim = pow(saturate(dot(r, coolRefDir)), 18);

                float2 uv = abs(localN.z) > .7 ? p.xy : abs(localN.x) > .7 ? p.zy : p.xz;
                float brush = grainHash(floor(uv * float2(8, 145))) - .5;
                float grain = grainHash(floor(uv * 108)) - .5;

                // Brushed antique brass / eclipse gold material
                float luster = .49 + .23 * n.y + .22 * diffuse + .15 * edge + .20 * sin(u * 8.3) + .068 * brush + .048 * grain;
                float3 gold = float3(1, .47, .072) * luster * warmBoost
                    + float3(1, .76, .31) * (strip * .82 + highlightWide * 1.28)
                    + float3(.44, .38, .26) * (coolRim + grazing);

                float3 col;
                if (_Kind < .5) {
                    // Piece 0: Anisotropic brushed gold key
                    col = gold;
                    if (abs(localN.z) > .965) col = keyFace(col, gold, p.xy);
                } else if (_Kind < 1.5) {
                    // Piece 1: Matte-satin midnight obsidian-indigo housing (broad low specular so gem sliders pop!)
                    float peb = grainHash(floor(uv * 64)) - .5;
                    float3 matteSpec = (highlightWide * .32 + strip * .028) * float3(1, .88, .70) * shadow.y
                        + (coolRim * .58 + .32 * grazing) * float3(.36, .66, 1.05);
                    col = float3(.020, .036, .165) * light * (1 + .15 * peb + .16 * sin(2.1 * p.y + 1.4 * p.x)) + matteSpec;

                    if (localN.z > .965 && p.z > 1.43) col = caseBack(col, gold, p.xy);
                    if (localN.z < -.965 && p.z < -1.43 && p.z > -1.57 && p.y < -2.5)
                        col = casePlinthFront(col, gold, p.xy);
                    if (localN.z < -.965 && p.z < -2.43) {
                        float sx = p.x < 0 ? -2.0 : 3.0;
                        float2 wq = p.xy - float2(sx, -2.0);
                        float wf = frame(wq, float2(.31, .31), .10);
                        col = lerp(col, gold, engrave(wf, .022));
                        col = setting(col, wq, gold, 1.0);
                    }
                    if (localN.y > .965 && p.y > 1.43) col = caseTopCrown(col, gold, p.xz);
                    if (localN.y > .965 && p.y > -1.57 && p.y < -1.43 && p.x > 2.43)
                        col = caseWingTop(col, gold, p.xz, 3.0);
                    if (localN.y > .965 && p.y > -1.57 && p.y < -1.43 && p.x < -1.43)
                        col = caseWingTop(col, gold, p.xz, -2.0);
                    if (abs(localN.x) > .965 && (p.x > 3.43 || p.x < -2.43)) {
                        float2 sq = float2(p.z + .5, p.y + 2.0);
                        float sf = frame(sq, float2(1.80, .31), .11);
                        col = lerp(col, gold, saturate(engrave(sf, .022) + star(sq, .14)));
                    }
                    if (abs(localN.x) > .965 && abs(p.x) > 1.43 && abs(p.x) < 1.57 && p.z > .45 && p.y > -2.4) {
                        float2 pq = float2(p.z - 1.0, p.y + .5);
                        col = lerp(col, gold, engrave(frame(pq, float2(.29, 1.80), .10), .022));
                    }
                } else if (_Kind < 2.5) {
                    // Piece 2: High-gloss lacquered ruby-crimson vertical slider (sharp clearcoat highlight!)
                    float3 rubySpec = (highlightTight * 2.25 + strip * .11) * float3(1, .86, .82) * shadow.y
                        + (coolRim * 1.15 + .58 * grazing) * float3(.95, .45, .64);
                    col = float3(.82, .018, .052) * light * (1.05 + .05 * grain + .22 * cos(p.y * 2.0)) + rubySpec;
                    if (localN.z < -.965 && p.z < -1.43) col = rubyFace(col, gold, p.xy - float2(1.0, .5));
                    if (abs(localN.x) > .965) {
                        float bands = engrave(abs(p.y - .5) - 1.80, .034);
                        col = lerp(col, gold, bands);
                    }
                    if (localN.y > .965 && p.y > 2.43) {
                        float2 tq = p.xz - float2(1.0, -1.0);
                        col = lerp(col, gold, saturate(engrave(frame(tq, float2(.31, .31), .09), .024) + star(tq, .14)));
                    }
                } else if (_Kind < 3.5) {
                    // Piece 3: Celestial lapis-sapphire vertical slider with shimmering gold pyrite flecks!
                    float fleck = step(.982, grainHash(floor(uv * 54)));
                    float3 lapisSpec = (highlightTight * 2.10 + strip * .12) * float3(.85, .94, 1.0) * shadow.y
                        + (coolRim * 1.45 + .62 * grazing) * float3(.36, .82, 1.32);
                    col = float3(.032, .35, .86) * light * (1.02 + .08 * grain + .18 * sin(p.y * 2.2 + p.x * 1.5)) + lapisSpec;
                    col = lerp(col, gold * 1.35, fleck * .48);
                    if (localN.z < -.965 && p.z < -1.43) col = sapphireFace(col, gold, p.xy - float2(-1.0, .5));
                    if (abs(localN.x) > .965) {
                        float bands = engrave(abs(p.y - .5) - 1.80, .034);
                        col = lerp(col, gold, bands);
                    }
                    if (localN.y > .965 && p.y > 2.43) {
                        float2 tq = p.xz - float2(-1.0, -1.0);
                        col = lerp(col, gold, saturate(engrave(frame(tq, float2(.31, .31), .09), .024) + star(tq, .14)));
                    }
                } else {
                    // Piece 4: Imperial emerald-jade horizontal slider (rich deep emerald satin-glass + nephrite veining)
                    float vein = .5 + .5 * sin(p.x * 3.6 + sin(p.z * 2.8 + p.y * 2.1) * 1.35);
                    float3 jadeBase = lerp(float3(.006, .27, .19), float3(.026, .47, .32), vein);
                    float3 jadeSpec = (highlightWide * .78 + highlightTight * 1.05 + strip * .07) * float3(.80, 1.0, .88) * shadow.y
                        + (coolRim * 1.05 + .46 * grazing) * float3(.26, .88, .74);
                    col = jadeBase * light * (1.02 + .06 * grain) + jadeSpec;
                    if (localN.z < -.965 && p.z < -2.43) col = emeraldFront(col, gold, p.xy - float2(0.0, -2.0));
                    if (localN.y > .965 && p.y > -1.57) col = emeraldTop(col, gold, p.xz);
                    if (abs(localN.x) > .965) {
                        float bands = engrave(abs(p.z + 2.0) - .32, .026);
                        col = lerp(col, gold, bands * step(p.z, -1.48));
                    }
                }

                // Dynamic real-time shadow & contact AO
                col *= shadow.x * (.64 + .36 * shadow.y);
                // Selection focus & collision flash
                col *= 1 + min(0, _Light) * .24;
                col += max(0, _Light) * (.11 * col + (.018 + .42 * grazing) * float3(1, .72, .34));
                // Subtle golden rim kiss when Tutulma breaks open on unlock
                col += _EclipseGlow * grazing * float3(.52, .32, .10);
                col = lerp(col, float3(1, .42, .22), .6 * _Flash);
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
