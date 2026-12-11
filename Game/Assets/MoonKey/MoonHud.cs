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
        if(menu)
        {
            if(previousPage.Contains(p) || nextPage.Contains(p))
            {
                int pages=(locks.Length+PageSize-1)/PageSize;
                page=(page+(nextPage.Contains(p)?1:-1)+pages)%pages;
                Play(pick);
                return true;
            }
            menu=false;
            for(int i=0;i<rows.Length;i++)
            {
                int num=page*PageSize+i;
                if(rows[i].Contains(p) && num<locks.Length && num!=chapter)Load(num);
            }
            Play(pick);
            return true;
        }
        if(levels.Contains(p)){page=chapter/PageSize;menu=true;Play(pick);return true;}
        if(sound.Contains(p)){muted=!muted;PlayerPrefs.SetInt(Save+"mute",muted?1:0);Play(pick);return true;}
        if(Won)
        {
            if(advance.Contains(p))Load((chapter+1)%locks.Length);
            else if(new Rect(mid-100,bottom-39,200,48).Contains(p))Load(chapter);
            return true;
        }
        if(undo.Contains(p))Undo();
        else if(reset.Contains(p)){Load(chapter);Play(click);}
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
    void Label(float x,float y,float width,float height,string text,int size,Color color,bool heavy=true)
    {
        style.font=heavy?bold:regular;
        style.fontSize=Mathf.RoundToInt(scale*size);
        style.normal.textColor=color;
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        GUI.Label(new Rect(x*scale,y*scale,width*scale,height*scale),text,style);
        GUI.matrix=matrix;
    }

    void Button(Rect r,bool bright=false)
    {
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
        Button(sound);
        for(int i=0;i<4;i++)
        {
            var p=levels.center+new Vector2(i%2*10-5,i/2*10-5);
            Box(new Rect(p.x-3.7f,p.y-3.7f,7.4f,7.4f),i==1?gold:white,2);
        }
        var c=sound.center;
        Box(new Rect(c.x-10,c.y-3,6,7),white,1);
        for(int i=0;i<6;i++)Stroke(c+new Vector2(-6+i,-3-i*.9f),c+new Vector2(-6+i,3+i*.9f),1.6f,white);
        if(muted)
        {
            Stroke(c+new Vector2(4,-3),c+new Vector2(10,3),2,white);
            Stroke(c+new Vector2(4,3),c+new Vector2(10,-3),2,white);
        }
        else {Arc(c,5,-49,49,1.8f,white);Arc(c,9,-48,48,1.8f,white);}
        float y=top+23;
        Star(new Vector2(mid-59,y),5,gold);
        Star(new Vector2(mid+59,y),5,gold);
        Label(mid-52,y-14,104,28,chapterLabel,14,gold);
        Label(left,top+59,348,54,Won?"Kilit açıldı!":level.title,42,white);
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

    void Guide()
    {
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
        else if(hinted && motor.Dial(selected))line=level.pieces[selected].name+" · Çeyrek tur";
        else if(hinted && Twins && selected==2)line="Gümüş anahtarı çıkar";
        else if(hinted && selected==0 && motor.CanExit(0,-1))line="Anahtarı çıkar";
        else if(hinted)line=level.pieces[selected].name+" · "+Mathf.Abs(hint.Target-(int)motor.Offset(selected,hint.Slot))+" adım";
        else if(selected==0 && motor.CanExit(0,-1))line="Şimdi anahtarı çek";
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
        Label(left,bottom-121,348,23,Echo?"Bir tuşa dokun":Auger?"Yatay sürükleyerek anahtarı çek":Orrery?"Dış halkalar komşularını da çevirir":RearLock && !AtBack?"Boşlukta sağa veya sola sürükle":seenOrbit?(Input.touchSupported?"İki parmakla yakınlaştır":"Fare tekerleğiyle yakınlaştır"):"Boşlukta sürükle ve 360° çevir",14,lilac,false);
    }

    void Picker()
    {
        Box(new Rect(0,0,Screen.width/scale,Screen.height/scale),new Color(.04f,.02f,.11f,.79f));
        Box(new Rect(mid-172,rows[0].y-79,344,242+(rows.Length-2)*76),panel,28);
        Label(left,rows[0].y-67,348,50,page==0?"Bölümler  1–5":page==1?"Bölümler  6–10":"Bölümler  11–15",22,white);
        Button(previousPage);Button(nextPage);
        Pointer(previousPage.center,Vector2.left,8,white);
        Pointer(nextPage.center,Vector2.right,8,white);
        for(int i=0;i<rows.Length;i++)
        {
            var r=rows[i];
            int num=page*PageSize+i;
            if(num>=chapters.Length)break;
            var meta=chapters[num];
            bool done=PlayerPrefs.GetInt(Save+meta.id)==1;
            Button(r,num==chapter);
            Label(r.x,r.y,r.width,r.height,(num+1)+"   "+meta.title,20,num==chapter?ink:white);
            if(done)Star(new Vector2(r.xMax-26,r.center.y),9,num==chapter?ink:gold);
        }
    }

    void OnGUI()
    {
        if(motor==null || Event.current.type!=EventType.Repaint)return;
        if(style==null)style=new GUIStyle {alignment=TextAnchor.MiddleCenter};
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        Header();
        if(Won)
        {
            float t=Time.unscaledTime-wonAt;
            for(int i=0;i<9;i++)
            {
                float a=(i+.5f)*2.4f;
                var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float radius=Mathf.SmoothStep(48,137+21*Mathf.Sin(i*6.7f),t/.66f);
                Star(new Vector2(mid,(top+bottom)*.5f)+radius*direction,5+3*Mathf.Sin(t*3+i),gold);
            }
            Button(advance,true);
            Label(advance.x,advance.y,advance.width,advance.height,chapter+1<locks.Length?"Sonraki kilit":"Başa dön",21,ink);
            Label(mid-100,bottom-38,200,42,"Tekrar oyna",16,white);
        }
        else {Guide();Controls();}
        if(menu)Picker();
        GUI.matrix=matrix;
    }
}
