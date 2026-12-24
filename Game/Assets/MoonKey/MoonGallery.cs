using UnityEngine;

public sealed partial class MoonGame
{
    readonly Color hair=new Color(.91f,.83f,1,.18f),
        bronze=new Color(1,.72f,.34f,.35f);
    readonly string[] series={"İlk Işık","Gökyüzü","Gece Yarısı","Yıldız Haritası","Gök Kubbe","Şafak","Rasathane","Dolunay","Sedef Koyu","Pim Yuvası"};

    void Tray(Rect rect,float radius,bool active=false)
    {
        Box(rect,active?gold:hair,radius);
        Box(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),active?
            new Color(.135f,.082f,.24f):new Color(.065f,.044f,.145f),radius-1);
    }

    void GridIcon(Vector2 p)
    {
        for(int i=0;i<4;i++)
        {
            var c=p+new Vector2(i%2*11-5.5f,i/2*11-5.5f);
            Box(new Rect(c.x-4,c.y-4,8,8),i==1?gold:white,2);
        }
    }

    void House(Rect r)
    {
        Button(r);
        var c=r.center;
        for(int i=-1;i<=1;i+=2)
        {
            Stroke(c+Vector2.down*10,c+new Vector2(11*i,-.5f),2.3f,white);
            Stroke(c+new Vector2(8*i,-2),c+new Vector2(8*i,9),2.3f,white);
        }
        Stroke(c+new Vector2(-8,9),c+new Vector2(8,9),2.3f,white);
        Stroke(c+new Vector2(0,9),c+new Vector2(0,4),2.3f,white);
    }

    void Back()
    {
        Button(levels);
        Pointer(levels.center,Vector2.left,9,white);
    }

    void Medal(Vector2 c)
    {
        Arc(c-Vector2.up*3,8,0,360,2,gold);
        Star(c-Vector2.up*3,4.5f,gold);
        for(int i=-1;i<=1;i+=2)
        {
            Stroke(c+new Vector2(4*i,4),c+new Vector2(7*i,12),2,gold);
            Stroke(c+new Vector2(7*i,12),c+new Vector2(0,9),2,gold);
        }
    }

    void Gilded(Rect r,string title)
    {
        Box(new Rect(r.x,r.y+4,r.width,r.height),new Color(.67f,.32f,.08f),24);
        Box(r,new Color(1,.96f,.76f),24);
        Box(new Rect(r.x+1,r.y+2,r.width-2,r.height-3),gold,23);
        int fsize=title.Length>18?19:22;
        Label(r.x+12,r.y,r.width-48,r.height,title,fsize,ink);
        Pointer(new Vector2(r.xMax-28,r.center.y),Vector2.right,8.5f,ink);
    }

    void Rule(float y)
    {
        for(int i=-1;i<=1;i+=2)
        {
            Star(new Vector2(mid+i*61,y),5,gold);
            Stroke(new Vector2(mid+i*73,y),new Vector2(mid+i*97,y),1,bronze);
        }
    }

    void Constellation()
    {
        float time=Time.unscaledTime;
        for(int i=0;i<6;i++)
        {
            float angle=(i*60+15)*Mathf.Deg2Rad;
            var p=new Vector2(mid,heroY)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*heroSize*.485f;
            float s=(i%3==0?8f:5f)+Mathf.Sin(time*1.7f+i*2);
            Dot(p,s*1.7f,new Color(1,.7f,.4f,.028f));
            Star(p,s,gold);
        }
    }

    void DrawHome()
    {
        SoundIcon();
        Medal(levels.center-new Vector2(8,0));
        Label(left+26,top,58,46,tally,16,white);
        float y=top+23;
        Star(new Vector2(mid-56,y),5,gold);
        Star(new Vector2(mid+56,y),5,gold);
        Label(mid-60,y-13,120,26,"G E Ç M E",15,gold);
        Label(left,y+16,348,76,"Ay Kapısı",59,white);
        Constellation();
        Label(left,primary.y-53,348,32,recommendation,18,white);
        Gilded(primary,action);
        Tray(pickList,22);
        Tray(shelf,22);
        GridIcon(pickList.center-Vector2.right*47);
        Medal(shelf.center-Vector2.right*51);
        Label(pickList.x+40,pickList.y,102,pickList.height,"Bölümler",18,white);
        Label(shelf.x+34,shelf.y,109,shelf.height,"Koleksiyon",18,white);
    }

    void Portrait(int index,Vector2 c,float height,bool hidden=false)
    {
        float width=height*1.28f;
        var old=GUI.color;
        if(hidden)GUI.color=new Color(.038f,.028f,.105f,.72f);
        float dy=1f/Mathf.Ceil(chapters.Length/3f);
        GUI.DrawTextureWithTexCoords(new Rect(c.x-width/2,c.y-height/2,width,height),miniatures,
            new Rect((index%3)/3f,1-(index/3+1)*dy,1f/3,dy));
        GUI.color=old;
    }

    void ProgressLine(float y)
    {
        float step=312f/earned.Length;
        for(int i=0;i<earned.Length;i++)
            Box(new Rect(mid-156+i*step,y,step-3,4),earned[i]?gold:hair,2);
    }

    void Picker()
    {
        Back();
        if(fromGame)House(backHome);else SoundIcon();
        Label(left,top-1,348,50,"Bölümler",30,white);
        float y=previousPage.center.y;
        Button(previousPage);
        Button(nextPage);
        Pointer(previousPage.center,Vector2.left,8,white);
        Pointer(nextPage.center,Vector2.right,8,white);
        Label(mid-112,y-26,224,32,series[page],23,white);
        for(int i=0;i<series.Length;i++)Dot(new Vector2(mid+12*(i-(series.Length-1)*.5f),y+16),i==page?3.6f:2.6f,i==page?gold:hair);
        for(int i=0;i<rows.Length;i++)
        {
            var r=rows[i];
            int n=page*PageSize+i;
            if(n>=chapters.Length)break;
            bool current=n==(fromGame?chapter:resume);
            Tray(r,20,current);
            Portrait(n,new Vector2(r.x+41,r.center.y),46);
            style.alignment=TextAnchor.MiddleLeft;
            Label(r.x+85,r.y+6,180,20,captions[n],12,current?gold:lilac);
            Label(r.x+85,r.y+24,186,32,chapters[n].title,20,white);
            style.alignment=TextAnchor.MiddleCenter;
            var c=new Vector2(r.xMax-25,r.center.y);
            if(earned[n])Star(c,10,gold);
            else Pointer(c,Vector2.right,6,current?gold:lilac);
        }
        Tray(shelf,22);
        Medal(shelf.center-Vector2.right*51);
        Label(shelf.x+34,shelf.y,109,shelf.height,"Koleksiyon",18,white);
        Label(pickList.x,pickList.y,pickList.width,pickList.height,countCaption,17,lilac);
    }

    void Cabinet()
    {
        Back();
        Button(sound);
        GridIcon(sound.center);
        Label(left,top-4,348,48,"Koleksiyon",30,white);
        int cabPages=(chapters.Length+CabinetSize-1)/CabinetSize;
        if(cabPages>1)
        {
            Button(collectionPrev);
            Button(collectionNext);
            Pointer(collectionPrev.center,Vector2.left,7,white);
            Pointer(collectionNext.center,Vector2.right,7,white);
        }
        Label(left,top+43,348,29,cabPages>1?countCaption+"  ·  "+(cabinetPage+1)+" / "+cabPages:countCaption,17,gold);
        ProgressLine(top+83);
        int start=cabinetPage*CabinetSize;
        for(int i=0;i<tiles.Length;i++)
        {
            int idx=start+i;
            if(idx>=chapters.Length)break;
            var r=tiles[i];
            Tray(r,18);
            Portrait(idx,r.center+Vector2.up*4,Mathf.Min(73,r.height-20),!earned[idx]);
            Label(r.x+5,r.y+3,26,22,numbers[idx],13,earned[idx]?white:lilac);
            var c=new Vector2(r.xMax-15,r.y+15);
            if(earned[idx])Star(c,7,gold);
            else Pointer(c,Vector2.right,5,lilac);
        }
        DrawBottomNav(1);
    }

    void Exhibit()
    {
        Back();
        House(backHome);
        Rule(top+23);
        Label(mid-60,top+9,120,28,chapterLabel,14,gold);
        Label(left,top+54,348,56,level.title,38,white);
        Constellation();
        if(total>1)
        {
            Button(prior);Button(following);
            Pointer(prior.center,Vector2.left,9,white);
            Pointer(following.center,Vector2.right,9,white);
        }
        Label(mid-116,prior.y,232,prior.height,"Sürükle ve incele",18,lilac,false);
        Gilded(advance,exhibitAction);
    }

    void DrawReward()
    {
        if(ShowcasePlay)Button(reward);else Tray(reward,21);
        Star(new Vector2(reward.x+23,reward.center.y),8,gold);
        Label(reward.x+20,reward.y,reward.width-40,reward.height,prize,17,white);
        Pointer(new Vector2(reward.xMax-23,reward.center.y),Vector2.right,6,gold);
    }

    void DrawCollection()
    {
        switch(screen)
        {
            case ScreenKind.Home:DrawAtlasHome();break;
            case ScreenKind.Picker:Picker();break;
            case ScreenKind.Collection:Cabinet();break;
            case ScreenKind.Exhibit:Exhibit();break;
            case ScreenKind.Events:DrawEvents();break;
            case ScreenKind.Shop:DrawShop();break;
        }
        DrawModal();
    }
}
