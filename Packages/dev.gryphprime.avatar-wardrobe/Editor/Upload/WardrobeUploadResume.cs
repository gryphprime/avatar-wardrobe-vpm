// Memory restarts for long Look upload queues.
//
// Unity's memory use grows with every avatar build until a long queue crawls or
// the editor gets killed mid-upload. With the opt-in "restart when memory runs
// high" toggle on, the queue is saved to Library/AvatarWardrobe/upload-queue.json
// as it runs. Between two Looks, when the editor's memory is over the limit, the
// editor saves its scenes, quits, a small helper script opens the project again,
// and the remaining Looks continue under the same job. The same file also lets
// the queue continue after the editor was killed from outside (a memory watcher,
// a crash), so a long batch never silently loses its tail.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Debug = UnityEngine.Debug;

namespace OutfitToggleGenerator
{
    internal static class WardrobeUploadResume
    {
        // A fresh editor is never restarted before it finishes one Look, so a limit set
        // below the editor's own baseline cannot loop.
        internal const int MinLimitGb = 6;
        internal const int MaxRestartsPerRun = 12;
        // A queue only resumes if the editor wrote it this recently, so opening Unity by hand
        // the next day never starts uploads on its own.
        internal const double StaleAfterMinutes = 15;
        private const double HeartbeatSeconds = 30;
        private const double ReadyTimeoutMinutes = 10;
        private const string QueuePath = "Library/AvatarWardrobe/upload-queue.json";
        private const string ControlPanelMenu = "VRChat SDK/Show Control Panel";

        [Serializable]
        internal sealed class Run
        {
            public int version = 1;
            public string job = "";
            public int limitGb;                       // 0 = automatic
            public List<string> ids = new List<string>();      // the whole queue, in order
            public List<string> pending = new List<string>();  // not finished yet, in-flight Look first
            public List<string> uploadedIds = new List<string>();
            public List<string> failedIds = new List<string>();
            public List<string> uploadedNames = new List<string>();
            public List<string> failureLines = new List<string>();
            public string inFlight = "";
            public string inFlightStamp = "";         // the Look's last-upload stamp when it started
            public int restarts;
            public bool restartPlanned;               // a restart we asked for is under way
            public string reason = "";
            public long beatUtcTicks;
            public string avatarIdentity = "", avatarGlobalId = "", avatarName = "", scenePath = "";

            internal void Start(string id, string stamp) { inFlight = id; inFlightStamp = stamp ?? ""; }

            internal void Finish(string id, string name, bool ok, string failure)
            {
                pending.Remove(id);
                if (inFlight == id) { inFlight = ""; inFlightStamp = ""; }
                (ok ? uploadedIds : failedIds).Add(id);
                if (ok) uploadedNames.Add(name);
                else if (!string.IsNullOrEmpty(failure)) failureLines.Add(failure);
            }
        }

        // ---- hold for an external memory watcher
        //
        // While an upload runs, Library/RamWatch/hold is rewritten every few seconds. unity-ramwatch (and any tool
        // that reads the file) then leaves this editor alone: Wardrobe handles memory itself, between Looks. A timer
        // thread writes it, because a build can block the main thread for minutes, but only while the editor has
        // ticked recently, so a truly hung editor goes stale and is still rescued from outside.
        private const string HoldPath = "Library/RamWatch/hold";
        private const double HoldSeconds = 15;
        private const double HoldMainThreadMinutes = 10;
        private static int uploadJobs;
        private static volatile bool uploadBusy;
        private static long lastEditorTick;
        private static double nextBusyCheck;
        private static string holdFullPath;
        private static Timer holdTimer;

        // A queue, resume or other upload job is running. Pair every Begin with an End.
        internal static void BeginUpload() { uploadJobs++; uploadBusy = true; }
        internal static void EndUpload() { if (uploadJobs > 0) uploadJobs--; }

        private static void HoldTick(object unused)
        {
            try
            {
                bool editorAlive = DateTime.UtcNow.Ticks - Interlocked.Read(ref lastEditorTick) < TimeSpan.FromMinutes(HoldMainThreadMinutes).Ticks;
                if (uploadBusy && editorAlive)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(holdFullPath));
                    File.WriteAllText(holdFullPath, "owner=Avatar Wardrobe\npid=" + Process.GetCurrentProcess().Id + "\n");
                }
                else DropHold();
            }
            catch (Exception) { }
        }

        private static void DropHold()
        {
            try
            {
                // Only our own hold: another tool may use the same file.
                if (holdFullPath != null && File.Exists(holdFullPath) && File.ReadAllText(holdFullPath).StartsWith("owner=Avatar Wardrobe", StringComparison.Ordinal))
                    File.Delete(holdFullPath);
            }
            catch (Exception) { }
        }

        private static Run active;
        private static double nextBeat;
        private static bool cancelRequested;
        private static bool resuming;

        // ---- settings and decisions (pure, covered by tests)

        internal static int AutoLimitGb(int systemMemoryMb)
        {
            // 45% of physical memory: 28 GB on a 64 GB Mac, never below 8.
            return Mathf.Clamp(Mathf.RoundToInt(systemMemoryMb / 1024f * 0.45f), 8, 28);
        }

        internal static int EffectiveLimitGb(int configuredGb)
        {
            return configuredGb > 0 ? Math.Max(MinLimitGb, configuredGb) : AutoLimitGb(SystemInfo.systemMemorySize);
        }

        internal static bool ShouldRestart(double footprintGb, int limitGb, int finishedThisSession, int restarts, bool batchMode)
        {
            return !batchMode && finishedThisSession >= 1 && restarts < MaxRestartsPerRun && footprintGb >= limitGb;
        }

        // A Look that was running when the editor died: done if its upload stamp moved, else run it again.
        internal static bool InFlightFinished(string stampBefore, string stampNow)
        {
            return !string.IsNullOrEmpty(stampNow) && !string.Equals(stampBefore ?? "", stampNow, StringComparison.Ordinal);
        }

        internal static bool ShouldResume(Run run, DateTime nowUtc)
        {
            if (run == null || run.pending.Count == 0) return false;
            return (nowUtc - new DateTime(run.beatUtcTicks, DateTimeKind.Utc)).TotalMinutes <= StaleAfterMinutes;
        }

        // ---- memory

#if UNITY_EDITOR_OSX
        [DllImport("/usr/lib/libproc.dylib")]
        private static extern int proc_pid_rusage(int pid, int flavor, byte[] buffer);
#endif

        // The editor's physical footprint in GB (what Activity Monitor shows on macOS).
        internal static double FootprintGb()
        {
            try
            {
                var process = Process.GetCurrentProcess();
#if UNITY_EDITOR_OSX
                var buffer = new byte[512];
                // rusage_info_v0: 16 byte uuid, then seven 8-byte counters, then ri_phys_footprint at 72.
                if (proc_pid_rusage(process.Id, 0, buffer) == 0) return BitConverter.ToUInt64(buffer, 72) / 1073741824.0;
#endif
                return process.PrivateMemorySize64 / 1073741824.0;
            }
            catch (Exception) { return 0; }
        }

        // ---- queue file

        private static string FullQueuePath
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), QueuePath); }
        }

        internal static Run Load()
        {
            try
            {
                if (!File.Exists(FullQueuePath)) return null;
                var run = JsonUtility.FromJson<Run>(File.ReadAllText(FullQueuePath));
                return run != null && run.version == 1 ? run : null;
            }
            catch (Exception) { return null; }
        }

        private static void Save(Run run)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FullQueuePath));
                run.beatUtcTicks = DateTime.UtcNow.Ticks;
                WardrobeAtomicFile.WriteText(QueuePath, JsonUtility.ToJson(run, true));
            }
            catch (Exception exception) { Debug.LogWarning("Avatar Wardrobe could not save the upload queue: " + exception.Message); }
        }

        internal static void Clear()
        {
            active = null;
            try { if (File.Exists(FullQueuePath)) File.Delete(FullQueuePath); }
            catch (Exception) { }
        }

        // The first Look of a queue starts a run. Only called with the toggle on.
        internal static Run Begin(string job, List<string> ids, int limitGb)
        {
            var run = new Run { job = job, limitGb = limitGb, restarts = 0 };
            run.ids.AddRange(ids);
            run.pending.AddRange(ids);
            Remember(run, AvatarWardrobeServer.SceneAvatar);
            Track(run);
            return run;
        }

        // The run goes on after a restart: same job, remaining Looks.
        internal static void Track(Run run)
        {
            active = run;
            cancelRequested = false;
            nextBeat = EditorApplication.timeSinceStartup + HeartbeatSeconds;
            Save(run);
        }

        // No-op once the run was cancelled or finished, so a late checkpoint cannot bring it back.
        internal static void Checkpoint(Run run) { if (active == run) Save(run); }

        private static void Remember(Run run, VRCAvatarDescriptor avatar)
        {
            if (avatar == null) return;
            run.avatarName = avatar.name;
            run.scenePath = avatar.gameObject.scene.path ?? "";
            var identity = avatar.GetComponent<WardrobeAvatarIdentity>();
            run.avatarIdentity = identity == null ? "" : identity.id ?? "";
            try { run.avatarGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(avatar.gameObject).ToString(); }
            catch (Exception) { run.avatarGlobalId = ""; }
        }

        // Returns true when a resumed queue was still waiting for Unity to be ready.
        internal static bool Cancel()
        {
            cancelRequested = true;
            Clear();
            return resuming;
        }

        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            EditorApplication.update += Heartbeat;
            EditorApplication.quitting += OnQuitting;
            holdFullPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), HoldPath);
            Interlocked.Exchange(ref lastEditorTick, DateTime.UtcNow.Ticks);
            holdTimer = new Timer(HoldTick, null, TimeSpan.FromSeconds(HoldSeconds), TimeSpan.FromSeconds(HoldSeconds));
            AssemblyReloadEvents.beforeAssemblyReload += () => { if (holdTimer != null) holdTimer.Dispose(); holdTimer = null; };
            EditorApplication.delayCall += () => { var _ = TryResumeAsync(); };
        }

        private static void Heartbeat()
        {
            Interlocked.Exchange(ref lastEditorTick, DateTime.UtcNow.Ticks);
            if (EditorApplication.timeSinceStartup >= nextBusyCheck)
            {
                nextBusyCheck = EditorApplication.timeSinceStartup + 5;
                uploadBusy = uploadJobs > 0 || ShiroTools.OutfitBatchUploader.BatchActiveNow;
            }
            if (active == null || EditorApplication.timeSinceStartup < nextBeat) return;
            nextBeat = EditorApplication.timeSinceStartup + HeartbeatSeconds;
            Save(active);
        }

        // A graceful quit that is not ours was a choice (Cmd+Q): do not bring the queue back.
        // A kill leaves the file in place, which is how a killed editor's queue resumes.
        private static void OnQuitting()
        {
            DropHold();
            if (active != null && !active.restartPlanned) Clear();
        }

        // ---- restart

        // Saves the queue and the scenes, then starts the helper that reopens the project.
        // Returns an error, or null once the editor is about to exit.
        internal static string BeginRestart(Run run, double footprintGb, int limitGb)
        {
            if (Application.isBatchMode) return "Restarting needs the Unity editor window.";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Unity is in play mode.";
            var prefabError = SaveOpenPrefab();
            if (prefabError != null) return prefabError;
            var sceneError = AvatarWardrobeUpload.SaveUploadSourceScenes();
            if (sceneError != null) return sceneError;
            AssetDatabase.SaveAssets();
            run.restartPlanned = true;
            run.restarts++;
            run.reason = string.Format("{0:0.#} GB in use, limit {1} GB", footprintGb, limitGb);
            Remember(run, AvatarWardrobeServer.SceneAvatar);
            Save(run);
            var error = StartRelauncher();
            if (error != null)
            {
                run.restartPlanned = false;
                run.restarts--;
                Save(run);
                return error;
            }
            return null;
        }

        // A prefab open in Prefab Mode is not one of the loaded scenes, so it is saved on its own.
        private static string SaveOpenPrefab()
        {
            try
            {
                var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
                if (stage == null || !stage.scene.isDirty) return null;
                PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, stage.assetPath, out bool saved);
                if (!saved) return "Could not save the open prefab " + stage.assetPath + ".";
                WardrobeLog.Write("upload", "Saved open prefab " + stage.assetPath);
                return null;
            }
            catch (Exception error) { return "Could not save the open prefab: " + error.Message; }
        }

        internal static void QuitEditor() { EditorApplication.Exit(0); }

        internal static string MacScript =
            "#!/bin/sh\n" +
            "# Waits for the old editor to exit (killing it if it hangs), then opens the project again.\n" +
            "pid=\"$1\"; app=\"$2\"; project=\"$3\"; logfile=\"$4\"\n" +
            "n=0\n" +
            "while kill -0 \"$pid\" 2>/dev/null; do\n" +
            "  n=$((n+1))\n" +
            "  if [ \"$n\" -gt 120 ]; then pkill -9 -P \"$pid\" 2>/dev/null; kill -9 \"$pid\" 2>/dev/null; sleep 3; break; fi\n" +
            "  sleep 1\n" +
            "done\n" +
            "sleep 2\n" +
            "rm -f \"$project/Temp/UnityLockfile\"\n" +
            "if [ -n \"$logfile\" ]; then exec open -n -a \"$app\" --args -projectPath \"$project\" -logFile \"$logfile\"; fi\n" +
            "exec open -n -a \"$app\" --args -projectPath \"$project\"\n";

        internal static string WindowsScript =
            "@echo off\r\n" +
            "set PID=%~1\r\n" +
            "set EXE=%~2\r\n" +
            "set PROJECT=%~3\r\n" +
            "set /a N=0\r\n" +
            ":wait\r\n" +
            "tasklist /FI \"PID eq %PID%\" 2>NUL | find \"%PID%\" >NUL\r\n" +
            "if errorlevel 1 goto launch\r\n" +
            "set /a N+=1\r\n" +
            "if %N% GTR 120 goto kill\r\n" +
            "timeout /t 1 /nobreak >NUL\r\n" +
            "goto wait\r\n" +
            ":kill\r\n" +
            "taskkill /F /T /PID %PID% >NUL 2>&1\r\n" +
            "timeout /t 3 /nobreak >NUL\r\n" +
            ":launch\r\n" +
            "timeout /t 2 /nobreak >NUL\r\n" +
            "del /f /q \"%PROJECT%\\Temp\\UnityLockfile\" >NUL 2>&1\r\n" +
            "start \"\" \"%EXE%\" -projectPath \"%PROJECT%\"\r\n";

        private static string StartRelauncher()
        {
            try
            {
                string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string exe = EditorApplication.applicationPath;
                string dir = Path.GetDirectoryName(FullQueuePath);
                Directory.CreateDirectory(dir);
                int pid = Process.GetCurrentProcess().Id;
                var info = new ProcessStartInfo { UseShellExecute = false, CreateNoWindow = true };
                if (Application.platform == RuntimePlatform.OSXEditor)
                {
                    int bundle = exe.IndexOf("/Contents/MacOS/", StringComparison.Ordinal);
                    string app = bundle > 0 ? exe.Substring(0, bundle) : exe;
                    string script = Path.Combine(dir, "relaunch.sh");
                    File.WriteAllText(script, MacScript);
                    info.FileName = "/bin/sh";
                    // nohup in a backgrounded shell: the helper outlives this editor.
                    foreach (var arg in new[] { "-c", "nohup /bin/sh \"$0\" \"$@\" >/dev/null 2>&1 &", script,
                        pid.ToString(), app, project, LogFileArgument() })
                        info.ArgumentList.Add(arg);
                }
                else if (Application.platform == RuntimePlatform.WindowsEditor)
                {
                    string script = Path.Combine(dir, "relaunch.cmd");
                    File.WriteAllText(script, WindowsScript);
                    info.FileName = "cmd.exe";
                    info.Arguments = "/c \"\"" + script + "\" \"" + pid + "\" \"" + exe + "\" \"" + project + "\"\"";
                }
                else return "Restarting is supported on macOS and Windows.";
                Process.Start(info);
                return null;
            }
            catch (Exception exception) { return "Could not start the restart helper: " + exception.Message; }
        }

        private static string LogFileArgument()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-logFile", StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return "";
        }

        // ---- resume

        private static async Task TryResumeAsync()
        {
            if (resuming) return;
            var run = Load();
            if (run == null) return;
            // The server sets the log path when it starts, which is after these first lines.
            WardrobeLog.Initialize(Directory.GetParent(Application.dataPath).FullName);
            if (!ShouldResume(run, DateTime.UtcNow))
            {
                WardrobeLog.Write("upload", "Dropped an old upload queue (" + run.pending.Count + " left).");
                Clear();
                return;
            }
            resuming = true;
            BeginUpload();
            string job = ShiroTools.OutfitBatchUploader.WebBeginResumedJob(run);
            try
            {
                bool planned = run.restartPlanned;
                WardrobeLog.Write("upload", (planned ? "Resuming after a restart (" + run.reason + "): "
                    : "Resuming after Unity closed during an upload: ") + run.pending.Count + " Looks left.");
                if (!AvatarWardrobeServer.Running) AvatarWardrobeServer.Start();
                var failure = await WaitUntilReadyAsync(run, job);
                if (cancelRequested) { ShiroTools.OutfitBatchUploader.WebJobEnd(job, false, "Upload cancelled. Remaining Looks were not started; completed uploads are kept."); return; }
                if (failure != null)
                {
                    Clear();
                    ShiroTools.OutfitBatchUploader.WebJobEnd(job, false, "Could not resume the upload after restarting Unity: " + failure +
                        " Uploads already finished are kept; start the rest again from Upload.");
                    return;
                }
                // A Look that was mid-upload when Unity died: if its stamp moved it finished, else it runs again.
                if (!string.IsNullOrEmpty(run.inFlight) && run.pending.Contains(run.inFlight))
                {
                    var preset = AvatarWardrobePresets.GetPreset(run.inFlight);
                    string now = AvatarWardrobePresets.GetPresetStatus(run.inFlight).lastUpload;
                    if (InFlightFinished(run.inFlightStamp, now))
                    {
                        run.Finish(run.inFlight, preset != null && !string.IsNullOrEmpty(preset.name) ? preset.name : run.inFlight, true, "");
                        WardrobeLog.Write("upload", "The Look that was uploading had finished before Unity closed.");
                    }
                    else
                    {
                        run.inFlight = "";
                        run.inFlightStamp = "";
                    }
                }
                run.restartPlanned = false;
                Save(run);
                if (run.pending.Count == 0)
                {
                    Clear();
                    ShiroTools.OutfitBatchUploader.WebJobEnd(job, run.failedIds.Count == 0, ResumedSummary(run));
                    return;
                }
                ShiroTools.OutfitBatchUploader.WebContinueResumedJob(job, run);
            }
            catch (Exception exception)
            {
                Clear();
                try { ShiroTools.OutfitBatchUploader.WebJobEnd(job, false, "Could not resume the upload: " + exception.Message); } catch (Exception) { }
            }
            finally { resuming = false; EndUpload(); }
        }

        internal static string ResumedSummary(Run run)
        {
            string summary = run.uploadedNames.Count == 0 ? "No presets were uploaded."
                : "Uploaded " + run.uploadedNames.Count + (run.uploadedNames.Count == 1 ? " preset: " : " presets: ") + string.Join(", ", run.uploadedNames.ToArray()) + ".";
            if (run.failureLines.Count > 0) summary += "\nCould not upload:\n" + string.Join("\n", run.failureLines.ToArray());
            return summary;
        }

        // Unity compiling, the avatar found again, and the VRChat SDK signed in and ready.
        private static async Task<string> WaitUntilReadyAsync(Run run, string job)
        {
            var start = DateTime.UtcNow;
            bool openedPanel = false;
            string lastDetail = null;
            while (!cancelRequested)
            {
                if ((DateTime.UtcNow - start).TotalMinutes >= ReadyTimeoutMinutes)
                    return "Unity was not ready in " + ReadyTimeoutMinutes + " minutes (still " + LowerFirst(lastDetail ?? "starting") + ").";
                string waiting = null, detail = null;
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) waiting = "Waiting for Unity to load";
                else
                {
                    var avatar = ResolveAvatar(run);
                    if (avatar == null)
                    {
                        waiting = "Waiting for the avatar";
                        detail = waiting + " in " + (string.IsNullOrEmpty(run.scenePath) ? "the open scene" : run.scenePath);
                    }
                    else
                    {
                        AvatarWardrobeServer.SceneAvatar = avatar;
                        var readiness = ShiroTools.OutfitBatchUploader.WardrobeUploadReadinessError();
                        if (readiness == null)
                        {
                            WardrobeLog.Write("upload", "Ready to resume after " + (int)(DateTime.UtcNow - start).TotalSeconds + " s.");
                            return null;
                        }
                        waiting = "Waiting for the VRChat SDK";
                        detail = waiting + ": " + readiness;
                        if (!openedPanel && (DateTime.UtcNow - start).TotalSeconds > 20 && !ShiroTools.OutfitBatchUploader.TryGetWardrobeBuilder(out _))
                        {
                            openedPanel = true;
                            WardrobeLog.Write("upload", "Opening the VRChat SDK Control Panel to resume.");
                            EditorApplication.ExecuteMenuItem(ControlPanelMenu);
                        }
                    }
                }
                detail = detail ?? waiting;
                if (detail != lastDetail)
                {
                    WardrobeLog.Write("upload", "Resume: " + WardrobeLog.Clean(detail) + " (" + (int)(DateTime.UtcNow - start).TotalSeconds + " s).");
                    lastDetail = detail;
                }
                ShiroTools.OutfitBatchUploader.WebJobStage(job, waiting);
                await Task.Delay(2000);
            }
            return null;
        }

        private static string LowerFirst(string value)
        {
            return string.IsNullOrEmpty(value) ? value : char.ToLowerInvariant(value[0]) + value.Substring(1);
        }

        private static VRCAvatarDescriptor ResolveAvatar(Run run)
        {
            if (!string.IsNullOrEmpty(run.scenePath) && File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), run.scenePath)))
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(run.scenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                    EditorSceneManager.OpenScene(run.scenePath, OpenSceneMode.Single);
            }
            var targets = AvatarWardrobeServer.SceneTargets();
            if (!string.IsNullOrEmpty(run.avatarIdentity))
            {
                var byIdentity = targets.FirstOrDefault(a =>
                {
                    var identity = a.GetComponent<WardrobeAvatarIdentity>();
                    return identity != null && identity.id == run.avatarIdentity;
                });
                if (byIdentity != null) return byIdentity;
            }
            if (!string.IsNullOrEmpty(run.avatarGlobalId))
            {
                var byId = targets.FirstOrDefault(a =>
                {
                    try { return GlobalObjectId.GetGlobalObjectIdSlow(a.gameObject).ToString() == run.avatarGlobalId; }
                    catch (Exception) { return false; }
                });
                if (byId != null) return byId;
            }
            return targets.FirstOrDefault(a => a.name == run.avatarName && a.gameObject.scene.path == run.scenePath);
        }
    }
}
