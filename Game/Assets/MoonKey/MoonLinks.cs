using System;

// Supported joints for the third page. Regular slides still go through Motion.
public sealed partial class MoonDrive
{
    readonly string mode;
    readonly int[] bank;
    readonly float[] emanet;
    readonly float[] vault;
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

    // Seri X Composable Holding-Slot Pin Vault Engine (L46 yuva, L47 civi, L48 soket, L49 mengene, L50 hazne):
    // Pins (indices 2..2+PinCount-1): 0 = seated in lock, 1 = lifted UP (+Y) into Top Holding Tray (strict capacity!).
    // Plates (indices 2+PinCount..Count-1): 0 = blocking key, -1 = slid DOWN (-Y) clear!
    // Key (0): exits left (-5) when all Plates == -1 and required blocking Pin(s) == 1.
    public bool IsPinVault => mode=="yuva" || mode=="civi" || mode=="soket" || mode=="mengene" || mode=="hazne";
    public int VaultPinCount => mode=="yuva"?2 : (mode=="civi" || mode=="soket")?3 : 4;
    public int VaultPlateStart => 2 + VaultPinCount;
    public int VaultCapacity => (mode=="yuva" || mode=="soket") ? 1 : 2;
    public int VaultUsedSlots()
    {
        if(vault==null)return 0;
        int c=0;
        for(int i=2;i<VaultPlateStart;i++)if(vault[i]>.5f)c++;
        return c;
    }

    static float[] InitPinVault(string m)
    {
        if(m=="yuva")    return new float[5]; // key, frame, pA, pB, pl1
        if(m=="civi")    return new float[7]; // key, frame, pA, pB, pC, pl1, pl2
        if(m=="soket")   return new float[7]; // key, frame, pA, pB, pC, pl1, pl2
        if(m=="mengene") return new float[8]; // key, frame, pA, pB, pC, pD, pl1, pl2
        if(m=="hazne")   return new float[9]; // key, frame, pA, pB, pC, pD, pl1, pl2, pl3
        return new float[5];
    }

    bool PinParked(int pinIdx) => Math.Round(vault[pinIdx])==1;
    bool PlateClear(int plateIdx) => Math.Round(vault[plateIdx])==-1;

    bool PinExposed(int pinIdx, out uint blocker)
    {
        blocker=0;
        int p0=VaultPlateStart;
        if(mode=="soket")
        {
            if(pinIdx==3 && !PlateClear(p0)){blocker=1u<<p0;return false;}
            if(pinIdx==4 && !PlateClear(p0+1)){blocker=1u<<(p0+1);return false;}
        }
        else if(mode=="mengene" || mode=="hazne")
        {
            if(pinIdx==4 && !PlateClear(p0)){blocker=1u<<p0;return false;}
            if(pinIdx==5 && !PlateClear(p0+1)){blocker=1u<<(p0+1);return false;}
        }
        return true;
    }

    bool PlateFree(int plateIdx, out uint blocker)
    {
        blocker=0;
        int k=plateIdx-VaultPlateStart;
        if(mode=="yuva")
        {
            if(!PinParked(2)){blocker=1u<<2;return false;}
            return true;
        }
        if(mode=="civi")
        {
            if(k==0){ if(!PinParked(2)){blocker=1u<<2;return false;} if(!PinParked(3)){blocker=1u<<3;return false;} return true; }
            if(k==1){ if(!PinParked(3)){blocker=1u<<3;return false;} if(!PinParked(4)){blocker=1u<<4;return false;} return true; }
        }
        if(mode=="soket")
        {
            if(k==0){ if(!PinParked(2)){blocker=1u<<2;return false;} if(PinParked(3)){blocker=1u<<3;return false;} return true; }
            if(k==1){ if(!PinParked(3)){blocker=1u<<3;return false;} if(PinParked(4)){blocker=1u<<4;return false;} return true; }
        }
        if(mode=="mengene" || mode=="hazne")
        {
            if(k==0){ if(!PinParked(2)){blocker=1u<<2;return false;} if(!PinParked(3)){blocker=1u<<3;return false;} if(PinParked(4)){blocker=1u<<4;return false;} return true; }
            if(k==1){ if(!PinParked(3)){blocker=1u<<3;return false;} if(!PinParked(4)){blocker=1u<<4;return false;} if(PinParked(5)){blocker=1u<<5;return false;} return true; }
            if(k==2){ if(!PinParked(4)){blocker=1u<<4;return false;} if(!PinParked(5)){blocker=1u<<5;return false;} return true; }
        }
        return false;
    }

    public bool PinVaultUnlocked()
    {
        if(vault==null)return false;
        for(int pl=VaultPlateStart;pl<vault.Length;pl++)if(!PlateClear(pl))return false;
        if(mode=="yuva")    return PinParked(3);
        if(mode=="civi")    return PinParked(4);
        if(mode=="soket")   return PinParked(4);
        if(mode=="mengene") return PinParked(5) && PinParked(2);
        if(mode=="hazne")   return PinParked(5) && PinParked(2);
        return false;
    }

    bool PinVaultCanSlide(int i,int dir)
    {
        if(i==0)return PinVaultUnlocked() && (dir<0 ? vault[0]>-5 : vault[0]<0);
        if(vault[0]!=0)return false;
        if(i>=2 && i<VaultPlateStart)
        {
            if(!PinExposed(i,out _))return false;
            if(dir>0)return vault[i]<1 && (vault[i]>0 || VaultUsedSlots()<VaultCapacity);
            return vault[i]>0;
        }
        if(i>=VaultPlateStart && i<vault.Length)
        {
            if(!PlateFree(i,out _))return false;
            return dir<0 ? vault[i]>-1 : vault[i]<0;
        }
        return false;
    }

    float PinVaultSlide(int i,float delta,out bool exit,out Motion.Contact contact)
    {
        exit=false;
        contact=default;
        if(i==0)
        {
            if(!PinVaultUnlocked())
            {
                uint b=1u<<VaultPlateStart;
                for(int pl=VaultPlateStart;pl<vault.Length;pl++)if(!PlateClear(pl)){b=1u<<pl;break;}
                if(b==1u<<VaultPlateStart && PlateClear(VaultPlateStart))
                    b=(mode=="yuva")?(1u<<3):(mode=="civi"||mode=="soket")?(1u<<4):(!PinParked(5)?(1u<<5):(1u<<2));
                contact=new Motion.Contact(b,2,0,0);
                return vault[0];
            }
            float to=Math.Max(-5,Math.Min(0,vault[0]+delta));
            if(to!=vault[0]+delta && delta>0)contact=new Motion.Contact(1u<<1,4,0,0);
            vault[0]=to;
            exit=to==-5;
            return to;
        }
        if(vault[0]!=0){contact=new Motion.Contact(1u,0,0,0);return vault[i];}
        if(i>=2 && i<VaultPlateStart)
        {
            if(!PinExposed(i,out uint b)){contact=new Motion.Contact(b,0,0,-1);return vault[i];}
            if(delta>0 && vault[i]==0 && VaultUsedSlots()>=VaultCapacity)
            {
                uint parked=0;
                for(int p=2;p<VaultPlateStart;p++)if(vault[p]>.5f)parked|=1u<<p;
                contact=new Motion.Contact(parked!=0?parked:1u<<1,0,3,-2);
                return vault[i];
            }
            float to=Math.Max(0,Math.Min(1,vault[i]+delta));
            if(to!=vault[i]+delta)contact=new Motion.Contact(1u<<1,0,0,-2);
            vault[i]=to;
            return to;
        }
        if(i>=VaultPlateStart && i<vault.Length)
        {
            if(!PlateFree(i,out uint b)){contact=new Motion.Contact(b,0,0,-2);return vault[i];}
            float to=Math.Max(-1,Math.Min(0,vault[i]+delta));
            if(to!=vault[i]+delta)contact=new Motion.Contact(1u<<1,0,0,-1);
            vault[i]=to;
            return to;
        }
        return 0;
    }
}
