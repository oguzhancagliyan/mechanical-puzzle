using UnityEngine;

public sealed class TableHud : MonoBehaviour
{
    InterlockGame game;
    Font regular, bold;
    GUIStyle type;
    static readonly Color ink=StudioArt.Hex("223F3D"), muted=StudioArt.Hex("526762");
    static readonly Color paper=StudioArt.Hex("F9F7F0"), snow=StudioArt.Hex("FAF8F1");
    float scale, left, right, top, bottom;
    Rect reset, hint, undo, replay, viewButton, levelsButton, next, muteButton, reassemble;
    int menuPage;
    const int PageSize=5;
    static readonly Color blocked=StudioArt.Hex("737C76"), guide=StudioArt.Hex("205C56"),
        solution=StudioArt.Hex("AB6418");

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
        levelsButton=new Rect(left+36,top-2,96,44);
        viewButton=new Rect(right-165,top-2,109,44);
        muteButton=new Rect(viewButton.x-54,top-2,44,44);
        hint=new Rect(right-91,bottom-70,80,48);
        undo=new Rect(hint.x-56,bottom-70,48,48);
        float half=(right-left-36)*.5f;
        replay=new Rect(left+12,bottom-80,game.HasNext?half:right-left-24,48);
        next=new Rect(replay.xMax+12,replay.y,half,48);
        reassemble=new Rect(right-118,bottom-138,106,36);
    }

#if INTERLOCK_QA
    public int MenuPage => menuPage;

    public Vector2 LevelRowCenter(int row)
    {
        Layout();
        Vector2 p=LevelRow(row).center*scale;
        return new Vector2(p.x/Screen.width,p.y/Screen.height);
    }

    public Vector2 ActionCenter(string action)
    {
        Layout();
        Vector2 p=(action=="first"?LevelRow(0):action=="pageNext"?PageArrow(true):action=="pagePrev"?PageArrow(false):
            action=="lang"?LangToggle():action=="reset"?reset:action=="hint"?hint:action=="undo"?undo:action=="view"?viewButton:
            action=="mute"?muteButton:action=="levels"?levelsButton:action=="next"?next:replay).center*scale;
        return new Vector2(p.x/Screen.width,p.y/Screen.height);
    }
#endif

    public bool ActionAt(Vector2 screenPoint)
    {
        Layout();
        var p=new Vector2(screenPoint.x, Screen.height-screenPoint.y)/scale;
        if (game.Cinematic != null && game.Cinematic.Active)
            return game.Cinematic.HandleTouch(p, left, right, bottom);
        if (new Rect(left - 4, top - 2, 36, 40).Contains(p) && game.Cinematic != null && game.Cinematic.HandleLogoTap())
            return true;
        if(levelsButton.Contains(p))
        {
            menuPage=game.LevelIndex/PageSize;
            game.ToggleLevels();
            return true;
        }
        if(muteButton.Contains(p)) { game.ToggleMute(); return true; }
        if(game.LevelMenu)
        {
            if(LangToggle().Contains(p)) game.ToggleLanguage();
            else if(CopyLogButton().Contains(p)) game.CopyAnalyticsLog();
            else if(DailyButton().Contains(p)) game.StartDailyLock();
            else if(ShowcaseButton().Contains(p)) game.OpenShowcase();
            else if(PageArrow(false).Contains(p) && menuPage>0)menuPage--;
            else if(PageArrow(true).Contains(p) && (menuPage+1)*PageSize<game.Levels.Length)menuPage++;
            else for(int row=0;row<PageSize;row++)
                if(LevelRow(row).Contains(p)) {game.LoadLevel(menuPage*PageSize+row);break;}
            return true;
        }
        if(game.ShowcaseMode)
        {
            if(ShowcasePrev().Contains(p)) { game.StepShowcase(-1); return true; }
            if(ShowcaseNext().Contains(p)) { game.StepShowcase(1); return true; }
            if(ShowcasePlay().Contains(p)) { game.ExitShowcase(true); return true; }
            if(viewButton.Contains(p)) { game.ResetView(); return true; }
            if(reset.Contains(p)) { game.ExitShowcase(false); return true; }
            return !StageContains(p);
        }
        if(game.Won && game.CanReassemble && reassemble.Contains(p)) {game.Reassemble();return true;}
        if(game.Won && game.HasNext && next.Contains(p)) {game.LoadLevel(game.LevelIndex+1);return true;}
        if(reset.Contains(p) || (game.Won && replay.Contains(p))) {game.Restart();return true;}
        if(viewButton.Contains(p)) {game.ResetView();return true;}
        if(!game.Won && game.CanUndo && undo.Contains(p)) {game.Undo();return true;}
        if(!game.Won && game.HintsAvailable && hint.Contains(p)) {game.Hint();return true;}
        return !StageContains(p);
    }

    bool StageContains(Vector2 point)
    {
        if (game.Cinematic != null && game.Cinematic.Active)
            return game.Cinematic.PanelHidden || point.y < bottom - 96f;
        return point.x>=left-15 && point.x<=right+15 && point.y>=top+143 &&
            point.y<=bottom-(game.Won?152:94);
    }

    public bool IsStage(Vector2 screenPoint)
    {
        Layout();
        return StageContains(ToGui(screenPoint));
    }

    Vector2 ToGui(Vector2 point) => new Vector2(point.x,Screen.height-point.y)/scale;

    public bool GuideAt(Vector2 screenPoint) => GuideAt(screenPoint, out _);

    public bool GuideAt(Vector2 screenPoint, out int axisSlot)
    {
        axisSlot = 0;
        if(game.Selected<0 || game.Won)return false;
        Layout();
        Vector2 pt = ToGui(screenPoint);
        if (game.HintTarget.HasValue)
        {
            int slot = game.HintAxisSlot;
            GuideGeometry(game.Selected, slot, out _, out Vector2 origin, out Vector2 direction);
            Vector2 delta = pt - origin;
            float projected = Vector2.Dot(delta, direction);
            float sign = HintSign();
            float low = Mathf.Min(0, 42 * sign);
            float high = Mathf.Max(0, 42 * sign);
            Vector2 nearest = direction * Mathf.Clamp(projected, low, high);
            axisSlot = slot;
            return (delta - nearest).sqrMagnitude <= 25f * 25f;
        }
        int axes = game.Puzzle.AxisCount(game.Selected);
        float bestDistSq = 25f * 25f;
        bool hit = false;
        for (int slot = 0; slot < axes; slot++)
        {
            GuideGeometry(game.Selected, slot, out _, out Vector2 origin, out Vector2 direction);
            Vector2 delta = pt - origin;
            float projected = Vector2.Dot(delta, direction);
            Vector2 nearest = direction * Mathf.Clamp(projected, -49f, 49f);
            float distSq = (delta - nearest).sqrMagnitude;
            if (distSq <= bestDistSq)
            {
                bestDistSq = distSq;
                axisSlot = slot;
                hit = true;
            }
        }
        return hit;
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
        Quaternion rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(a.x,a.y,0),rotation,Vector3.one);
        Box(new Rect(0,-weight/2,d.magnitude,weight),c,weight/2);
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

    void MuteIcon()
    {
        bool muted = game.Muted;
        Box(muteButton,new Color(.99f,.985f,.96f,.85f),22);
        var c=muteButton.center;
        Color fg = muted ? mutedColor() : ink;
        // Minimal speaker body + cone
        Box(new Rect(c.x-8f,c.y-3f,4.5f,6f),fg,1f);
        Line(new Vector2(c.x-3.5f,c.y-3f),new Vector2(c.x+1.5f,c.y-6.5f),fg,2.2f);
        Line(new Vector2(c.x-3.5f,c.y+3f),new Vector2(c.x+1.5f,c.y+6.5f),fg,2.2f);
        Line(new Vector2(c.x+1.5f,c.y-6.5f),new Vector2(c.x+1.5f,c.y+6.5f),fg,2.2f);
        if (muted)
        {
            Line(new Vector2(c.x+4.5f,c.y-3.5f),new Vector2(c.x+9.5f,c.y+3.5f),fg,2f);
            Line(new Vector2(c.x+9.5f,c.y-3.5f),new Vector2(c.x+4.5f,c.y+3.5f),fg,2f);
        }
        else
        {
            Line(new Vector2(c.x+4.8f,c.y-3.2f),new Vector2(c.x+5.8f,c.y),fg,1.7f);
            Line(new Vector2(c.x+5.8f,c.y),new Vector2(c.x+4.8f,c.y+3.2f),fg,1.7f);
            Line(new Vector2(c.x+7.8f,c.y-5.5f),new Vector2(c.x+9.2f,c.y),fg,1.7f);
            Line(new Vector2(c.x+9.2f,c.y),new Vector2(c.x+7.8f,c.y+5.5f),fg,1.7f);
        }
    }

    static Color mutedColor() => StudioArt.Hex("7A8884");

    void UndoButton()
    {
        bool active = game.CanUndo;
        Box(undo, new Color(.98f, .98f, .94f, active ? .14f : .06f), 22);
        Color fg = active ? snow : new Color(.82f, .88f, .85f, .38f);
        var c = undo.center;
        // Clean left-curving undo arrow
        Line(new Vector2(c.x - 6.5f, c.y - 2.5f), new Vector2(c.x + 3f, c.y - 2.5f), fg, 2f);
        Line(new Vector2(c.x - 6.5f, c.y - 2.5f), new Vector2(c.x - 2.5f, c.y - 6.5f), fg, 2f);
        Line(new Vector2(c.x - 6.5f, c.y - 2.5f), new Vector2(c.x - 2.5f, c.y + 1.5f), fg, 2f);
        Vector2 last = new Vector2(c.x + 3f, c.y - 2.5f);
        for (int j = 1; j <= 8; j++)
        {
            float a = (-90f + j * (180f / 8f)) * Mathf.Deg2Rad;
            Vector2 pt = new Vector2(c.x + 3f, c.y + 2f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.5f;
            Line(last, pt, fg, 2f);
            last = pt;
        }
        Line(last, new Vector2(c.x - 3.5f, c.y + 6.5f), fg, 2f);
    }

    void Arrow(Vector2 origin,Vector2 direction,float length,Color color,bool available)
    {
        Vector2 end=origin+direction*length;
        Vector2 cross=new Vector2(-direction.y,direction.x);
        if(available) Line(origin,end,color,3.5f);
        else for(int i=0;i<3;i++)
            Line(origin+direction*(3+i*9),origin+direction*(8+i*9),color,2f);
        Line(end,end-direction*10+cross*7,color,3.3f);
        Line(end,end-direction*10-cross*7,color,3.3f);
        if(!available)Line(end-direction*11+cross*7,end-direction*11-cross*7,color,2.4f);
    }

    void GuideGeometry(int i, int axisSlot, out Vector3 screen, out Vector2 origin, out Vector2 direction)
    {
        var center=game.Studio.PieceBounds(i).center;
        screen=game.Studio.Lens.WorldToScreenPoint(center);
        var axis=game.Studio.GuideAxis(i, axisSlot);
        direction=new Vector2(axis.X,-axis.Y).normalized;
        origin=ToGui(screen);
        origin.x=Mathf.Clamp(origin.x,left+56,right-56);
        origin.y=Mathf.Clamp(origin.y,top+204,bottom-160);
    }

    float HintSign() => Mathf.Sign(game.HintTarget.Value-game.Puzzle.Offset(game.Selected, game.HintAxisSlot));

    void Direction()
    {
        int i=game.Selected;
        if(i<0 || game.Won)return;
        if(game.HintTarget.HasValue)
        {
            int slot = game.HintAxisSlot;
            GuideGeometry(i, slot, out Vector3 screen, out Vector2 origin, out Vector2 direction);
            float delta=game.HintTarget.Value-game.Puzzle.Offset(i, slot);
            Vector2 end=direction*HintSign();
            Line(origin,end*42+origin,paper,9);
            Arrow(origin,end,42,solution,true);
            if (!game.Puzzle.CanExit(i, slot, delta>0?1:-1))
            {
                Vector2 projected=game.Studio.AxisPixels(i, slot);
                Vector2 target=new Vector2(screen.x+projected.x*delta,
                    Screen.height-screen.y-projected.y*delta)/scale;
                if(target.x>=left && target.x<=right && target.y>=top+170 && target.y<bottom-120)
                {
                    Box(new Rect(target.x-7,target.y-7,14,14),paper,7);
                    Box(new Rect(target.x-4,target.y-4,8,8),solution,4);
                }
            }
            return;
        }

        int axes = game.Puzzle.AxisCount(i);
        GuideGeometry(i, 0, out _, out Vector2 baseOrigin, out _);
        Box(new Rect(baseOrigin.x-7,baseOrigin.y-7,14,14),paper,7);
        for (int slot = 0; slot < axes; slot++)
        {
            GuideGeometry(i, slot, out _, out Vector2 origin, out Vector2 direction);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Vector2 dir=direction*sign;
                bool available=game.Puzzle.CanSlide(i, slot, sign);
                Line(origin+dir*10,origin+dir*49,paper,9);
                Arrow(origin+dir*10,dir,39,available?guide:blocked,available);
            }
        }
    }

    void DrawOnboarding()
    {
        int stage = game.OnboardingStage;
        if (stage == 0) return;
        float t = Time.unscaledTime;
        if (stage == 1)
        {
            // Subtle animated 360-degree orbit hint pill in upper-right empty space (non-blocking)
            Rect pill = new Rect(right - 134f, top + 156f, 134f, 36f);
            Box(pill, new Color(.99f, .985f, .96f, .86f), 18f);
            Vector2 arcCenter = new Vector2(pill.x + 22f, pill.center.y);
            Vector2 prev = Vector2.zero;
            for (int j = 0; j <= 14; j++)
            {
                float a = (-140f + j * (280f / 14f)) * Mathf.Deg2Rad;
                Vector2 pt = arcCenter + new Vector2(Mathf.Cos(a) * 10f, Mathf.Sin(a) * 6f);
                if (j > 0) Line(prev, pt, new Color(.13f, .25f, .24f, .38f), 1.6f);
                prev = pt;
            }
            float phase = Mathf.Sin(t * 2.4f);
            float dotAngle = phase * 1.6f;
            Vector2 dot = arcCenter + new Vector2(Mathf.Cos(dotAngle) * 10f, Mathf.Sin(dotAngle) * 6f);
            Box(new Rect(dot.x - 3.5f, dot.y - 3.5f, 7f, 7f), guide, 3.5f);
            Text(new Rect(pill.x + 38f, pill.y, pill.width - 44f, pill.height), GameLocale.T("onboard_orbit"), 13, ink, true);
            return;
        }
        if (stage == 2)
        {
            // Soft pulsing ring over the first free-to-exit piece after initial orbit
            int freePiece = -1;
            for (int i = 0; i < game.Level.pieces.Length; i++)
            {
                if (!game.Puzzle.Removed(i) && (game.Puzzle.CanExit(i, -1) || game.Puzzle.CanExit(i, 1)))
                {
                    freePiece = i;
                    break;
                }
            }
            if (freePiece < 0) return;
            Vector3 screen = game.Studio.Lens.WorldToScreenPoint(game.Studio.PieceBounds(freePiece).center);
            Vector2 center = ToGui(screen);
            if (screen.z <= 0f || !StageContains(center)) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
            float size = Mathf.Lerp(26f, 38f, pulse);
            float alpha = Mathf.Lerp(0.75f, 0.25f, pulse);
            Box(new Rect(center.x - size * .5f, center.y - size * .5f, size, size), new Color(.67f, .39f, .09f, alpha), size * .5f);
            float inner = size - 6f;
            Box(new Rect(center.x - inner * .5f, center.y - inner * .5f, inner, inner), new Color(.99f, .985f, .96f, alpha * .75f), inner * .5f);
            return;
        }
        if (stage == 11)
        {
            // L11 Stone Gate: subtle non-blocking matte fixed-frame pill (does not spoil solution)
            Rect pill = new Rect(right - 134f, top + 156f, 134f, 36f);
            Box(pill, new Color(.99f, .985f, .96f, .88f), 18f);
            // Minimal padlock/anchor icon
            Vector2 ic = new Vector2(pill.x + 20f, pill.center.y);
            Box(new Rect(ic.x - 6f, ic.y - 1f, 12f, 9f), StudioArt.Hex("8C8476"), 2f);
            Line(new Vector2(ic.x - 3.5f, ic.y - 1f), new Vector2(ic.x - 3.5f, ic.y - 6f), StudioArt.Hex("8C8476"), 2f);
            Line(new Vector2(ic.x + 3.5f, ic.y - 1f), new Vector2(ic.x + 3.5f, ic.y - 6f), StudioArt.Hex("8C8476"), 2f);
            Line(new Vector2(ic.x - 3.5f, ic.y - 6f), new Vector2(ic.x + 3.5f, ic.y - 6f), StudioArt.Hex("8C8476"), 2f);
            Text(new Rect(pill.x + 34f, pill.y, pill.width - 40f, pill.height), GameLocale.T("onboard_anchor"), 13, ink, true);
            return;
        }
        if (stage == 14)
        {
            // L14 Captive: animated half-slide stop ghost pill (teaches park-halfway concept without spoiling piece)
            Rect pill = new Rect(right - 150f, top + 156f, 150f, 36f);
            Box(pill, new Color(.99f, .985f, .96f, .88f), 18f);
            float railX = pill.x + 12f, railY = pill.center.y;
            Line(new Vector2(railX, railY), new Vector2(railX + 24f, railY), new Color(.13f, .25f, .24f, .32f), 2f);
            Line(new Vector2(railX + 14f, railY - 5f), new Vector2(railX + 14f, railY + 5f), solution, 2f);
            float cycle = Mathf.PingPong(t * 0.9f, 1f);
            float ease = cycle * cycle * (3f - 2f * cycle);
            float dotX = Mathf.Lerp(railX + 1f, railX + 14f, ease);
            Box(new Rect(dotX - 3.5f, railY - 3.5f, 7f, 7f), guide, 3.5f);
            Text(new Rect(pill.x + 42f, pill.y, pill.width - 48f, pill.height), GameLocale.T("onboard_captive"), 13, ink, true);
            return;
        }
        if (stage == 21)
        {
            // L21 Corner: animated 2-axis L-corner ghost pill (teaches right-angle slide without spoiling solution)
            Rect pill = new Rect(right - 166f, top + 156f, 166f, 36f);
            Box(pill, new Color(.99f, .985f, .96f, .88f), 18f);
            Vector2 p0 = new Vector2(pill.x + 14f, pill.center.y - 6f);
            Vector2 p1 = new Vector2(pill.x + 28f, pill.center.y - 6f);
            Vector2 p2 = new Vector2(pill.x + 28f, pill.center.y + 7f);
            Line(p0, p1, new Color(.13f, .25f, .24f, .35f), 2f);
            Line(p1, p2, new Color(.13f, .25f, .24f, .35f), 2f);
            float cyc = (t * 0.65f) % 1.3f;
            Vector2 dot = cyc < 0.5f ? Vector2.Lerp(p0, p1, cyc / 0.5f) :
                          cyc < 1.0f ? Vector2.Lerp(p1, p2, (cyc - 0.5f) / 0.5f) : p2;
            Box(new Rect(dot.x - 3.5f, dot.y - 3.5f, 7f, 7f), guide, 3.5f);
            Text(new Rect(pill.x + 38f, pill.y, pill.width - 44f, pill.height), GameLocale.T("onboard_corner"), 13, ink, true);
        }
    }

    void DrawContact()
    {
        float strength=game.Feedback.Strength;
        if(strength<=0f)return;
        Vector3 screen=game.Studio.Lens.WorldToScreenPoint(game.Feedback.Point);
        Vector2 center=ToGui(screen);
        if(screen.z<=0f || !StageContains(center))return;
        float size=Mathf.Lerp(24f,12f,strength);
        Color ring=new Color(.11f,.55f,.52f,strength);
        Box(new Rect(center.x-size/2,center.y-size/2,size,size),ring,size/2);
        float core=size-4;
        Box(new Rect(center.x-core/2,center.y-core/2,core,core),new Color(.98f,1f,.98f,strength),core/2);
    }

#if INTERLOCK_QA
    public Vector2 GuideCenter()
    {
        Layout();
        int slot = game.HintTarget.HasValue ? game.HintAxisSlot : 0;
        GuideGeometry(game.Selected, slot, out _, out Vector2 origin, out Vector2 direction);
        Vector2 point=(origin+direction*(game.HintTarget.HasValue?HintSign()*32f:34f))*scale;
        return new Vector2(point.x/Screen.width,point.y/Screen.height);
    }
#endif

    Rect LevelRow(int row) => new Rect(left+14,top+123+row*56,right-left-28,48);
    Rect PageArrow(bool forward) => new Rect(forward?right-66:left+14,top+414,52,38);
    Rect LangToggle() => new Rect(right-90,top+70,76,34);
    Rect CopyLogButton() => new Rect(right-148,top+70,50,34);
    Rect DailyButton() => new Rect(left,top+476,(right-left-10)*.5f,48);
    Rect ShowcaseButton() => new Rect(left+(right-left-10)*.5f+10,top+476,(right-left-10)*.5f,48);
    Rect ShowcasePrev() => new Rect(left+12,bottom-70,44,44);
    Rect ShowcaseNext() => new Rect(left+64,bottom-70,44,44);
    Rect ShowcasePlay() => new Rect(right-92,bottom-70,80,44);

    void PageNavButton(Rect rect, string symbol, bool enabled)
    {
        Color bg = enabled ? StudioArt.Hex("E3E0D3") : new Color(.92f, .91f, .87f, .45f);
        Color fg = enabled ? ink : new Color(.13f, .25f, .24f, .25f);
        Box(rect, bg, 19);
        Text(new Rect(rect.x, rect.y - 2, rect.width, rect.height), symbol, 26, fg, true, TextAnchor.MiddleCenter);
    }

    void LevelPicker()
    {
        Box(new Rect(left,top+55,right-left,411),paper,20);
        int pageStart=menuPage*PageSize;
        string collId=pageStart<game.Levels.Length ? game.Levels[pageStart].collection : "flow";
        Text(new Rect(left+15,top+60,right-left-170,34),GameLocale.T("levels"),26,ink,true);
        Text(new Rect(left+15,top+93,right-left-170,22),GameLocale.CollectionName(collId),13,muted,true);
        Rect logRect=CopyLogButton();
        Box(logRect,StudioArt.Hex("EBE9DE"),17);
        Text(logRect,GameLocale.T("copy_log"),13,muted,true,TextAnchor.MiddleCenter);
        Rect langRect=LangToggle();
        Box(langRect,StudioArt.Hex("EBE9DE"),17);
        bool tr=GameLocale.IsTurkish;
        float halfW=langRect.width*.5f;
        Box(new Rect(tr?langRect.x+2:langRect.x+halfW,langRect.y+2,halfW-2,langRect.height-4),ink,15);
        Text(new Rect(langRect.x,langRect.y,halfW,langRect.height),"TR",13,tr?snow:ink,true,TextAnchor.MiddleCenter);
        Text(new Rect(langRect.x+halfW,langRect.y,halfW,langRect.height),"EN",13,tr?ink:snow,true,TextAnchor.MiddleCenter);
        for(int row=0;row<PageSize;row++)
        {
            int index=menuPage*PageSize+row;
            if(index>=game.Levels.Length)break;
            Rect r=LevelRow(row);
            Box(r,index==game.LevelIndex?ink:StudioArt.Hex("EBE9DE"),14);
            Color c=index==game.LevelIndex?snow:ink;
            Text(new Rect(r.x+13,r.y,r.width-78,r.height),(index+1)+"   "+GameLocale.LevelTitle(game.Levels[index]),18,c,true);
            if(game.Completed(index))
                Text(new Rect(r.xMax-66,r.y,60,r.height),GameLocale.T("done"),15,c,true,TextAnchor.MiddleCenter);
        }
        int totalPages=(game.Levels.Length+PageSize-1)/PageSize;
        PageNavButton(PageArrow(false),"‹",menuPage>0);
        PageNavButton(PageArrow(true),"›",menuPage+1<totalPages);
        Text(new Rect(left+72,top+414,right-left-144,38),(menuPage+1)+" / "+totalPages,15,muted,true,TextAnchor.MiddleCenter);

        // Quick bar below Level Picker: Offline Daily Lock + 360° Collection Showcase
        Rect dailyRect=DailyButton();
        bool dailyDone=game.DailyCompleted;
        Box(dailyRect,dailyDone?StudioArt.Hex("228783"):ink,16);
        string dailyLabel=GameLocale.T(dailyDone?"daily_done":"daily_lock")+" · #"+(game.DailyLevelIndex+1);
        Text(dailyRect,dailyLabel,14,snow,true,TextAnchor.MiddleCenter);

        Rect showRect=ShowcaseButton();
        int doneCount=game.CompletedCount;
        Box(showRect,paper,16);
        string showLabel=GameLocale.T("showcase")+" · "+doneCount+"/"+game.Levels.Length;
        Text(showRect,showLabel,14,doneCount>0?ink:muted,true,TextAnchor.MiddleCenter);
    }

    void Button(Rect rect,string text)
    {
        Box(rect,paper,22);
        Text(rect,text,16,ink,true,TextAnchor.MiddleCenter);
    }

    void Progress(int n)
    {
        float py=bottom-(game.Won?171:114);
        int movable=game.MovableCount;
        float maxDots=Mathf.Min(movable,12);
        float dot=9f;
        float gap=Mathf.Max(4f,Mathf.Min(6f,(right-left-51-maxDots*dot)/Mathf.Max(1,maxDots-1)));
        float total=maxDots*dot+(maxDots-1)*gap;
        float x=left+2;
        int drawn=0;
        for(int i=0;i<n && drawn<maxDots;i++){
            if(game.Puzzle.Fixed(i))continue;
            float dx=x+drawn*(dot+gap);
            Box(new Rect(dx,py-4,dot,dot),game.Puzzle.Removed(i)?ink:game.Studio.PieceColor(i),4.5f);
            if(game.Puzzle.Removed(i)){
                Line(new Vector2(dx+2,py),new Vector2(dx+4,py+2),snow,1.2f);
                Line(new Vector2(dx+4,py+2),new Vector2(dx+7,py-2),snow,1.2f);
            }
            drawn++;
        }
        float textX=left+2+total+12;
        float textW=Mathf.Max(0f,right-textX);
        Text(new Rect(textX,py-13,textW,26),GameLocale.F("freed_fmt",game.Freed,movable),14,muted,true);
    }

    void OnGUI()
    {
        if(game==null || game.Puzzle==null || Event.current.type!=EventType.Repaint)return;
        Layout();
        int n=game.Level.pieces.Length;
        var saved=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if (game.Cinematic != null && game.Cinematic.Active)
        {
            game.Cinematic.DrawOverlay(left, right, bottom, Box, Text);
            GUI.matrix = saved;
            return;
        }
        float width=right-left;
        Mark(left+2,top+9);
        Button(levelsButton,GameLocale.T(game.LevelMenu?"close":"levels"));
        MuteIcon();
        ResetIcon();
        Button(viewButton,GameLocale.T("reset_view"));
        Box(new Rect(left,top+54,width,1),new Color(.12f,.21f,.2f,.19f));
        Text(new Rect(left-1,top+62,width,55),GameLocale.LevelTitle(game.Level),40,ink,true);
        Text(new Rect(left,top+118,width,26),GameLocale.LevelLesson(game.Level),15,muted);
        if(!game.LevelMenu){DrawOnboarding();DrawContact();Direction();}
        if(game.ShowcaseMode)
        {
            float y=bottom-91;
            Box(new Rect(left,y,width,91),ink,19);
            PageNavButton(ShowcasePrev(),"‹",game.CompletedCount>1);
            PageNavButton(ShowcaseNext(),"›",game.CompletedCount>1);
            float midX=left+118, midW=Mathf.Max(40f,right-102-midX);
            Text(new Rect(midX,y+12,midW,28),GameLocale.CollectionName(game.Level.collection),14,snow,true);
            Text(new Rect(midX,y+44,midW,26),GameLocale.T("showcase_sub"),13,new Color(.82f,.88f,.85f));
            Box(ShowcasePlay(),paper,20);
            Text(ShowcasePlay(),GameLocale.T("play_lock"),15,ink,true,TextAnchor.MiddleCenter);
        }
        else if(game.Won)
        {
            Box(new Rect(left,bottom-150,width,150),ink,24);
            bool showReassemble = game.CanReassemble || game.Reassembling;
            bool firstClear = game.WonFirstTime;
            float titleTop = firstClear ? bottom - 144 : bottom - 138;
            if (showReassemble)
            {
                Text(new Rect(left+18,titleTop,width-142,36),GameLocale.T("unlocked"),26,snow,true,TextAnchor.MiddleLeft);
                if (firstClear)
                    Text(new Rect(left+18,bottom-109,width-142,20),GameLocale.F("added_collection",game.CompletedCount,game.Levels.Length),13,new Color(.82f,.90f,.86f),true,TextAnchor.MiddleLeft);
                Box(reassemble,new Color(.98f,.98f,.94f,game.Reassembling?.08f:.15f),18);
                Text(reassemble,GameLocale.T(game.Reassembling?"reassembling":"reassemble"),13,snow,true,TextAnchor.MiddleCenter);
            }
            else
            {
                Text(new Rect(left,titleTop,width,36),GameLocale.T("unlocked"),28,snow,true,TextAnchor.MiddleCenter);
                if (firstClear)
                    Text(new Rect(left,bottom-109,width,20),GameLocale.F("added_collection",game.CompletedCount,game.Levels.Length),13,new Color(.82f,.90f,.86f),true,TextAnchor.MiddleCenter);
            }
            if (game.HasNext)
            {
                // Secondary: Play again (calm translucent), Primary: Next level (bright paper)
                Box(replay,new Color(.98f,.98f,.94f,.15f),24);
                Text(replay,GameLocale.T("replay"),16,snow,true,TextAnchor.MiddleCenter);
                Button(next,GameLocale.T("next_level"));
            }
            else
            {
                Box(replay,paper,24);
                Text(replay,GameLocale.T("replay"),16,ink,true,TextAnchor.MiddleCenter);
            }
        }
        else
        {
            float y=bottom-91;
            Box(new Rect(left,y,width,91),ink,19);
            bool dual = game.Selected >= 0 && game.Puzzle.AxisCount(game.Selected) > 1;
            string heading=game.Selected<0?GameLocale.T("tap_piece"):
                GameLocale.F(dual?"selected_dual_fmt":"selected_fmt",GameLocale.PieceName(game.Level.pieces[game.Selected].name));
            string detail=game.Selected<0?GameLocale.T("drag_prompt"):
                dual?GameLocale.T("drag_dual"):
                game.Studio.GuideAxis(game.Selected).Depth?GameLocale.T("drag_depth"):GameLocale.T("drag_piece");
            if(game.HintTarget.HasValue)
            {
                int hSlot = game.HintAxisSlot;
                float remaining=game.HintTarget.Value-game.Puzzle.Offset(game.Selected, hSlot);
                detail=GameLocale.HintDetail(game.Puzzle.CanExit(game.Selected, hSlot, remaining>0?1:-1),remaining);
            }
            else if(game.Notice.Length>0)detail=game.Notice;

            float tx=left+16;
            float swatchOffset=game.Selected>=0?22f:0f;
            float textWidth=width-(game.HintsAvailable?168:88);
            if(game.Selected>=0)
                Box(new Rect(tx,y+17,14,14),game.Studio.PieceColor(game.Selected),7);
            Text(new Rect(tx+swatchOffset,y+7,textWidth-swatchOffset,34),heading,22,snow,true);
            Text(new Rect(tx,y+44,textWidth,38),detail,14,new Color(.82f,.88f,.85f));
            UndoButton();
            if(game.HintsAvailable)
            {
                Box(hint,new Color(.98f,.98f,.94f,.14f),22);
                Text(hint,GameLocale.T("hint"),17,snow,true,TextAnchor.MiddleCenter);
            }
        }
        if(!game.ShowcaseMode)Progress(n);
        if(game.LevelMenu)LevelPicker();
        GUI.matrix=saved;
    }
}
