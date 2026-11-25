using System;

public sealed class Motion
{
    public const float Exit = 5f;

    private readonly int[][][] cells;
    private readonly int[][] axes;
    private readonly float[] offsets;
    private readonly bool[] removed;
    public bool Won { get; private set; }

    public Motion(int[][][] cells, int[][] axes)
    {
        this.cells = cells;
        this.axes = axes;
        int n = cells.Length;
        offsets = new float[n];
        removed = new bool[n];
        for (int i = 0; i < n; i++)
        {
            offsets[i] = 0f;
            removed[i] = false;
        }
        Won = false;
    }

    public float Offset(int piece)
    {
        return offsets[piece];
    }

    public bool Removed(int piece)
    {
        return removed[piece];
    }

    public float Move(int piece, float delta)
    {
        float cur = offsets[piece];
        if (removed[piece] || float.IsNaN(delta) || float.IsInfinity(delta)) return cur;

        float target = Math.Min(Exit, Math.Max(0f, cur + delta));
        float step = SweepDelta(piece, cur, target);

        offsets[piece] = cur + step;
        if (offsets[piece] >= Exit)
        {
            removed[piece] = true;
            Won = Array.TrueForAll(removed, r => r);
        }
        return offsets[piece];
    }

    public bool CanExit(int piece)
    {
        if (removed[piece]) return false;
        float cur = offsets[piece];
        float target = Exit;
        if (cur >= target) return false;
        float step = SweepDelta(piece, cur, target);
        return cur + step >= target;
    }

    private float SweepDelta(int piece, float cur, float target)
    {
        float step = target - cur;
        if (step == 0f) return 0f;

        int k = Array.IndexOf(axes[piece], 1);
        int u = (k + 1) % 3;
        int v = (k + 2) % 3;

        for (int q = 0; q < cells.Length; q++)
        {
            if (q == piece || removed[q]) continue;
            foreach (int[] a in cells[piece])
            {
                foreach (int[] b in cells[q])
                {
                    float gu = b[u] + axes[q][u] * offsets[q] - a[u];
                    float gv = b[v] + axes[q][v] * offsets[q] - a[v];
                    if (Math.Abs(gu) >= 1f || Math.Abs(gv) >= 1f) continue;

                    float g = b[k] + axes[q][k] * offsets[q] - a[k] - cur;
                    if (step > 0 && g >= 1f) step = Math.Min(step, g - 1f);
                    else if (step < 0 && g <= -1f) step = Math.Max(step, g + 1f);
                }
            }
        }

        return step;
    }
}
