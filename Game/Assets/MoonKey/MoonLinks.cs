using System;

// Supported joints for the third page. Regular slides still go through Motion.
public sealed partial class MoonDrive
{
    readonly string mode;
    readonly int[] bank;
    readonly float[] emanet;
    float phase, axial;

    // Counterweight carriages (Seri XIV · Karşı Ağırlık): pieces 2 & 3 hang from opposite sides
    // of a twin-pulley brass chain so pulling either carriage raises its partner equally.
    bool IsCounterweight => mode=="makara" || mode=="denge" || mode=="kefe" || mode=="askida" || mode=="kantar"
        || mode=="kefekemer" || mode=="salkim" || mode=="dengekapi" || mode=="salinim" || mode=="terazitac"
        || mode=="rasat" || mode=="goktasi" || mode=="yildiztaci" || mode=="yuzuncuay";
    public bool Paired(int i) => IsCounterweight && (i==2 || i==3);
    bool FreePair(int i,int dir) => rails!=null && rails.CanSlide(i,dir) && rails.CanSlide(5-i,-dir);

    float Pair(int i,float delta,out Motion.Contact contact)
    {
        int j=5-i;
        float xi=rails.Offset(i), xj=rails.Offset(j);
        var pa=rails.Copy();
        float a=pa.Slide(i,delta,out _,out var ca);
        var pb=rails.Copy();
        float b=pb.Slide(j,-delta,out _,out var cb);
        float di=a-xi, dj=b-xj;
        bool first=Math.Abs(di)<=Math.Abs(dj);
        contact=first?ca:cb;
        float step=(first?Math.Abs(di):Math.Abs(dj))*Math.Sign(delta);
        if(step==0)return xi;
        rails.Slide(j,-step,out _);
        return rails.Slide(i,step,out _);
    }

    // Supported joints for the third page. Regular slides still go through Motion.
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

    // Seri IX Composable Emanet Engine (L41 emanet, L42 nobet, L43 iskele, L44 medcezir, L45 sedef):
    // Pieces: 0=Key, 1=Housing, 2=LeftDial, 3=RightDial, 4=Pearl, optional Pin & Bridge.
    public bool IsEmanet => mode=="emanet" || mode=="nobet" || mode=="iskele" || mode=="medcezir" || mode=="sedef";
    public bool HasEmanetPin => mode=="nobet" || mode=="medcezir" || mode=="sedef";
    public bool HasEmanetBridge => mode=="iskele" || mode=="medcezir" || mode=="sedef";
    public int EmanetPinPiece => HasEmanetPin ? 5 : -1;
    public int EmanetBridgePiece => mode=="iskele" ? 5 : (mode=="medcezir" || mode=="sedef") ? 6 : -1;
    bool EmanetCoupled => mode=="sedef";

    static float[] InitEmanet(string m)
    {
        if(m=="emanet")   return new float[]{0,0,1,3,0};
        if(m=="nobet")    return new float[]{0,0,1,3,0,1};
        if(m=="iskele")   return new float[]{0,0,1,3,0,0};
        if(m=="medcezir") return new float[]{0,0,1,3,0,1,0};
        if(m=="sedef")    return new float[]{0,0,2,1,0,0,0};
        return new float[]{0,0,1,3,0};
    }

    bool BridgeClosed() => HasEmanetBridge && Math.Round(emanet[EmanetBridgePiece])==1;
    int PinPos() => HasEmanetPin ? (int)Math.Round(emanet[EmanetPinPiece]) : -1;

    public bool EmanetAligned() =>
        emanet!=null && (((int)Math.Round(emanet[2])&3)==0) && (((int)Math.Round(emanet[3])&3)==2);

    public bool EmanetCanTransferNow() =>
        EmanetAligned() && (!HasEmanetBridge || BridgeClosed());

    public bool EmanetUnlocked()
    {
        if(emanet==null || Math.Round(emanet[4])!=1 || (((int)Math.Round(emanet[3])&3)!=0))return false;
        if(HasEmanetBridge && BridgeClosed())return false;
        if(EmanetCoupled && (((int)Math.Round(emanet[2])&3)!=0))return false;
        return true;
    }

    bool DialFree(int i)
    {
        if(emanet[0]!=0)return false;
        if(BridgeClosed())return false;
        if(HasEmanetPin)
        {
            int pin=PinPos();
            // pin==0 (LEFT): locks Left Dial A, frees Right Dial B
            // pin==1 (RIGHT): locks Right Dial B (or couples both in sedef), frees Left Dial A
            if(i==2 && pin==0)return false;
            if(i==3 && pin==1)return false;
        }
        return true;
    }

    bool EmanetCanSlide(int i,int dir)
    {
        if(i==2 || i==3)return DialFree(i);
        if(i==4)return emanet[0]==0 && EmanetCanTransferNow() && (dir>0 ? emanet[4]<1 : emanet[4]>0);
        if(i==EmanetPinPiece)return emanet[0]==0 && !BridgeClosed() && (dir>0 ? emanet[i]<1 : emanet[i]>0);
        if(i==EmanetBridgePiece)return emanet[0]==0 && (dir>0 ? emanet[i]<1 : emanet[i]>0);
        if(i==0)return EmanetUnlocked() && (dir<0 ? emanet[0]>-5 : emanet[0]<0);
        return false;
    }

    float EmanetSlide(int i,float delta,out bool exit,out Motion.Contact contact)
    {
        exit=false;
        contact=default;
        if(i==2 || i==3)
        {
            if(!DialFree(i))
            {
                uint b=emanet[0]!=0?1u:BridgeClosed()?(1u<<EmanetBridgePiece):(1u<<EmanetPinPiece);
                contact=new Motion.Contact(b,0,0,-1);
                return emanet[i];
            }
            emanet[i]+=delta;
            if(EmanetCoupled && i==2 && PinPos()==1)emanet[3]-=delta;
            return emanet[i];
        }
        if(i==4)
        {
            if(emanet[0]!=0 || !EmanetCanTransferNow())
            {
                uint blocker=emanet[0]!=0?1u:!EmanetAligned()
                    ?((((int)Math.Round(emanet[2])&3)!=0)?(1u<<2):(1u<<3))
                    :(1u<<EmanetBridgePiece);
                contact=new Motion.Contact(blocker,0,0,-1);
                return emanet[4];
            }
            float to=Math.Max(0,Math.Min(1,emanet[4]+delta));
            if(to!=emanet[4]+delta)contact=new Motion.Contact(delta>0?(1u<<3):(1u<<2),0,0,-1);
            emanet[4]=to;
            return to;
        }
        if(i==EmanetPinPiece)
        {
            if(emanet[0]!=0 || BridgeClosed())
            {
                contact=new Motion.Contact(emanet[0]!=0?1u:(1u<<EmanetBridgePiece),0,2,-2);
                return emanet[i];
            }
            float to=Math.Max(0,Math.Min(1,emanet[i]+delta));
            if(to!=emanet[i]+delta)contact=new Motion.Contact(1u<<1,0,2,-2);
            emanet[i]=to;
            return to;
        }
        if(i==EmanetBridgePiece)
        {
            if(emanet[0]!=0){contact=new Motion.Contact(1u,0,-2,-2);return emanet[i];}
            float to=Math.Max(0,Math.Min(1,emanet[i]+delta));
            if(to!=emanet[i]+delta)contact=new Motion.Contact(1u<<1,0,-2,-2);
            emanet[i]=to;
            return to;
        }
        if(i==0)
        {
            if(!EmanetUnlocked())
            {
                uint b=BridgeClosed()?(1u<<EmanetBridgePiece):(1u<<4);
                contact=new Motion.Contact(b,3,0,0);
                return emanet[0];
            }
            float to=Math.Max(-5,Math.Min(0,emanet[0]+delta));
            if(to!=emanet[0]+delta && delta>0)contact=new Motion.Contact(1u<<1,4,0,0);
            emanet[0]=to;
            exit=to==-5;
            return to;
        }
        return 0;
    }
}
