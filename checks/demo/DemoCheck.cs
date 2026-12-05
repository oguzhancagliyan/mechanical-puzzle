using System;
using System.Collections.Generic;
using System.Globalization;

partial class DemoCheck
{
    static string Key(Motion motion)
    {
        var offsets = new string[motion.Count];
        for (int i=0;i<motion.Count;i++)
            offsets[i]=motion.Removed(i)?"x":(motion.AxisCount(i)>1
                ?motion.Offset(i,0).ToString("R",CultureInfo.InvariantCulture)+"|"+motion.Offset(i,1).ToString("R",CultureInfo.InvariantCulture)
                :motion.Offset(i,0).ToString("R",CultureInfo.InvariantCulture));
        return string.Join(",",offsets);
    }

    static double PieceShift(Motion state, int p, int dim, int[][] axes, int[][] axes2)
    {
        double s = axes[p][dim] * (double)state.Offset(p, 0);
        if (axes2 != null && axes2[p] != null) s += axes2[p][dim] * (double)state.Offset(p, 1);
        return s;
    }

    static void VerifyTravel(Motion state,int p,int slot,double target,int[][][] cells,int[][] axes,int[][] axes2)
    {
        double start=state.Offset(p,slot);
        int[] moveAxis = slot == 0 ? axes[p] : axes2[p];
        for(int q=0;q<state.Count;q++)
        {
            if(p==q || state.Removed(q))continue;
            foreach(var a in cells[p]) foreach(var b in cells[q])
            {
                double lo=0,hi=1;
                for(int k=0;k<3 && lo<hi;k++)
                {
                    double gap=a[k]+PieceShift(state,p,k,axes,axes2)-b[k]-PieceShift(state,q,k,axes,axes2);
                    double d=moveAxis[k]*(target-start);
                    const double inside=.99999;
                    if(d==0) { if(Math.Abs(gap)>=inside) hi=lo; continue; }
                    double t0=(-inside-gap)/d,t1=(inside-gap)/d;
                    lo=Math.Max(lo,Math.Min(t0,t1));hi=Math.Min(hi,Math.Max(t0,t1));
                }
                if(lo<hi)throw new Exception("Swept volumes intersect: piece "+p+" vs "+q+" "+Key(state)+" -> "+target+" cells "+string.Join(",",a)+"/"+string.Join(",",b));
            }
        }
    }

    static Motion Step(Motion start,int i,int slot,float delta,out float reached)
    {
        Motion next=start.Copy();
        reached=next.Slide(i,slot,delta,out bool auto);
        if(auto && !next.FinishExit(i,slot,delta>0?1:-1))throw new Exception("Invalid separation");
        return next;
    }

    static void SameRailContact()
    {
        var motion=new Motion(new[]{new[]{new[]{0,-2,0}},new[]{new[]{0,-1,0}},new[]{new[]{2,3,0}}},
                              new[]{new[]{0,1,0},new[]{0,1,0},new[]{0,0,1}});
        const float contact=.9948395f;
        motion.Move(1,contact);
        motion.Move(0,2f);
        if(motion.Offset(0)!=motion.Offset(1) || motion.CanExit(0,1) ||
           motion.Slide(0,2f,out bool auto)!=contact || auto)
            throw new Exception("Co-linear fractional contact was lost");
    }

    static void Run(string title,int[][][] cells,int[][] axes,string[] names,bool[] anchors=null,int[][] axes2=null)
    {
        SameRailContact();
        var start=new Motion(cells,axes,anchors,axes2);
        var reduced=Peel(start);
        var all=new Dictionary<string,Motion>{{Key(reduced),reduced}};
        var pending=new Queue<string>();pending.Enqueue(Key(reduced));
        var parents=new Dictionary<string,HashSet<string>>();
        var depths=new Dictionary<string,int>{{Key(reduced),0}};
        var finish=new HashSet<string>();
        while(pending.Count>0)
        {
            string key=pending.Dequeue();var state=all[key];
            if(state.Won){finish.Add(key);continue;}
            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                for(int slot=0;slot<state.AxisCount(i);slot++)
                foreach(float target in GraphTargets(state,i,slot))
                {
                    var next=Step(state,i,slot,target-state.Offset(i,slot),out _);
                    if(Key(next)==key)continue;
                    next=Peel(next);
                    string dest=Key(next);
                    if(dest==key)continue;
                    if(!parents.TryGetValue(dest,out var upstream))parents[dest]=upstream=new HashSet<string>();
                    upstream.Add(key);
                    if(all.ContainsKey(dest))continue;
                    if(all.Count>250000)throw new Exception("Graph limit");
                    all.Add(dest,next);depths.Add(dest,depths[key]+1);pending.Enqueue(dest);
                }
            }
        }

        if(finish.Count!=1)throw new Exception(title+": no win");
        int shortest=0;
        foreach(string goal in finish){pending.Enqueue(goal);shortest=depths[goal]+start.MovableCount;}
        while(pending.Count>0)
        {
            if(!parents.TryGetValue(pending.Dequeue(),out var upstream))continue;
            foreach(string key in upstream)if(finish.Add(key))pending.Enqueue(key);
        }
        if(finish.Count!=all.Count)throw new Exception(title+": "+(all.Count-finish.Count)+" irreversible states");

        FollowHints(title,start,cells,axes,axes2,names,true,all.Count,shortest);
        var random=new Random(83);
        for(int sample=0;sample<20;sample++)
        {
            var current=start;
            for(int turn=0;turn<18 && !current.Won;turn++)
            {
                int selected=random.Next(current.Count);
                if(current.Fixed(selected))continue;
                int slot=random.Next(current.AxisCount(selected));
                float delta=(float)(random.NextDouble()*3.7-1.85);
                var next=Step(current,selected,slot,delta,out float reached);
                if(!current.Removed(selected))
                    VerifyTravel(current,selected,slot,reached,cells,axes,axes2);
                current=next;
            }
            FollowHints(title,current,cells,axes,axes2,names,false);
        }
        Console.WriteLine(title+": 20 seeded fractional starts replayed");
        if(title=="return" || title=="master")
            Console.WriteLine(title+": direction changes "+(CanSolveWithoutReversal(start)?"can be avoided on the sampled grid":"required on the sampled grid"));
    }

    static bool CanSolveWithoutReversal(Motion start)
    {
        var pending=new Queue<(Motion State,int Positive,int Negative)>();
        var seen=new HashSet<string>();
        pending.Enqueue((start,0,0));
        while(pending.Count>0)
        {
            var entry=pending.Dequeue();
            var state=entry.State.Copy();
            int positive=entry.Positive,negative=entry.Negative;
            // A removal in a still-allowed direction cannot obstruct another rail.
            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                int bit=1<<i;
                int sign=(positive&bit)==0 && state.CanExit(i,0,-1)?-1:
                    (negative&bit)==0 && state.CanExit(i,0,1)?1:0;
                if(sign==0)continue;
                state=Step(state,i,0,sign*float.MaxValue,out _);
                positive &= ~bit; negative &= ~bit;
                i=-1;
            }
            if(state.Won)return true;
            if(!seen.Add(Key(state)+":"+positive+":"+negative))continue;
            if(seen.Count>250000)throw new Exception("Signed direction graph limit");
            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                int bit=1<<i;
                foreach(float target in GraphTargets(state,i,0))
                {
                    float delta=target-state.Offset(i,0);
                    if(delta==0f || (delta>0?(negative&bit)!=0:(positive&bit)!=0))continue;
                    var next=Step(state,i,0,delta,out float reached);
                    if(reached==state.Offset(i,0))continue;
                    pending.Enqueue((next,positive|(delta>0?bit:0),negative|(delta<0?bit:0)));
                }
            }
        }
        return false;
    }

    static Motion Peel(Motion state)
    {
        var copy=state.Copy();
        for(int i=0;i<copy.Count;i++)
        {
            if(copy.Removed(i) || copy.Fixed(i))continue;
            bool peeled=false;
            for(int slot=0;slot<copy.AxisCount(i);slot++)
            {
                int direction=copy.CanExit(i,slot,-1)?-1:copy.CanExit(i,slot,1)?1:0;
                if(direction==0)continue;
                copy=Step(copy,i,slot,direction*float.MaxValue,out _);
                if(!copy.Removed(i))throw new Exception("Clear rail did not detach");
                peeled=true;break;
            }
            if(peeled)i=-1;
        }
        return copy;
    }

    static IEnumerable<float> GraphTargets(Motion state,int piece,int slot)
    {
        float lo=state.ExitTarget(piece,slot,-1),hi=state.ExitTarget(piece,slot,1);
        yield return lo-1;yield return hi+1;
        for(int step=(int)Math.Ceiling(lo*4);step<=Math.Floor(hi*4);step++)
            yield return step*.25f;
    }

    static void FollowHints(string title,Motion start,int[][][] cells,int[][] axes,int[][] axes2,string[] names,
                            bool print,int stateCount=0,int shortest=0)
    {
        var m=start;
        var route=new List<string>();int partial=0,reverse=0;var directions=new int[m.Count];
        for(int count=0;count<65 && !m.Won;count++)
        {
            if(!HintSolver.TryNext(m,out int i,out int slot,out float target))throw new Exception(title+": no hint at "+Key(m));
            float delta=target-m.Offset(i,slot);
            var next=Step(m,i,slot,delta,out float reached);
            VerifyTravel(m,i,slot,reached,cells,axes,axes2);
            if(Key(m)==Key(next) || Math.Abs(reached-target)>.00001f)throw new Exception("Hint cannot be replayed");
            if(!next.Removed(i))partial++;
            int sign=delta>0?1:-1;
            if(directions[i]!=0 && directions[i]!=sign)reverse++;
            directions[i]=sign;
            string axTag = m.AxisCount(i)>1 ? (slot==0?"[1]":"[2]") : "";
            route.Add(names[i]+axTag+" "+delta.ToString("+0.###;-0.###",CultureInfo.InvariantCulture)+(next.Removed(i)?" çıkış":""));
            m=next;
        }
        if(!m.Won)throw new Exception(title+": cyclic hint");
        if(print)
        {
            Console.WriteLine($"{title}: {stateCount} reduced states, 0 dead ends, {shortest} minimum, {partial} partial, {reverse} reverse");
            Console.WriteLine(string.Join(" → ",route));
        }
    }
}
