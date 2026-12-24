using System;

public sealed class Motion
{
    private readonly int[][][] cells;
    private readonly int[][] axes;
    private readonly int[][] axes2;
    private readonly int[][] min;
    private readonly int[][] max;
    private readonly int[] lane;
    private readonly int[] lane2;
    private readonly float[] offsets;
    private readonly float[] offsets2;
    private readonly bool[] removed;
    private readonly bool[] anchors;
    public int MovableCount { get; private set; }
    public bool Won { get; private set; }

    public Motion(int[][][] cells, int[][] axes) : this(cells, axes, null, null) { }

    public Motion(int[][][] cells, int[][] axes, bool[] anchors) : this(cells, axes, anchors, null) { }

    public Motion(int[][][] cells, int[][] axes, bool[] anchors, int[][] axes2)
    {
        this.cells = cells;
        this.axes = axes;
        this.axes2 = axes2;
        int n = cells.Length;
        offsets = new float[n];
        offsets2 = new float[n];
        removed = new bool[n];
        this.anchors = anchors != null ? (bool[])anchors.Clone() : null;
        min = new int[n][];
        max = new int[n][];
        lane = new int[n];
        lane2 = new int[n];
        int movable = 0;
        for(int i=0;i<n;i++)
        {
            if (this.anchors == null || !this.anchors[i]) movable++;
            lane[i]=Array.IndexOf(axes[i],1);
            int l2 = (axes2 != null && i < axes2.Length && axes2[i] != null) ? Array.IndexOf(axes2[i], 1) : -1;
            lane2[i] = (l2 >= 0 && l2 != lane[i]) ? l2 : -1;
            min[i]=(int[])cells[i][0].Clone();
            max[i]=(int[])cells[i][0].Clone();
            foreach(int[] cell in cells[i])
                for(int k=0;k<3;k++)
                {
                    min[i][k]=Math.Min(min[i][k],cell[k]);
                    max[i][k]=Math.Max(max[i][k],cell[k]);
                }
        }
        MovableCount = movable;
        Won = movable == 0;
    }

    public int Count => offsets.Length;
    public bool Fixed(int piece) => anchors != null && anchors[piece];
    public int AxisCount(int piece) => lane2[piece] >= 0 ? 2 : 1;
    public int AxisLane(int piece, int axisSlot) => axisSlot == 0 ? lane[piece] : lane2[piece];

    private Motion(Motion source)
    {
        cells = source.cells;
        axes = source.axes;
        axes2 = source.axes2;
        min=source.min; max=source.max; lane=source.lane; lane2=source.lane2;
        offsets = (float[])source.offsets.Clone();
        offsets2 = (float[])source.offsets2.Clone();
        removed = (bool[])source.removed.Clone();
        anchors = source.anchors;
        MovableCount = source.MovableCount;
        Won = source.Won;
    }

    public Motion Copy() => new Motion(this);

    public void ExportState(out float[] outOffsets, out float[] outOffsets2, out bool[] outRemoved)
    {
        outOffsets = (float[])offsets.Clone();
        outOffsets2 = (float[])offsets2.Clone();
        outRemoved = (bool[])removed.Clone();
    }

    public bool TryRestoreState(float[] savedOffsets, float[] savedOffsets2, bool[] savedRemoved)
    {
        int n = offsets.Length;
        if (savedOffsets == null || savedRemoved == null || savedOffsets.Length != n || savedRemoved.Length != n)
            return false;
        if (savedOffsets2 != null && savedOffsets2.Length != n)
            return false;

        for (int i = 0; i < n; i++)
        {
            float o1 = savedOffsets[i];
            float o2 = savedOffsets2 != null ? savedOffsets2[i] : 0f;
            if (float.IsNaN(o1) || float.IsInfinity(o1) || float.IsNaN(o2) || float.IsInfinity(o2))
                return false;
            if (Math.Abs(o1) > 64f || Math.Abs(o2) > 64f)
                return false;
            if (Fixed(i) && (savedRemoved[i] || Math.Abs(o1) > 0.0001f || Math.Abs(o2) > 0.0001f))
                return false;
            if (AxisCount(i) <= 1 && Math.Abs(o2) > 0.0001f)
                return false;
        }

        // Validate no overlap between remaining pieces before mutating live state.
        for (int a = 0; a < n; a++)
        {
            if (savedRemoved[a]) continue;
            for (int b = a + 1; b < n; b++)
            {
                if (savedRemoved[b]) continue;
                for (int ca = 0; ca < cells[a].Length; ca++)
                {
                    int[] va = cells[a][ca];
                    double ax = va[0] + (lane[a] == 0 ? savedOffsets[a] : (lane2[a] == 0 && savedOffsets2 != null ? savedOffsets2[a] : 0.0));
                    double ay = va[1] + (lane[a] == 1 ? savedOffsets[a] : (lane2[a] == 1 && savedOffsets2 != null ? savedOffsets2[a] : 0.0));
                    double az = va[2] + (lane[a] == 2 ? savedOffsets[a] : (lane2[a] == 2 && savedOffsets2 != null ? savedOffsets2[a] : 0.0));
                    for (int cb = 0; cb < cells[b].Length; cb++)
                    {
                        int[] vb = cells[b][cb];
                        double bx = vb[0] + (lane[b] == 0 ? savedOffsets[b] : (lane2[b] == 0 && savedOffsets2 != null ? savedOffsets2[b] : 0.0));
                        double by = vb[1] + (lane[b] == 1 ? savedOffsets[b] : (lane2[b] == 1 && savedOffsets2 != null ? savedOffsets2[b] : 0.0));
                        double bz = vb[2] + (lane[b] == 2 ? savedOffsets[b] : (lane2[b] == 2 && savedOffsets2 != null ? savedOffsets2[b] : 0.0));
                        if (Math.Abs(ax - bx) < 0.999 && Math.Abs(ay - by) < 0.999 && Math.Abs(az - bz) < 0.999)
                            return false;
                    }
                }
            }
        }

        bool allFreed = true;
        for (int i = 0; i < n; i++)
        {
            offsets[i] = savedOffsets[i];
            offsets2[i] = savedOffsets2 != null ? savedOffsets2[i] : 0f;
            removed[i] = savedRemoved[i];
            if (!Fixed(i) && !removed[i]) allFreed = false;
        }
        Won = allFreed;
        return true;
    }

    double Shift(int piece, int dim)
    {
        if (lane[piece] == dim) return offsets[piece];
        if (lane2[piece] == dim) return offsets2[piece];
        return 0.0;
    }

    public bool SharesLane(int piece, int other) => SharesLane(piece, 0, other);

    public bool SharesLane(int piece, int axisSlot, int other)
    {
        int k = AxisLane(piece, axisSlot);
        if (k < 0) return false;
        if (lane[other] != k && lane2[other] != k) return false;
        int u = (k + 1) % 3, v = (k + 2) % 3;
        double pu = Shift(piece, u), pv = Shift(piece, v);
        double qu = Shift(other, u), qv = Shift(other, v);
        foreach (var a in cells[piece])
            foreach (var b in cells[other])
                if (Math.Abs((b[u] + qu) - (a[u] + pu)) < 1.0 && Math.Abs((b[v] + qv) - (a[v] + pv)) < 1.0)
                    return true;
        return false;
    }

    public struct Contact
    {
        public readonly uint Blockers;
        public readonly float X, Y, Z;
        public Contact(uint blockers,double x,double y,double z)
        {
            Blockers=blockers; X=(float)x; Y=(float)y; Z=(float)z;
        }
    }

    public float Slide(int piece, float delta, out bool autoExit) =>
        Slide(piece, 0, delta, out autoExit, out _);

    public float Slide(int piece, float delta, out bool autoExit, out Contact contact) =>
        Slide(piece, 0, delta, out autoExit, out contact);

    public float Slide(int piece, int axisSlot, float delta, out bool autoExit) =>
        Slide(piece, axisSlot, delta, out autoExit, out _);

    public float Slide(int piece, int axisSlot, float delta, out bool autoExit, out Contact contact)
    {
        autoExit=false;
        contact=default(Contact);
        if (axisSlot < 0 || axisSlot >= AxisCount(piece)) return 0f;
        float current = Offset(piece, axisSlot);
        if(removed[piece] || Fixed(piece) || delta==0f || float.IsNaN(delta) || float.IsInfinity(delta))
            return current;

        int direction=delta>0f?1:-1;
        float exit=ExitTarget(piece,axisSlot,direction);
        float target=direction>0?Math.Min(exit,current+delta):Math.Max(exit,current+delta);
        float reached=SweepTarget(piece,axisSlot,current,target,out contact);
        if (axisSlot == 0) offsets[piece] = reached;
        else offsets2[piece] = reached;
        bool alreadyClear=direction>0?current>=Separation(piece,axisSlot,1):current<=Separation(piece,axisSlot,-1);
        autoExit=reached==exit || (alreadyClear && reached!=current);
        return reached;
    }

    public float Offset(int piece) => offsets[piece];
    public float Offset(int piece, int axisSlot) => axisSlot == 0 ? offsets[piece] : offsets2[piece];
    public bool Removed(int piece) => removed[piece];

    public float Move(int piece, float delta) => Move(piece, 0, delta);

    public float Move(int piece, int axisSlot, float delta)
    {
        float reached=Slide(piece,axisSlot,delta,out bool autoExit);
        if(autoExit) FinishExit(piece,axisSlot,delta>0f?1:-1);
        return reached;
    }

    public bool FinishExit(int piece, int direction) => FinishExit(piece, 0, direction);

    public bool FinishExit(int piece, int axisSlot, int direction)
    {
        if(axisSlot < 0 || axisSlot >= AxisCount(piece)) return false;
        float current = Offset(piece, axisSlot);
        if(removed[piece] || Fixed(piece) || direction==0 || (direction>0?
            current<Separation(piece,axisSlot,1):current>Separation(piece,axisSlot,-1)))return false;
        removed[piece]=true;
        bool allFreed = true;
        for (int i = 0; i < removed.Length; i++)
            if (!Fixed(i) && !removed[i]) { allFreed = false; break; }
        Won = allFreed;
        return true;
    }

    // The trailing face must clear the occupied axial slab. There's no stop at
    // the assembled position, and a nearer obstruction is handled by the sweep.
    double Separation(int piece, int axisSlot, int direction)
    {
        int k=AxisLane(piece,axisSlot);
        bool hasOther=false;
        double extreme=direction>0?double.NegativeInfinity:double.PositiveInfinity;
        for(int q=0;q<Count;q++)
        {
            if(q==piece || removed[q])continue;
            hasOther=true;
            double shift=Shift(q,k);
            extreme=direction>0?Math.Max(extreme,max[q][k]+shift):Math.Min(extreme,min[q][k]+shift);
        }
        if(!hasOther)return direction*.75;
        return direction>0?extreme-min[piece][k]+1.0:extreme-max[piece][k]-1.0;
    }

    public float ExitTarget(int piece, int direction) => ExitTarget(piece, 0, direction);

    public float ExitTarget(int piece, int axisSlot, int direction)
    {
        double boundary=Separation(piece,axisSlot,direction);
        float current=Offset(piece,axisSlot);
        if(direction>0 && boundary<=current)boundary=current+.125;
        if(direction<0 && boundary>=current)boundary=current-.125;
        return DirectedFloat(boundary,direction>0);
    }

    public bool CanSlide(int piece, int direction) => CanSlide(piece, 0, direction);

    public bool CanSlide(int piece, int axisSlot, int direction)
    {
        if(axisSlot < 0 || axisSlot >= AxisCount(piece) || removed[piece] || Fixed(piece) || direction==0)return false;
        float current=Offset(piece,axisSlot),target=ExitTarget(piece,axisSlot,direction);
        return Math.Abs(SweepTarget(piece,axisSlot,current,target,out _)-current)>.00001f;
    }

    public bool CanExit(int piece, int direction) => CanExit(piece, 0, direction);

    public bool CanExit(int piece, int axisSlot, int direction)
    {
        if(axisSlot < 0 || axisSlot >= AxisCount(piece) || removed[piece] || Fixed(piece) || direction==0)return false;
        float current=Offset(piece,axisSlot),target=ExitTarget(piece,axisSlot,direction);
        return SweepTarget(piece,axisSlot,current,target,out _)==target;
    }

    // Pure geometric query: returns true when a dragged piece has a 100% collision-free exit path
    // along (axisSlot, direction) AND has been pulled clearly past its interlocking teeth (or >= 1.20 units).
    // Never fires when CanExit is false (captive/partial moves remain completely protected).
    public bool ReadyForAutoExit(int piece, int axisSlot, int direction, float dragStartOffset, bool onRelease = false)
    {
        if (!CanExit(piece, axisSlot, direction)) return false;
        float cur = Offset(piece, axisSlot);
        float moved = (cur - dragStartOffset) * direction;
        float minDrag = onRelease ? 0.55f : 0.48f;
        if (moved < minDrag) return false;
        if (moved >= (onRelease ? 0.65f : 1.15f)) return true;

        int k = AxisLane(piece, axisSlot);
        int u = (k + 1) % 3;
        int v = (k + 2) % 3;
        double pu = Shift(piece, u), pv = Shift(piece, v);
        bool hasNeighbor = false;
        double extreme = direction > 0 ? double.NegativeInfinity : double.PositiveInfinity;
        for (int q = 0; q < Count; q++)
        {
            if (q == piece || removed[q]) continue;
            double qu = Shift(q, u), qv = Shift(q, v), qk = Shift(q, k);
            // Check whether piece q sits adjacent (within 1 unit transversely) to piece's sliding corridor
            bool nearCorridor = false;
            foreach (var a in cells[piece])
            {
                foreach (var b in cells[q])
                {
                    if (Math.Abs((b[u] + qu) - (a[u] + pu)) <= 1.05 && Math.Abs((b[v] + qv) - (a[v] + pv)) <= 1.05)
                    {
                        nearCorridor = true;
                        break;
                    }
                }
                if (nearCorridor) break;
            }
            if (!nearCorridor) continue;
            hasNeighbor = true;
            extreme = direction > 0 ? Math.Max(extreme, max[q][k] + qk) : Math.Min(extreme, min[q][k] + qk);
        }
        if (!hasNeighbor) return true;
        double toothClear = direction > 0 ? extreme - min[piece][k] + 0.12 : extreme - max[piece][k] - 0.12;
        return direction > 0 ? cur >= toothClear : cur <= toothClear;
    }

    private float SweepTarget(int piece, int axisSlot, float cur, float target, out Contact contact)
    {
        contact=default(Contact);
        if (target == cur) return cur;
        bool forward = target > cur;
        double limit = target;
        uint blockers=0;
        double x=0,y=0,z=0;

        int k = AxisLane(piece, axisSlot);
        int u = (k + 1) % 3;
        int v = (k + 2) % 3;
        double pu = Shift(piece, u);
        double pv = Shift(piece, v);

        for (int q = 0; q < cells.Length; q++)
        {
            if (q == piece || removed[q]) continue;
            double qu = Shift(q, u);
            double qv = Shift(q, v);
            double qk = Shift(q, k);
            foreach (int[] a in cells[piece])
            {
                foreach (int[] b in cells[q])
                {
                    double gu = (b[u] + qu) - (a[u] + pu);
                    double gv = (b[v] + qv) - (a[v] + pv);
                    if (Math.Abs(gu) >= 1.0 || Math.Abs(gv) >= 1.0) continue;

                    double center = (b[k] + qk) - a[k];
                    if (forward ? center < cur : center > cur) continue;
                    double face = forward ? Math.Max(cur,center-1.0) : Math.Min(cur,center+1.0);
                    bool closer = forward ? face < limit : face > limit;
                    if (closer)
                    {
                        limit=face;
                        blockers=0;
                        x=ContactCoordinate(0,k,a,b,piece,q,forward);
                        y=ContactCoordinate(1,k,a,b,piece,q,forward);
                        z=ContactCoordinate(2,k,a,b,piece,q,forward);
                    }
                    if (face==limit && limit!=(double)target && q<32) blockers|=1u<<q;
                }
            }
        }

        contact=new Contact(blockers,x,y,z);
        // Round a fractional contact toward the starting side. Rounding through
        // a face would make the next sweep begin microscopically overlapped.
        return DirectedFloat(limit,!forward);
    }

    static float DirectedFloat(double value,bool up)
    {
        float result=(float)value;
        if(up ? result>=value : result<=value)return result;
        if(result==0f)return up?float.Epsilon:-float.Epsilon;
        int bits=BitConverter.SingleToInt32Bits(result);
        return BitConverter.Int32BitsToSingle(bits+((result>0f)==up?1:-1));
    }

    double ContactCoordinate(int dimension,int moveAxis,int[] a,int[] b,int piece,int blocker,bool forward)
    {
        double blockerCenter=b[dimension]+Shift(blocker,dimension);
        return dimension==moveAxis ? blockerCenter+(forward ? -.5 : .5) :
            (a[dimension]+Shift(piece,dimension)+blockerCenter)*.5;
    }
}
