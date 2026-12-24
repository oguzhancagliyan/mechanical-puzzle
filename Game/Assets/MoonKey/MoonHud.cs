using UnityEngine;

public sealed partial class MoonGame
{
    readonly Color white=StudioArt.Hex("FFF9F4"), gold=StudioArt.Hex("FFD673"),
        lilac=StudioArt.Hex("CCC6EB"), ink=StudioArt.Hex("241C40"), panel=StudioArt.Hex("332950");
    Font regular,bold;
    GUIStyle style;
    float scale,left,right,top,bottom,mid;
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
        mid=safe.center.x/scale;
        left=mid-174;
        right=mid+174;
        top=(Screen.height-safe.yMax)/scale+18;
        bottom=(Screen.height-safe.yMin)/scale-22;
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
        if(sound.Contains(p)){ToggleSound();return true;}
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
        SoundIcon();
        GridIcon(levels.center);
        DrawTitle();
    }

    void SoundIcon()
    {
        Button(sound);
        var c=sound.center;
        Box(new Rect(c.x-10,c.y-3,6,7),white,1);
        for(int i=0;i<6;i++)Stroke(c+new Vector2(-6+i,-3-i*.9f),c+new Vector2(-6+i,3+i*.9f),1.6f,white);
        if(muted)
        {
            Stroke(c+new Vector2(4,-3),c+new Vector2(10,3),2,white);
            Stroke(c+new Vector2(4,3),c+new Vector2(10,-3),2,white);
        }
        else {Arc(c,5,-49,49,1.8f,white);Arc(c,9,-48,48,1.8f,white);}
    }

    void DrawTitle()
    {
        float y=top+23;
        bool boss=IsMasterLevel(chapter);
        Star(new Vector2(mid-(boss?72:59),y),5,gold);
        Star(new Vector2(mid+(boss?72:59),y),5,gold);
        Label(mid-66,y-14,132,28,boss?"USTA · "+chapterLabel:chapterLabel,13,boss?new Color(.88f,.74f,1f):gold);
        if(ShowcasePlay)
        {
            float sx=boss?84:70, ex=boss?106:95;
            Stroke(new Vector2(mid-ex,y),new Vector2(mid-sx,y),1,gold);
            Stroke(new Vector2(mid+ex,y),new Vector2(mid+sx,y),1,gold);
            Label(left,top+48,348,64,Won?"Kilit açıldı!":level.title,48,white,true,dawnTitle);
        }
        else Label(left,top+59,348,54,Won?"Kilit açıldı!":level.title,42,white);
        Label(left,top+115,348,28,Won?winCaption:"Altın anahtarı çıkar.",19,lilac,false);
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
        c=help.center+new Vector2(-30,-2);
        Arc(c,8,132,408,2,ink);
        Stroke(c+new Vector2(-4,9),c+new Vector2(4,9),2,ink);
        Stroke(c+new Vector2(-2,13),c+new Vector2(2,13),2,ink);
        Label(help.x+46,help.y,61,65,"İpucu",18,ink);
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
        else if(RearLock && !AtBack && !motor.CanExit(0,-1))line="Kilidi çevir, arkasına bak";
        else if(hinted && motor.Turning(selected,hint.Slot))line="Anahtarı çeyrek tur çevir";
        else if(hinted && Echo && selected>=2)line=level.pieces[selected].name+" · Dokun";
        else if(hinted && Cocoon && selected>1 && motor.CanExit(selected,(int)Mathf.Sign(hint.Target-motor.Offset(selected))))line=level.pieces[selected].name+" · Çıkar";
        else if(hinted && motor.Rotary(selected))line=level.pieces[selected].name+" · Çeyrek tur";
        else if(hinted && Emanet && selected==4)line="İnciyi diğer çarka geçir";
        else if(hinted && Twins && selected==2)line="Gümüş anahtarı çıkar";
        else if(hinted && RemovableWedge && selected==2 && motor.CanExit(2,1))line=level.id=="koz"?"Kırmızı kamayı çıkar":level.id=="kule"?"Gümüş kapağı çıkar":"Gümüş kamayı çıkar";
        else if(hinted && DawnFinale && selected==2 && motor.CanExit(2,1))line="Gümüş mührü çıkar";
        else if(hinted && selected==0 && motor.CanExit(0,-1))line="Anahtarı çıkar";
        else if(hinted)line=level.pieces[selected].name+" · "+Mathf.Abs(hint.Target-(int)motor.Offset(selected,hint.Slot))+" adım";
        else if(selected==0 && motor.CanExit(0,-1))line="Şimdi anahtarı çek";
        else if(RemovableWedge && !motor.Removed(2) && motor.CanExit(2,1))line=level.id=="koz"?"Kırmızı kamayı yukarı çek":level.id=="kule"?"Gümüş kapağı yukarı çıkar":"Gümüş kamayı yukarı çek";
        else if(DawnFinale && !motor.Removed(2) && motor.CanExit(2,1))line="Gümüş mührü yukarı çıkar";
        else if(KnotLock)line="Halkaların yarıklarını hizala, düğümü çöz";
        else if(JanusLock)line="Çift perçini itip kilidin arka yüzüne bak";
        else if(Counterweight && (selected==2 || selected==3))line="Biri inerken diğeri aynı anda yükselir";
        else if(Counterweight)line="Karşı ağırlıkları dengeleyip anahtarı geçir";
        else if(SideArch && selected>=2 && motor.AxisCount(selected)>1)line="Yukarı hizala, yan pencereden öne çek";
        else if(SideArch)line="Yan kemer penceresine kaldırıp öne çek";
        else if(ArchLock && selected>=2 && motor.AxisCount(selected)>1)line="Pencereye kaydır, ardından öne çek";
        else if(ArchLock)line="Ön kemer penceresine hizalayıp öne çek";
        else if(Gezgin && selected>=2 && motor.AxisCount(selected)>1)line="Gezgin taş hem yatay hem dikey kayar";
        else if(Gezgin && (level.id=="kosegen" || level.id=="labirent" || level.id=="sancak") && selected<0)line="İki gezgin taşı köşe yuvalara kaydır";
        else if(Gezgin)line="Gezgin taşı köşeden dolandırıp yuvaya al";
        else if(PocketLock && (level.id=="civi" || level.id=="mengene" || level.id=="hazne") && selected<0)line="Derinlik pimini öne çek, yuvaları aç";
        else if(PocketLock && level.id=="soket" && selected<0)line="Anahtarı yarı çekip pimi geri indir";
        else if(PocketLock || Gezgin || ArchLock || SideArch || Counterweight || JanusLock || KnotLock)line="Üst ve alt yuvaları kullanarak yolu aç";
        else if(Emanet && motor.EmanetUnlocked())line="İnci yuvaya oturdu · Anahtarı çek";
        else if(Emanet && motor.EmanetCanTransferNow())line="Oyuklar hizalandı · İnciyi geçir";
        else if(Emanet && motor.EmanetAligned() && motor.HasEmanetBridge)line="Aktarım köprüsünü yukarı kapat";
        else if(Emanet && motor.HasEmanetPin && level.id=="sedef")line="Pim sağdayken çarklar birlikte döner";
        else if(Emanet && motor.HasEmanetPin)line="Nöbet pimi tek çarkı serbest bırakır";
        else if(Emanet)line="İki çarkın oyuklarını karşı karşıya getir";
        else if(level.id=="saat" || level.id=="terazi")line="İki yıldız aynı anda ilerler";
        else if(level.id=="mercan" && selected<=0)line="Mercan taşlarını kaydır, yolu aç";
        else if(level.id=="cini" && selected<=0)line="Çini taşlarını kaydır, yolu aç";
        else if((level.id=="kiragi" || level.id=="can" || level.id=="muhur" || level.id=="kule") && selected<0)line="Derinlik pimini it veya çek";
        else if(StarMaze && selected<=0)line="Yıldızı kanalda sürükle";
        else if(Echo)line="Tuşlar komşularını da değiştirir";
        else if(Lift)line=motor.Carrying(2)||motor.Carrying(3)?"Kabini yıldızla birlikte kaydır":"Yıldızı kabine taşı";
        else if(Cocoon)line="Kafesi katman katman sök";
        else if(Auger)line="Anahtarı döndürmek için dikey çek";
        else if(Duet)line="İki yıldız aynı anda ilerler";
        else if(Twins && !motor.Removed(2) && motor.CanExit(2,1))line="Gümüş anahtarı çek";
        else if(Lantern)line="Üç pencereyi aynı hizaya getir";
        else if(Hook && selected==3)line="Yeşil düğmeyi içeri it";
        else if(Hook && selected<0)line="Anahtar iki yöne de gider";
        else if(Twins && !motor.Removed(2))line="İki anahtar birbirini tutuyor";
        else if(Mosaic && selected<0)line="Taşları kaydır, yıldızın yolunu aç";
        else if(Orrery && selected>=2 && !motor.CanSlide(selected,1))line="Altın pim halkayı tutuyor";
        else if(Orrery && selected>=2)line="Halkayı çevir veya oka dokun";
        else if(Orrery)line="Halkaların yarıklarını sola hizala";
        else if(Maze && selected<=0)line="Yıldızı kanalda sürükle";
        else if(Shuttle && selected<0)line="Pembe dişler birlikte hareket eder";
        else if(selected>=0 && !motor.CanSlide(selected,-1) && !motor.CanSlide(selected,1))line="Sıkıştı · Diğer sürgüyü dene";
        else if(chapter==0 && history.Count==0 && selected==2 && Project(2).normalized.y>.8f)line="Kırmızı sürgüyü aşağı çek";
        else if(selected>=0)line="Parçayı sürükle veya oka dokun";
        else line="Hareket ettirmek için bir parça seç";
        Label(left,bottom-153,348,30,line,18,white);
        Label(left,bottom-121,348,23,KnotLock?"İlmekleri kaydırıp altın anahtar gözünü kurtar":JanusLock?"Kilidi 360° çevirip hem ön hem arka yüzü çöz":Counterweight?"İki turkuaz ağırlık makarayla ters yönde bağlıdır":SideArch?"Dikey gezgin yan kemer penceresinden öne çıkar":ArchLock?"Derinlik gezgini kemer penceresinden öne çıkar":Gezgin?"Gezgin taşlar iki eksende (yatay+dikey) kayar":PocketLock?"Pimleri gövde yuvalarına kaydır, kilidi çöz":Emanet?"Çarkları çevir, inciyi sağ yuvaya taşı":Echo?"Bir tuşa dokun":Auger?"Yatay sürükleyerek anahtarı çek":Orrery?"Dış halkalar komşularını da çevirir":RearLock && !AtBack?"Boşlukta sağa veya sola sürükle":seenOrbit?(Input.touchSupported?"İki parmakla yakınlaştır":"Fare tekerleğiyle yakınlaştır"):"Boşlukta sürükle ve 360° çevir",14,lilac,false);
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
                    ?(lastWinDust>0?"Altın Mühür  ·  +"+lastWinDust+" Ay Tozu":"Altın Mühür Kazanıldı!")
                    :"+"+lastWinDust+" Ay Tozu";
                float bw=lastWinGoldSeal?246:184;
                var dustBadge=new Rect(mid-bw*.5f,reward.y-36,bw,28);
                Box(dustBadge,new Color(.12f,.08f,.24f,.88f),14);
                Star(new Vector2(dustBadge.x+16,dustBadge.center.y),6,gold);
                Label(dustBadge.x+24,dustBadge.y,dustBadge.width-28,dustBadge.height,winBadge,13,gold);
            }
            DrawReward();
            Button(advance,true);
            Label(advance.x,advance.y,advance.width,advance.height,nextLock>=0?"Sonraki kilit":"Koleksiyonum",21,ink);
            Label(mid-100,bottom-38,200,42,"Tekrar oyna",16,white);
        }
        else
        {
            if(chapter>=5)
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
                    Label(pill.x+22,pill.y,pill.width-28,pill.height,"Usta Paketi · Zen",13,gold);
                }
                else
                {
                    var mc=new Vector2(pill.x+19,pill.center.y);
                    Dot(mc,6.5f,gold);
                    Dot(mc+new Vector2(2.6f,-1.4f),5.2f,urgent?new Color(.42f,.10f,.16f):new Color(.05f,.04f,.14f));
                    string hudTxt=lives+" Can  ·  "+rem+" hamle"+(winStreak>0?"  ·  Seri x"+winStreak:"");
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
