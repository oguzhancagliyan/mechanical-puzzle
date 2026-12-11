using System;

// All rail locks use Motion unchanged. The orrery has angular coordinates in quarter turns.
public sealed class MoonDrive
{
    readonly Motion rails;
    readonly float[] turns;
    bool escaped;

    public MoonDrive(Motion motion)
    {
        rails=motion;
        if(rails==null)turns=new float[5];
    }

    public MoonDrive Copy()
    {
        var copy=new MoonDrive(rails?.Copy());
        if(turns!=null)Array.Copy(turns,copy.turns,5);
        copy.escaped=escaped;
        return copy;
    }

    public int Count => rails?.Count ?? 5;
    public int AxisCount(int i) => rails?.AxisCount(i) ?? 1;
    public bool Fixed(int i) => rails!=null ? rails.Fixed(i) : i==1;
    public bool Removed(int i) => rails!=null ? rails.Removed(i) : i==0 && escaped;
    public float Offset(int i,int slot=0) => rails!=null ? rails.Offset(i,slot) : slot==0 ? turns[i] : 0;
    public bool Dial(int i) => turns!=null && i>=2;
    // The two outer bezels drive their inner neighbour in the opposite direction.
    public float Angle(int i) => turns[i]+(i==2?1:i==4?2:0)-(i<4?turns[i+1]:0);

    public float ExitTarget(int i,int slot,int dir) =>
        rails!=null ? rails.ExitTarget(i,slot,dir) : -5;

    public bool FinishExit(int i,int slot,int dir)
    {
        if(rails!=null)return rails.FinishExit(i,slot,dir);
        if(i!=0 || escaped || turns[0]>-5 || dir!=-1)return false;
        return escaped=true;
    }

    public bool CanExit(int i,int dir) => CanExit(i,0,dir);
    public bool CanExit(int i,int slot,int dir)
    {
        if(rails!=null)return rails.CanExit(i,slot,dir);
        return i==0 && !escaped && dir<0 && Limit(dir,out _)==-5;
    }

    public bool CanSlide(int i,int dir) => CanSlide(i,0,dir);
    public bool CanSlide(int i,int slot,int dir)
    {
        if(rails!=null)return rails.CanSlide(i,slot,dir);
        if(escaped || i==1)return false;
        return Dial(i) ? !Pinned(i) : (Limit(dir,out _)-turns[0])*dir>0;
    }

    // At stop d the 1x1 pin straddles band d-1. The inner corner clearance is
    // sqrt((n+.5)^2+.5^2) < n+.60, and the preceding band ends at n+.39.
    bool Pinned(int i)
    {
        float d=-turns[0];
        return d>i-1 && d<i+1 || i>2 && d>i-2 && d<i;
    }

    float Limit(int dir,out uint blocker)
    {
        blocker=dir>0?2u:0;
        float limit=dir>0?0:-5;
        for(int i=2;i<=4;i++)
        {
            if(Math.Abs(Angle(i)%4)<.001f)continue;
            int contact=dir<0?1-i:-1-i;
            if((contact-turns[0])*dir>=0 && (limit-contact)*dir>0)
            {
                limit=contact;
                blocker=1u<<i;
            }
        }
        return limit;
    }

    public float Slide(int i,int slot,float delta,out bool exit) => Slide(i,slot,delta,out exit,out _);
    public float Slide(int i,int slot,float delta,out bool exit,out Motion.Contact contact)
    {
        if(rails!=null)return rails.Slide(i,slot,delta,out exit,out contact);
        exit=false;
        contact=default;
        if(escaped || i==1 || delta==0 || float.IsNaN(delta) || float.IsInfinity(delta))return turns[i];
        if(Dial(i))
        {
            if(Pinned(i))contact=new Motion.Contact(1,1+turns[0],0,-1);
            else turns[i]+=delta;
        }
        else
        {
            float end=Limit(Math.Sign(delta),out uint blocker);
            float to=turns[0]+delta;
            turns[0]=delta>0?Math.Min(to,end):Math.Max(to,end);
            if(to!=turns[0])contact=new Motion.Contact(blocker,1+end,0,-1);
            exit=turns[0]==-5;
        }
        return turns[i];
    }

    public float Move(int i,int slot,float delta)
    {
        float at=Slide(i,slot,delta,out bool exit);
        if(exit)FinishExit(i,slot,Math.Sign(delta));
        return at;
    }
}
