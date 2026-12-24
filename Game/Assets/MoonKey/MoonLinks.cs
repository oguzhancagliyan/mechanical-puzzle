using System;

// Supported joints for the third page. Regular slides still go through Motion.
public sealed partial class MoonDrive
{
    readonly string mode;
    readonly int[] bank;
    float phase, axial;

    // A rocker flips itself and its immediate neighbours. Choose each neighbour's
    // direction at the detent and retain it through a mid-stroke reversal.
    bool CanStrike(int i,int dir,out Motion.Contact contact,bool report=true)
    {
        contact=default;
        for(int j=Math.Max(2,i-1);j<=Math.Min(Count-1,i+1);j++)
        {
            int sign=j==i?dir:rails.CanSlide(j,1)?1:-1;
            if(rails.CanSlide(j,sign))continue;
            if(!report)return false;
            var probe=rails.Copy();
            probe.Slide(j,sign,out _,out contact);
            return false;
        }
        return true;
    }

    float Strike(int i,float delta,out Motion.Contact contact)
    {
        contact=default;
        float start=Offset(i);
        int dir=Math.Sign(delta);
        int lo=Math.Max(2,i-1),hi=Math.Min(Count-1,i+1);
        if(start==Math.Round(start))
        {
            if(!CanStrike(i,dir,out contact))return start;
            // Store slope and intercept once. Summing frame deltas can leave a
            // raised neighbour a fraction below its physical stop.
            for(int j=lo;j<=hi;j++)
            {
                bank[j]=(rails.CanSlide(j,1)?1:-1)*dir;
                bank[j+Count]=(int)Offset(j)-bank[j]*(int)start;
            }
        }
        float at=rails.Slide(i,delta,out _,out contact);
        for(int j=lo;j<=hi;j++)if(j!=i)
        {
            float target=bank[j+Count]+at*bank[j];
            rails.Slide(j,target-Offset(j),out _);
        }
        return at;
    }

    public bool Carrying(int i)
    {
        if(mode!="lift" || i<2 || Removed(0))return false;
        return Offset(0)==(i==2?-2:-4) && Offset(0,1)==Offset(i)+(i==2?0:2);
    }

    static int CarLimit(int i,int dir) => i==2 ? (dir<0?0:2) : (dir<0?-3:0);

    // In a pocket the car and the key are one assembly. There are no internal
    // obstacles along the shaft. Validate the joint pose before committing it.
    float Carry(int i,float delta,out Motion.Contact contact)
    {
        contact=default;
        float start=Offset(i);
        float to=Math.Max(CarLimit(i,-1),Math.Min(CarLimit(i,1),start+delta));
        if(start+delta!=to)contact=new Motion.Contact(2,0,0,0);
        if(start==to)return start;
        rails.ExportState(out var x,out var y,out var removed);
        x[i]=to;
        y[0]=to+(i==2?0:2);
        return rails.TryRestoreState(x,y,removed)?to:start;
    }

    // Three split collars at x=3,1,-1. A 90-degree twist is possible only in
    // the open space between collars. The central shaft fits at all angles.
    public bool Turning(int i,int slot) => mode=="auger" && i==0 && slot==1;
    bool FreeToTurn() => Offset(0)%2==0;

    float GateLimit(int dir,out uint blocker)
    {
        float d=-Offset(0);
        float limit=dir>0?0:-6;
        blocker=dir>0?2u:0;
        for(int index=1;index<=3;index++)
        {
            int opening=index==1?1:index==2?3:0;
            if((phase-opening)%4==0)continue;
            float stop=-(2*index-1)-dir;
            if((stop+d)*dir>=0 && (limit-stop)*dir>0)
            {
                limit=stop;
                blocker=1u<<(index+1);
            }
        }
        return limit;
    }

    float Screw(int i,int slot,float delta,out bool exit,out Motion.Contact contact)
    {
        exit=false;
        contact=default;
        if(i!=0 || Removed(0))return Offset(i,slot);
        if(slot==1)
        {
            if(FreeToTurn())phase+=delta;
            else contact=new Motion.Contact(1u<<(2+(int)(-Offset(0)/2)),0,0,0);
            return phase;
        }
        int dir=Math.Sign(delta);
        float stop=GateLimit(dir,out uint blocker);
        float travel=dir*Math.Min(Math.Abs(delta),Math.Abs(stop-Offset(0)));
        if(delta!=travel)contact=new Motion.Contact(blocker,4+stop,0,0);
        axial+=travel;
        exit=axial==-6;
        return axial;
    }
}
