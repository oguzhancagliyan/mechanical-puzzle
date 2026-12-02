using System;

public class MotionTest
{
    public static void Main(string[] args)
    {
        TestForwardCollision();
        TestBackwardCollision();
        TestLargeInput();
        TestFractionalMoves();
        TestExit();
        Console.WriteLine("All tests passed");
    }

    private static void TestForwardCollision()
    {
        int[][][] cells = new int[][][] {
            new int[][] { new int[]{0,0,0} },
            new int[][] { new int[]{2,0,0} },
            new int[][] { new int[]{6,2,1} }
        };
        int[][] axes = new int[][] {
            new int[]{1, 0, 0},
            new int[]{0, 1, 0},
            new int[]{0, 0, 1}
        };

        var m = new Motion(cells, axes);
        float offset = m.Move(0, 0.5f);
        if (Math.Abs(offset - 0.5f) > 1e-6f) throw new Exception("Forward collision failed: " + offset);

        m = new Motion(cells, axes);
        offset = m.Move(0, 10f);
        if (Math.Abs(offset - 1f) > 1e-6f) throw new Exception("Forward collision failed: " + offset);

        m = new Motion(cells, axes);
        m.Move(0, 1f);
        m.Move(1, 1f);
        float exit = m.ExitTarget(0,1);
        offset = m.Move(0, 99f);
        if (Math.Abs(offset - exit) > 1e-6f) throw new Exception("Large input failed: " + offset);
        if (!m.Removed(0)) throw new Exception("Mover not removed");
        if (m.Won) throw new Exception("Won should be false");

        m.Move(1, 99f);
        m.Move(2, 99f);
        if (!m.Won) throw new Exception("Won should be true");

        Console.WriteLine("Forward collision passed");
    }

    private static void TestBackwardCollision()
    {
        int[][][] cells = new int[][][] {
            new int[][] { new int[]{2,0,0} },
            new int[][] { new int[]{1,0,0} },
            new int[][] { new int[]{5,2,1} }
        };
        int[][] axes = new int[][] {
            new int[]{1, 0, 0},
            new int[]{0, 1, 0},
            new int[]{0, 0, 1}
        };

        var m = new Motion(cells, axes);
        m.Move(0, 0.5f);
        float offset = m.Move(0, -0.5f);
        if (Math.Abs(offset - 0f) > 1e-6f) throw new Exception("Backward collision failed: " + offset);

        Console.WriteLine("Backward collision passed");
    }

    private static void TestLargeInput()
    {
        int[][][] cells = new int[][][] {
            new int[][] { new int[]{0,0,0} },
            new int[][] { new int[]{10,0,0} }
        };
        int[][] axes = new int[][] {
            new int[]{1, 0, 0},
            new int[]{0, 1, 0}
        };

        var m = new Motion(cells, axes);
        float offset = m.Move(0, 9f);
        if (Math.Abs(offset - 9f) > 1e-6f || m.Removed(0)) throw new Exception("Large input failed: " + offset);
        if (m.Move(0,float.MaxValue)!=9f) throw new Exception("Tunneling");

        Console.WriteLine("Large input passed");
    }

    private static void TestFractionalMoves()
    {
        int[][][] cells = new int[][][] {
            new int[][] { new int[]{0,0,0} },
            new int[][] { new int[]{1,0,0} }
        };
        int[][] axes = new int[][] {
            new int[]{1, 0, 0},
            new int[]{0, 1, 0}
        };

        var m = new Motion(cells, axes);
        float offset = m.Move(0, 0.5f);
        if (Math.Abs(offset - 0f) > 1e-6f) throw new Exception("Fractional move failed: " + offset);

        Console.WriteLine("Fractional moves passed");
    }

    private static void TestExit()
    {
        int[][][] cells = new int[][][] {
            new int[][] { new int[]{0,0,0} }
        };
        int[][] axes = new int[][] {
            new int[]{1, 0, 0}
        };

        var m = new Motion(cells, axes);
        float offset = m.Move(0, 5f);
        if (Math.Abs(offset - .75f) > 1e-6f) throw new Exception("Exit offset failed: " + offset);
        if (!m.Removed(0)) throw new Exception("Exit removal failed");
        if (!m.Won) throw new Exception("Exit won failed");

        Console.WriteLine("Exit passed");
    }
}
