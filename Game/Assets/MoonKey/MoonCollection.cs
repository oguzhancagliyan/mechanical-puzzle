using System;
using UnityEngine;

public sealed partial class MoonGame
{
    enum ScreenKind { Home, Picker, Play, Collection, Exhibit }
    ScreenKind screen;
    bool Showcase => screen==ScreenKind.Home || screen==ScreenKind.Exhibit;
    bool fromGame,spun;
    readonly MoonJournal journal=new MoonJournal();
    const string Last=Save+"last";
    string Trail => Save+"moves."+level.id;
    bool[] earned;
    const int CabinetSize=15;
    int total,resume,nextLock,cabinetPage;
    string[] numbers,captions;
    string tally,countCaption,recommendation,action,prize,exhibitAction;
    Material night;
    float entered,heroY,heroSize;
    Rect primary,pickList,shelf,reward,backHome,prior,following,collectionPrev,collectionNext;
    Rect[] tiles;
    Vector3 focus;
    float diameter;

    void SetupCollection()
    {
        night=lens.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        numbers=new string[chapters.Length];
        captions=new string[chapters.Length];
        earned=new bool[chapters.Length];
        tiles=new Rect[Mathf.Min(CabinetSize,chapters.Length)];
        for(int i=0;i<chapters.Length;i++)
        {
            numbers[i]=(i+1).ToString("00");
            captions[i]="BÖLÜM  "+numbers[i];
            earned[i]=PlayerPrefs.GetInt(Save+chapters[i].id)==1;
            if(earned[i])total++;
        }
        string saved=PlayerPrefs.GetString(Last);
        int last=Array.FindIndex(chapters,x=>x.id==saved);
        resume=last>=0?last:Math.Max(0,MoonJournal.Next(earned,0));
        RefreshProgress();
        LayoutCollection();
    }

    void RefreshProgress()
    {
        tally=total+" / "+chapters.Length;
        countCaption=tally+"  kilit";
        recommendation=captions[resume]+"   ·   "+chapters[resume].title;
        action=PlayerPrefs.HasKey(Save+"moves."+chapters[resume].id)?"Devam et":
            earned[resume]?"Yeniden oyna":total==0 && !PlayerPrefs.HasKey(Last)?"Başla":"Devam et";
    }

    void Record(bool detached)
    {
        int delta=Mathf.RoundToInt(motor.Offset(selected,slot)-startOffset);
        journal.Add(selected,slot,delta,detached);
        Store();
    }

    void Store()
    {
        if(history.Count==0)PlayerPrefs.DeleteKey(Trail);
        else PlayerPrefs.SetString(Trail,journal.Encode());
        PlayerPrefs.Save();
    }

    void Award()
    {
        bool fresh=!earned[chapter];
        if(fresh)total++;
        earned[chapter]=true;
        PlayerPrefs.SetInt(Save+level.id,1);
        PlayerPrefs.DeleteKey(Trail);
        int remaining=MoonJournal.Next(earned,chapter+1);
        resume=remaining<0?0:remaining;
        // Replays follow the original order. A new win skips already earned locks.
        nextLock=fresh || chapter+1==chapters.Length?remaining:chapter+1;
        PlayerPrefs.SetString(Last,chapters[resume].id);
        PlayerPrefs.Save();
        RefreshProgress();
        prize=total==chapters.Length?"Koleksiyon tamamlandı":fresh?"Koleksiyona eklendi":"Koleksiyonda";
    }

    void StartLevel(int index,bool restart=false)
    {
        Change(ScreenKind.Play);
        Load(index);
        if(restart || !journal.Restore(PlayerPrefs.GetString(Trail),ref motor,history))
            PlayerPrefs.DeleteKey(Trail);
        if(history.Count!=0)
        {
            selected=motor.CanExit(0,-1)?0:-1;
            ResetCamera();
            Sync();
        }
        resume=index;
        PlayerPrefs.SetString(Last,level.id);
        PlayerPrefs.Save();
        RefreshProgress();
        Play(pick);
    }

    void Change(ScreenKind kind)
    {
        screen=kind;
        entered=Time.unscaledTime;
        spun=false;
        night.SetFloat("_Gallery",kind==ScreenKind.Play?0:kind==ScreenKind.Home || kind==ScreenKind.Exhibit?1:2);
        foreach(var b in bodies)b.enabled=kind==ScreenKind.Play;
    }

    void Home()
    {
        RefreshProgress();
        Display(2,true);
    }

    void OpenPicker()
    {
        fromGame=screen==ScreenKind.Play;
        page=resume/PageSize;
        if(fromGame)page=chapter/PageSize;
        Change(ScreenKind.Picker);
        Play(pick);
    }

    void OpenCollection()
    {
        int anchor=screen==ScreenKind.Play?chapter:resume;
        cabinetPage=anchor/CabinetSize;
        Change(ScreenKind.Collection);
        Play(pick);
    }

    void Inspect(int index)
    {
        Display(index,false);
        exhibitAction=PlayerPrefs.HasKey(Trail)?"Devam et":"Tekrar oyna";
        Play(pick);
    }

    void Display(int index,bool home)
    {
        Change(home?ScreenKind.Home:ScreenKind.Exhibit);
        Load(index);
        selected=-1;
        var bounds=bodies[0].bounds;
        foreach(var b in bodies)
        {
            bounds.Encapsulate(b.bounds);
            if(home)b.sharedMaterial.SetFloat("_Crest",1);
        }
        focus=bounds.center;
        diameter=bounds.size.magnitude;
        if(home)orientation=Quaternion.Euler(17,-28,-10);
        LayoutCollection();
        ShowpieceCamera();
    }

    void ShowpieceCamera()
    {
        float t=Time.unscaledTime-entered;
        bool home=screen==ScreenKind.Home;
        var view=orientation;
        if(!spun)view*=Quaternion.Euler(Mathf.Sin(t*.95f)*3,Mathf.Sin(t*.72f)*11,Mathf.Sin(t*.85f)*2.4f);
        float pixels=heroSize*scale*(home?1.1f:1.04f)*zoom;
        float units=diameter/pixels;
        lens.orthographicSize=Screen.height*.5f*units;
        float y=heroY+Mathf.Sin(t*1.6f)*4+12*(1-Mathf.SmoothStep(0,1,t/.43f));
        var offset=new Vector3(mid*scale-Screen.width*.5f,Screen.height*.5f-y*scale,0);
        lens.transform.SetPositionAndRotation(focus-view*(offset*units+Vector3.forward*24),view);
        night.SetVector("_Dial",new Vector4(mid*scale/Screen.width,1-heroY*scale/Screen.height,
            heroSize*scale/Screen.height,.5f*scale/Screen.height));
    }

    void ToggleSound()
    {
        muted=!muted;
        PlayerPrefs.SetInt(Save+"mute",muted?1:0);
        PlayerPrefs.Save();
        Play(pick);
    }

    void LayoutCollection()
    {
        float height=bottom-top;
        primary=new Rect(mid-156,bottom-155,312,66);
        pickList=new Rect(mid-156,bottom-74,150,62);
        shelf=new Rect(mid+6,bottom-74,150,62);
        reward=new Rect(mid-146,bottom-171,292,50);
        backHome=sound;
        heroY=top+(height-90)*.5f;
        heroSize=Mathf.Min(336,height-366);
        prior=new Rect(left,bottom-207,54,52);
        following=new Rect(right-54,bottom-207,54,52);
        collectionPrev=new Rect(mid-132,top+41,38,34);
        collectionNext=new Rect(mid+94,top+41,38,34);
        float h=(height-161)/5;
        for(int i=0;i<tiles.Length;i++)tiles[i]=new Rect(left+118*(i%3),top+110+i/3*h,112,h-7);
    }

    bool Browse(Vector2 p)
    {
        if(screen==ScreenKind.Home)
        {
            if(sound.Contains(p))ToggleSound();
            else if(primary.Contains(p))StartLevel(resume);
            else if(pickList.Contains(p))OpenPicker();
            else if(shelf.Contains(p) || new Rect(left,top,90,46).Contains(p))OpenCollection();
            else return false;
        }
        else if(screen==ScreenKind.Picker)
        {
            if(previousPage.Contains(p) || nextPage.Contains(p))
            {
                int pages=(chapters.Length+PageSize-1)/PageSize;
                page=(page+(nextPage.Contains(p)?1:-1)+pages)%pages;
                Play(pick);
            }
            else if(levels.Contains(p))
            {
                if(fromGame)Change(ScreenKind.Play);
                else Home();
            }
            else if(backHome.Contains(p)){if(fromGame)Home();else ToggleSound();}
            else if(shelf.Contains(p))OpenCollection();
            else for(int i=0;i<rows.Length;i++)
            {
                int n=page*PageSize+i;
                if(n>=chapters.Length || !rows[i].Contains(p))continue;
                if(fromGame && n==chapter && !Won)Change(ScreenKind.Play);
                else StartLevel(n);
                break;
            }
        }
        else if(screen==ScreenKind.Collection)
        {
            int cabPages=(chapters.Length+CabinetSize-1)/CabinetSize;
            if(levels.Contains(p))Home();
            else if(sound.Contains(p))OpenPicker();
            else if(cabPages>1 && (collectionPrev.Contains(p) || collectionNext.Contains(p)))
            {
                cabinetPage=(cabinetPage+(collectionNext.Contains(p)?1:-1)+cabPages)%cabPages;
                Play(pick);
            }
            else for(int i=0;i<tiles.Length;i++)
            {
                int idx=cabinetPage*CabinetSize+i;
                if(idx>=chapters.Length || !tiles[i].Contains(p))continue;
                if(earned[idx])Inspect(idx);
                else StartLevel(idx);
                break;
            }
        }
        else
        {
            if(levels.Contains(p))OpenCollection();
            else if(backHome.Contains(p))Home();
            else if(advance.Contains(p))StartLevel(chapter);
            else if(total>1 && (prior.Contains(p) || following.Contains(p)))
            {
                int index=chapter,dir=prior.Contains(p)?-1:1;
                do index=(index+dir+earned.Length)%earned.Length;while(!earned[index]);
                Inspect(index);
            }
            else return false;
        }
        return true;
    }
}
