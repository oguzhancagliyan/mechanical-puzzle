using UnityEngine;

// Living atmosphere & tactile micro-juice:
// 1. Subtle drifting ambient stardust motes (edges only, calm central negative space)
// 2. Micro golden detent & contact sparks (zero-allocation fixed pool)
// 3. Non-blocking 0.11s elastic micro-settle overshoot on piece release
// 4. Soft expanding golden light halo behind the freed key on win
public sealed partial class MoonGame
{
    struct JuiceSpark
    {
        public Vector2 pos, vel;
        public float born, life, size;
        public Color col;
    }

    readonly JuiceSpark[] sparks = new JuiceSpark[48];
    int sparkCursor;

    int bouncePiece = -1;
    Vector3 bounceAxis;
    float bounceAt;
    const float BounceDuration = 0.11f;

    void ClearJuice()
    {
        bouncePiece = -1;
        for (int i = 0; i < sparks.Length; i++) sparks[i].life = 0;
    }

    void TriggerSettleBounce(int piece, int lane, float dirSign)
    {
        if (piece < 0 || piece >= bodies.Count || motor == null || motor.Rotary(piece) || Emanet) return;
        bouncePiece = piece;
        bounceAxis = level.pieces[piece].AxisVector(lane) * (dirSign < 0 ? -1f : 1f);
        bounceAt = Time.unscaledTime;
    }

    void ApplySettleBounce()
    {
        if (bouncePiece < 0 || bouncePiece >= bodies.Count || screen != ScreenKind.Play || Won || held || animating >= 0)
        {
            bouncePiece = -1;
            return;
        }
        float elapsed = Time.unscaledTime - bounceAt;
        if (elapsed >= BounceDuration)
        {
            bouncePiece = -1;
            Sync();
            return;
        }
        float t = elapsed / BounceDuration;
        // Quick 0.06-unit overshoot and smooth damped settle along movement axis
        float kick = Mathf.Sin(t * Mathf.PI) * (1f - t) * 0.065f;
        Sync();
        bodies[bouncePiece].transform.localPosition += bounceAxis * kick;
    }

    void SpawnWorldSparks(Vector3 worldPos, int count, bool burst = false)
    {
        if (!lens) return;
        Vector3 sp = lens.WorldToScreenPoint(worldPos);
        if (sp.z < 0) return;
        Vector2 gp = GuiPoint(new Vector2(sp.x, sp.y));
        SpawnGuiSparks(gp, count, burst);
    }

    void SpawnGuiSparks(Vector2 origin, int count, bool burst = false)
    {
        float now = Time.unscaledTime;
        float baseAngle = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            float a = baseAngle + (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
            float spd = burst ? Random.Range(110f, 235f) : Random.Range(48f, 118f);
            bool warmGold = (i % 3) != 0;
            sparks[sparkCursor] = new JuiceSpark
            {
                pos = origin + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(3f, 9f),
                vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * spd,
                born = now,
                life = burst ? Random.Range(0.42f, 0.68f) : Random.Range(0.24f, 0.38f),
                size = burst ? Random.Range(2.4f, 4.4f) : Random.Range(1.6f, 3.0f),
                col = warmGold ? gold : white
            };
            sparkCursor = (sparkCursor + 1) % sparks.Length;
        }
    }

    void DrawAmbientStardust()
    {
        float t = Time.unscaledTime;
        float spanW = right - left + 36f;
        float spanH = bottom - top;
        for (int i = 0; i < 16; i++)
        {
            // Keep motes gently framing the edges/sky/water without distracting the central lock
            float seed = i * 1.6180339f;
            float rx = Mathf.Repeat(seed * 2.31f + Mathf.Sin(t * (0.14f + (i % 4) * 0.03f) + seed) * 0.045f, 1f);
            float ry = Mathf.Repeat(seed * 3.17f - t * (0.012f + (i % 3) * 0.004f), 1f);
            // Push motes softly away from the very center lock band during active play
            if (screen == ScreenKind.Play && !Won && rx > 0.24f && rx < 0.76f && ry > 0.28f && ry < 0.72f)
                continue;
            float x = left - 18f + rx * spanW;
            float y = top + 12f + ry * (spanH - 24f);
            float twinkle = 0.5f + 0.5f * Mathf.Sin(t * (1.3f + (i % 5) * 0.35f) + seed * 4f);
            float alpha = (0.045f + twinkle * 0.095f) * (screen == ScreenKind.Play ? 1f : 0.85f);
            float r = 1.2f + (i % 3) * 0.65f;
            var col = (i % 2 == 0)
                ? new Color(1f, 0.86f, 0.52f, alpha)
                : new Color(0.84f, 0.82f, 1f, alpha * 0.9f);
            Dot(new Vector2(x, y), r * 2.2f, new Color(col.r, col.g, col.b, alpha * 0.35f));
            Dot(new Vector2(x, y), r, col);
        }
    }

    void DrawWinHalo()
    {
        float t = Time.unscaledTime - wonAt;
        var c = new Vector2(mid, (top + bottom) * 0.5f);
        float expand = Mathf.SmoothStep(0.25f, 1f, Mathf.Clamp01(t / 0.55f));
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
        // Soft layered atmospheric glow behind the freed golden key
        Dot(c, (72f + pulse * 10f) * expand, new Color(1f, 0.84f, 0.44f, 0.06f));
        Dot(c, (46f + pulse * 6f) * expand, new Color(1f, 0.90f, 0.60f, 0.08f));
        Arc(c, (88f + pulse * 6f) * expand, t * 14f, t * 14f + 150f, 1.3f, new Color(1f, 0.86f, 0.48f, 0.28f));
        Arc(c, (88f + pulse * 6f) * expand, t * 14f + 180f, t * 14f + 330f, 1.3f, new Color(1f, 0.86f, 0.48f, 0.28f));
    }

    void DrawSparks()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < sparks.Length; i++)
        {
            var s = sparks[i];
            if (s.life <= 0) continue;
            float age = now - s.born;
            if (age < 0 || age >= s.life) { sparks[i].life = 0; continue; }
            float u = age / s.life;
            // Smooth exponential drag integral: (1 - exp(-k*age)) / k
            float drag = (1f - Mathf.Exp(-6.2f * age)) / 6.2f;
            Vector2 p = s.pos + s.vel * drag;
            float fade = (1f - u) * (1f - u);
            float sz = s.size * (0.45f + 0.55f * (1f - u));
            var c = new Color(s.col.r, s.col.g, s.col.b, fade * 0.88f);
            Dot(p, sz * 1.9f, new Color(c.r, c.g, c.b, fade * 0.22f));
            if (sz >= 2.2f) Star(p, sz * 1.45f, c);
            else Dot(p, sz, c);
        }
    }
}
