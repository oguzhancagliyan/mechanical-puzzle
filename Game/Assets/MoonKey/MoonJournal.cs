using System;
using System.Collections.Generic;

// Only record completed strokes. Replaying the same motor also restores undo,
// including coupled parts, rotation, and pieces that have left the assembly.
public sealed class MoonJournal
{
    readonly List<string> steps=new List<string>();
    public string Encode() => string.Join(";",steps);
    public void Clear() => steps.Clear();
    public void Undo() => steps.RemoveAt(steps.Count-1);
    public void Add(int piece,int slot,int delta,bool detached)
    {
        steps.Add(piece+","+slot+","+delta+","+(detached?1:0));
    }

    public bool Restore(string saved,ref MoonDrive motor,Stack<MoonDrive> history)
    {
        if(string.IsNullOrEmpty(saved))return true;
        var moves=saved.Split(';');
        var trial=motor;
        var frames=new List<MoonDrive>();
        foreach(string move in moves)
        {
            var fields=move.Split(',');
            if(fields.Length!=4 || !int.TryParse(fields[0],out int i) || i<0 || i>=trial.Count ||
                trial.Fixed(i) || trial.Removed(i) ||
                !int.TryParse(fields[1],out int lane) || lane<0 || lane>=trial.AxisCount(i) ||
                !int.TryParse(fields[2],out int delta) || delta==0 || delta < -64 || delta>64 ||
                (fields[3]!="1" && fields[3]!="0"))return false;
            var next=trial.Copy();
            float target=trial.Offset(i,lane)+delta;
            if(next.Slide(i,lane,delta,out bool exit)!=target)return false;
            if(fields[3]=="1" && (i==0 || !exit || !next.FinishExit(i,lane,Math.Sign(delta))))return false;
            frames.Add(trial);
            trial=next;
        }
        foreach(var frame in frames)history.Push(frame);
        steps.AddRange(moves);
        motor=trial;
        return true;
    }

    public static int Next(bool[] completed,int first)
    {
        for(int n=0;n<completed.Length;n++)
        {
            int i=(first+n)%completed.Length;
            if(!completed[i])return i;
        }
        return -1;
    }
}
