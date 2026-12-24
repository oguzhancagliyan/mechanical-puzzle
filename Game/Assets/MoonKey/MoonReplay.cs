using System;
using System.Collections.Generic;
using UnityEngine;

// Player Delight: "Ustanın İzi" — Living Museum Replay in Koleksiyon Exhibit.
// Saves the player's shortest winning move sequence under moon.eco.replay.<id>
// and animates the mechanical solution live in 3D while the player orbits 360°.
public sealed partial class MoonGame
{
    readonly struct ReplayMove
    {
        public readonly int Piece, Slot, Delta;
        public ReplayMove(int piece, int slot, int delta) { Piece = piece; Slot = slot; Delta = delta; }
    }

    readonly List<ReplayMove> exhibitMoves = new List<ReplayMove>();
    bool exhibitPlaying;
    int exhibitStep;
    float exhibitStepStart;
    float exhibitFrom;
    const float ExhibitStepDur = 0.52f;
    Rect exhibitReplayBtn;

    void SaveWinningReplay()
    {
        if (level == null) return;
        string encoded = journal.Encode();
        if (string.IsNullOrEmpty(encoded)) return;
        string key = Eco + "replay." + level.id;
        string prev = PlayerPrefs.GetString(key, "");
        int curCount = encoded.Split(';').Length;
        int prevCount = string.IsNullOrEmpty(prev) ? int.MaxValue : prev.Split(';').Length;
        if (curCount <= prevCount)
        {
            PlayerPrefs.SetString(key, encoded);
            PlayerPrefs.Save();
        }
    }

    void PrepareExhibitReplay()
    {
        exhibitMoves.Clear();
        exhibitPlaying = false;
        exhibitStep = 0;
        if (level == null) return;

        // First try player's recorded winning performance, then fall back to optimal KeyPath!
        string saved = PlayerPrefs.GetString(Eco + "replay." + level.id, "");
        var probe = new MoonDrive(Orrery || Emanet ? null : level.StartMotion(), level.id);
        if (!string.IsNullOrEmpty(saved))
        {
            foreach (string entry in saved.Split(';'))
            {
                var f = entry.Split(',');
                if (f.Length == 4 && int.TryParse(f[0], out int p) && int.TryParse(f[1], out int s) && int.TryParse(f[2], out int d))
                {
                    float from = probe.Offset(p, s);
                    if (probe.Slide(p, s, d, out bool ex) == from + d)
                    {
                        exhibitMoves.Add(new ReplayMove(p, s, d));
                        if (ex) probe.FinishExit(p, s, Math.Sign(d));
                    }
                }
            }
        }
        // Complete with final golden key extraction (or compute full golden path for pre-update wins)
        int guard = 0;
        while (!probe.Removed(0) && ++guard <= 16)
        {
            if (!KeyPath.Next(probe, out var step)) break;
            int d = step.Target - Mathf.RoundToInt(probe.Offset(step.Piece, step.Slot));
            if (d == 0) break;
            probe.Move(step.Piece, step.Slot, d);
            exhibitMoves.Add(new ReplayMove(step.Piece, step.Slot, d));
        }
        exhibitReplayBtn = new Rect(mid - 108, prior.y + 4, 216, 44);
    }

    void ToggleExhibitReplay()
    {
        if (exhibitMoves.Count == 0) return;
        if (exhibitPlaying)
        {
            exhibitPlaying = false;
            PlayUi();
            return;
        }
        if (exhibitStep >= exhibitMoves.Count)
        {
            motor = new MoonDrive(Orrery || Emanet ? null : level.StartMotion(), level.id);
            Sync();
            exhibitStep = 0;
        }
        exhibitPlaying = true;
        exhibitStepStart = Time.unscaledTime;
        var m = exhibitMoves[exhibitStep];
        exhibitFrom = motor.Offset(m.Piece, m.Slot);
        PlayUi();
    }

    void TickExhibitReplay()
    {
        if (screen != ScreenKind.Exhibit || !exhibitPlaying || exhibitStep >= exhibitMoves.Count) return;
        var m = exhibitMoves[exhibitStep];
        float t = Mathf.Clamp01((Time.unscaledTime - exhibitStepStart) / ExhibitStepDur);
        float target = exhibitFrom + m.Delta;
        float val = Mathf.SmoothStep(exhibitFrom, target, t);
        motor.Slide(m.Piece, m.Slot, val - motor.Offset(m.Piece, m.Slot), out _);
        Sync();
        if (t >= 1f)
        {
            motor.Slide(m.Piece, m.Slot, target - motor.Offset(m.Piece, m.Slot), out bool ex);
            if (ex) motor.FinishExit(m.Piece, m.Slot, Math.Sign(m.Delta));
            Sync();
            Play(ex ? release : click, .42f, UnityEngine.Random.Range(.97f, 1.03f));
            exhibitStep++;
            if (exhibitStep >= exhibitMoves.Count)
            {
                exhibitPlaying = false;
            }
            else
            {
                exhibitStepStart = Time.unscaledTime;
                var next = exhibitMoves[exhibitStep];
                exhibitFrom = motor.Offset(next.Piece, next.Slot);
            }
        }
    }

    void DrawExhibitReplayBar()
    {
        if (exhibitMoves.Count == 0) return;
        exhibitReplayBtn = new Rect(mid - 108, prior.y + 4, 216, 44);
        Tray(exhibitReplayBtn, 22, exhibitPlaying);
        string lbl = exhibitPlaying
            ? MoonLoc.T("Duraklat  ·  ", "Pause  ·  ") + (exhibitStep + 1) + "/" + exhibitMoves.Count
            : exhibitStep >= exhibitMoves.Count
                ? MoonLoc.T("Tekrar İzle  ·  Ustanın İzi", "Watch Again  ·  Master's Trace")
                : MoonLoc.T("Çözümü İzle  ·  " + exhibitMoves.Count + " hamle", "Watch Solution  ·  " + exhibitMoves.Count + " moves");
        var ic = new Vector2(exhibitReplayBtn.x + 22, exhibitReplayBtn.center.y);
        if (exhibitPlaying)
        {
            Box(new Rect(ic.x - 5, ic.y - 6, 3.5f, 12), gold, 1);
            Box(new Rect(ic.x + 1.5f, ic.y - 6, 3.5f, 12), gold, 1);
        }
        else Pointer(ic, Vector2.right, 6.5f, gold);
        Label(exhibitReplayBtn.x + 32, exhibitReplayBtn.y, exhibitReplayBtn.width - 42, exhibitReplayBtn.height, lbl, 13, exhibitPlaying ? gold : white);
    }
}
