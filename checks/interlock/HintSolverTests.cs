using System;

public static class HintSolverTests
{
    static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Unexpected hint");
    }

    public static void Main()
    {
        var single = new Motion(new[]{new[]{new[]{0,0,0}}}, new[]{new[]{1,0,0}});
        single.Slide(0, .4f, out _);
        Check(HintSolver.TryNext(single, out int piece, out float target));
        Check(piece == 0 && target == .75f && single.Offset(0) == .4f);
        single.Slide(0, target - single.Offset(0), out bool exit);
        Check(exit);
        Check(single.FinishExit(0,1));
        Check(single.Won && !HintSolver.TryNext(single, out _, out _));

        var locked = new Motion(
            new[]{new[]{new[]{0,0,0},new[]{1,1,0}},new[]{new[]{1,0,0},new[]{0,1,0}}},
            new[]{new[]{1,0,0},new[]{0,1,0}});
        Check(!HintSolver.TryNext(locked, out _, out _));
        Console.WriteLine("Hint solver: live-state target, automatic exit, solved and blocked fixtures passed.");
    }
}
