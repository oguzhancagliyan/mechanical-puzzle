using UnityEngine;

public sealed partial class MoonGame
{
    readonly Color white=StudioArt.Hex("FFF9F4"), gold=StudioArt.Hex("FFD673"),
        lilac=StudioArt.Hex("CCC6EB"), ink=StudioArt.Hex("241C40"), panel=StudioArt.Hex("332950");
    Font regular,bold;
    GUIStyle style;
    float scale,left,right,top,bottom,mid,screenW,screenH,safeBottomY,dockTop;
    Rect levels,sound,undo,reset,help,recenter,advance;
    Rect[] rows;
    Rect previousPage,nextPage;
    int page;
    const int PageSize=5;
    string chapterLabel,winCaption;

    void SetupHud()
    {
        rows=new Rect[PageSize];
        regular=Resources.Load<Font>("Type/Barlow-Regular");
        bold=Resources.Load<Font>("Type/Barlow-SemiBold");
        Layout();
    }

    void Layout()
    {
        var safe=Screen.safeArea;
        scale=Mathf.Min(safe.width/390f,safe.height/715f);
        screenW=Screen.width/scale;
        screenH=Screen.height/scale;
        mid=safe.center.x/scale;
        left=mid-174;
        right=mid+174;
        top=(Screen.height-safe.yMax)/scale+14;
        safeBottomY=(Screen.height-safe.yMin)/scale;
        dockTop=safeBottomY-66f;
        bottom=safeBottomY-18;
        levels=new Rect(left,top,46,46);
        sound=new Rect(right-46,top,46,46);
        undo=new Rect(left,bottom-66,65,65);
        reset=new Rect(left+76,bottom-66,65,65);
        recenter=new Rect(left+152,bottom-66,65,65);
        help=new Rect(right-118,bottom-66,118,65);
        advance=new Rect(mid-139,bottom-100,278,60);
        for(int i=0;i<rows.Length;i++)rows[i]=new Rect(mid-151,(top+bottom)*.5f-50-(rows.Length-2)*38+i*76,302,64);
        previousPage=new Rect(mid-157,rows[0].y-67,54,50);
        nextPage=new Rect(mid+103,rows[0].y-67,54,50);
    }

    Vector2 GuiPoint(Vector2 p) => new Vector2(p.x,Screen.height-p.y)/scale;

    bool ActionAt(Vector2 p)
    {
        if(HandleModalTap(p))return true;
        if(screen!=ScreenKind.Play)return Browse(p);
        if(levels.Contains(p)){OpenPicker();return true;}
        if(sound.Contains(p)){OpenSettings();return true;}
        if(Won)
        {
            if(advance.Contains(p))
            {
                if(nextLock<0)OpenCollection();
                else TryStartLevelWithEconomy(nextLock);
            }
            else if(new Rect(mid-100,bottom-39,200,48).Contains(p))TryStartLevelWithEconomy(chapter,true);
            else if(reward.Contains(p))Inspect(chapter);
            return true;
        }
        if(undo.Contains(p))Undo();
        else if(reset.Contains(p))RequestRestart();
        else if(recenter.Contains(p)){ResetCamera();Play(pick);}
        else if(help.Contains(p))Suggest();
        else return false;
        return true;
    }

    Vector2 ArrowPosition(int dir,int lane)
    {
        var axis=Project(selected,lane);
        var d=new Vector2(axis.x,-axis.y).normalized*dir;
        var body=bodies[selected];
        Vector3 pivot=body.bounds.center;
        float reach=selected==0?1.65f:selected==4?1.8f:2.4f;
        if(motor.Dial(selected))
        {
            pivot=new Vector3(1,selected,-1.46f);
            reach=1.45f;
        }
        else if(Emanet)
        {
            if(selected==0){pivot=body.transform.position+Vector3.left*4;reach=1.4f;}
            else if(selected==2 || selected==3){pivot=new Vector3(selected==2?-1f:2f,1.5f,-1.5f);reach=1.35f;}
            else if(selected==motor.EmanetPinPiece){pivot=body.bounds.center+Vector3.up*.5f;reach=1.3f;}
            else if(selected==motor.EmanetBridgePiece){pivot=body.bounds.center;reach=1.3f;}
            else {pivot=body.bounds.center;reach=1.25f;}
        }
        else if(PocketLock || Gezgin || ArchLock || SideArch || Counterweight || JanusLock || KnotLock)
        {
            if(selected==0){pivot=body.transform.position+Vector3.left*4;reach=1.4f;}
            else {pivot=body.bounds.center;reach=1.35f;}
        }
        else if(chapter>=15)
        {
            reach=1.45f;
            if(selected==0)
            {
                if(level.id=="pusula" || level.id=="firtina" || level.id=="safak" || level.id=="mercek")
                {
                    pivot=body.transform.position+new Vector3(4,0,-2);
                    reach=1.22f;
                }
                else if(level.id=="dolunay")
                {
                    pivot=body.transform.position+new Vector3(6,0,-2);
                    reach=1.22f;
                }
                else if(level.id=="mercan" || level.id=="cini")
                {
                    pivot=body.transform.position+new Vector3(3,0,-2);
                    reach=1.22f;
                }
                else if(level.id=="saat" || level.id=="terazi")
                {
                    pivot=body.transform.position+new Vector3(4,0,0);
                    reach=1.35f;
                }
                else if(level.id=="can")
                {
                    pivot=body.transform.position+new Vector3(2,0,-1.5f);
                    reach=1.35f;
                }
                else
                {
                    pivot=body.transform.position+Vector3.left*3;
                    reach=1.65f;
                }
            }
            else if(RearLock && selected>1)
            {
                pivot.z=1;
                reach=1.55f;
            }
            else if(level.id=="kubbe" && selected>=2 && selected<=4)
            {
                pivot.z=-1;
                reach=2.6f;
            }
            else if((RemovableWedge || DawnFinale) && selected==2)
            {
                float px=level.id=="koz"?1.5f:level.id=="dolunay"?2.5f:level.id=="safak"?.5f:0f;
                pivot=body.transform.position+new Vector3(px,3.5f,-1.5f);
                reach=1.6f;
            }
            else reach=1.55f;
        }
        else if(chapter>=10)
        {
            reach=1.45f;
            if(selected==0)
            {
                var local=Auger ? (lane==1?new Vector3(-3,0,0):new Vector3(4,0,0)) :
                    new Vector3(Echo?5:Cocoon?2:4,0,Duet?0:-1);
                pivot=body.transform.position+local;
                reach=Auger && lane==1?2.15f:1.22f;
            }
            else if(Echo)reach=1.9f;
            else if(Lift)reach=2.05f;
        }
        else if(chapter>=5)
        {
            if(selected==0)
            {
                pivot=body.transform.position+new Vector3(Orrery?1:Lantern?4:Mosaic?3:2,0,-1);
                reach=1.22f;
            }
            else if(Twins && selected==2)
            {
                pivot=body.transform.position+new Vector3(1,4,-2);
                reach=1.65f;
            }
            else if(Lantern)
            {
                pivot.z=-1;
                reach=3.1f;
            }
            else reach=1.34f;
        }
        else if(Maze)
        {
            if(selected==0)pivot=body.transform.position+new Vector3(4,0,-2);
            reach=selected==0?1.25f:1.65f;
        }
        else if(Shuttle)
        {
            pivot=body.transform.position+(selected==0?new Vector3(4,0,-1):new Vector3(1,0,-1));
            reach=selected==0?1.2f:2.85f;
        }
        else if(RearLock && selected!=0)
        {
            pivot.z=1;
            reach=selected==3?1.2f:1.85f;
        }
        else if(selected==0)pivot=body.transform.position+Vector3.left*3;
        else if(selected==4)pivot=body.transform.position+new Vector3(0,-2,-2);
        else pivot=body.transform.position+new Vector3(selected==2?1:-1,.5f,-1);
        var pos=GuiPoint(lens.WorldToScreenPoint(pivot));
        float length=reach*axis.magnitude/scale;
        pos+=d*Mathf.Max(34,length);
        return new Vector2(Mathf.Clamp(pos.x,left+11,right-11),Mathf.Clamp(pos.y,top+173,bottom-156));
    }

    bool VisibleArrow(int dir,int lane)
    {
        if(selected<0 || turning || Won || animating>=0 || held && moved)return false;
        if(RearLock && selected>1 && !AtBack)return false;
        if(hinted)return lane==hint.Slot && (hint.Target-motor.Offset(selected,lane))*dir>0;
        return motor.CanSlide(selected,lane,dir);
    }

    int ArrowAt(Vector2 p,out int lane)
    {
        lane=0;
        if(selected<0)return 0;
        float nearest=26;
        int result=0;
        for(int l=0;l<motor.AxisCount(selected);l++)
        for(int dir=-1;dir<=1;dir+=2)
        {
            if(!VisibleArrow(dir,l))continue;
            float distance=Vector2.Distance(p,ArrowPosition(dir,l));
            if(distance>=nearest)continue;
            nearest=distance;
            lane=l;
            result=dir;
        }
        return result;
    }

    static void Box(Rect rect,Color color,float radius=0)
    {
        GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    static void Dot(Vector2 p,float r,Color color) =>
        Box(new Rect(p.x-r,p.y-r,r*2,r*2),color,r);

    static void Stroke(Vector2 a,Vector2 b,float weight,Color color)
    {
        var v=b-a;
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg),Vector3.one);
        Box(new Rect(-weight/2,-weight/2,v.magnitude+weight,weight),color,weight/2);
        GUI.matrix=old;
    }

    static void Arc(Vector2 c,float radius,float start,float end,float weight,Color color)
    {
        Vector2 prev=default;
        for(int i=0;i<=24;i++)
        {
            float a=Mathf.Lerp(start,end,i/24f)*Mathf.Deg2Rad;
            var v=c+radius*new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            if(i>0)Stroke(prev,v,weight,color);
            prev=v;
        }
    }
    static void Pointer(Vector2 c,Vector2 d,float size,Color color)
    {
        Vector2 n=new Vector2(-d.y,d.x);
        Stroke(c-d*size,c+d*size,2.5f,color);
        Stroke(c+d*size,c+(d*.18f+n*.8f)*size,2.5f,color);
        Stroke(c+d*size,c+(d*.18f-n*.8f)*size,2.5f,color);
    }
    void Label(float x,float y,float width,float height,string text,int size,Color color,bool heavy=true,Font face=null,bool wrap=false)
    {
        style.font=face?face:heavy?bold:regular;
        style.fontSize=Mathf.RoundToInt(scale*size);
        style.normal.textColor=color;
        style.wordWrap=wrap;
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        GUI.Label(new Rect(x*scale,y*scale,width*scale,height*scale),text,style);
        GUI.matrix=matrix;
        style.wordWrap=false;
    }

    void Button(Rect r,bool bright=false)
    {
        if(ShowcasePlay)
        {
            float radius=r.height*.4f;
            Box(new Rect(r.x,r.y+3,r.width,r.height),bright?new Color(.43f,.181f,.031f):new Color(0,0,.04f,.6f),radius);
            Box(r,bright?new Color(1,.91f,.57f):new Color(1,.81f,.46f,.55f),radius);
            Box(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),
                bright?new Color(1,.66f,.216f):new Color(.009f,.025f,.082f),radius-1);
            return;
        }
        Box(new Rect(r.x,r.y+3,r.width,r.height),bright?StudioArt.Hex("D99B37"):new Color(.03f,.02f,.1f,.44f),r.height*.42f);
        Box(r,bright?gold:new Color(.91f,.89f,1,.11f),r.height*.42f);
    }

    void Star(Vector2 c,float r,Color color)
    {
        for(int i=-6;i<=6;i++)
        {
            float w=Mathf.Pow(1-Mathf.Abs(i/7f),2)*r;
            Box(new Rect(c.x-w,c.y+r*i/7f-r/14,2*w,r/7+.3f),color);
        }
    }

    void Header()
    {
        Button(levels);
        SettingsIcon();
        GridIcon(levels.center);
        DrawTitle();
    }

    void SettingsIcon()
    {
        Button(sound);
        var c=sound.center;
        Arc(c,7.2f,0,360,2.2f,white);
        Dot(c,2.7f,white);
        for(int i=0;i<8;i++)
        {
            float a=i*45f*Mathf.Deg2Rad;
            var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            Stroke(c+dir*7.2f,c+dir*10.4f,2.3f,white);
        }
    }

    void SoundIcon()
    {
        SettingsIcon();
    }

    void DrawTitle()
    {
        float y=top+23;
        bool boss=IsMasterLevel(chapter);
        Star(new Vector2(mid-(boss?72:59),y),5,gold);
        Star(new Vector2(mid+(boss?72:59),y),5,gold);
        Label(mid-66,y-14,132,28,boss?MoonLoc.T("USTA · ","MASTER · ")+chapterLabel:chapterLabel,13,boss?new Color(.88f,.74f,1f):gold);
        if(ShowcasePlay)
        {
            float sx=boss?84:70, ex=boss?106:95;
            Stroke(new Vector2(mid-ex,y),new Vector2(mid-sx,y),1,gold);
            Stroke(new Vector2(mid+ex,y),new Vector2(mid+sx,y),1,gold);
            Label(left,top+48,348,64,Won?MoonLoc.T("Kilit açıldı!","Unlocked!"):CurrentLockTitle(),48,white,true,dawnTitle);
        }
        else Label(left,top+59,348,54,Won?MoonLoc.T("Kilit açıldı!","Unlocked!"):CurrentLockTitle(),42,white);
        Label(left,top+115,348,28,Won?winCaption:MoonLoc.T("Altın anahtarı çıkar.","Free the golden key."),19,lilac,false);
    }

    void Controls()
    {
        Button(undo);Button(reset);Button(recenter);Button(help,true);
        var c=undo.center;
        var color=history.Count>0?white:new Color(1,1,1,.35f);
        Arc(c+new Vector2(3,1),8,-90,90,2.5f,color);
        Stroke(c+new Vector2(3,-7),c+new Vector2(-9,-7),2.5f,color);
        Stroke(c+new Vector2(-9,-7),c+new Vector2(-4,-12),2.5f,color);
        Stroke(c+new Vector2(-9,-7),c+new Vector2(-4,-2),2.5f,color);
        Stroke(c+new Vector2(3,9),c+new Vector2(-3,9),2.5f,color);
        c=reset.center;
        Arc(c,10,-137,149,2.3f,white);
        Stroke(c+new Vector2(-8,-7),c+new Vector2(-8,-14),2.3f,white);
        Stroke(c+new Vector2(-8,-7),c+new Vector2(-1,-7),2.3f,white);
        c=recenter.center;
        for(int i=0;i<4;i++)
        {
            float x=i%2==0?-1:1,y=i<2?-1:1;
            var p=c+new Vector2(10*x,10*y);
            Stroke(p,p-Vector2.right*x*5,2.1f,white);
            Stroke(p,p-Vector2.up*y*5,2.1f,white);
        }
        Dot(c,3.6f,white);
        c=help.center+new Vector2(-36,-2);
        Arc(c,7.5f,132,408,2,ink);
        Stroke(c+new Vector2(-3.5f,8.5f),c+new Vector2(3.5f,8.5f),2,ink);
        Stroke(c+new Vector2(-2,12),c+new Vector2(2,12),2,ink);
        string hintCount = masterPack ? "∞" : attemptHintsLeft > 0 ? attemptHintsLeft.ToString() : "+" + HintRefillCount;
        Label(help.x+34,help.y,54,65,MoonLoc.T("İpucu","Hint"),16,ink);
        var hBadge=new Rect(help.xMax-30,help.center.y-11,22,22);
        Box(hBadge,attemptHintsLeft>0 || masterPack ? new Color(.14f,.10f,.26f,.92f) : new Color(.56f,.16f,.22f,.94f),11);
        Label(hBadge.x,hBadge.y,hBadge.width,hBadge.height,hintCount,11,gold);
    }

    void DrawCounterweightChain()
    {
        if(!Counterweight || bodies.Count<4 || !lens)return;
        Vector3 wL=bodies[2].bounds.center+Vector3.up*.9f;
        Vector3 wR=bodies[3].bounds.center+Vector3.up*.9f;
        Vector3 pL=new Vector3(0f,3.35f,-1f);
        Vector3 pR=new Vector3(3f,3.35f,-1f);
        Vector2 gL=GuiPoint(lens.WorldToScreenPoint(wL));
        Vector2 gR=GuiPoint(lens.WorldToScreenPoint(wR));
        Vector2 tL=GuiPoint(lens.WorldToScreenPoint(pL));
        Vector2 tR=GuiPoint(lens.WorldToScreenPoint(pR));
        var chainCol=new Color(.96f,.85f,.54f,.88f);
        var shadowCol=new Color(.08f,.05f,.16f,.65f);
        Stroke(gL+Vector2.up*1.5f,tL+Vector2.up*1.5f,3.6f,shadowCol);
        Stroke(tL+Vector2.up*1.5f,tR+Vector2.up*1.5f,3.6f,shadowCol);
        Stroke(tR+Vector2.up*1.5f,gR+Vector2.up*1.5f,3.6f,shadowCol);
        Stroke(gL,tL,2.4f,chainCol);
        Stroke(tL,tR,2.4f,chainCol);
        Stroke(tR,gR,2.4f,chainCol);
        // Twin brass pulleys at the upper bridge
        foreach(var pt in new[]{tL,tR})
        {
            Dot(pt,7.5f,new Color(.12f,.08f,.22f,.95f));
            Arc(pt,7f,0,360,2f,gold);
            Dot(pt,2.6f,white);
        }
    }

    void Guide()
    {
        DrawCounterweightChain();
        int lanes=selected<0?0:motor.AxisCount(selected);
        for(int lane=0;lane<lanes;lane++)
        for(int sign=-1;sign<=1;sign+=2)
        {
            if(!VisibleArrow(sign,lane))continue;
            var p=ArrowPosition(sign,lane);
            var axis=Project(selected,lane);
            Vector2 d=new Vector2(axis.x,-axis.y).normalized*sign;
            float wave=.5f+.5f*Mathf.Sin(Time.unscaledTime*4);
            var tint=hinted || selected==0?gold:white;
            Dot(p,22+3*wave,new Color(tint.r,tint.g,tint.b,.13f));
            Dot(p,17,tint);
            Pointer(p+d*(wave-.5f)*2,d,8,ink);
        }
        string line;
        if(Time.unscaledTime<messageUntil)line=message;
        else if(RearLock && !AtBack && !motor.CanExit(0,-1))line=MoonLoc.T("Kilidi çevir, arkasına bak","Rotate the lock to check the back");
        else if(hinted && motor.Turning(selected,hint.Slot))line=MoonLoc.T("Anahtarı çeyrek tur çevir","Turn the key a quarter turn");
        else if(hinted && Echo && selected>=2)line=MoonLoc.T(level.pieces[selected].name+" · Dokun","Tap the highlighted bar");
        else if(hinted && Cocoon && selected>1 && motor.CanExit(selected,(int)Mathf.Sign(hint.Target-motor.Offset(selected))))line=MoonLoc.T(level.pieces[selected].name+" · Çıkar","Pull the highlighted shell out");
        else if(hinted && motor.Rotary(selected))line=MoonLoc.T(level.pieces[selected].name+" · Çeyrek tur","Rotate a quarter turn");
        else if(hinted && Emanet && selected==4)line=MoonLoc.T("İnciyi diğer çarka geçir","Pass the pearl to the other dial");
        else if(hinted && Twins && selected==2)line=MoonLoc.T("Gümüş anahtarı çıkar","Pull out the silver key");
        else if(hinted && RemovableWedge && selected==2 && motor.CanExit(2,1))line=MoonLoc.T(level.id=="koz"?"Kırmızı kamayı çıkar":level.id=="kule"?"Gümüş kapağı çıkar":"Gümüş kamayı çıkar","Remove the top wedge");
        else if(hinted && DawnFinale && selected==2 && motor.CanExit(2,1))line=MoonLoc.T("Gümüş mührü çıkar","Remove the silver seal");
        else if(hinted && selected==0 && motor.CanExit(0,-1))line=MoonLoc.T("Anahtarı çıkar","Pull out the golden key");
        else if(hinted)line=MoonLoc.T(level.pieces[selected].name+" · "+Mathf.Abs(hint.Target-(int)motor.Offset(selected,hint.Slot))+" adım","Slide "+Mathf.Abs(hint.Target-(int)motor.Offset(selected,hint.Slot))+" step(s)");
        else if(selected==0 && motor.CanExit(0,-1))line=MoonLoc.T("Şimdi anahtarı çek","Pull the golden key out now");
        else if(RemovableWedge && !motor.Removed(2) && motor.CanExit(2,1))line=MoonLoc.T(level.id=="koz"?"Kırmızı kamayı yukarı çek":level.id=="kule"?"Gümüş kapağı yukarı çıkar":"Gümüş kamayı yukarı çek","Pull the top wedge out");
        else if(DawnFinale && !motor.Removed(2) && motor.CanExit(2,1))line=MoonLoc.T("Gümüş mührü yukarı çıkar","Lift the silver seal out");
        else if(KnotLock)line=MoonLoc.T("Halkaların yarıklarını hizala, düğümü çöz","Align the split rings to untie the knot");
        else if(JanusLock)line=MoonLoc.T("Çift perçini itip kilidin arka yüzüne bak","Push the through-bolt and check the rear");
        else if(Counterweight && (selected==2 || selected==3))line=MoonLoc.T("Biri inerken diğeri aynı anda yükselir","As one descends, the twin rises");
        else if(Counterweight)line=MoonLoc.T("Karşı ağırlıkları dengeleyip anahtarı geçir","Balance the counterweights to free the key");
        else if(SideArch && selected>=2 && motor.AxisCount(selected)>1)line=MoonLoc.T("Yukarı hizala, yan pencereden öne çek","Align up, then pull through the side window");
        else if(SideArch)line=MoonLoc.T("Yan kemer penceresine kaldırıp öne çek","Lift to the side arch window and pull out");
        else if(ArchLock && selected>=2 && motor.AxisCount(selected)>1)line=MoonLoc.T("Pencereye kaydır, ardından öne çek","Slide to the window, then pull forward");
        else if(ArchLock)line=MoonLoc.T("Ön kemer penceresine hizalayıp öne çek","Align with the front arch window and pull");
        else if(Gezgin && selected>=2 && motor.AxisCount(selected)>1)line=MoonLoc.T("Gezgin taş hem yatay hem dikey kayar","This wandering stone slides on two axes");
        else if(Gezgin && (level.id=="kosegen" || level.id=="labirent" || level.id=="sancak") && selected<0)line=MoonLoc.T("İki gezgin taşı köşe yuvalara kaydır","Tuck both wandering stones into corners");
        else if(Gezgin)line=MoonLoc.T("Gezgin taşı köşeden dolandırıp yuvaya al","Route the wandering stone into its pocket");
        else if(PocketLock && (level.id=="civi" || level.id=="mengene" || level.id=="hazne") && selected<0)line=MoonLoc.T("Derinlik pimini öne çek, yuvaları aç","Pull the depth pin forward to clear pockets");
        else if(PocketLock && level.id=="soket" && selected<0)line=MoonLoc.T("Anahtarı yarı çekip pimi geri indir","Half-pull the key, then lower the pin");
        else if(PocketLock || Gezgin || ArchLock || SideArch || Counterweight || JanusLock || KnotLock)line=MoonLoc.T("Üst ve alt yuvaları kullanarak yolu aç","Use the carved pockets to clear the path");
        else if(Emanet && motor.EmanetUnlocked())line=MoonLoc.T("İnci yuvaya oturdu · Anahtarı çek","Pearl seated · Pull the golden key");
        else if(Emanet && motor.EmanetCanTransferNow())line=MoonLoc.T("Oyuklar hizalandı · İnciyi geçir","Notches aligned · Transfer the pearl");
        else if(Emanet && motor.EmanetAligned() && motor.HasEmanetBridge)line=MoonLoc.T("Aktarım köprüsünü yukarı kapat","Raise the transfer bridge");
        else if(Emanet && motor.HasEmanetPin && level.id=="sedef")line=MoonLoc.T("Pim sağdayken çarklar birlikte döner","With pin right, both dials turn together");
        else if(Emanet && motor.HasEmanetPin)line=MoonLoc.T("Nöbet pimi tek çarkı serbest bırakır","The watch pin frees one dial at a time");
        else if(Emanet)line=MoonLoc.T("İki çarkın oyuklarını karşı karşıya getir","Align both dial notches face to face");
        else if(level.id=="saat" || level.id=="terazi")line=MoonLoc.T("İki yıldız aynı anda ilerler","Both stars move together");
        else if(level.id=="mercan" && selected<=0)line=MoonLoc.T("Mercan taşlarını kaydır, yolu aç","Slide the coral tiles to clear the way");
        else if(level.id=="cini" && selected<=0)line=MoonLoc.T("Çini taşlarını kaydır, yolu aç","Slide the glazed tiles to clear the way");
        else if((level.id=="kiragi" || level.id=="can" || level.id=="muhur" || level.id=="kule") && selected<0)line=MoonLoc.T("Derinlik pimini it veya çek","Push or pull the depth pin");
        else if(StarMaze && selected<=0)line=MoonLoc.T("Yıldızı kanalda sürükle","Guide the star through the channel");
        else if(Echo)line=MoonLoc.T("Tuşlar komşularını da değiştirir","Each bar also toggles its neighbors");
        else if(Lift)line=motor.Carrying(2)||motor.Carrying(3)?MoonLoc.T("Kabini yıldızla birlikte kaydır","Slide the cabin with the star inside"):MoonLoc.T("Yıldızı kabine taşı","Move the star into the lift cabin");
        else if(Cocoon)line=MoonLoc.T("Kafesi katman katman sök","Peel the cage layer by layer");
        else if(Auger)line=MoonLoc.T("Anahtarı döndürmek için dikey çek","Drag vertically to rotate the key");
        else if(Duet)line=MoonLoc.T("İki yıldız aynı anda ilerler","Both stars move in unison");
        else if(Twins && !motor.Removed(2) && motor.CanExit(2,1))line=MoonLoc.T("Gümüş anahtarı çek","Pull out the silver key");
        else if(Lantern)line=MoonLoc.T("Üç pencereyi aynı hizaya getir","Line up all three lantern windows");
        else if(Hook && selected==3)line=MoonLoc.T("Yeşil düğmeyi içeri it","Push the green catch inward");
        else if(Hook && selected<0)line=MoonLoc.T("Anahtar iki yöne de gider","The key slides in both directions");
        else if(Twins && !motor.Removed(2))line=MoonLoc.T("İki anahtar birbirini tutuyor","The twin keys interlock");
        else if(Mosaic && selected<0)line=MoonLoc.T("Taşları kaydır, yıldızın yolunu aç","Slide the tiles to free the star");
        else if(Orrery && selected>=2 && !motor.CanSlide(selected,1))line=MoonLoc.T("Altın pim halkayı tutuyor","The golden pin holds this ring");
        else if(Orrery && selected>=2)line=MoonLoc.T("Halkayı çevir veya oka dokun","Turn the ring or tap an arrow");
        else if(Orrery)line=MoonLoc.T("Halkaların yarıklarını sola hizala","Align the ring notches to the left");
        else if(Maze && selected<=0)line=MoonLoc.T("Yıldızı kanalda sürükle","Slide the star along the track");
        else if(Shuttle && selected<0)line=MoonLoc.T("Pembe dişler birlikte hareket eder","The linked teeth move together");
        else if(selected>=0 && !motor.CanSlide(selected,-1) && !motor.CanSlide(selected,1))line=MoonLoc.T("Sıkıştı · Diğer sürgüyü dene","Blocked · Try another piece");
        else if(chapter==0 && history.Count==0 && selected==2 && Project(2).normalized.y>.8f)line=MoonLoc.T("Kırmızı sürgüyü aşağı çek","Pull the red slider down");
        else if(selected>=0)line=MoonLoc.T("Parçayı sürükle veya oka dokun","Drag the piece or tap an arrow");
        else line=MoonLoc.T("Hareket ettirmek için bir parça seç","Tap a piece to slide it");
        Label(left,bottom-153,348,30,line,18,white);
        string subLine =
            KnotLock?MoonLoc.T("İlmekleri kaydırıp altın anahtar gözünü kurtar","Slide the split rings to free the golden eye"):
            JanusLock?MoonLoc.T("Kilidi 360° çevirip hem ön hem arka yüzü çöz","Orbit 360° to solve both front and rear faces"):
            Counterweight?MoonLoc.T("İki turkuaz ağırlık makarayla ters yönde bağlıdır","Twin weights move in opposite directions on a pulley"):
            SideArch?MoonLoc.T("Dikey gezgin yan kemer penceresinden öne çıkar","Pull the vertical stone through the side arch"):
            ArchLock?MoonLoc.T("Derinlik gezgini kemer penceresinden öne çıkar","Pull the depth stone through the front arch"):
            Gezgin?MoonLoc.T("Gezgin taşlar iki eksende (yatay+dikey) kayar","Wandering stones glide across both axes"):
            PocketLock?MoonLoc.T("Pimleri gövde yuvalarına kaydır, kilidi çöz","Tuck pins into body pockets to unlock"):
            Emanet?MoonLoc.T("Çarkları çevir, inciyi sağ yuvaya taşı","Rotate dials to carry the pearl to the right dock"):
            Echo?MoonLoc.T("Bir tuşa dokun","Tap a bar"):
            Auger?MoonLoc.T("Yatay sürükleyerek anahtarı çek","Drag horizontally to draw the key"):
            Orrery?MoonLoc.T("Dış halkalar komşularını da çevirir","Outer rings carry their neighbors"):
            RearLock && !AtBack?MoonLoc.T("Boşlukta sağa veya sola sürükle","Drag empty space to flip the lock"):
            seenOrbit?(Input.touchSupported?MoonLoc.T("İki parmakla yakınlaştır","Pinch with two fingers to zoom"):MoonLoc.T("Fare tekerleğiyle yakınlaştır","Scroll to zoom")):
            MoonLoc.T("Boşlukta sürükle ve 360° çevir","Drag empty space to orbit 360°");
        Label(left,bottom-121,348,23,subLine,14,lilac,false);
    }

    void OnGUI()
    {
        if(motor==null || Event.current.type!=EventType.Repaint)return;
        if(style==null)style=new GUIStyle {alignment=TextAnchor.MiddleCenter};
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(screen!=ScreenKind.Play)
        {
            if(screen==ScreenKind.Home)DrawAmbientStardust();
            DrawCollection();
            GUI.matrix=matrix;
            return;
        }
        DrawAmbientStardust();
        Header();
        if(Won)
        {
            DrawWinHalo();
            float t=Time.unscaledTime-wonAt;
            for(int i=0;i<9;i++)
            {
                float a=(i+.5f)*2.4f;
                var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float radius=Mathf.SmoothStep(48,137+21*Mathf.Sin(i*6.7f),t/.66f);
                Star(new Vector2(mid,(top+bottom)*.5f)+radius*direction,5+3*Mathf.Sin(t*3+i),gold);
            }
            if(lastWinDust>0 || lastWinGoldSeal)
            {
                string winBadge=lastWinGoldSeal
                    ?(lastWinDust>0?MoonLoc.T("Altın Mühür  ·  +"+lastWinDust+" Ay Tozu","Gold Seal  ·  +"+lastWinDust+" Moon Dust"):MoonLoc.T("Altın Mühür Kazanıldı!","Gold Seal Earned!"))
                    :MoonLoc.T("+"+lastWinDust+" Ay Tozu","+"+lastWinDust+" Moon Dust");
                float bw=lastWinGoldSeal?246:184;
                var dustBadge=new Rect(mid-bw*.5f,reward.y-36,bw,28);
                Box(dustBadge,new Color(.12f,.08f,.24f,.88f),14);
                Star(new Vector2(dustBadge.x+16,dustBadge.center.y),6,gold);
                Label(dustBadge.x+24,dustBadge.y,dustBadge.width-28,dustBadge.height,winBadge,13,gold);
            }
            DrawReward();
            Button(advance,true);
            Label(advance.x,advance.y,advance.width,advance.height,nextLock>=0?MoonLoc.T("Sonraki kilit","Next Lock"):MoonLoc.T("Koleksiyonum","My Collection"),21,ink);
            Label(mid-100,bottom-38,200,42,MoonLoc.T("Tekrar oyna","Replay"),16,white);
        }
        else
        {
            if(chapter>=MoonConfig.Current.safeOnboardingLevels && MoonConfig.Current.economyEnabled)
            {
                int rem=Mathf.Max(0,MovesRemaining);
                bool urgent=EcoActive && rem<=2;
                bool low=EcoActive && rem<=4;
                float pw=winStreak>0 && !masterPack?252:204;
                var pill=new Rect(mid-pw*.5f,top+144,pw,26);
                Box(pill,urgent?new Color(.42f,.10f,.16f,.85f):new Color(.05f,.04f,.14f,.72f),13);
                if(masterPack)
                {
                    Star(new Vector2(pill.x+18,pill.center.y),5.5f,gold);
                    Label(pill.x+22,pill.y,pill.width-28,pill.height,MoonLoc.T("Usta Paketi · Zen","Master Pack · Zen"),13,gold);
                }
                else
                {
                    var mc=new Vector2(pill.x+19,pill.center.y);
                    Dot(mc,6.5f,gold);
                    Dot(mc+new Vector2(2.6f,-1.4f),5.2f,urgent?new Color(.42f,.10f,.16f):new Color(.05f,.04f,.14f));
                    string hudTxt=MoonLoc.T(
                        lives+" Can  ·  "+rem+" hamle"+(winStreak>0?"  ·  Seri x"+winStreak:""),
                        lives+" Lives  ·  "+rem+" moves"+(winStreak>0?"  ·  Streak x"+winStreak:""));
                    Label(pill.x+26,pill.y,pill.width-32,pill.height,hudTxt,winStreak>0?12:13,urgent?new Color(1,.62f,.62f):low?gold:white);
                }
            }
            Guide();
            Controls();
            DrawTutorialOverlay();
        }
        DrawSparks();
        DrawModal();
        GUI.matrix=matrix;
    }
}
