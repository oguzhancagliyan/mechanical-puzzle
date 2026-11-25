using UnityEngine;

public sealed class TableHud : MonoBehaviour
{
    InterlockGame game;
    Font regular, bold;
    GUIStyle type;
    static readonly Color ink=StudioArt.Hex("223F3D"), muted=StudioArt.Hex("526762");
    static readonly Color paper=StudioArt.Hex("F9F7F0"), snow=StudioArt.Hex("FAF8F1");
    float scale, left, right, top, bottom;
    Rect reset, hint, replay;

    public void Attach(InterlockGame owner)
    {
        game=owner;
        regular=Resources.Load<Font>("Type/Barlow-Regular");
        bold=Resources.Load<Font>("Type/Barlow-SemiBold");
    }

    void Layout()
    {
        Rect safe=Screen.safeArea;
        scale=Mathf.Max(.5f,Mathf.Min(safe.width/414f,safe.height/760f));
        float margin=23;
        left=safe.xMin/scale+margin;
        right=safe.xMax/scale-margin;
        top=(Screen.height-safe.yMax)/scale+18;
        bottom=(Screen.height-safe.yMin)/scale-21;
        reset=new Rect(right-46,top-2,46,44);
        hint=new Rect(right-91,bottom-70,80,48);
        replay=new Rect((left+right)/2-91,bottom-80,182,48);
    }

#if INTERLOCK_QA
    public Vector2 ActionCenter(string action)
    {
        Layout();
        Vector2 p=(action=="reset"?reset:action=="hint"?hint:replay).center*scale;
        return new Vector2(p.x/Screen.width,p.y/Screen.height);
    }
#endif

    public bool ActionAt(Vector2 screenPoint)
    {
        Layout();
        var p=new Vector2(screenPoint.x, Screen.height-screenPoint.y)/scale;
        if(reset.Contains(p) || (game.Won && replay.Contains(p))) {game.Restart();return true;}
        if(!game.Won && hint.Contains(p)) {game.Hint();return true;}
        return p.y < top+44 || p.y > bottom-(game.Won?132:91);
    }

    static void Box(Rect r, Color c, float radius=0)
    {
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }

    static void Line(Vector2 a,Vector2 b,Color c,float weight=1)
    {
        Vector2 d=b-a;
        if(d.sqrMagnitude<.001f)return;
        Matrix4x4 old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
        Box(new Rect(a.x,a.y-weight/2,d.magnitude,weight),c,weight/2);
        GUI.matrix=old;
    }

    void Text(Rect r,string s,int size,Color color,bool heavy=false,TextAnchor anchor=TextAnchor.MiddleLeft)
    {
        if(type==null)type=new GUIStyle();
        type.font=heavy?bold:regular;type.fontSize=Mathf.RoundToInt(size*scale);type.alignment=anchor;
        type.normal.textColor=color;type.clipping=TextClipping.Clip;
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        GUI.Label(new Rect(r.x*scale,r.y*scale,r.width*scale,r.height*scale),s,type);
        GUI.matrix=old;
    }

    static void Mark(float x,float y)
    {
        Line(new Vector2(x+1,y+16),new Vector2(x+16,y+7),StudioArt.ColorOf(0),6);
        Line(new Vector2(x+9,y+22),new Vector2(x+24,y+13),StudioArt.ColorOf(1),6);
        Line(new Vector2(x+17,y+16),new Vector2(x+17,y+1),StudioArt.ColorOf(2),6);
    }

    void ResetIcon()
    {
        Box(reset,new Color(.99f,.985f,.96f,.85f),22);
        var c=reset.center;
        Vector2 last=c;
        for(int j=0;j<=23;j++){
            float a=(-132+j*(286f/23))*Mathf.Deg2Rad;
            Vector2 pt=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*8.4f;
            if(j>0)Line(last,pt,ink,1.8f);last=pt;
        }
        Vector2 tip=c+new Vector2(-6,-6);
        Line(tip,tip+new Vector2(.4f,-4.8f),ink,1.8f);
        Line(tip,tip+new Vector2(4.9f,.2f),ink,1.8f);
    }

    void Direction()
    {
        int i=game.Selected;
        if(i<0 || game.Won)return;
        var piece=game.Studio.Piece(i);
        var center=piece.GetComponent<Renderer>().bounds.center;
        Vector3 screen=game.Studio.Lens.WorldToScreenPoint(center);
        Vector2 dir=game.Studio.AxisPixels(i);
        dir=new Vector2(dir.x,-dir.y).normalized;
        Vector2 start=new Vector2(screen.x, Screen.height-screen.y)/scale+dir*21;
        Vector2 end=start+dir*42;
        Vector2 normal=new Vector2(-dir.y,dir.x);
        Line(start,end,ink,4.4f);Line(start,end,snow,2.1f);
        Line(end,end-dir*9+normal*6,ink,4.4f);Line(end,end-dir*9-normal*6,ink,4.4f);
        Line(end,end-dir*9+normal*6,snow,2.1f);Line(end,end-dir*9-normal*6,snow,2.1f);
    }

    void OnGUI()
    {
        if(game==null || game.Puzzle==null || Event.current.type!=EventType.Repaint)return;
        Layout();
        var saved=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float width=right-left;
        Mark(left+2,top+9);
        Text(new Rect(left+36,top,112,40),"GEÇME",17,ink,true);
        ResetIcon();
        Box(new Rect(left,top+54,width,1),new Color(.12f,.21f,.2f,.19f));
        Text(new Rect(left-1,top+61,width,65),"Üçlü kilit",47,ink,true);
        Text(new Rect(left,top+121,width,26),"Üç parçayı birbirinden ayır.",17,muted);
        Direction();
        if(game.Won)
        {
            Box(new Rect(left,bottom-150,width,150),ink,24);
            Text(new Rect(left,bottom-142,width,47),"Kilit açıldı",32,snow,true,TextAnchor.MiddleCenter);
            Box(replay,paper,24);
            Text(replay,"Yeniden oyna",18,ink,true,TextAnchor.MiddleCenter);
        }
        else
        {
            float y=bottom-91;
            Box(new Rect(left,y,width,91),ink,19);
            string heading=game.Selected<0?"Bir parça seç":game.Level.pieces[game.Selected].name;
            string detail=game.Selected<0?"Parçayı kaydır · Boş alanda döndür":"Ok yönünde kaydır";
            if(game.Notice.Length>0)detail=game.Notice;
            float tx=left+16;
            Text(new Rect(tx,y+7,width-120,34),heading,22,snow,true);
            Text(new Rect(tx,y+44,width-112,38),detail,14,new Color(.82f,.88f,.85f));
            Box(hint,new Color(.98f,.98f,.94f,.14f),22);
            Text(hint,"İpucu",17,snow,true,TextAnchor.MiddleCenter);
        }
        float py=bottom-(game.Won?171:114);
        for(int i=0;i<3;i++){
            float x=left+2+i*15;
            Box(new Rect(x,py-4,9,9),game.Puzzle.Removed(i)?ink:StudioArt.ColorOf(i),4.5f);
            if(game.Puzzle.Removed(i)){
                Line(new Vector2(x+2,py),new Vector2(x+4,py+2),snow,1.2f);
                Line(new Vector2(x+4,py+2),new Vector2(x+7,py-2),snow,1.2f);
            }
        }
        Text(new Rect(left+51,py-13,135,26),game.Freed+" / 3 ayrıldı",14,muted,true);
        GUI.matrix=saved;
    }
}
