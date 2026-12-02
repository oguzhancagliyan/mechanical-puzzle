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
        public readonly float FirstTarget;

        public Node(Motion state, int firstPiece, float firstTarget)
        {
            State = state;
            FirstPiece = firstPiece;
            FirstTarget = firstTarget;
        }
    }

    public static bool TryNext(Motion start, out int piece, out float target)
    {
        piece = -1;
        target = 0f;
        if (start.Won) return false;

        var pending = new Queue<Node>();
        var visited = new HashSet<string>();
        Node root=Peel(new Node(start.Copy(),-1,0f));
        visited.Add(Key(root.State));
        pending.Enqueue(root);

        while(pending.Count>0)
        {
            Node parent=pending.Dequeue();
            Motion state=parent.State;
            if(state.Won)
            {
                piece=parent.FirstPiece;
                target=parent.FirstTarget;
                return true;
            }

            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                float current=state.Offset(i);
                foreach(float destination in HintCoordinates.Targets(state,i))
                {
                    float delta=destination-current;
                    if(Math.Abs(delta)<.00001f)continue;
                    Motion next=state.Copy();
                    float reached=next.Move(i,delta);
                    if(reached==current)continue;
                    int firstPiece=parent.FirstPiece<0?i:parent.FirstPiece;
                    float firstTarget=parent.FirstPiece<0?reached:parent.FirstTarget;
                    Node child=Peel(new Node(next,firstPiece,firstTarget));
                    if(!visited.Add(Key(child.State)))continue;
                    if(visited.Count>=MaxStates)return false;
                    pending.Enqueue(child);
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
        float firstTarget=node.FirstTarget;
        while(!state.Won)
        {
            int selected=-1, direction=0;
            float travel=float.PositiveInfinity;
            for(int i=0;i<state.Count;i++)
            {
                if(state.Removed(i) || state.Fixed(i))continue;
                for(int sign=1;sign>=-1;sign-=2)
                {
                    float distance=Math.Abs(state.ExitTarget(i,sign)-state.Offset(i));
                    if(distance>=travel || !state.CanExit(i,sign))continue;
                    selected=i;
                    direction=sign;
                    travel=distance;
                }
            }
            if(selected<0)break;
            float reached=state.Slide(selected,direction*float.MaxValue,out bool auto);
            if(!auto || !state.FinishExit(selected,direction))break;
            if(firstPiece<0){firstPiece=selected;firstTarget=reached;}
        }
        return new Node(state,firstPiece,firstTarget);
    }

    static string Key(Motion state)
    {
        var key = new StringBuilder();
        for (int i = 0; i < state.Count; i++)
        {
            key.Append(state.Removed(i)?"x":state.Offset(i).ToString("R",CultureInfo.InvariantCulture));
            key.Append(';');
        }
        return key.ToString();
    }
}
