#if INTERLOCK_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Observation only. The external driver interacts through the operating system.
public sealed class PlaytestProbe : MonoBehaviour
{
    [Serializable] public class Target {public float x,y,dx,dy,offset;public bool visible,removed;}
    [Serializable] public class Frame
    { public int selected,count,touches,w,h,level,menuPage,analyticsEvents; public bool[] completed; public bool won,hasHint,canUndo,menuOpen; public uint blockers; public float zoom; public Vector2 guide,view; public float hintTarget; public float yaw,pitch; public string notice,lang; public Target[] parts; public Vector2 reset,hint,undo,replay,empty,levels,next,first,pageNext,pagePrev,langButton; public Vector2[] emptyPoints,levelRows; }
    InterlockGame game;
    string directory;
    uint lastBlockers;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartProbe()
    {
        if(Environment.GetEnvironmentVariable("GECME_QA")!="1" &&
           Array.IndexOf(Environment.GetCommandLineArgs(),"-gecmeQA")<0)return;
        var g=UnityEngine.Object.FindFirstObjectByType<InterlockGame>();
        if(g!=null)g.gameObject.AddComponent<PlaytestProbe>();
    }

    IEnumerator Start()
    {
        game=GetComponent<InterlockGame>();
        directory=Environment.GetEnvironmentVariable("GECME_QA_DIR");
        if(string.IsNullOrEmpty(directory)) directory=Path.Combine(Application.persistentDataPath,"Playtest");
        Directory.CreateDirectory(directory);
        Debug.Log("PLAYTEST "+directory);
        while(true)
        {
            yield return new WaitForSecondsRealtime(.20f);
            if(game.Puzzle==null)continue;
            int pieceCount=Mathf.Clamp(game.Level.pieces.Length,1,12);
            if(game.Feedback.Current!=0) lastBlockers=game.Feedback.Current;
            var frame=new Frame {selected=game.Selected,count=game.Freed,touches=game.TouchStarts,
                level=game.LevelIndex,menuPage=game.Hud.MenuPage,menuOpen=game.LevelMenu,
                analyticsEvents=game.Analytics!=null?game.Analytics.EventCount:0,
                pageNext=game.Hud.ActionCenter("pageNext"),pagePrev=game.Hud.ActionCenter("pagePrev"),
                levelRows=System.Array.ConvertAll(new[]{0,1,2,3,4},game.Hud.LevelRowCenter),completed=System.Array.ConvertAll(game.Levels,l=>PlayerPrefs.GetInt("gecme.done."+l.id)==1),
                levels=game.Hud.ActionCenter("levels"),next=game.Hud.ActionCenter("next"),first=game.Hud.ActionCenter("first"),
                won=game.Won,zoom=game.Studio.ZoomFactor,blockers=lastBlockers,view=game.Hud.ActionCenter("view"),
                guide=game.Selected>=0?game.Hud.GuideCenter():Vector2.zero,hasHint=game.HintTarget.HasValue,canUndo=game.CanUndo,
                hintTarget=game.HintTarget.GetValueOrDefault(),notice=game.Notice,lang=game.Language,w=Screen.width,h=Screen.height,
                reset=game.Hud.ActionCenter("reset"),hint=game.Hud.ActionCenter("hint"),undo=game.Hud.ActionCenter("undo"),replay=game.Hud.ActionCenter("replay"),
                langButton=game.Hud.ActionCenter("lang"),
                yaw=game.Studio.Lens.transform.eulerAngles.y,pitch=game.Studio.Lens.transform.eulerAngles.x,parts=new Target[pieceCount]};
            var emptyPoints=new System.Collections.Generic.List<Vector2>();
            foreach(var y in new[]{.53f,.43f,.36f,.64f,.30f})
                foreach(var x in new[]{.22f,.78f,.12f,.88f,.06f,.94f,.34f,.66f})
                {
                    var p=new Vector2(x*Screen.width,(1f-y)*Screen.height);
                    if(game.Hud.IsStage(p) && !game.Hud.GuideAt(p) && game.Studio.Pick(p)<0)emptyPoints.Add(new Vector2(x,y));
                }
            frame.emptyPoints=emptyPoints.ToArray();
            if(frame.emptyPoints.Length>0)frame.empty=frame.emptyPoints[0];
            for(int i=0;i<pieceCount;i++){
                int slot = (game.HintTarget.HasValue && i == game.Selected) ? game.HintAxisSlot : 0;
                var t=new Target {offset=game.Puzzle.Offset(i, slot),removed=game.Puzzle.Removed(i)};
                frame.parts[i]=t;
                if(t.removed)continue;
                Vector2 axis=game.Studio.SlideAxisPixels(i, slot);
                t.dx=axis.x/Screen.width;t.dy=-axis.y/Screen.height;
                var g=game.Studio.Piece(i);
                float best=-1000;
                foreach(var cell in game.Level.pieces[i].cells){
                    Vector3 pos=game.Studio.Lens.WorldToScreenPoint(g.TransformPoint(cell.Vector));
                    var point=(Vector2)pos;
                    if(game.Studio.Pick(point)!=i)continue;
                    var x=pos.x/Screen.width;var y=1-pos.y/Screen.height;
                    float margin=Mathf.Min(x,1-x,y-.15f,.81f-y);
                    if(margin>best && margin>.015f){best=margin;t.x=x;t.y=y;t.visible=true;}
                }
            }
            string tmp=Path.Combine(directory,"state.tmp"),dst=Path.Combine(directory,"state.json");
            File.WriteAllText(tmp,JsonUtility.ToJson(frame));
            if(File.Exists(dst))File.Delete(dst);File.Move(tmp,dst);
            string shot=Path.Combine(directory,"capture.txt");
            if(File.Exists(shot)){
                string name=Path.GetFileNameWithoutExtension(File.ReadAllText(shot).Trim());
                File.Delete(shot);
                if(!string.IsNullOrEmpty(name))ScreenCapture.CaptureScreenshot(Path.Combine(directory,name+".png"));
            }
        }
    }
}
#endif
