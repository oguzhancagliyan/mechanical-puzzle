using System;

public static class SlideGestureTests
{
    private static int _failures;

    public static int Main()
    {
        TestProjectedSlopArmsAndWholeDisplacement();
        TestPerpendicularSwipeDoesNotArm();
        TestSignedIncrementalProjectionAndReversal();
        TestNegativeOwnerId();
        TestInvalidAxisReturnsZero();
        TestEndClearsActive();
        TestNonUnitAxisSlopAndReturn();

        if (_failures == 0)
        {
            Console.WriteLine("SlideGestureTests: all tests passed");
            return 0;
        }

        Console.WriteLine("SlideGestureTests: " + _failures + " test(s) failed");
        return 1;
    }

    private static void TestProjectedSlopArmsAndWholeDisplacement()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 1f, 0f, 10f);
        float first = g.Drag(1, 4f, 100f);
        Check("projected slop not reached", first == 0f);
        float second = g.Drag(1, 12f, 100f);
        Check("first crossing returns whole projected displacement", Math.Abs(second - 12f) < 0.0001f);
    }

    private static void TestPerpendicularSwipeDoesNotArm()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 1f, 0f, 10f);
        float d = g.Drag(1, 0f, 50f);
        Check("perpendicular swipe returns zero", d == 0f);
        float d2 = g.Drag(1, 0f, 60f);
        Check("still zero after perpendicular movement", d2 == 0f);
        float d3 = g.Drag(1, 12f, 60f);
        Check("later projected crossing returns whole displacement", Math.Abs(d3 - 12f) < 0.0001f);
    }

    private static void TestSignedIncrementalProjectionAndReversal()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 1f, 0f, 5f);
        float first = g.Drag(1, 8f, 0f);
        float second = g.Drag(1, 12f, 0f);
        float third = g.Drag(1, 6f, 0f);
        Check("first crossing whole displacement", Math.Abs(first - 8f) < 0.0001f);
        Check("incremental forward", Math.Abs(second - 4f) < 0.0001f);
        Check("reversal is signed negative", Math.Abs(third - (-6f)) < 0.0001f);
    }

    private static void TestNegativeOwnerId()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(-7, 0f, 0f, 1f, 0f, 5f);
        Check("negative owner active", g.Active);
        float d = g.Drag(-7, 8f, 0f);
        Check("negative owner drag works", Math.Abs(d - 8f) < 0.0001f);
        g.End(-7);
        Check("negative owner end clears active", !g.Active);
    }

    private static void TestInvalidAxisReturnsZero()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 0f, 0f, 5f);
        float d = g.Drag(1, 100f, 100f);
        Check("invalid axis returns zero", d == 0f);
    }

    private static void TestEndClearsActive()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 1f, 0f, 5f);
        Check("active after begin", g.Active);
        g.End(1);
        Check("inactive after end", !g.Active);
        float d = g.Drag(1, 10f, 0f);
        Check("drag after end returns zero", d == 0f);
    }

    private static void TestNonUnitAxisSlopAndReturn()
    {
        SlideGesture g = new SlideGesture();
        g.Begin(1, 0f, 0f, 2f, 0f, 10f);
        float first = g.Drag(1, 4f, 0f);
        Check("non-unit axis slop not reached", first == 0f);
        float second = g.Drag(1, 12f, 0f);
        Check("non-unit axis first crossing returns world displacement", Math.Abs(second - 6f) < 0.0001f);
        float third = g.Drag(1, 20f, 0f);
        Check("non-unit axis incremental return", Math.Abs(third - 4f) < 0.0001f);
    }

    private static void Check(string name, bool ok)
    {
        if (!ok)
        {
            _failures++;
            Console.WriteLine("FAIL: " + name);
        }
    }
}
