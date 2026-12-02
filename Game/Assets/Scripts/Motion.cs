using System;

public sealed class Motion
{
    private readonly int[][][] cells;
    private readonly int[][] axes;
    private readonly int[][] min;
    private readonly int[][] max;
    private readonly int[] lane;
    private readonly float[] offsets;
    private readonly bool[] removed;
    private readonly bool[] anchors;
    public int MovableCount { get; private set; }
    public bool Won { get; private set; }

    public Motion(int[][][] cells, int[][] axes) : this(cells, axes, null) { }

    public Motion(int[][][] cells, int[][] axes, bool[] anchors)
    {
        this.cells = cells;
        this.axes = axes;
        int n = cells.Length;
        offsets = new float[n];
        removed = new bool[n];
        this.anchors = anchors != null ? (bool[])anchors.Clone() : null;
        min = new int[n][];
        max = new int[n][];
        lane = new int[n];
        int movable = 0;
        for(int i=0;i<n;i++)
        {
            if (this.anchors == null || !this.anchors[i]) movable++;
            lane[i]=Array.IndexOf(axes[i],1);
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

    private Motion(Motion source)
    {
        cells = source.cells;
        axes = source.axes;
        min=source.min; max=source.max; lane=source.lane;
        offsets = (float[])source.offsets.Clone();
        removed = (bool[])source.removed.Clone();
        anchors = source.anchors;
        MovableCount = source.MovableCount;
        Won = source.Won;
    }

    public Motion Copy() => new Motion(this);

    public bool SharesLane(int piece, int other)
    {
        int k = lane[piece];
        if (axes[other][k] != 1) return false;
        int u = (k + 1) % 3, v = (k + 2) % 3;
        foreach (var a in cells[piece])
            foreach (var b in cells[other])
                if (a[u] == b[u] && a[v] == b[v]) return true;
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
        Slide(piece,delta,out autoExit,out _);

    public float Slide(int piece, float delta, out bool autoExit,out Contact contact)
    {
        autoExit=false;
        contact=default(Contact);
        float current=offsets[piece];
        if(removed[piece] || Fixed(piece) || delta==0f || float.IsNaN(delta) || float.IsInfinity(delta))
            return current;

        int direction=delta>0f?1:-1;
        float exit=ExitTarget(piece,direction);
        float target=direction>0?Math.Min(exit,current+delta):Math.Max(exit,current+delta);
        float reached=SweepTarget(piece,current,target,out contact);
        offsets[piece]=reached;
        bool alreadyClear=direction>0?current>=Separation(piece,1):current<=Separation(piece,-1);
        autoExit=reached==exit || (alreadyClear && reached!=current);
        return reached;
    }

    public float Offset(int piece) => offsets[piece];
    public bool Removed(int piece) => removed[piece];

    public float Move(int piece,float delta)
    {
        float reached=Slide(piece,delta,out bool autoExit);
        if(autoExit) FinishExit(piece,delta>0f?1:-1);
        return reached;
    }

    public bool FinishExit(int piece,int direction)
    {
        if(removed[piece] || Fixed(piece) || direction==0 || (direction>0?
            offsets[piece]<Separation(piece,1):offsets[piece]>Separation(piece,-1)))return false;
        removed[piece]=true;
        bool allFreed = true;
        for (int i = 0; i < removed.Length; i++)
            if (!Fixed(i) && !removed[i]) { allFreed = false; break; }
        Won = allFreed;
        return true;
    }

    // The trailing face must clear the occupied axial slab. There's no stop at
    // the assembled position, and a nearer obstruction is handled by the sweep.
    double Separation(int piece,int direction)
    {
        int k=lane[piece];
        bool hasOther=false;
        double extreme=direction>0?double.NegativeInfinity:double.PositiveInfinity;
        for(int q=0;q<Count;q++)
        {
            if(q==piece || removed[q])continue;
            hasOther=true;
            double shift=lane[q]==k?offsets[q]:0.0;
            extreme=direction>0?Math.Max(extreme,max[q][k]+shift):Math.Min(extreme,min[q][k]+shift);
        }
        if(!hasOther)return direction*.75;
        return direction>0?extreme-min[piece][k]+1.0:extreme-max[piece][k]-1.0;
    }

    public float ExitTarget(int piece,int direction)
    {
        double boundary=Separation(piece,direction);
        float current=offsets[piece];
        if(direction>0 && boundary<=current)boundary=current+.125;
        if(direction<0 && boundary>=current)boundary=current-.125;
        return DirectedFloat(boundary,direction>0);
    }

    public bool CanSlide(int piece,int direction)
    {
        if(removed[piece] || Fixed(piece) || direction==0)return false;
        float current=offsets[piece],target=ExitTarget(piece,direction);
        return Math.Abs(SweepTarget(piece,current,target,out _)-current)>.00001f;
    }

    public bool CanExit(int piece,int direction)
    {
        if(removed[piece] || Fixed(piece) || direction==0)return false;
        float current=offsets[piece],target=ExitTarget(piece,direction);
        return SweepTarget(piece,current,target,out _)==target;
    }

    private float SweepTarget(int piece, float cur, float target,out Contact contact)
    {
        contact=default(Contact);
        if (target == cur) return cur;
        bool forward = target > cur;
        double limit = target;
        uint blockers=0;
        double x=0,y=0,z=0;

        int k = lane[piece];
        int u = (k + 1) % 3;
        int v = (k + 2) % 3;

        for (int q = 0; q < cells.Length; q++)
        {
            if (q == piece || removed[q]) continue;
            foreach (int[] a in cells[piece])
            {
                foreach (int[] b in cells[q])
                {
                    double otherOffset = offsets[q];
                    double gu = (b[u] - a[u]) + axes[q][u] * otherOffset;
                    double gv = (b[v] - a[v]) + axes[q][v] * otherOffset;
                    if (Math.Abs(gu) >= 1.0 || Math.Abs(gv) >= 1.0) continue;

                    double center = (b[k] - a[k]) + axes[q][k] * otherOffset;
                    if (forward ? center < cur : center > cur) continue;
                    double face = forward ? Math.Max(cur,center-1.0) : Math.Min(cur,center+1.0);
                    bool closer = forward ? face < limit : face > limit;
                    if (closer)
                    {
                        limit=face;
                        blockers=0;
                        x=ContactCoordinate(0,k,a,b,axes[q],otherOffset,forward);
                        y=ContactCoordinate(1,k,a,b,axes[q],otherOffset,forward);
                        z=ContactCoordinate(2,k,a,b,axes[q],otherOffset,forward);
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

    static double ContactCoordinate(int dimension,int moveAxis,int[] a,int[] b,int[] blockerAxis,
                                    double offset,bool forward)
    {
        double blockerCenter=b[dimension]+blockerAxis[dimension]*offset;
        return dimension==moveAxis ? blockerCenter+(forward ? -.5 : .5) :
            (a[dimension]+blockerCenter)*.5;
    }
}
