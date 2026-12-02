using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public interface IAnalyticsSink
{
    void Emit(string eventName, string jsonLine);
}

public sealed class GameAnalytics
{
    readonly List<string> buffer = new List<string>(32);
    readonly string logPath;
    readonly string sessionId;
    readonly List<IAnalyticsSink> sinks = new List<IAnalyticsSink>();

    string levelId;
    int levelOrder;
    int attempt;
    float levelStartTime;
    bool firstMoveRecorded;
    int contacts, undos, hints, moves;
    bool active;

    public int EventCount { get; private set; }
    public string LogPath => logPath;

    public GameAnalytics(string directoryOverride = null)
    {
        sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
        string dir = string.IsNullOrEmpty(directoryOverride)
            ? Path.Combine(Application.persistentDataPath, "Analytics")
            : directoryOverride;
        try
        {
            Directory.CreateDirectory(dir);
            logPath = Path.Combine(dir, "events.jsonl");
        }
        catch
        {
            logPath = null;
        }
    }

    public void AddSink(IAnalyticsSink sink)
    {
        if (sink != null && !sinks.Contains(sink)) sinks.Add(sink);
    }

    public void TrackLevelStart(string id, int order)
    {
        if (id == levelId) attempt++;
        else { levelId = id; levelOrder = order; attempt = 1; }
        levelStartTime = Time.unscaledTime;
        firstMoveRecorded = false;
        contacts = 0;
        undos = 0;
        hints = 0;
        moves = 0;
        active = true;
        Record("level_start", $"\"attempt\":{attempt}");
    }

    public void TrackMove(bool exited)
    {
        if (!active) return;
        moves++;
        if (!firstMoveRecorded)
        {
            firstMoveRecorded = true;
            float elapsed = Mathf.Max(0f, Time.unscaledTime - levelStartTime);
            Record("first_move_time", $"\"seconds\":{F(elapsed)},\"exited\":{(exited ? "true" : "false")}");
        }
    }

    public void TrackContact()
    {
        if (!active) return;
        contacts++;
    }

    public void TrackUndo(int remainingStack)
    {
        if (!active) return;
        undos++;
        Record("undo_used", $"\"stack\":{remainingStack}");
    }

    public void TrackHint(int freed)
    {
        if (!active) return;
        hints++;
        Record("hint_used", $"\"freed\":{freed}");
    }

    public void TrackRestart(int freed)
    {
        if (!active) return;
        float elapsed = Mathf.Max(0f, Time.unscaledTime - levelStartTime);
        Record("level_restart",
            $"\"elapsed\":{F(elapsed)},\"freed\":{freed},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        Flush();
    }

    public void TrackComplete()
    {
        if (!active) return;
        float elapsed = Mathf.Max(0f, Time.unscaledTime - levelStartTime);
        Record("level_complete",
            $"\"elapsed\":{F(elapsed)},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        active = false;
        Flush();
    }

    public void Flush()
    {
        if (buffer.Count == 0 || string.IsNullOrEmpty(logPath)) return;
        try
        {
            var sb = new StringBuilder(buffer.Count * 120);
            for (int i = 0; i < buffer.Count; i++) sb.AppendLine(buffer[i]);
            File.AppendAllText(logPath, sb.ToString());
            buffer.Clear();
        }
        catch { }
    }

    public string ExportLogText(int maxLines = 200)
    {
        Flush();
        if (string.IsNullOrEmpty(logPath) || !File.Exists(logPath)) return "{}";
        try
        {
            var lines = File.ReadAllLines(logPath);
            int start = Math.Max(0, lines.Length - maxLines);
            return string.Join("\n", lines, start, lines.Length - start);
        }
        catch { return "{}"; }
    }

    void Record(string name, string fields)
    {
        string ts = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        string line = $"{{\"ts\":\"{ts}\",\"session\":\"{sessionId}\",\"lang\":\"{GameLocale.Code}\",\"event\":\"{name}\",\"level\":\"{Escape(levelId)}\",\"order\":{levelOrder},{fields}}}";
        buffer.Add(line);
        EventCount++;
        for (int i = 0; i < sinks.Count; i++) sinks[i].Emit(name, line);
        if (buffer.Count >= 16) Flush();
    }

    static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    static string Escape(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
