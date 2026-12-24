using System;

// All rail locks use Motion unchanged. The orrery has angular coordinates in quarter turns.
public sealed partial class MoonDrive
{
    readonly Motion rails;
    readonly float[] turns;
    bool escaped;

    public MoonDrive(Motion motion,string mode="")
    {
        this.mode=mode;
        rails=motion;
        if(mode=="echo")bank=new int[2*Count];
        if(IsEmanet)emanet=InitEmanet(mode);
        if(IsPinVault)vault=InitPinVault(mode);
        if(rails==null && !IsEmanet && !IsPinVault)turns=new float[5];
    }

    public MoonDrive Copy()
    {
        var copy=new MoonDrive(rails?.Copy(),mode);
        if(turns!=null)Array.Copy(turns,copy.turns,5);
        if(emanet!=null)Array.Copy(emanet,copy.emanet,emanet.Length);
        if(vault!=null)Array.Copy(vault,copy.vault,vault.Length);
        copy.escaped=escaped;
        if(bank!=null)Array.Copy(bank,copy.bank,bank.Length);
        copy.phase=phase;
        copy.axial=axial;
        return copy;
    }

    public int Count => IsEmanet?emanet.Length:IsPinVault?vault.Length:rails?.Count ?? 5;
    public int AxisCount(int i) => mode=="lift" || IsEmanet || IsPinVault?1:rails?.AxisCount(i) ?? 1;
    public bool Fixed(int i) => IsEmanet || IsPinVault?i==1:rails!=null ? rails.Fixed(i) : i==1;
    public bool Removed(int i) => rails!=null && mode!="auger" && !IsEmanet && !IsPinVault ? rails.Removed(i) : i==0 && escaped;
    public float Offset(int i,int slot=0) => IsEmanet?(slot==0?emanet[i]:0):IsPinVault?(slot==0?vault[i]:0):Turning(i,slot)?phase:mode=="auger" && i==0?axial:rails!=null ? rails.Offset(i,slot) : slot==0 ? turns[i] : 0;
    public bool Dial(int i) => turns!=null && i>=2;
    public bool Rotary(int i) => Dial(i) || IsEmanet && (i==2 || i==3);
    // The two outer bezels drive their inner neighbour in the opposite direction.
    public float Angle(int i) => IsEmanet?emanet[i]:turns[i]+(i==2?1:i==4?2:0)-(i<4?turns[i+1]:0);

    public float ExitTarget(int i,int slot,int dir) =>
        mode=="auger"?-6:IsEmanet || IsPinVault?-5:rails!=null ? rails.ExitTarget(i,slot,dir) : -5;

    public bool FinishExit(int i,int slot,int dir)
    {
        if(mode=="auger")
        {
            if(escaped || axial!=-6 || i!=0 || slot!=0 || dir!=-1)return false;
            return escaped=true;
        }
        if(IsEmanet)
        {
            if(escaped || emanet[0]!=-5 || i!=0 || slot!=0 || dir!=-1)return false;
            return escaped=true;
        }
        if(IsPinVault)
        {
            if(escaped || vault[0]!=-5 || i!=0 || slot!=0 || dir!=-1)return false;
            return escaped=true;
        }
        if(rails!=null)return rails.FinishExit(i,slot,dir);
        if(i!=0 || escaped || turns[0]>-5 || dir!=-1)return false;
        return escaped=true;
    }

    public bool CanExit(int i,int dir) => CanExit(i,0,dir);
    public bool CanExit(int i,int slot,int dir)
    {
        if(mode=="auger")return i==0 && slot==0 && dir<0 && !Removed(0) && GateLimit(dir,out _)==-6;
        if(IsEmanet)return i==0 && slot==0 && dir<0 && !escaped && EmanetUnlocked();
        if(IsPinVault)return i==0 && slot==0 && dir<0 && !escaped && PinVaultUnlocked();
        if(mode=="lift" && (i!=0 || slot!=0))return false;
        if(rails!=null)return rails.CanExit(i,slot,dir);
        return i==0 && !escaped && dir<0 && Limit(dir,out _)==-5;
    }

    public bool CanSlide(int i,int dir) => CanSlide(i,0,dir);
    public bool CanSlide(int i,int slot,int dir)
    {
        if(mode=="auger")return i==0 && !Removed(0) && (slot==1 ? FreeToTurn() : (GateLimit(dir,out _)-Offset(0))*dir>0);
        if(IsEmanet)return !escaped && slot==0 && EmanetCanSlide(i,dir);
        if(IsPinVault)return !escaped && slot==0 && PinVaultCanSlide(i,dir);
        if(mode=="echo" && i>=2)return CanStrike(i,dir,out _,false);
        if(mode=="lift" && Carrying(i))return (CarLimit(i,dir)-Offset(i))*dir>0;
        if(mode=="lift" && slot!=0)return false;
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
        exit=false;
        contact=default;
        if(escaped || i==1 || delta==0 || float.IsNaN(delta) || float.IsInfinity(delta))return Offset(i,slot);
        if(mode=="auger")return Screw(i,slot,delta,out exit,out contact);
        if(IsEmanet)return EmanetSlide(i,delta,out exit,out contact);
        if(IsPinVault)return PinVaultSlide(i,delta,out exit,out contact);
        if(mode=="echo" && i>=2)return Strike(i,delta,out contact);
        if(mode=="lift" && slot!=0)return Offset(i,slot);
        if(mode=="lift" && Carrying(i))return Carry(i,delta,out contact);
        if(rails!=null)return rails.Slide(i,slot,delta,out exit,out contact);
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
