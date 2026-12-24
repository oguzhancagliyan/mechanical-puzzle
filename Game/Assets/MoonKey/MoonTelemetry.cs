using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Zero-dependency structured analytics & playtest funnel telemetry for Geçme · Ay Kapısı.
// Records level drop-off, move efficiency, ad-continue conversion, hint/undo usage, and economy
// events to a compact local JSONL ring-buffer (for playtest exports) and forwards every event
// to any registered IMoonAnalyticsSink (Firebase / GameAnalytics / AppsFlyer).
public interface IMoonAnalyticsSink
{
    void LogEvent(string name, Dictionary<string, object> parameters);
}

public static class MoonTelemetry
{
    static readonly List<IMoonAnalyticsSink> sinks = new List<IMoonAnalyticsSink>();
    static string sessionId;
    static string logPath;
    static int sessionEvents;
    const int MaxLogBytes = 512 * 1024;

    public static int SessionEventCount => sessionEvents;
    public static string LogFilePath => logPath ?? "(memory/webgl)";

    public static void RegisterSink(IMoonAnalyticsSink sink)
    {
        if (sink != null && !sinks.Contains(sink)) sinks.Add(sink);
    }

    public static void StartSession(int totalSolved, string language)
    {
        sessionId = Guid.NewGuid().ToString("N").Substring(0, 10);
        sessionEvents = 0;
#if !UNITY_WEBGL || UNITY_EDITOR
        try
        {
            logPath = Path.Combine(Application.persistentDataPath, "moon_telemetry.jsonl");
            if (File.Exists(logPath) && new FileInfo(logPath).Length > MaxLogBytes)
            {
                string backup = logPath + ".prev";
                if (File.Exists(backup)) File.Delete(backup);
                File.Move(logPath, backup);
            }
        }
        catch { logPath = null; }
#endif
        Log("session_start", new Dictionary<string, object>
        {
            ["solved_total"] = totalSolved,
            ["lang"] = language,
            ["variant"] = MoonConfig.Current.variant,
            ["platform"] = Application.platform.ToString()
        });
    }

    public static void LevelStart(int index, string id, bool restart, int optMoves, int budget, int lives, int streak)
    {
        Log("level_start", new Dictionary<string, object>
        {
            ["level_num"] = index + 1,
            ["level_id"] = id,
            ["restart"] = restart,
            ["opt_moves"] = optMoves,
            ["budget"] = budget,
            ["lives"] = lives,
            ["streak"] = streak
        });
    }

    public static void LevelComplete(int index, string id, bool fresh, int moves, int optMoves, int adsUsed, bool goldSeal, float seconds)
    {
        Log("level_complete", new Dictionary<string, object>
        {
            ["level_num"] = index + 1,
            ["level_id"] = id,
            ["fresh"] = fresh,
            ["moves"] = moves,
            ["opt_moves"] = optMoves,
            ["ads_used"] = adsUsed,
            ["gold_seal"] = goldSeal,
            ["duration_s"] = Mathf.RoundToInt(seconds)
        });
    }

    public static void OutOfMoves(int index, string id, int adsUsed, int solverDist, bool ayIziAvailable)
    {
        Log("out_of_moves", new Dictionary<string, object>
        {
            ["level_num"] = index + 1,
            ["level_id"] = id,
            ["ads_used"] = adsUsed,
            ["solver_dist"] = solverDist,
            ["ay_izi"] = ayIziAvailable
        });
    }

    public static void Simple(string name, int levelIndex, string levelId, string detail = null)
    {
        var p = new Dictionary<string, object>
        {
            ["level_num"] = levelIndex + 1,
            ["level_id"] = levelId ?? ""
        };
        if (!string.IsNullOrEmpty(detail)) p["detail"] = detail;
        Log(name, p);
    }

    public static void Log(string name, Dictionary<string, object> parameters)
    {
        if (string.IsNullOrEmpty(name)) return;
        sessionEvents++;
        for (int i = 0; i < sinks.Count; i++)
        {
            try { sinks[i].LogEvent(name, parameters); } catch { }
        }
        if (string.IsNullOrEmpty(logPath)) return;
        try
        {
            var sb = new StringBuilder(160);
            sb.Append("{\"ts\":\"").Append(DateTime.UtcNow.ToString("o"))
              .Append("\",\"sid\":\"").Append(sessionId ?? "")
              .Append("\",\"seq\":").Append(sessionEvents)
              .Append(",\"ev\":\"").Append(Escape(name)).Append("\"");
            if (parameters != null)
            {
                foreach (var kv in parameters)
                {
                    sb.Append(",\"").Append(Escape(kv.Key)).Append("\":");
                    if (kv.Value == null) sb.Append("null");
                    else if (kv.Value is bool b) sb.Append(b ? "true" : "false");
                    else if (kv.Value is int || kv.Value is long || kv.Value is float || kv.Value is double)
                        sb.Append(Convert.ToString(kv.Value, System.Globalization.CultureInfo.InvariantCulture));
                    else sb.Append("\"").Append(Escape(kv.Value.ToString())).Append("\"");
                }
            }
            sb.Append("}\n");
            File.AppendAllText(logPath, sb.ToString());
        }
        catch { }
    }

    static string Escape(string s)
    {
        return string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
    }
}
