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

public interface IAnalyticsClock
{
    DateTime Today { get; }
    DateTime UtcNow { get; }
    float RealtimeSeconds { get; }
}

sealed class UnityAnalyticsClock : IAnalyticsClock
{
    public DateTime Today => DateTime.Today;
    public DateTime UtcNow => DateTime.UtcNow;
    public float RealtimeSeconds => Time.unscaledTime;
}

public sealed class GameAnalytics
{
    const string PlayerIdPref = "gecme.alpha.player_id";
    const string FirstDayPref = "gecme.alpha.first_day";
    const string LastDayPref = "gecme.alpha.last_day";
    const string ActiveDaysPref = "gecme.alpha.active_days";

    readonly List<string> buffer = new List<string>(32);
    readonly HashSet<string> leftLevels = new HashSet<string>();
    readonly List<IAnalyticsSink> sinks = new List<IAnalyticsSink>();
    readonly IAnalyticsClock clock;
    readonly IKeyValueStore store;
    readonly Func<string> languageProvider;
    readonly string logPath;
    readonly string playerId;
    readonly string buildVersion;

    string sessionId;
    bool sessionOpen;
    int eventSeq;
    int attemptSeq;
    float sessionSegmentStart;
    float sessionActiveSeconds;
    int sessionCompleted;

    string levelId = "";
    int levelOrder;
    string levelMode = "normal";
    string attemptId = "";
    int attempt;
    float levelSegmentStart;
    float levelActiveSeconds;
    bool firstMoveRecorded;
    int contacts, undos, hints, moves;
    bool active;

    public int EventCount { get; private set; }
    public string LogPath => logPath;
    public string PlayerId => playerId;
    public string SessionId => sessionId;
    public string AttemptId => attemptId;
    public string BuildVersion => buildVersion;
    public bool SessionOpen => sessionOpen;
    public bool ReturningNextDay { get; private set; }
    public bool ReturningAnyDay { get; private set; }
    public int DaysSinceFirst { get; private set; }
    public int ActiveDays { get; private set; }

    public GameAnalytics(string directoryOverride = null)
        : this(directoryOverride, null, null, null, null) { }

    public GameAnalytics(string directoryOverride, IAnalyticsClock clockOverride, IKeyValueStore storeOverride, string buildOverride = null, Func<string> languageOverride = null)
    {
        clock = clockOverride ?? new UnityAnalyticsClock();
        store = storeOverride ?? new UnityPrefsStore();
        languageProvider = languageOverride ?? (() => GameLocale.Code);
        buildVersion = !string.IsNullOrEmpty(buildOverride)
            ? buildOverride
            : (string.IsNullOrEmpty(Application.version) ? "0.1.0" : Application.version);

        playerId = store.GetString(PlayerIdPref, "");
        if (string.IsNullOrEmpty(playerId))
        {
            playerId = Guid.NewGuid().ToString("N").Substring(0, 16);
            store.SetString(PlayerIdPref, playerId);
            store.Save();
        }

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
        BeginSession("launch");
    }

    void BeginSession(string reason)
    {
        sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
        eventSeq = 0;
        sessionOpen = true;
        sessionSegmentStart = clock.RealtimeSeconds;
        sessionActiveSeconds = 0f;
        sessionCompleted = 0;

        DateTime today = clock.Today;
        string todayStr = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string firstStr = store.GetString(FirstDayPref, "");
        string lastStr = store.GetString(LastDayPref, "");
        int activeDays = store.GetInt(ActiveDaysPref, 0);

        if (string.IsNullOrEmpty(firstStr))
        {
            firstStr = todayStr;
            store.SetString(FirstDayPref, firstStr);
        }
        int daysSinceFirst = 0;
        if (DateTime.TryParseExact(firstStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime firstDate))
            daysSinceFirst = Math.Max(0, (today - firstDate).Days);

        bool returningAnyDay = !string.IsNullOrEmpty(lastStr) && lastStr != todayStr;
        bool isD1Return = daysSinceFirst == 1;
        if (lastStr != todayStr)
        {
            activeDays++;
            store.SetString(LastDayPref, todayStr);
            store.SetInt(ActiveDaysPref, activeDays);
            store.Save();
        }
        DaysSinceFirst = daysSinceFirst;
        ReturningNextDay = isD1Return;
        ReturningAnyDay = returningAnyDay;
        ActiveDays = Math.Max(1, activeDays);
        Record("session_start",
            $"\"reason\":\"{Escape(reason)}\",\"days_since_first\":{daysSinceFirst},\"active_days\":{ActiveDays},\"is_d1_return\":{(isD1Return ? "true" : "false")},\"is_returning_day\":{(returningAnyDay ? "true" : "false")},\"returning_next_day\":{(isD1Return ? "true" : "false")}");
    }

    float CurrentSessionActiveSeconds()
    {
        if (!sessionOpen) return sessionActiveSeconds;
        return sessionActiveSeconds + Math.Max(0f, clock.RealtimeSeconds - sessionSegmentStart);
    }

    float CurrentLevelActiveSeconds()
    {
        if (!active) return levelActiveSeconds;
        if (!sessionOpen) return levelActiveSeconds;
        return levelActiveSeconds + Math.Max(0f, clock.RealtimeSeconds - levelSegmentStart);
    }

    public void AddSink(IAnalyticsSink sink)
    {
        if (sink != null && !sinks.Contains(sink)) sinks.Add(sink);
    }

    public void TrackLevelStart(string id, int order, string mode = "normal", bool restored = false)
    {
        if (!sessionOpen) BeginSession("auto");
        if (active && !string.IsNullOrEmpty(levelId) && (levelId != id || levelMode != mode))
            TrackLevelLeave("switch");

        string key = mode + ":" + id;
        bool resumed = restored || leftLevels.Remove(key);
        if (id == levelId && mode == levelMode) attempt++;
        else { levelId = id; levelOrder = order; levelMode = string.IsNullOrEmpty(mode) ? "normal" : mode; attempt = 1; }
        attemptSeq++;
        attemptId = sessionId + "-a" + attemptSeq.ToString(CultureInfo.InvariantCulture);
        levelSegmentStart = clock.RealtimeSeconds;
        levelActiveSeconds = 0f;
        firstMoveRecorded = false;
        contacts = 0;
        undos = 0;
        hints = 0;
        moves = 0;
        active = true;
        Record("level_start",
            $"\"mode\":\"{Escape(levelMode)}\",\"attempt\":{attempt},\"resumed\":{(resumed ? "true" : "false")}");
        if (resumed) Record("level_resume", $"\"mode\":\"{Escape(levelMode)}\",\"reason\":\"{(restored ? "restore" : "reenter")}\"");
    }

    public void TrackLevelLeave(string reason, int freed = -1)
    {
        if (!active || string.IsNullOrEmpty(levelId) || !sessionOpen) return;
        float elapsed = CurrentLevelActiveSeconds();
        leftLevels.Add(levelMode + ":" + levelId);
        int freedVal = freed >= 0 ? freed : 0;
        Record("level_leave",
            $"\"mode\":\"{Escape(levelMode)}\",\"reason\":\"{Escape(reason)}\",\"elapsed\":{F(elapsed)},\"freed\":{freedVal},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        if (reason == "switch") active = false;
        Flush();
    }

    public void TrackLevelResume(string reason)
    {
        if (!active || string.IsNullOrEmpty(levelId)) return;
        if (!sessionOpen) BeginSession("foreground");
        levelSegmentStart = clock.RealtimeSeconds;
        Record("level_resume", $"\"mode\":\"{Escape(levelMode)}\",\"reason\":\"{Escape(reason)}\"");
    }

    public void TrackTutorialComplete(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId)) return;
        string pref = "gecme.tut." + tutorialId;
        if (store.GetInt(pref, 0) == 1) return;
        store.SetInt(pref, 1);
        store.Save();
        if (!sessionOpen) return;
        float elapsed = CurrentLevelActiveSeconds();
        Record("tutorial_complete", $"\"mode\":\"{Escape(levelMode)}\",\"tutorial\":\"{Escape(tutorialId)}\",\"seconds\":{F(elapsed)}");
    }

    public void TrackMove(bool exited)
    {
        if (!active || !sessionOpen) return;
        moves++;
        if (!firstMoveRecorded)
        {
            firstMoveRecorded = true;
            float elapsed = CurrentLevelActiveSeconds();
            Record("first_move_time", $"\"mode\":\"{Escape(levelMode)}\",\"seconds\":{F(elapsed)},\"exited\":{(exited ? "true" : "false")}");
        }
    }

    public void TrackContact()
    {
        if (!active || !sessionOpen) return;
        contacts++;
    }

    public void TrackUndo(int remainingStack)
    {
        if (!active || !sessionOpen) return;
        undos++;
        Record("undo_used", $"\"mode\":\"{Escape(levelMode)}\",\"stack\":{remainingStack}");
    }

    public void TrackHint(int freed)
    {
        if (!active || !sessionOpen) return;
        hints++;
        Record("hint_used", $"\"mode\":\"{Escape(levelMode)}\",\"freed\":{freed}");
    }

    public void TrackRestart(int freed)
    {
        if (!active || !sessionOpen) return;
        float elapsed = CurrentLevelActiveSeconds();
        Record("level_restart",
            $"\"mode\":\"{Escape(levelMode)}\",\"elapsed\":{F(elapsed)},\"freed\":{freed},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        active = false;
        Flush();
    }

    public void TrackComplete()
    {
        if (!active || !sessionOpen) return;
        float elapsed = CurrentLevelActiveSeconds();
        sessionCompleted++;
        leftLevels.Remove(levelMode + ":" + levelId);
        Record("level_complete",
            $"\"mode\":\"{Escape(levelMode)}\",\"elapsed\":{F(elapsed)},\"moves\":{moves},\"contact_count\":{contacts},\"undos\":{undos},\"hints\":{hints}");
        active = false;
        Flush();
    }

    public void Pause(int freed, bool includeLevelLeave)
    {
        if (!sessionOpen) return;
        sessionActiveSeconds = CurrentSessionActiveSeconds();
        if (active)
        {
            levelActiveSeconds = CurrentLevelActiveSeconds();
            if (includeLevelLeave)
                TrackLevelLeave("background", freed);
        }
        EndSessionInternal("background");
    }

    public void Resume(bool resumeActiveLevel)
    {
        if (sessionOpen) return;
        BeginSession("foreground");
        if (resumeActiveLevel && active && !string.IsNullOrEmpty(levelId))
        {
            levelSegmentStart = clock.RealtimeSeconds;
            Record("level_resume", $"\"mode\":\"{Escape(levelMode)}\",\"reason\":\"foreground\"");
        }
    }

    public void Quit(int freed, bool includeLevelLeave)
    {
        if (!sessionOpen) return;
        sessionActiveSeconds = CurrentSessionActiveSeconds();
        if (active)
        {
            levelActiveSeconds = CurrentLevelActiveSeconds();
            if (includeLevelLeave)
                TrackLevelLeave("quit", freed);
        }
        EndSessionInternal("quit");
    }

    public void TrackSessionEnd() => EndSessionInternal("end");

    void EndSessionInternal(string reason)
    {
        if (!sessionOpen) return;
        float duration = CurrentSessionActiveSeconds();
        Record("session_end", $"\"reason\":\"{Escape(reason)}\",\"duration\":{F(duration)},\"active_duration\":{F(duration)},\"levels_completed\":{sessionCompleted}");
        sessionOpen = false;
        Flush();
    }

    public void Flush()
    {
        if (buffer.Count == 0 || string.IsNullOrEmpty(logPath)) return;
        try
        {
            var sb = new StringBuilder(buffer.Count * 180);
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
        eventSeq++;
        string eventId = sessionId + "-" + eventSeq.ToString(CultureInfo.InvariantCulture);
        string ts = clock.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        string lang = languageProvider != null ? languageProvider() : "en";
        bool isSessionEvent = name == "session_start" || name == "session_end";
        string attemptPart = (!isSessionEvent && !string.IsNullOrEmpty(attemptId)) ? $"\"attempt_id\":\"{Escape(attemptId)}\"," : "";
        string evLevel = isSessionEvent ? "" : Escape(levelId);
        int evOrder = isSessionEvent ? 0 : levelOrder;
        string line = $"{{\"event_id\":\"{eventId}\",\"ts\":\"{ts}\",\"build\":\"{Escape(buildVersion)}\",\"player_id\":\"{Escape(playerId)}\",\"session\":\"{sessionId}\",{attemptPart}\"lang\":\"{Escape(lang)}\",\"event\":\"{name}\",\"level\":\"{evLevel}\",\"order\":{evOrder},{fields}}}";
        buffer.Add(line);
        EventCount++;
        for (int i = 0; i < sinks.Count; i++) sinks[i].Emit(name, line);
        if (buffer.Count >= 16) Flush();
    }

    static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    static string Escape(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
