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
    { public int selected,count,touches,w,h; public bool won; public float yaw; public string notice; public Target[] parts; public Vector2 reset,hint,replay; }
    InterlockGame game;
    string directory;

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
            var frame=new Frame {selected=game.Selected,count=game.Freed,touches=game.TouchStarts,
                won=game.Won,notice=game.Notice,w=Screen.width,h=Screen.height,
                reset=game.Hud.ActionCenter("reset"),hint=game.Hud.ActionCenter("hint"),replay=game.Hud.ActionCenter("replay"),
                yaw=game.Studio.Lens.transform.eulerAngles.y,parts=new Target[3]};
            for(int i=0;i<3;i++){
                var t=new Target {offset=game.Puzzle.Offset(i),removed=game.Puzzle.Removed(i)};
                frame.parts[i]=t;
                if(t.removed)continue;
                Vector2 axis=game.Studio.AxisPixels(i);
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
