using System;

class ExitTest
{
    static void Main()
    {
        var m = new Motion(
            new int[][][] {
                new int[][] { new int[]{0,0,0} },
                new int[][] { new int[]{2,0,0} }
            },
            new int[][] {
                new int[]{1,0,0},
                new int[]{0,1,0}
            });

        m.Move(0, .5f);
        if (m.CanExit(0)) throw new Exception("Blocked exit");
        m.Move(1, 1f);
        if (!m.CanExit(0)) throw new Exception("Clear exit");
        if (m.Offset(0) != .5f || m.Removed(0) || m.Won)
            throw new Exception("State mutated");

        m.Move(0, 5f);
        if (!m.Removed(0) || m.CanExit(0))
            throw new Exception("Removed piece");

        Console.WriteLine("Auto-exit tests passed");
    }
}
