using System;

public static class GestureTest
{
    static int _failures;

    static void Check(bool cond, string name)
    {
        if (!cond) { _failures++; Console.WriteLine("FAIL: " + name); }
    }

    static void Near(float actual, float expected, string name)
    {
        Check(Math.Abs(actual - expected) < 0.0001f, name);
    }

    public static int Main()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 1f, 0f, 5f);
        Near(g.Drag(1, 4f, 0f), 0f, "below slop");
        Near(g.Drag(1, 3f, 0f), 0f, "last not advanced");
        Near(g.Drag(1, 6f, 0f), 6f, "first crossing whole displacement");
        Near(g.Drag(1, 8f, 0f), 2f, "incremental");
        Near(g.Drag(1, 8f, 3f), 0f, "perpendicular zero");
        Check(g.Active, "active");

        Near(g.Drag(2, 50f, 0f), 0f, "nonowner drag ignored");
        g.End(2);
        Check(g.Active, "end wrong owner keeps active");

        g.End(1);
        Check(!g.Active, "end clears");

        SlideGesture g2 = new SlideGesture();
        g2.Begin(7, 0f, 0f, 0f, 0f, 0f);
        Near(g2.Drag(7, 100f, 0f), 0f, "tiny axis ignored");

        SlideGesture g3 = new SlideGesture();
        g3.Begin(3, 0f, 0f, 1f, 1f, 0f);
        Near(g3.Drag(3, 3f, 0f), 1.5f, "diagonal projection");
        Near(g3.Drag(3, 4f, 1f), 1.0f, "diagonal incremental");

        if (_failures == 0) Console.WriteLine("PASS");
        return _failures == 0 ? 0 : 1;
    }
}
