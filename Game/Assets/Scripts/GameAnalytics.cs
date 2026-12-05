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
    const string FirstDayPref = "gecme.alpha.first_day";
    const string LastDayPref = "gecme.alpha.last_day";
    const string ActiveDaysPref = "gecme.alpha.active_days";

    readonly List<string> buffer = new List<string>(32);
    readonly HashSet<string> leftLevels = new HashSet<string>();
    readonly string logPath;
    readonly string sessionId;
    readonly string buildVersion;
    readonly List<IAnalyticsSink> sinks = new List<IAnalyticsSink>();

    float sessionStartTime;
    int sessionCompleted;
    string levelId;
    int levelOrder;
    int attempt;
    float levelStartTime;
    bool firstMoveRecorded;
    int contacts, undos, hints, moves;
    bool active;

    public int EventCount { get; private set; }
    public string LogPath => logPath;
    public string BuildVersion => buildVersion;
    public bool ReturningNextDay { get; private set; }
    public int ActiveDays { get; private set; }

    public GameAnalytics(string directoryOverride = null)
    {
        sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
        buildVersion = string.IsNullOrEmpty(Application.version) ? "0.1.0" : Application.version;
        sessionStartTime = Time.unscaledTime;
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
        RecordSessionStart();
    }

    void RecordSessionStart()
    {
        DateTime today = DateTime.Today;
        string todayStr = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string firstStr = PlayerPrefs.GetString(FirstDayPref, "");
        string lastStr = PlayerPrefs.GetString(LastDayPref, "");
        int activeDays = PlayerPrefs.GetInt(ActiveDaysPref, 0);

        if (string.IsNullOrEmpty(firstStr))
        {
            firstStr = todayStr;
            PlayerPrefs.SetString(FirstDayPref, firstStr);
        }
        int daysSinceFirst = 0;
        if (DateTime.TryParseExact(firstStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime firstDate))
            daysSinceFirst = Math.Max(0, (today - firstDate).Days);

        bool returningDay = !string.IsNullOrEmpty(lastStr) && lastStr != todayStr;
        if (lastStr != todayStr)
        {
            activeDays++;
            PlayerPrefs.SetString(LastDayPref, todayStr);
            PlayerPrefs.SetInt(ActiveDaysPref, activeDays);
            PlayerPrefs.Save();
        }
        ReturningNextDay = returningDay;
        ActiveDays = Math.Max(1, activeDays);
        Record("session_start",
            $"\"days_since_first\":{daysSinceFirst},\"active_days\":{ActiveDays},\"returning_next_day\":{(ReturningNextDay ? "true" : "false")}");
    }

    public void AddSink(IAnalyticsSink sink)
    {
        if (sink != null && !sinks.Contains(sink)) sinks.Add(sink);
    }

    public void TrackLevelStart(string id, int order)
    {
        if (active && !string.IsNullOrEmpty(levelId) && levelId != id)
            TrackLevelLeave("switch");

        bool resumed = leftLevels.Remove(id);
        if (id == levelId) attempt++;
        else { levelId = id; levelOrder = order; attempt = 1; }
        levelStartTime = Time.unscaledTime;
        firstMoveRecorded = false;
        contacts = 0;
        undos = 0;
        hints = 0;
        moves = 0;
        active = true;
        Record("level_start", $"\"attempt\":{attempt},\"resumed\":{(resumed ? "true" : "false")}");
        if (resumed) Record("level_resume", "\"reason\":\"reenter\"");
    }

    public void TrackLevelLeave(string reason, int freed = -1)
    {
        if (!active || string.IsNullOrEmpty(levelId)) return;
        float elapsed = Mathf.Max(0f, Time.unscaledTime - levelStartTime);
        leftLevels.Add(levelId);
        int freedVal = freed >= 0 ? freed : 0;
        Record("level_leave",
            $"\"reason\":\"{Escape(reason)}\",\"elapsed\":{F(elapsed)},\"freed\":{freedVal},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        if (reason == "switch") active = false;
        Flush();
    }

    public void TrackLevelResume(string reason)
    {
        if (!active || string.IsNullOrEmpty(levelId)) return;
        Record("level_resume", $"\"reason\":\"{Escape(reason)}\"");
    }

    public void TrackTutorialComplete(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId)) return;
        string pref = "gecme.tut." + tutorialId;
        if (PlayerPrefs.GetInt(pref, 0) == 1) return;
        PlayerPrefs.SetInt(pref, 1);
        PlayerPrefs.Save();
        float elapsed = Mathf.Max(0f, Time.unscaledTime - levelStartTime);
        Record("tutorial_complete", $"\"tutorial\":\"{Escape(tutorialId)}\",\"seconds\":{F(elapsed)}");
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
        sessionCompleted++;
        leftLevels.Remove(levelId);
        Record("level_complete",
            $"\"elapsed\":{F(elapsed)},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        active = false;
        Flush();
    }

    public void TrackSessionEnd()
    {
        float duration = Mathf.Max(0f, Time.unscaledTime - sessionStartTime);
        Record("session_end", $"\"duration\":{F(duration)},\"levels_completed\":{sessionCompleted}");
        Flush();
    }

    public void Flush()
    {
        if (buffer.Count == 0 || string.IsNullOrEmpty(logPath)) return;
        try
        {
            var sb = new StringBuilder(buffer.Count * 140);
            for (int i = 0; i < buffer.Count; i++) sb.AppendLine(buffer[i]);
            File.AppendAllText(logPath, sb.ToString());
            buffer.Clear();
        }
        catch { }
    }

    public string ExportLogText(int maxLines = 1000)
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
        string line = $"{{\"ts\":\"{ts}\",\"build\":\"{Escape(buildVersion)}\",\"session\":\"{sessionId}\",\"lang\":\"{GameLocale.Code}\",\"event\":\"{name}\",\"level\":\"{Escape(levelId)}\",\"order\":{levelOrder},{fields}}}";
        buffer.Add(line);
        EventCount++;
        for (int i = 0; i < sinks.Count; i++) sinks[i].Emit(name, line);
        if (buffer.Count >= 16) Flush();
    }

    static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    static string Escape(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
