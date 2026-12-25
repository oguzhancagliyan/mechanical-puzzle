using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

class Locks
{
    static readonly bool[][] Fits = /* fits */;

    static void Main()
    {
        var earned=new[]{true,false,true,false};
        if(MoonJournal.Next(earned,2)!=3 || MoonJournal.Next(earned,4)!=1 ||
           MoonJournal.Next(new[]{true,true},1)!=-1)throw new Exception("Progress order");
        var cases = new Func<string>[] {
            // CASES
        };
        var lines = new string[cases.Length];
        var opts = new ParallelOptions();
        if (int.TryParse(Environment.GetEnvironmentVariable("GAME_STUDIO_WORKERS"), out int w) && w > 0)
            opts.MaxDegreeOfParallelism = w;
        // Dynamic 1-item work stealing eliminates straggler tails across uneven lock state spaces.
        Parallel.ForEach(Partitioner.Create(0, cases.Length, 1), opts, range =>
        {
            for (int i = range.Item1; i < range.Item2; i++) lines[i] = cases[i]();
        });
        foreach (var line in lines) Console.WriteLine(line);
    }

    // Golden paths are independent of the hint search. Replay the UI sweep + detach contract.
    static void Replay(MoonDrive start, params (int piece, int slot, int delta)[] moves)
    {
        var test=start.Copy();
        foreach(var m in moves)
        {
            float from=test.Offset(m.piece,m.slot);
            float at=test.Slide(m.piece,m.slot,m.delta,out bool exit);
            if(at!=from+m.delta) throw new Exception("Blocked reference path");
            if(exit && !test.FinishExit(m.piece,m.slot,Math.Sign(m.delta)))
                throw new Exception("Exit did not detach");
        }
        if(!test.Removed(0)) throw new Exception("Key did not leave the lock");
    }

    // Relaunch after each stroke. Verify the saved game and all undo frames,
    // then resume from the reconstructed state rather than the original.
    static void CheckResume(MoonDrive start)
    {
        var journal=new MoonJournal();
        var path=start.Copy();
        var keys=new List<string>();
        while(!path.Removed(0))
        {
            if(!KeyPath.Next(path,out var hint) || keys.Count>16)throw new Exception("Bad saved path");
            keys.Add(KeyPath.Key(path));
            int delta=hint.Target-(int)path.Offset(hint.Piece,hint.Slot);
            path.Move(hint.Piece,hint.Slot,delta);
            if(path.Removed(0))break;
            journal.Add(hint.Piece,hint.Slot,delta,path.Removed(hint.Piece));
            var restored=start.Copy();
            var stack=new Stack<MoonDrive>();
            var saved=journal.Encode();
            var copy=new MoonJournal();
            if(copy.Restore(saved+";broken",ref restored,stack) || stack.Count!=0 ||
               KeyPath.Key(restored)!=KeyPath.Key(start))throw new Exception("Partial restore");
            if(!copy.Restore(saved,ref restored,stack) || KeyPath.Key(restored)!=KeyPath.Key(path) ||
                stack.Count!=keys.Count)throw new Exception("Resume mismatch");
            for(int i=keys.Count-1;i>=0;i--)
            {
                if(KeyPath.Key(stack.Pop())!=keys[i])throw new Exception("Missing undo frame");
                copy.Undo();
            }
            if(copy.Encode()!="")throw new Exception("Undo left a checkpoint");
            path=restored;
        }
    }

    static string Run(string name, MoonDrive start, int minimum, int expected)
    {
        if(name=="shadow")Replay(start,(2,0,1),(3,0,-1),(4,0,-1),(0,0,-5));
        if(name=="tide")Replay(start,(2,0,-1),(0,0,-2),(2,0,1),(0,0,-2),(2,0,-1),(0,0,-2));
        if(name=="maze")Replay(start,(0,1,2),(0,0,-2),(2,0,-1),(0,1,-4),(0,0,-2),(2,0,1),(0,1,2),(0,0,-2));
        if(name=="lantern")Replay(start,(4,0,-1),(2,0,-1),(3,0,1),(0,0,-6));
        if(name=="return")Replay(start,(3,0,1),(0,0,1),(2,0,-2),(0,0,-4));
        if(name=="twins")Replay(start,(3,0,-1),(2,0,6),(3,0,1),(4,0,2),(0,0,-5));
        if(name=="mosaic")Replay(start,(8,0,-2),(2,0,1),(0,0,-2),(6,0,1),(7,0,1),(4,0,-1),(9,0,-1),(0,0,-4));
        if(name=="orbit")
        {
            Replay(start,(4,0,1),(4,0,1),(3,0,1),(3,0,1),(2,0,1),(0,0,-5));
            var dial=start.Copy();
            if(dial.Move(0,0,-7)!=-1)throw new Exception("Passed a closed inner band");
            dial.Move(2,0,-1);
            if(dial.Move(0,0,-7)!=-3 || dial.CanSlide(4,0,1))throw new Exception("Pin failed to bind middle band");
        }
        if(name=="echo")
        {
            Replay(start,(2,0,-1),(3,0,-1),(4,0,-1),(5,0,1),(7,0,1),(0,0,-7));
            var played=start.Copy();
            foreach(int hit in new[]{-2,-3,-4,5,7})
            {
                int i=Math.Abs(hit);
                float from=played.Offset(i);
                foreach(float t in new[]{.001f,.04f,.625f,.162f,.98f,1f})
                    played.Slide(i,0,from+Math.Sign(hit)*t-played.Offset(i),out _);
            }
            if(!played.CanExit(0,-1))throw new Exception("Bar drift after reversal");
        }
        if(name=="lift")
        {
            Replay(start,(0,0,-2),(2,0,2),(0,0,-2),(3,0,-3),(0,0,-2));
            var car=start.Copy();
            car.Move(0,0,-2);
            car.Move(2,0,1.25f);
            if(car.Offset(0,1)!=1.25f || car.CanSlide(0,1) || car.CanSlide(0,-1))
                throw new Exception("Key slipped between floors");
            car.Move(2,0,-.75f);
            if(car.Offset(0,1)!=.5f || !car.Carrying(2))throw new Exception("Lost key on reversal");
        }
        if(name=="cocoon")Replay(start,(0,0,1),(5,0,-1),(4,0,-3),(3,0,5),(2,0,5),(5,0,1),(0,0,-5));
        if(name=="auger")Replay(start,(0,1,1),(0,0,-2),(0,1,1),(0,1,1),(0,0,-2),(0,1,1),(0,0,-2));
        if(name=="duet")Replay(start,(0,1,-2),(2,0,1),(0,0,-4),(0,1,2),(2,0,-1),(0,0,2),(0,1,2),(3,0,-1),(0,0,-4));
        if(name=="kutup")Replay(start,(2,0,-1),(0,0,-3),(2,0,1),(5,0,1),(4,0,1),(3,0,-1),(0,0,-3));
        if(name=="kemer")Replay(start,(3,0,-1),(4,0,1),(2,0,1),(0,0,-2),(2,0,-1),(4,0,-1),(3,0,1),(0,0,-6));
        if(name=="sarkac")Replay(start,(3,0,1),(4,0,1),(2,0,-1),(0,0,-2),(2,0,1),(4,0,-1),(3,0,-1),(5,0,-1),(0,0,-3),(3,0,1),(5,0,1),(4,0,1),(2,0,-1),(0,0,-3));
        if(name=="pusula")Replay(start,(0,1,-2),(0,0,-3),(2,0,1),(0,1,2),(3,0,1),(0,0,-3));
        if(name=="kervan")Replay(start,(3,0,1),(4,0,1),(5,0,1),(2,0,-1),(0,0,-2),(2,0,1),(5,0,-1),(4,0,-1),(0,0,-7));
        if(name=="kiragi")Replay(start,(0,0,-1),(5,0,-1),(3,0,1),(4,0,-1),(2,0,1),(0,0,-5));
        if(name=="koz")Replay(start,(0,0,1),(4,0,-1),(3,0,1),(2,0,5),(3,0,-1),(4,0,1),(0,0,-7));
        if(name=="mercan")Replay(start,(0,0,-2),(4,0,-1),(3,0,1),(2,0,1),(0,0,-3));
        if(name=="kubbe")Replay(start,(3,0,-1),(5,0,-1),(4,0,1),(0,0,-2),(4,0,-1),(5,0,1),(2,0,1),(0,0,-5));
        if(name=="firtina")Replay(start,(0,1,2),(0,0,-2),(2,0,2),(3,0,1),(0,1,-4),(0,0,-2),(4,0,2),(0,1,2),(0,0,-2));
        if(name=="buzul")Replay(start,(5,0,1),(4,0,-1),(3,0,-1),(2,0,1),(0,0,-2),(2,0,-1),(3,0,1),(4,0,1),(0,0,-4));
        if(name=="sarnic")Replay(start,(5,0,-1),(6,0,1),(2,0,1),(3,0,1),(4,0,1),(0,0,-9));
        if(name=="can")Replay(start,(3,0,-1),(0,0,1),(4,0,1),(2,0,-2),(0,0,-6));
        if(name=="saat")Replay(start,(0,1,1),(2,0,-1),(0,0,-2),(0,1,-2),(2,0,1),(4,0,1),(3,0,1),(0,0,-2),(0,1,1),(0,0,-2));
        if(name=="safak")Replay(start,(0,1,-2),(0,0,-2),(5,0,1),(4,0,-1),(3,0,2),(0,1,4),(2,0,4),(0,0,-2),(0,1,-2),(0,0,-2));
        if(name=="usturlab")Replay(start,(3,0,-1),(2,0,-1),(0,0,-2),(2,0,1),(0,0,-4));
        if(name=="mercek")Replay(start,(0,1,2),(0,0,-2),(2,0,1),(0,1,-2),(3,0,1),(0,0,-4));
        if(name=="muhur")Replay(start,(2,0,-1),(0,0,-2),(2,0,1),(4,0,1),(3,0,1),(2,0,1),(0,0,-4));
        if(name=="mahzen")Replay(start,(2,0,1),(3,0,-1),(4,0,-1),(0,0,-2),(4,0,1),(3,0,1),(2,0,-1),(0,0,-4));
        if(name=="kopru")Replay(start,(0,0,-1),(3,0,-1),(4,0,1),(2,0,1),(0,0,-2),(2,0,-1),(4,0,-1),(3,0,1),(0,0,-6));
        if(name=="cini")Replay(start,(0,1,1),(2,0,1),(3,0,-1),(4,0,-1),(0,0,-2),(0,1,-1),(4,0,1),(3,0,1),(2,0,-2),(0,0,-3));
        if(name=="kama")Replay(start,(0,0,1),(4,0,-1),(3,0,1),(2,0,3),(3,0,-1),(4,0,1),(0,0,-2),(4,0,-1),(0,0,-2),(4,0,1),(0,0,-4));
        if(name=="terazi")Replay(start,(0,1,1),(4,0,-1),(2,0,-1),(0,0,-2),(0,1,-2),(2,0,1),(4,0,2),(3,0,1),(0,0,-2),(0,1,1),(3,0,-1),(0,0,-2));
        if(name=="kule")Replay(start,(0,0,1),(3,0,-1),(5,0,-1),(4,0,1),(2,0,3),(4,0,-1),(5,0,1),(3,0,1),(0,0,-2),(3,0,-1),(0,0,-2),(3,0,1),(0,0,-4));
        if(name=="dolunay")Replay(start,(0,1,-2),(0,0,-2),(5,0,1),(4,0,-1),(3,0,2),(0,1,4),(2,0,4),(0,0,-2),(0,1,-4),(0,0,-2),(0,1,2),(3,0,-2),(4,0,1),(0,0,-2));
        if(name=="emanet")
        {
            Replay(start,(2,0,-1),(3,0,-1),(4,0,1),(3,0,-1),(3,0,-1),(0,0,-5));
            var t=start.Copy();
            if(t.CanSlide(4,1) || t.CanSlide(0,-1))throw new Exception("Pearl or key moved while misaligned");
            t.Move(2,0,-1); t.Move(3,0,-1);
            if(!t.EmanetAligned() || !t.CanSlide(4,1))throw new Exception("Aligned dials failed to allow pearl transfer");
            t.Move(4,0,1);
            if(t.CanExit(0,-1))throw new Exception("Key unlocked before pearl docked in right receptor");
            if(KeyPath.Distance(start)!=6)throw new Exception("KeyPath.Distance mismatch for emanet");
        }
        if(name=="nobet")
        {
            Replay(start,(2,0,-1),(5,0,-1),(3,0,-1),(4,0,1),(3,0,-1),(3,0,-1),(0,0,-5));
            var t=start.Copy();
            if(t.CanSlide(3,1) || !t.CanSlide(2,1))throw new Exception("Nobet pin failed to lock right dial");
        }
        if(name=="iskele")
        {
            Replay(start,(2,0,-1),(3,0,-1),(5,0,1),(4,0,1),(5,0,-1),(3,0,-1),(3,0,-1),(0,0,-5));
            var t=start.Copy();
            t.Move(2,0,-1); t.Move(3,0,-1);
            if(t.CanSlide(4,1))throw new Exception("Iskele allowed pearl transfer with open bridge");
            t.Move(5,0,1);
            if(t.CanSlide(2,1) || t.CanSlide(3,1))throw new Exception("Closed bridge failed to lock dials");
        }
        if(name=="medcezir")Replay(start,(2,0,-1),(5,0,-1),(3,0,-1),(6,0,1),(4,0,1),(6,0,-1),(3,0,-1),(3,0,-1),(0,0,-5));
        if(name=="sedef")
        {
            // Coupled gears: pin=1 turns A and B opposite! Start (a=2,b=1,p=0,pin=0,br=0):
            // pin->1(1), A 2->1 & B 1->2(2), A 1->0 & B 2->3(3), pin->0(4), B 3->2(5), br->1(6), pearl->1(7), br->0(8), B 2->1(9), B 1->0(10), key(11)!
            Replay(start,(5,0,1),(2,0,-1),(2,0,-1),(5,0,-1),(3,0,-1),(6,0,1),(4,0,1),(6,0,-1),(3,0,-1),(3,0,-1),(0,0,-5));
        }
        if(name=="yuva")Replay(start,(2,0,1),(3,0,2),(4,0,1),(5,0,-2),(0,0,-7));
        if(name=="civi")Replay(start,(2,0,-1),(3,0,-2),(4,0,2),(5,0,2),(6,0,1),(7,0,-2),(0,0,-7));
        if(name=="soket")Replay(start,(3,0,2),(0,0,-2),(3,0,-2),(2,0,1),(4,0,2),(5,0,1),(6,0,-2),(0,0,-5));
        if(name=="mengene")Replay(start,(2,0,-1),(4,0,2),(0,0,-2),(4,0,-2),(3,0,1),(5,0,2),(6,0,1),(7,0,-2),(0,0,-5));
        if(name=="hazne")Replay(start,(2,0,-1),(3,0,-1),(5,0,2),(0,0,-2),(5,0,-2),(4,0,1),(6,0,2),(7,0,1),(8,0,-2),(0,0,-5));
        if(name=="gezgin"){if(start.AxisCount(2)!=2)throw new Exception("gezgin must have 2-axis piece");Replay(start,(4,0,-2),(3,0,-2),(2,0,3),(2,1,1),(0,0,-7));}
        if(name=="kavsak"){if(start.AxisCount(2)!=2)throw new Exception("kavsak must have 2-axis piece");Replay(start,(5,0,2),(4,0,-1),(3,0,-2),(2,0,2),(2,1,1),(0,0,-7));}
        if(name=="kosegen"){if(start.AxisCount(2)!=2 || start.AxisCount(3)!=2)throw new Exception("kosegen must have dual 2-axis pieces");Replay(start,(2,0,-1),(3,0,1),(4,0,1),(2,1,-2),(5,0,-1),(3,1,2),(0,0,-7));}
        if(name=="labirent")Replay(start,(2,0,-1),(3,0,-1),(4,0,1),(5,0,1),(3,1,-2),(6,0,-1),(4,1,2),(0,0,-7));
        if(name=="sancak")Replay(start,(2,0,-1),(3,0,-1),(4,0,-1),(5,0,1),(6,0,1),(4,1,-2),(7,0,-1),(5,1,2),(0,0,-7));
        if(name=="derin"){if(start.AxisCount(2)!=2)throw new Exception("derin must have 3D X+Z piece");Replay(start,(4,0,-2),(3,0,-2),(2,0,2),(2,1,-1),(0,0,-7));}
        if(name=="kademe"){if(start.AxisCount(2)!=2)throw new Exception("kademe must have 3D X+Z piece");Replay(start,(5,0,2),(4,0,-1),(3,0,-2),(2,0,2),(2,1,-1),(0,0,-7));}
        if(name=="esik"){if(start.AxisCount(2)!=2 || start.AxisCount(3)!=2)throw new Exception("esik must have X+Z and X+Y pieces");Replay(start,(3,0,-1),(3,1,-2),(4,0,-1),(5,0,-2),(2,0,1),(2,1,-1),(0,0,-7));}
        if(name=="dehliz"){if(start.AxisCount(2)!=2 || start.AxisCount(3)!=2)throw new Exception("dehliz must have dual 3D X+Z pieces");Replay(start,(5,0,-2),(3,0,1),(3,1,-1),(6,0,1),(4,0,-2),(2,0,-1),(2,1,-1),(0,0,-7));}
        if(name=="mihrap")Replay(start,(2,0,-1),(5,0,-1),(6,0,-2),(3,0,1),(3,1,-1),(4,0,1),(4,1,1),(7,0,2),(0,0,-7));
        if(name=="galeri"){if(start.AxisCount(2)!=2)throw new Exception("galeri must have 3D Y+Z piece");Replay(start,(3,0,-1),(2,0,1),(2,1,-1),(4,0,-2),(0,0,-7));}
        if(name=="sundurma")Replay(start,(5,0,-2),(4,0,-3),(3,0,-1),(2,0,1),(2,1,-1),(0,0,-7));
        if(name=="gecit")Replay(start,(4,0,-1),(3,0,-1),(2,0,1),(2,1,-1),(3,0,1),(4,0,1),(0,0,-7));
        if(name=="koridor")Replay(start,(4,0,-1),(3,0,-1),(2,0,1),(2,1,-1),(3,0,1),(4,0,1),(6,0,1),(0,0,-7));
        if(name=="hisar")Replay(start,(2,0,-1),(5,0,-1),(4,0,-1),(3,0,1),(3,1,-1),(6,0,2),(5,0,-2),(7,0,-2),(0,0,-7));
        if(name=="makara"){var t=start.Copy();t.Move(4,0,1);t.Move(2,0,-1);if(t.Offset(2)!=-1 || t.Offset(3)!=1)throw new Exception("Counterweight failed to oppose");Replay(start,(4,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));}
        if(name=="denge")Replay(start,(4,0,1),(2,0,-1),(5,0,1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="kefe")Replay(start,(4,0,1),(2,0,-1),(0,0,-2),(2,0,1),(4,0,-1),(2,0,1),(0,0,-5));
        if(name=="askida")Replay(start,(4,0,1),(2,0,-1),(5,0,1),(0,0,-2),(2,0,1),(4,0,-1),(2,0,1),(0,0,-5));
        if(name=="kantar")Replay(start,(4,0,-1),(5,0,1),(2,0,-1),(6,0,1),(0,0,-2),(2,0,1),(5,0,-1),(2,0,1),(0,0,-5));
        if(name=="percin")Replay(start,(2,0,1),(3,0,-1),(4,0,1),(5,0,1),(0,0,-7));
        if(name=="otekiyuz")Replay(start,(2,0,-1),(3,0,-1),(4,0,1),(5,0,1),(6,0,-1),(0,0,-7));
        if(name=="bogum")Replay(start,(2,0,-1),(5,0,-3),(2,0,2),(3,0,-1),(4,0,1),(6,0,1),(0,0,-7));
        if(name=="ciftemuhur")Replay(start,(2,0,-1),(5,0,-3),(2,0,2),(3,0,-1),(4,0,1),(6,0,1),(7,0,-1),(0,0,-7));
        if(name=="janus")Replay(start,(2,0,1),(5,0,-2),(3,0,2),(0,0,-2),(3,0,-1),(2,0,-2),(6,0,-2),(4,0,2),(0,0,-5));
        if(name=="halka")Replay(start,(3,0,-1),(2,0,1),(0,0,-2),(2,0,-2),(0,0,-3));
        if(name=="ilmek")Replay(start,(3,0,-1),(2,0,1),(0,0,-2),(4,0,1),(2,0,-2),(0,0,-3));
        if(name=="zincir")Replay(start,(3,0,-1),(4,0,1),(2,0,1),(0,0,-2),(5,0,1),(2,0,-2),(0,0,-3));
        if(name=="kordugum")Replay(start,(3,0,-1),(4,0,1),(2,0,1),(0,0,-2),(5,0,1),(6,0,-1),(2,0,-2),(0,0,-3));
        if(name=="sonsuzluk")Replay(start,(3,0,-1),(4,0,1),(2,0,1),(0,0,-2),(5,0,1),(7,0,1),(6,0,-1),(2,0,-2),(0,0,-3));
        if(name=="kefekemer")Replay(start,(4,0,-1),(5,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="salkim")Replay(start,(4,0,-1),(5,0,-1),(6,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="dengekapi")Replay(start,(4,0,-1),(4,1,1),(5,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="salinim")Replay(start,(4,0,-1),(5,0,-1),(6,0,1),(2,0,-1),(0,0,-2),(2,0,1),(6,0,-1),(2,0,1),(0,0,-5));
        if(name=="terazitac")Replay(start,(4,0,-1),(5,0,-1),(5,1,1),(6,0,1),(2,0,-1),(0,0,-2),(2,0,1),(6,0,-1),(2,0,1),(0,0,-5));
        if(name=="ikizpercin")Replay(start,(2,0,1),(3,0,1),(0,0,-2),(3,0,-1),(2,0,-2),(4,0,1),(0,0,-5));
        if(name=="tersyuz")Replay(start,(2,0,1),(5,0,-2),(3,0,2),(0,0,-2),(3,0,-1),(2,0,-2),(4,0,1),(0,0,-5));
        if(name=="ayna")Replay(start,(2,0,1),(3,0,1),(3,1,1),(0,0,-2),(3,1,-1),(2,0,-2),(4,0,1),(0,0,-5));
        if(name=="kilitliayna")Replay(start,(2,0,1),(3,0,1),(3,1,1),(0,0,-2),(3,1,-1),(2,0,-2),(5,0,-2),(4,0,2),(0,0,-5));
        if(name=="kralkapi")Replay(start,(2,0,1),(5,0,-2),(3,0,2),(6,0,-2),(7,0,1),(0,0,-2),(3,0,-1),(2,0,-2),(4,0,2),(0,0,-5));
        if(name=="dugumyolu")Replay(start,(4,0,-1),(3,0,-1),(2,0,1),(0,0,-2),(2,0,-2),(0,0,-3));
        if(name=="buka")Replay(start,(4,0,1),(5,0,-1),(3,0,-1),(2,0,1),(0,0,-2),(2,0,-2),(0,0,-3));
        if(name=="cengel")Replay(start,(5,0,-1),(3,0,-1),(2,0,1),(0,0,-2),(6,0,-1),(4,0,1),(2,0,-2),(0,0,-3));
        if(name=="halat")Replay(start,(4,0,1),(5,0,1),(6,0,-1),(3,0,-1),(2,0,1),(0,0,-2),(2,0,-2),(0,0,-3));
        if(name=="burma")Replay(start,(4,0,1),(6,0,-1),(3,0,-1),(2,0,1),(0,0,-2),(7,0,-1),(5,0,1),(2,0,-2),(0,0,-3));
        if(name=="rasat")Replay(start,(4,0,1),(4,1,-1),(5,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="goktasi")Replay(start,(4,0,1),(4,1,-1),(5,0,1),(2,0,-1),(0,0,-2),(2,0,1),(5,0,-1),(2,0,1),(0,0,-5));
        if(name=="yildiztaci")Replay(start,(5,0,-2),(4,0,1),(4,1,-1),(5,0,3),(6,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="aytac")Replay(start,(2,0,1),(3,0,1),(3,1,1),(5,0,1),(0,0,-2),(3,1,-1),(2,0,-2),(4,0,1),(0,0,-5));
        if(name=="yuzuncuay")Replay(start,(4,0,-1),(6,0,-2),(5,0,1),(5,1,-1),(6,0,3),(7,0,1),(2,0,-1),(0,0,-2),(2,0,2),(0,0,-5));
        if(name=="billur")Replay(start,(5,0,-1),(6,0,-1),(4,0,-2),(2,0,2),(2,1,-1),(3,0,1),(3,1,1),(0,0,-7));
        CheckResume(start);
        var states = new Queue<MoonDrive>();
        states.Enqueue(start);
        var seen = new HashSet<string>();
        var allStates = new List<MoonDrive>();
        while (states.Count > 0)
        {
            var state = states.Dequeue();
            if(!seen.Add(KeyPath.Key(state)))continue;
            if(seen.Count>3500)throw new Exception("Large space "+name);
            allStates.Add(state);
            if(name=="auger")
            {
                int depth=-(int)state.Offset(0);
                var fits=Fits[(int)state.Offset(0,1)&3];
                if(!fits[depth] || fits[depth+1]!=state.CanSlide(0,-1) ||
                   (depth>0 && fits[depth-1])!=state.CanSlide(0,1))
                    throw new Exception("Rotary stops disagree with gate geometry");
                var between=state.Copy();
                if(between.Slide(0,1,.5f,out _)!=state.Offset(0,1) &&
                   (between.CanSlide(0,-1) || between.CanSlide(0,1)))
                    throw new Exception("Partially turned pin passed a gate");
            }
            if(name=="orbit")
            {
                // A closed band may not occupy the pin's cell. Check the actual
                // neighbours moved by each input, including those moved indirectly.
                int radius=(int)-state.Offset(0);
                if(radius>=2 && radius<=4)
                {
                    if(state.Angle(radius)%4!=0)throw new Exception("Ring crossed pin");
                    for(int dial=2;dial<=4;dial++)
                    {
                        var spun=state.Copy();
                        spun.Slide(dial,0,.5f,out _);
                        if(spun.Angle(radius)!=state.Angle(radius))throw new Exception("Coupled ring crossed pin");
                    }
                }
            }
            for (int i=0; i<state.Count; i++)
            for (int slot=0; slot<state.AxisCount(i); slot++)
            for (int sign=-1; sign<=1; sign+=2)
            {
                if(state.Removed(i))continue;
                var next = state.Copy();
                float offset = next.Offset(i,slot);
                next.Move(i,slot,sign);
                // A long swipe must not jump over any stop that blocks a sequence of short swipes.
                var fast=state.Copy();
                fast.Move(i,slot,sign*64);
                var slow=state.Copy();
                for(int n=0; n<64 && !slow.Removed(i); n++)
                {
                    float prior=slow.Offset(i,slot);
                    slow.Move(i,slot,sign);
                    if(slow.Offset(i,slot)==prior)break;
                }
                if(fast.Removed(i)!=slow.Removed(i) || fast.Offset(i,slot)!=slow.Offset(i,slot))
                    throw new Exception(name+" sweep mismatch");
                if(!next.Removed(i) && next.Offset(i,slot)!=offset)
                {
                    var reverse=next.Copy();
                    if(reverse.Move(i,slot,-sign)!=offset || reverse.Removed(i))
                        throw new Exception(name+" irreversible move");
                }
                if(next.Removed(i) && i!=0)
                {
                    if(!((name=="twins" || name=="koz" || name=="safak" || name=="kama" || name=="kule" || name=="dolunay") && i==2 || name=="cocoon" && i>=2 && i<=4))throw new Exception("Lost captive slider "+name+" "+i);
                    states.Enqueue(next);
                }
                if (!next.Removed(i) && next.Offset(i,slot)!=offset) states.Enqueue(next);
            }
        }
        if(seen.Count!=expected) throw new Exception(name+" reachable count "+seen.Count);

        // Verify KeyPath.Next() once per reachable state (parallelized on large state spaces so
        // heavy locks never stall idle cores) and verify the full directed chain reaches exit <= 16 steps.
        var nextKeys = new string[allStates.Count];
        var keyToIdx = new Dictionary<string, int>(allStates.Count);
        for (int idx = 0; idx < allStates.Count; idx++) keyToIdx[KeyPath.Key(allStates[idx])] = idx;

        Action<int> checkState = idx =>
        {
            var path = allStates[idx].Copy();
            if (!KeyPath.Next(path, out var hint)) throw new Exception("Dead end");
            float delta = hint.Target - path.Offset(hint.Piece, hint.Slot);
            // A clear pull runs to separation automatically in the view.
            if (path.CanExit(hint.Piece, hint.Slot, Math.Sign(delta)) &&
                hint.Target != path.ExitTarget(hint.Piece, hint.Slot, Math.Sign(delta))) throw new Exception("Premature stop");
            if (delta == 0 || path.Move(hint.Piece, hint.Slot, delta) != hint.Target) throw new Exception("Unreachable hint");
            nextKeys[idx] = path.Removed(0) ? null : KeyPath.Key(path);
        };

        if (allStates.Count >= 128)
        {
            var stateOpts = new ParallelOptions();
            if (int.TryParse(Environment.GetEnvironmentVariable("GAME_STUDIO_WORKERS"), out int sw) && sw > 0)
                stateOpts.MaxDegreeOfParallelism = sw;
            Parallel.ForEach(Partitioner.Create(0, allStates.Count, 16), stateOpts, range =>
            {
                for (int idx = range.Item1; idx < range.Item2; idx++) checkState(idx);
            });
        }
        else
        {
            for (int idx = 0; idx < allStates.Count; idx++) checkState(idx);
        }

        int max = 0;
        for (int idx = 0; idx < allStates.Count; idx++)
        {
            int steps = 0;
            string curKey = KeyPath.Key(allStates[idx]);
            MoonDrive fallback = null;
            while (true)
            {
                if (++steps > 16) throw new Exception("Dead end");
                if (fallback == null && keyToIdx.TryGetValue(curKey, out int ci))
                {
                    curKey = nextKeys[ci];
                    if (curKey == null) break;
                }
                else
                {
                    if (fallback == null) fallback = allStates[idx].Copy();
                    if (!KeyPath.Next(fallback, out var hint)) throw new Exception("Dead end");
                    float delta = hint.Target - fallback.Offset(hint.Piece, hint.Slot);
                    if (fallback.CanExit(hint.Piece, hint.Slot, Math.Sign(delta)) &&
                        hint.Target != fallback.ExitTarget(hint.Piece, hint.Slot, Math.Sign(delta))) throw new Exception("Premature stop");
                    if (delta == 0 || fallback.Move(hint.Piece, hint.Slot, delta) != hint.Target) throw new Exception("Unreachable hint");
                    if (fallback.Removed(0)) break;
                    curKey = KeyPath.Key(fallback);
                    if (keyToIdx.ContainsKey(curKey)) fallback = null;
                }
            }
            if (idx == 0 && steps != minimum) throw new Exception(name+" opening path "+steps);
            max = Math.Max(max, steps);
        }
        return $"{name}: {seen.Count} reachable stops, all solved, opening {minimum}, max {max}";
    }
}
