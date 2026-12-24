using System;
using UnityEngine;

public sealed partial class MoonGame
{
    enum ScreenKind { Home, Picker, Play, Collection, Exhibit, Events, Shop }
    ScreenKind screen;
    bool Showcase => screen==ScreenKind.Home || screen==ScreenKind.Exhibit;
    bool fromGame,spun;
    readonly MoonJournal journal=new MoonJournal();
    const string Last=Save+"last";
    string Trail => Save+"moves."+level.id;
    bool[] earned;
    const int CabinetSize=10;
    int total,resume,nextLock,cabinetPage;
    string[] numbers,captions;
    string tally,countCaption,recommendation,action,prize,exhibitAction;
    Material night;
    float entered,heroX,heroY,heroSize;
    Rect primary,pickList,shelf,reward,backHome,prior,following,collectionPrev,collectionNext;
    Rect[] tiles;
    readonly Rect[] seriesClaimBtns=new Rect[2];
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
            captions[i]=MoonLoc.T("BÖLÜM  ","LEVEL  ")+numbers[i];
            earned[i]=PlayerPrefs.GetInt(Save+chapters[i].id)==1;
            if(earned[i])total++;
        }
        string saved=PlayerPrefs.GetString(Last);
        int last=Array.FindIndex(chapters,x=>x.id==saved);
        resume=last>=0?last:Math.Max(0,MoonJournal.Next(earned,0));
        RefreshProgress();
        LayoutCollection();
        SetupEconomy();
        SetupAtlas();
    }

    void RefreshProgress()
    {
        tally=total+" / "+chapters.Length;
        countCaption=tally+MoonLoc.T("  kilit","  locks");
        recommendation=captions[resume]+"   ·   "+LockTitle(resume);
        action=PlayerPrefs.HasKey(Save+"moves."+chapters[resume].id)?MoonLoc.T("Devam et","Continue"):
            earned[resume]?MoonLoc.T("Yeniden oyna","Replay"):total==0 && !PlayerPrefs.HasKey(Last)?MoonLoc.T("Başla","Start"):MoonLoc.T("Devam et","Continue");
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
        SaveWinningReplay();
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
        prize=total==chapters.Length?MoonLoc.T("Koleksiyon tamamlandı","Collection complete"):fresh?MoonLoc.T("Koleksiyona eklendi","Added to Collection"):MoonLoc.T("Koleksiyonda","In Collection");
        OnLevelWonEconomy(fresh);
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
        InitAttemptForCurrentLevel(restart || history.Count==0);
        SetupTutorialForLevel();
        levelStartedAt=Time.unscaledTime;
        MoonTelemetry.LevelStart(index, level.id, restart, attemptStartOpt, attemptInitialBudget, lives, winStreak);
        resume=index;
        atlasFocus=index;
        atlasTargetScroll=index*AtlasNodeStep;
        PlayerPrefs.SetString(Last,level.id);
        PlayerPrefs.Save();
        RefreshProgress();
        Play(pick);
    }

    void Change(ScreenKind kind)
    {
        exhibitPlaying=false;
        screen=kind;
        entered=Time.unscaledTime;
        spun=false;
        night.SetFloat("_Gallery",kind==ScreenKind.Play?0:kind==ScreenKind.Home || kind==ScreenKind.Exhibit?1:2);
        foreach(var b in bodies)b.enabled=kind==ScreenKind.Play;
    }

    void Home()
    {
        RefreshProgress();
        atlasFocus=Mathf.Clamp(resume,0,Math.Max(0,chapters.Length-1));
        atlasScroll=atlasTargetScroll=atlasFocus*AtlasNodeStep;
        atlasVel=0;
        Display(atlasFocus,true);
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
        PrepareExhibitReplay();
        exhibitAction=PlayerPrefs.HasKey(Trail)?MoonLoc.T("Devam et","Continue"):MoonLoc.T("Tekrar oyna","Replay");
        Play(pick);
    }

    void Display(int index,bool home)
    {
        Change(home?ScreenKind.Home:ScreenKind.Exhibit);
        LoadShowcaseModel(index,home);
    }

    void LoadShowcaseModel(int index,bool home)
    {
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
        float pixels=heroSize*scale*(home?1.08f:1.04f)*zoom;
        float units=diameter/Mathf.Max(1f,pixels);
        lens.orthographicSize=Screen.height*.5f*units;
        float cx=home?heroX:mid;
        float y=heroY+Mathf.Sin(t*1.6f)*(home?2.5f:4f)+(home?0f:12*(1-Mathf.SmoothStep(0,1,t/.43f)));
        var offset=new Vector3(cx*scale-Screen.width*.5f,Screen.height*.5f-y*scale,0);
        lens.transform.SetPositionAndRotation(focus-view*(offset*units+Vector3.forward*24),view);
        night.SetVector("_Dial",new Vector4(cx*scale/Screen.width,1-heroY*scale/Screen.height,
            heroSize*scale/Screen.height,.5f*scale/Screen.height));
    }

    void ToggleSound()
    {
        muted=!muted;
        PlayerPrefs.SetInt(Save+"mute",muted?1:0);
        PlayerPrefs.Save();
        EnsureMusic();
        PlayUi();
    }

    void LayoutCollection()
    {
        float height=bottom-top;
        primary=new Rect(mid-156,bottom-155,312,66);
        pickList=new Rect(mid-156,bottom-74,150,62);
        shelf=new Rect(mid+6,bottom-74,150,62);
        reward=new Rect(mid-146,bottom-171,292,50);
        backHome=sound;
        heroX=mid;
        heroY=top+(height-90)*.5f;
        heroSize=Mathf.Min(336,height-366);
        prior=new Rect(left,bottom-207,54,52);
        following=new Rect(right-54,bottom-207,54,52);
        collectionPrev=new Rect(mid-118,top+36,30,26);
        collectionNext=new Rect(mid+88,top+36,30,26);
        float usableH=Mathf.Max(340f,(dockTop-10)-(top+92));
        float blockH=usableH*.5f;
        float rowH=(blockH-44f)*.5f;
        for(int s=0;s<2;s++)
        {
            float by=top+92+s*blockH;
            seriesClaimBtns[s]=new Rect(right-104,by+2,104,28);
            float y1=by+34,y2=y1+rowH+4;
            for(int c=0;c<3;c++)
            {
                int ti=s*5+c;
                if(ti<tiles.Length)tiles[ti]=new Rect(left+c*118,y1,112,rowH-2);
            }
            for(int c=0;c<2;c++)
            {
                int ti=s*5+3+c;
                if(ti<tiles.Length)tiles[ti]=new Rect(left+c*177,y2,171,rowH-2);
            }
        }
        LayoutAtlas();
    }

    bool Browse(Vector2 p)
    {
        if(HandleModalTap(p))return true;
        if(screen==ScreenKind.Home)return BrowseAtlas(p);
        if(screen==ScreenKind.Events)return BrowseEvents(p);
        if(screen==ScreenKind.Shop)return BrowseShop(p);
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
            else if(backHome.Contains(p)){if(fromGame)Home();else OpenSettings();}
            else if(shelf.Contains(p))OpenCollection();
            else for(int i=0;i<rows.Length;i++)
            {
                int n=page*PageSize+i;
                if(n>=chapters.Length || !rows[i].Contains(p))continue;
                if(fromGame && n==chapter && !Won)Change(ScreenKind.Play);
                else { weeklyActive=false; TryStartLevelWithEconomy(n); }
                break;
            }
        }
        else if(screen==ScreenKind.Collection)
        {
            if(HandleBottomNavTap(p))return true;
            int cabPages=(chapters.Length+CabinetSize-1)/CabinetSize;
            if(levels.Contains(p))Home();
            else if(sound.Contains(p))OpenPicker();
            else if(cabPages>1 && (collectionPrev.Contains(p) || collectionNext.Contains(p)))
            {
                cabinetPage=(cabinetPage+(collectionNext.Contains(p)?1:-1)+cabPages)%cabPages;
                Play(pick);
            }
            else
            {
                for(int s=0;s<2;s++)
                {
                    int sIdx=cabinetPage*2+s;
                    if(sIdx>=series.Length || !seriesClaimBtns[s].Contains(p))continue;
                    if(IsSeriesComplete(sIdx) && !IsChestClaimed(sIdx))ClaimSeriesChest(sIdx);
                    else
                    {
                        int firstUnsolved=sIdx*PageSize;
                        for(int k=sIdx*PageSize;k<Mathf.Min(chapters.Length,(sIdx+1)*PageSize);k++)
                            if(!earned[k]){firstUnsolved=k;break;}
                        weeklyActive=false;
                        TryStartLevelWithEconomy(firstUnsolved);
                    }
                    return true;
                }
                for(int i=0;i<tiles.Length;i++)
                {
                    int idx=cabinetPage*CabinetSize+i;
                    if(idx>=chapters.Length || !tiles[i].Contains(p))continue;
                    if(earned[idx])Inspect(idx);
                    else { weeklyActive=false; TryStartLevelWithEconomy(idx); }
                    break;
                }
            }
        }
        else
        {
            if(levels.Contains(p))OpenCollection();
            else if(backHome.Contains(p))Home();
            else if(exhibitMoves.Count>0 && exhibitReplayBtn.Contains(p))ToggleExhibitReplay();
            else if(advance.Contains(p)){ weeklyActive=false; TryStartLevelWithEconomy(chapter); }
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
