using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class HintSolver
{
    const int MaxStates = 20000;

    readonly struct Node
    {
        public readonly Motion State;
        public readonly int FirstPiece;
        public readonly int FirstAxis;
        public readonly float FirstTarget;

        public Node(Motion state, int firstPiece, int firstAxis, float firstTarget)
        {
            State = state;
            FirstPiece = firstPiece;
            FirstAxis = firstAxis;
            FirstTarget = firstTarget;
        }
    }

    public static bool TryNext(Motion start, out int piece, out float target) =>
        TryNext(start, out piece, out _, out target);

    public static bool TryNext(Motion start, out int piece, out int axisSlot, out float target)
    {
        piece = -1;
        axisSlot = 0;
        target = 0f;
        if (start.Won) return false;

        var pending = new Queue<Node>();
        var visited = new HashSet<string>();
        Node root=Peel(new Node(start.Copy(),-1,0,0f));
        visited.Add(Key(root.State));
        pending.Enqueue(root);

        while(pending.Count>0)
        {
            Node parent=pending.Dequeue();
            Motion state=parent.State;
            if(state.Won)
            {
                piece=parent.FirstPiece;
                axisSlot=parent.FirstAxis;
                target=parent.FirstTarget;
                return true;
            }

            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                int axes = state.AxisCount(i);
                for (int slot = 0; slot < axes; slot++)
                {
                    float current=state.Offset(i,slot);
                    var targets = (axes == 1 && slot == 0) ? HintCoordinates.Targets(state, i) : AxisTargets(state, i, slot);
                    foreach(float destination in targets)
                    {
                        float delta=destination-current;
                        if(Math.Abs(delta)<.00001f)continue;
                        Motion next=state.Copy();
                        float reached=next.Move(i,slot,delta);
                        if(reached==current)continue;
                        int firstPiece=parent.FirstPiece<0?i:parent.FirstPiece;
                        int firstAxis=parent.FirstPiece<0?slot:parent.FirstAxis;
                        float firstTarget=parent.FirstPiece<0?reached:parent.FirstTarget;
                        Node child=Peel(new Node(next,firstPiece,firstAxis,firstTarget));
                        if(!visited.Add(Key(child.State)))continue;
                        if(visited.Count>=MaxStates)return false;
                        pending.Enqueue(child);
                    }
                }
            }
        }
        return false;
    }

    // Removing a free body only removes collision constraints. Collapse these
    // mandatory extraction moves before exploring alternate partial positions.
    static Node Peel(Node node)
    {
        Motion state=node.State;
        int firstPiece=node.FirstPiece;
        int firstAxis=node.FirstAxis;
        float firstTarget=node.FirstTarget;
        while(!state.Won)
        {
            int selected=-1, selectedSlot=0, direction=0;
            float travel=float.PositiveInfinity;
            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                int axes = state.AxisCount(i);
                for (int slot = 0; slot < axes; slot++)
                {
                    for(int sign=1;sign>=-1;sign-=2)
                    {
                        float distance=Math.Abs(state.ExitTarget(i,slot,sign)-state.Offset(i,slot));
                        if(distance>=travel || !state.CanExit(i,slot,sign))continue;
                        selected=i;
                        selectedSlot=slot;
                        direction=sign;
                        travel=distance;
                    }
                }
            }
            if(selected<0)break;
            float reached=state.Slide(selected,selectedSlot,direction*float.MaxValue,out bool auto);
            if(!auto || !state.FinishExit(selected,selectedSlot,direction))break;
            if(firstPiece<0){firstPiece=selected;firstAxis=selectedSlot;firstTarget=reached;}
        }
        return new Node(state,firstPiece,firstAxis,firstTarget);
    }

    static string Key(Motion state)
    {
        var key = new StringBuilder();
        for (int i = 0; i < state.Count; i++)
        {
            if (state.Removed(i)) key.Append("x");
            else
            {
                key.Append(state.Offset(i, 0).ToString("R", CultureInfo.InvariantCulture));
                if (state.AxisCount(i) > 1)
                {
                    key.Append('|');
                    key.Append(state.Offset(i, 1).ToString("R", CultureInfo.InvariantCulture));
                }
            }
            key.Append(';');
        }
        return key.ToString();
    }

    static IEnumerable<float> AxisTargets(Motion state, int piece, int axisSlot)
    {
        var seen = new HashSet<float>();
        var results = new List<float>();
        float left = state.ExitTarget(piece, axisSlot, -1);
        float right = state.ExitTarget(piece, axisSlot, 1);
        if (seen.Add(left)) results.Add(left);
        if (seen.Add(right)) results.Add(right);
        float min = Math.Min(left, right), max = Math.Max(left, right);
        for (int v = (int)Math.Ceiling(min); v <= (int)Math.Floor(max); v++)
            if (seen.Add(v)) results.Add(v);
        int k = state.AxisLane(piece, axisSlot);
        for (int other = 0; other < state.Count; other++)
        {
            if (other == piece || state.Removed(other) || !state.SharesLane(piece, axisSlot, other)) continue;
            int otherSlot = state.AxisLane(other, 0) == k ? 0 : 1;
            float offset = state.Offset(other, otherSlot);
            float frac = offset - (float)Math.Floor(offset);
            for (int x = (int)Math.Ceiling(min - frac); x <= (int)Math.Floor(max - frac); x++)
                if (seen.Add(x + frac)) results.Add(x + frac);
        }
        return results;
    }
}
