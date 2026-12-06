using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public enum GameMode
{
    Normal,
    Daily,
    Showcase,
    Cinematic
}

public interface IKeyValueStore
{
    string GetString(string key, string fallback = "");
    void SetString(string key, string value);
    int GetInt(string key, int fallback = 0);
    void SetInt(string key, int value);
    void DeleteKey(string key);
    void Save();
}

public sealed class UnityPrefsStore : IKeyValueStore
{
    public string GetString(string key, string fallback = "") => UnityEngine.PlayerPrefs.GetString(key, fallback);
    public void SetString(string key, string value) => UnityEngine.PlayerPrefs.SetString(key, value);
    public int GetInt(string key, int fallback = 0) => UnityEngine.PlayerPrefs.GetInt(key, fallback);
    public void SetInt(string key, int value) => UnityEngine.PlayerPrefs.SetInt(key, value);
    public void DeleteKey(string key) => UnityEngine.PlayerPrefs.DeleteKey(key);
    public void Save() => UnityEngine.PlayerPrefs.Save();
}

public struct SavedSolveStep
{
    public int Piece;
    public int AxisSlot;
    public float From;
    public float To;
    public float OtherOffset;
    public bool Exited;
}

public sealed class SavedUndoEntry
{
    public float[] Offsets;
    public float[] Offsets2;
    public bool[] Removed;
    public int Freed;
    public int Selected;
}

public sealed class SavedPuzzleState
{
    public const int CurrentVersion = 2;

    public int Version = CurrentVersion;
    public string LevelId = "";
    public string GeometryHash = "";
    public string DailyDate = "";
    public float[] Offsets;
    public float[] Offsets2;
    public bool[] Removed;
    public int Freed;
    public int Selected = -1;
    public bool HasOrbited;
    public bool Won;
    public bool WonFirstTime;
    public List<SavedUndoEntry> History = new List<SavedUndoEntry>();
    public List<SavedSolveStep> SolveSteps = new List<SavedSolveStep>();

    public bool HasProgress
    {
        get
        {
            if (Freed > 0 || (History != null && History.Count > 0)) return true;
            if (Offsets != null)
            {
                for (int i = 0; i < Offsets.Length; i++)
                    if (Math.Abs(Offsets[i]) > 0.001f) return true;
            }
            if (Offsets2 != null)
            {
                for (int i = 0; i < Offsets2.Length; i++)
                    if (Math.Abs(Offsets2[i]) > 0.001f) return true;
            }
            if (Removed != null)
            {
                for (int i = 0; i < Removed.Length; i++)
                    if (Removed[i]) return true;
            }
            return false;
        }
    }
}

public static class PlayStateStore
{
    public const string NormalStateKey = "gecme.state.normal.v2";
    public const string DailyStateKey = "gecme.state.daily.v2";
    const string LegacyNormalStateKey = "gecme.state.normal.v1";
    const string LegacyDailyStateKey = "gecme.state.daily.v1";
    const int MaxHistory = 64;
    const int MaxSolveSteps = 128;

    // Deterministic FNV-1a 64-bit fingerprint over piece cells, axes, anchors, and dual axes.
    // Detects any level geometry change across releases and invalidates only the stale mid-puzzle snapshot.
    public static string ComputeGeometryHash(TableData level)
    {
        if (level == null || level.pieces == null) return "";
        ulong h = 14695981039346656037UL;
        h = MixInt(h, level.pieces.Length);
        for (int i = 0; i < level.pieces.Length; i++)
        {
            var p = level.pieces[i];
            h = MixInt(h, p.anchor ? 1 : 0);
            h = MixInt(h, p.axis.x); h = MixInt(h, p.axis.y); h = MixInt(h, p.axis.z);
            if (p.HasSecondAxis)
            {
                h = MixInt(h, 1);
                h = MixInt(h, p.axis2.x); h = MixInt(h, p.axis2.y); h = MixInt(h, p.axis2.z);
            }
            else h = MixInt(h, 0);
            int clen = p.cells != null ? p.cells.Length : 0;
            h = MixInt(h, clen);
            for (int c = 0; c < clen; c++)
            {
                h = MixInt(h, p.cells[c].x);
                h = MixInt(h, p.cells[c].y);
                h = MixInt(h, p.cells[c].z);
            }
        }
        return h.ToString("x16", CultureInfo.InvariantCulture);
    }

    public static string ComputeGeometryHash(int[][][] cells, int[][] axes, bool[] anchors, int[][] axes2 = null)
    {
        if (cells == null || axes == null) return "";
        ulong h = 14695981039346656037UL;
        h = MixInt(h, cells.Length);
        for (int i = 0; i < cells.Length; i++)
        {
            h = MixInt(h, (anchors != null && i < anchors.Length && anchors[i]) ? 1 : 0);
            h = MixInt(h, axes[i][0]); h = MixInt(h, axes[i][1]); h = MixInt(h, axes[i][2]);
            bool has2 = axes2 != null && i < axes2.Length && axes2[i] != null;
            h = MixInt(h, has2 ? 1 : 0);
            if (has2) { h = MixInt(h, axes2[i][0]); h = MixInt(h, axes2[i][1]); h = MixInt(h, axes2[i][2]); }
            h = MixInt(h, cells[i].Length);
            for (int c = 0; c < cells[i].Length; c++)
            {
                h = MixInt(h, cells[i][c][0]);
                h = MixInt(h, cells[i][c][1]);
                h = MixInt(h, cells[i][c][2]);
            }
        }
        return h.ToString("x16", CultureInfo.InvariantCulture);
    }

    static ulong MixInt(ulong hash, int v)
    {
        unchecked
        {
            hash ^= (ulong)(uint)v;
            hash *= 1099511628211UL;
            return hash;
        }
    }

    public static void SaveNormal(IKeyValueStore store, SavedPuzzleState state)
    {
        if (store == null) return;
        store.DeleteKey(LegacyNormalStateKey);
        if (state == null)
        {
            store.DeleteKey(NormalStateKey);
            store.Save();
            return;
        }
        store.SetString(NormalStateKey, Serialize(state));
        store.Save();
    }

    public static void SaveDaily(IKeyValueStore store, SavedPuzzleState state)
    {
        if (store == null) return;
        store.DeleteKey(LegacyDailyStateKey);
        if (state == null)
        {
            store.DeleteKey(DailyStateKey);
            store.Save();
            return;
        }
        store.SetString(DailyStateKey, Serialize(state));
        store.Save();
    }

    public static bool TryLoadNormal(IKeyValueStore store, string expectedLevelId, int expectedPieces, out SavedPuzzleState state) =>
        TryLoadNormal(store, expectedLevelId, expectedPieces, "", out state);

    public static bool TryLoadNormal(IKeyValueStore store, string expectedLevelId, int expectedPieces, string expectedGeometryHash, out SavedPuzzleState state)
    {
        state = null;
        if (store == null) return false;
        string raw = store.GetString(NormalStateKey, "");
        if (string.IsNullOrEmpty(raw))
        {
            // Clean up any pre-hash v1 temporary state without touching collection completions
            if (!string.IsNullOrEmpty(store.GetString(LegacyNormalStateKey, "")))
            {
                store.DeleteKey(LegacyNormalStateKey);
                store.Save();
            }
            return false;
        }
        if (TryDeserialize(raw, expectedLevelId, expectedPieces, "", expectedGeometryHash, out state))
            return true;
        // Stale or geometry-mismatched temporary state: reset ONLY this temporary puzzle state
        store.DeleteKey(NormalStateKey);
        store.Save();
        return false;
    }

    public static bool TryLoadDaily(IKeyValueStore store, string expectedLevelId, int expectedPieces, string expectedDailyDate, out SavedPuzzleState state) =>
        TryLoadDaily(store, expectedLevelId, expectedPieces, expectedDailyDate, "", out state);

    public static bool TryLoadDaily(IKeyValueStore store, string expectedLevelId, int expectedPieces, string expectedDailyDate, string expectedGeometryHash, out SavedPuzzleState state)
    {
        state = null;
        if (store == null || string.IsNullOrEmpty(expectedDailyDate)) return false;
        string raw = store.GetString(DailyStateKey, "");
        if (string.IsNullOrEmpty(raw))
        {
            if (!string.IsNullOrEmpty(store.GetString(LegacyDailyStateKey, "")))
            {
                store.DeleteKey(LegacyDailyStateKey);
                store.Save();
            }
            return false;
        }
        if (TryDeserialize(raw, expectedLevelId, expectedPieces, expectedDailyDate, expectedGeometryHash, out state))
            return true;
        store.DeleteKey(DailyStateKey);
        store.Save();
        return false;
    }

    // Versioned compact format (v2 adds GeometryHash):
    // v2|<levelId>|<geoHash>|<dailyDate>|<freed>|<selected>|<orbited>|<won>|<wonFirst>|<offsets>|<offsets2>|<removed>|<history>|<solveSteps>
    public static string Serialize(SavedPuzzleState s)
    {
        if (s == null || s.Offsets == null || s.Removed == null) return "";
        int n = s.Offsets.Length;
        var sb = new StringBuilder(256);
        sb.Append("v").Append(SavedPuzzleState.CurrentVersion).Append('|');
        sb.Append(SanitizeToken(s.LevelId)).Append('|');
        sb.Append(SanitizeToken(s.GeometryHash)).Append('|');
        sb.Append(SanitizeToken(s.DailyDate)).Append('|');
        sb.Append(s.Freed).Append('|');
        sb.Append(s.Selected).Append('|');
        sb.Append(s.HasOrbited ? '1' : '0').Append('|');
        sb.Append(s.Won ? '1' : '0').Append('|');
        sb.Append(s.WonFirstTime ? '1' : '0').Append('|');
        AppendFloats(sb, s.Offsets);
        sb.Append('|');
        AppendFloats(sb, s.Offsets2 != null && s.Offsets2.Length == n ? s.Offsets2 : new float[n]);
        sb.Append('|');
        AppendBools(sb, s.Removed);
        sb.Append('|');

        if (s.History != null && s.History.Count > 0)
        {
            int start = Math.Max(0, s.History.Count - MaxHistory);
            for (int i = start; i < s.History.Count; i++)
            {
                if (i > start) sb.Append(';');
                var h = s.History[i];
                sb.Append(h.Freed).Append(':').Append(h.Selected).Append(':');
                AppendFloats(sb, h.Offsets);
                sb.Append(':');
                AppendFloats(sb, h.Offsets2 != null && h.Offsets2.Length == n ? h.Offsets2 : new float[n]);
                sb.Append(':');
                AppendBools(sb, h.Removed);
            }
        }
        sb.Append('|');

        if (s.SolveSteps != null && s.SolveSteps.Count > 0)
        {
            int start = Math.Max(0, s.SolveSteps.Count - MaxSolveSteps);
            for (int i = start; i < s.SolveSteps.Count; i++)
            {
                if (i > start) sb.Append(';');
                var st = s.SolveSteps[i];
                sb.Append(st.Piece).Append(',')
                  .Append(st.AxisSlot).Append(',')
                  .Append(F(st.From)).Append(',')
                  .Append(F(st.To)).Append(',')
                  .Append(F(st.OtherOffset)).Append(',')
                  .Append(st.Exited ? '1' : '0');
            }
        }
        return sb.ToString();
    }

    public static bool TryDeserialize(string raw, string expectedLevelId, int expectedPieces, string expectedDailyDate, out SavedPuzzleState state) =>
        TryDeserialize(raw, expectedLevelId, expectedPieces, expectedDailyDate, "", out state);

    public static bool TryDeserialize(string raw, string expectedLevelId, int expectedPieces, string expectedDailyDate, string expectedGeometryHash, out SavedPuzzleState state)
    {
        state = null;
        if (string.IsNullOrEmpty(raw) || expectedPieces <= 0) return false;
        string[] parts = raw.Split('|');
        if (parts.Length != 14) return false;
        if (parts[0] != "v" + SavedPuzzleState.CurrentVersion) return false;

        string levelId = parts[1];
        if (!string.IsNullOrEmpty(expectedLevelId) && levelId != expectedLevelId) return false;
        string geoHash = parts[2];
        if (!string.IsNullOrEmpty(expectedGeometryHash) && geoHash != expectedGeometryHash) return false;
        string dailyDate = parts[3];
        if (!string.IsNullOrEmpty(expectedDailyDate) && dailyDate != expectedDailyDate) return false;

        if (!int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int freed) || freed < 0 || freed > expectedPieces)
            return false;
        if (!int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int selected) || selected < -1 || selected >= expectedPieces)
            return false;
        bool hasOrbited = parts[6] == "1";
        bool won = parts[7] == "1";
        bool wonFirst = parts[8] == "1";

        if (!TryParseFloats(parts[9], expectedPieces, out float[] offsets)) return false;
        if (!TryParseFloats(parts[10], expectedPieces, out float[] offsets2)) return false;
        if (!TryParseBools(parts[11], expectedPieces, out bool[] removed)) return false;

        int actualRemoved = 0;
        for (int i = 0; i < expectedPieces; i++) if (removed[i]) actualRemoved++;
        if (actualRemoved != freed) return false;

        var history = new List<SavedUndoEntry>();
        if (!string.IsNullOrEmpty(parts[12]))
        {
            string[] entries = parts[12].Split(';');
            if (entries.Length > MaxHistory) return false;
            for (int i = 0; i < entries.Length; i++)
            {
                string[] f = entries[i].Split(':');
                if (f.Length != 5) return false;
                if (!int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hf) || hf < 0 || hf > expectedPieces) return false;
                if (!int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hs) || hs < -1 || hs >= expectedPieces) return false;
                if (!TryParseFloats(f[2], expectedPieces, out float[] ho1)) return false;
                if (!TryParseFloats(f[3], expectedPieces, out float[] ho2)) return false;
                if (!TryParseBools(f[4], expectedPieces, out bool[] hrem)) return false;
                history.Add(new SavedUndoEntry { Freed = hf, Selected = hs, Offsets = ho1, Offsets2 = ho2, Removed = hrem });
            }
        }

        var solveSteps = new List<SavedSolveStep>();
        if (!string.IsNullOrEmpty(parts[13]))
        {
            string[] steps = parts[13].Split(';');
            if (steps.Length > MaxSolveSteps) return false;
            for (int i = 0; i < steps.Length; i++)
            {
                string[] f = steps[i].Split(',');
                if (f.Length != 6) return false;
                if (!int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sp) || sp < 0 || sp >= expectedPieces) return false;
                if (!int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ss) || ss < 0 || ss > 1) return false;
                if (!TryParseFiniteFloat(f[2], out float sfrom)) return false;
                if (!TryParseFiniteFloat(f[3], out float sto)) return false;
                if (!TryParseFiniteFloat(f[4], out float sother)) return false;
                solveSteps.Add(new SavedSolveStep
                {
                    Piece = sp,
                    AxisSlot = ss,
                    From = sfrom,
                    To = sto,
                    OtherOffset = sother,
                    Exited = f[5] == "1"
                });
            }
        }

        state = new SavedPuzzleState
        {
            Version = SavedPuzzleState.CurrentVersion,
            LevelId = levelId,
            GeometryHash = geoHash,
            DailyDate = dailyDate,
            Offsets = offsets,
            Offsets2 = offsets2,
            Removed = removed,
            Freed = freed,
            Selected = selected,
            HasOrbited = hasOrbited,
            Won = won,
            WonFirstTime = wonFirst,
            History = history,
            SolveSteps = solveSteps
        };
        return true;
    }

    static string SanitizeToken(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("|", "").Replace(";", "").Replace("\n", "").Replace("\r", "");
    }

    static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static void AppendFloats(StringBuilder sb, float[] arr)
    {
        for (int i = 0; i < arr.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(F(arr[i]));
        }
    }

    static void AppendBools(StringBuilder sb, bool[] arr)
    {
        for (int i = 0; i < arr.Length; i++)
            sb.Append(arr[i] ? '1' : '0');
    }

    static bool TryParseFiniteFloat(string s, out float value)
    {
        if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return false;
        return !float.IsNaN(value) && !float.IsInfinity(value) && Math.Abs(value) <= 64f;
    }

    static bool TryParseFloats(string raw, int expectedCount, out float[] result)
    {
        result = null;
        if (string.IsNullOrEmpty(raw)) return false;
        string[] parts = raw.Split(',');
        if (parts.Length != expectedCount) return false;
        result = new float[expectedCount];
        for (int i = 0; i < expectedCount; i++)
            if (!TryParseFiniteFloat(parts[i], out result[i])) return false;
        return true;
    }

    static bool TryParseBools(string raw, int expectedCount, out bool[] result)
    {
        result = null;
        if (string.IsNullOrEmpty(raw) || raw.Length != expectedCount) return false;
        result = new bool[expectedCount];
        for (int i = 0; i < expectedCount; i++)
        {
            if (raw[i] == '1') result[i] = true;
            else if (raw[i] == '0') result[i] = false;
            else return false;
        }
        return true;
    }
}
