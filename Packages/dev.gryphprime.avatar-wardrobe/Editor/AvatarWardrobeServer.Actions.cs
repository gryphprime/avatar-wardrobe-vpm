using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

// Explicit avatar edits and existing name/upload job integration.
namespace OutfitToggleGenerator
{
    internal static partial class AvatarWardrobeServer
    {
        private static NameJobDto StartNameJob(string familyId)
        {
            var result = new NameJobDto();
            var family = CachedFamilies()
                .Concat(CachedCandidates())
                .FirstOrDefault(candidate => candidate.id == familyId);
            if (family == null) return new NameJobDto { message = WardrobeStrings.T("err.notfound") };
            var provider = WardrobeMetadataProvider.Current;
            if (!provider.IsAvailable)
                return new NameJobDto { message = WardrobeStrings.T("name.unavailable") };
            PruneUploadJobs();
            var jobId = Guid.NewGuid().ToString("N");
            lock (nameJobsLock) nameJobs[jobId] = new NameJobState();
            var avatar = AvatarWardrobeCatalog.GetRecord(ActiveAvatarGuid());
            var avatarName = avatar == null ? (SceneAvatar == null ? string.Empty : SceneAvatar.name) : avatar.displayName;
            try
            {
                provider.CleanFamilyName(
                    avatarName,
                    family,
                    name =>
                    {
                        var clean = string.IsNullOrEmpty(name) ? string.Empty : name.Trim();
                        if (string.IsNullOrEmpty(clean))
                        {
                            lock (nameJobsLock) nameJobs[jobId] = new NameJobState { done = true, message = WardrobeStrings.T("name.empty") };
                            return;
                        }
                        foreach (var variant in family.variants)
                        {
                            var assetOverride = AvatarWardrobeCatalog.OverrideFor(variant.guid);
                            AvatarWardrobeCatalog.SetOverride(
                                variant.guid,
                                assetOverride == null ? -1 : assetOverride.kind,
                                clean,
                                assetOverride == null ? null : assetOverride.variantName);
                        }
                        familiesCache = null;
                        lock (nameJobsLock) nameJobs[jobId] = new NameJobState { done = true, ok = true, name = clean, message = WardrobeStrings.T("name.renamed", clean) };
                    },
                    error =>
                    {
                        lock (nameJobsLock) nameJobs[jobId] = new NameJobState { done = true, message = error };
                    });
            }
            catch (Exception exception)
            {
                lock (nameJobsLock) nameJobs[jobId] = new NameJobState { done = true, message = exception.Message };
            }
            result.ok = 1;
            result.job = jobId;
            return result;
        }

        private static NameResultDto GetNameResult(Dictionary<string, string> query)
        {
            string job;
            query.TryGetValue("job", out job);
            NameJobState state;
            lock (nameJobsLock)
            {
                if (string.IsNullOrEmpty(job) || !nameJobs.TryGetValue(job, out state))
                    return new NameResultDto { message = WardrobeStrings.T("name.unknownjob") };
                if (!state.done) return new NameResultDto { pending = 1 };
                nameJobs.Remove(job);
            }
            return new NameResultDto { ok = state.ok ? 1 : 0, message = state.message, name = state.name ?? string.Empty };
        }

        // ---- Variant upload as separate avatar (v1: single variant, Windows) ----
        // TODO(v1): busy/notfound strings below are plain English; move them to
        // lang.json once upload keys are added (see WardrobeStrings).

        [Serializable]
        private sealed class UploadJobDto
        {
            public int ok;
            public string message;
            public string job = string.Empty;
        }

        [Serializable]
        private sealed class UploadResultDto
        {
            public int pending;
            public int ok;
            public string message;
            public string blueprintId = string.Empty;
            public int isNew;
        }

        [Serializable]
        private sealed class UploadStatusDto
        {
            public string blueprintId = string.Empty;
            public string lastUpload = string.Empty;
        }

        private sealed class UploadJobState
        {
            public DateTime created = DateTime.UtcNow;
            public bool done;
            public bool ok;
            public string message;
            public string blueprintId;
            public bool isNew;
        }

        private static readonly Dictionary<string, UploadJobState> uploadJobs = new Dictionary<string, UploadJobState>();
        private static readonly object uploadJobsLock = new object();
        private static void PruneUploadJobs()
        {
            lock (uploadJobsLock)
                foreach (var expired in uploadJobs.Where(kv => kv.Value.done).OrderByDescending(kv => kv.Value.created).Skip(63).Select(kv => kv.Key).ToList()) uploadJobs.Remove(expired);
        }
        [Serializable]
        private sealed class SceneUploadReview
        {
            public int ok, avatarId;
            public string name, blueprintId, message;
            public bool isNew;
        }
        private static CancellationTokenSource sceneUploadCancellation;
        private static string sceneUploadJob;
        internal static bool SceneUploadActive => sceneUploadJob != null;

        private static SceneUploadReview ReviewSceneUpload()
        {
            AssertOperationsSettled();
            var avatar = SceneAvatar;
            var result = new SceneUploadReview();
            if (AvatarWardrobePresets.SeparateAvatarUploads) { result.message = global::OutfitToggleGenerator.WardrobeStrings.T("server.use.single.avatar.mode.for.upload.avatar"); return result; }
            if (avatar == null || EditorUtility.IsPersistent(avatar)) { result.message = global::OutfitToggleGenerator.WardrobeStrings.T("server.select.a.scene.avatar.first"); return result; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { result.message = global::OutfitToggleGenerator.WardrobeStrings.T("server.leave.play.mode.first"); return result; }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) { result.message = global::OutfitToggleGenerator.WardrobeStrings.T("server.this.first.version.supports.pc.switch.the.build.target.to"); return result; }
            if (ShiroTools.OutfitBatchUploader.TryGetWardrobeBuilder(out var sdk) &&
                (sdk.BuildState == VRC.SDKBase.Editor.SdkBuildState.Building || sdk.UploadState == VRC.SDKBase.Editor.SdkUploadState.Uploading))
            { result.message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.vrchat.sdk.is.already.building.or.uploading"); return result; }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).path))
                { result.message = global::OutfitToggleGenerator.WardrobeStrings.T("server.save.untitled.scenes.before.building.aw.does.not.save.your"); return result; }
            result.avatarId = avatar.GetInstanceID();
            result.name = avatar.name;
            result.blueprintId = avatar.GetComponent<VRC.Core.PipelineManager>()?.blueprintId ?? "";
            result.isNew = string.IsNullOrEmpty(result.blueprintId);
            result.message = ShiroTools.OutfitBatchUploader.WardrobeUploadReadinessError();
            result.ok = result.message == null ? 1 : 0;
            return result;
        }

        private static UploadJobDto StartSceneUpload(Dictionary<string, string> query)
        {
            var review = ReviewSceneUpload();
            if (review.ok == 0) return new UploadJobDto { message = review.message };
            query.TryGetValue("avatarId", out var id);
            query.TryGetValue("blueprintId", out var expectedBlueprint);
            if (id != review.avatarId.ToString() || expectedBlueprint != review.blueprintId)
                return new UploadJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.avatar.or.blueprint.id.changed.close.this.panel.and") };
            query.TryGetValue("check", out var check);
            query.TryGetValue("name", out var name);
            bool buildOnly = check == "1";
            query.TryGetValue("consent", out var consent);
            if (!buildOnly && consent != "1")
                return new UploadJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.confirm.the.copyright.ownership.checkbox.before.uploading") };
            if (!buildOnly && review.isNew && string.IsNullOrWhiteSpace(name))
                return new UploadJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.enter.a.name.for.the.new.avatar") };
            if (uploadRunning || UploadTargetLocked || ShiroTools.OutfitBatchUploader.BatchActiveNow)
                return new UploadJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.an.upload.or.batch.is.already.running") };
            string thumbnail = null;
            var avatar = SceneAvatar;
            var job = Guid.NewGuid().ToString("N");
            lock (uploadJobsLock)
            {
                uploadRunning = true;
                uploadJobs[job] = new UploadJobState { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.preparing.avatar.copy") };
                sceneUploadJob = job;
                sceneUploadCancellation = new CancellationTokenSource();
            }
            RunSceneUpload(job, avatar, review.blueprintId, name, thumbnail, buildOnly, sceneUploadCancellation.Token);
            return new UploadJobDto { ok = 1, job = job };
        }

        private static ResultDto CancelSceneUpload(string job)
        {
            lock (uploadJobsLock)
            {
                if (job != sceneUploadJob || sceneUploadCancellation == null)
                    return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.no.matching.active.avatar.upload") };
                sceneUploadCancellation.Cancel();
                return new ResultDto { ok = 1, message = global::OutfitToggleGenerator.WardrobeStrings.T("server.cancellation.requested.a.build.already.in.progress.may.need.to") };
            }
        }

        private static async void RunSceneUpload(string job, VRC.SDK3.Avatars.Components.VRCAvatarDescriptor source,
            string blueprint, string name, string thumbnail, bool buildOnly, CancellationToken cancellation)
        {
            var targetLock = LockUploadTarget();
            void Progress(string message) { lock (uploadJobsLock) uploadJobs[job].message = message; }
            try
            {
                var result = await AvatarWardrobeUpload.UploadSceneAvatarAsync(source, blueprint, name, thumbnail, buildOnly, cancellation, Progress);
                lock (uploadJobsLock) uploadJobs[job] = new UploadJobState { done = true, ok = result.ok,
                    message = result.message, blueprintId = result.blueprintId, isNew = result.isNew };
            }
            catch (Exception error)
            {
                lock (uploadJobsLock) uploadJobs[job] = new UploadJobState { done = true,
                    message = error is OperationCanceledException ? "Cancelled." : error.Message };
            }
            finally
            {
                targetLock.Dispose();
                lock (uploadJobsLock) { uploadRunning = false; sceneUploadJob = null; sceneUploadCancellation.Dispose(); sceneUploadCancellation = null; }
            }
        }

        private static bool uploadRunning;

        private static UploadJobDto StartUpload(string guid, string preset)
        {
            AssertOperationsSettled();
            lock (uploadJobsLock)
            {
                if (uploadRunning)
                    return new UploadJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.an.upload.is.already.running.wait.for.it.to.finish") };
            }
            var cleanPreset = (preset ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(cleanPreset))
            {
                if (AvatarWardrobePresets.GetPreset(cleanPreset) == null)
                    return new UploadJobDto { message = WardrobeStrings.T("preset.notfound") };
                if (SceneAvatar == null)
                    return new UploadJobDto { message = WardrobeStrings.T("install.noavatar") };
                var presetJobId = Guid.NewGuid().ToString("N");
                lock (uploadJobsLock) uploadJobs[presetJobId] = new UploadJobState();
                RunPresetUploadJob(presetJobId, cleanPreset);
                return new UploadJobDto { ok = 1, job = presetJobId };
            }
            return new UploadJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.variant.uploads.were.retired.create.a.preset.and.upload.that") };
        }

        private static async void RunPresetUploadJob(string jobId, string presetId)
        {
            // Same main-thread assumption as RunUploadJob: started via
            // RunOnMain, so UploadPresetAsync resumes on the main thread.
            try
            {
                lock (uploadJobsLock) uploadRunning = true;
                var outcome = await AvatarWardrobePresets.UploadPresetAsync(presetId);
                lock (uploadJobsLock) uploadJobs[jobId] = new UploadJobState
                {
                    done = true,
                    ok = outcome.ok,
                    message = outcome.message,
                    blueprintId = outcome.blueprintId ?? string.Empty,
                    isNew = outcome.isNew,
                };
            }
            catch (Exception exception)
            {
                lock (uploadJobsLock) uploadJobs[jobId] = new UploadJobState { done = true, message = exception.Message };
            }
            finally
            {
                lock (uploadJobsLock) uploadRunning = false;
            }
        }

        private static UploadResultDto GetUploadResult(Dictionary<string, string> query)
        {
            string job;
            query.TryGetValue("job", out job);
            UploadJobState state;
            lock (uploadJobsLock)
            {
                foreach (var expired in uploadJobs.Where(kv => kv.Value.done && DateTime.UtcNow - kv.Value.created > TimeSpan.FromHours(24)).Select(kv => kv.Key).ToList()) uploadJobs.Remove(expired);
                if (string.IsNullOrEmpty(job) || !uploadJobs.TryGetValue(job, out state))
                    return new UploadResultDto { message = WardrobeStrings.T("name.unknownjob") };
                if (!state.done) return new UploadResultDto { pending = 1, message = state.message };

            }
            return new UploadResultDto
            {
                ok = state.ok ? 1 : 0,
                message = state.message,
                blueprintId = state.blueprintId ?? string.Empty,
                isNew = state.isNew ? 1 : 0,
            };
        }

        private static UploadStatusDto GetUploadStatus(string guid, string preset)
        {
            var cleanPreset = (preset ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(cleanPreset))
            {
                var presetStatus = AvatarWardrobePresets.GetPresetStatus(cleanPreset);
                return new UploadStatusDto
                {
                    blueprintId = presetStatus.blueprintId ?? string.Empty,
                    lastUpload = presetStatus.lastUpload ?? string.Empty,
                };
            }
            return new UploadStatusDto();
        }

        private static string PresetDisplayName(string target)
        {
            if (string.IsNullOrEmpty(target) || target == AvatarWardrobePresets.CommonTarget) return string.Empty;
            try { return AvatarWardrobePresets.GetPresetName(target); }
            catch (Exception) { return string.Empty; }
        }

        private static PresetListDto GetPresets()
        {
            if (SceneAvatar != null && !EditorApplication.isPlayingOrWillChangePlaymode)
                ShiroTools.OutfitBatchUploader.WebEngine();
            string baseKey;
            string baseName;
            AvatarWardrobePresets.CurrentBase(out baseKey, out baseName);
            var list = new PresetListDto { baseKey = baseKey ?? string.Empty, baseName = baseName ?? string.Empty };
            try
            {
                foreach (var preset in AvatarWardrobePresets.PresetsForBase(baseKey))
                {
                    var status = AvatarWardrobePresets.GetPresetStatus(preset.id);
                    list.presets.Add(new PresetDto
                    {
                        id = preset.id ?? string.Empty,
                        name = preset.name ?? string.Empty,
                        outfits = AvatarWardrobePresets.CountAssigned(preset.id, baseKey),
                        blueprintId = status.blueprintId ?? string.Empty,
                        lastUpload = status.lastUpload ?? string.Empty,
                    });
                }
                foreach (var assignment in AvatarWardrobePresets.AssignmentsForBase(baseKey))
                    list.assignments.Add(new PresetAssignDto
                    {
                        guid = assignment.guid ?? string.Empty,
                        target = assignment.target ?? string.Empty,
                    });
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Avatar Wardrobe presets failed: " + exception.Message);
            }
            return list;
        }

        // UI preferences deliberately live apart from preset/scene configuration.
        [Serializable]
        private sealed class WorkflowPreferences
        {
            public string wardrobeMode = "one-avatar";
            public string selectedPreset = "common";
            // Look uploads: restart Unity between Looks when memory runs high, then carry on (opt-in).
            public bool restartOnHighMemory;
            public int restartMemoryGb;   // 0 = automatic
        }
        private const string WorkflowPath = "ProjectSettings/AvatarWardrobeUI.json";
        internal static bool SeparateAvatarUploads => ReadWorkflow().wardrobeMode == "multi-avatar";
        internal static bool RestartOnHighMemory { get { try { return ReadWorkflow().restartOnHighMemory; } catch (Exception) { return false; } } }
        internal static int RestartMemoryGb { get { try { return Math.Max(0, ReadWorkflow().restartMemoryGb); } catch (Exception) { return 0; } } }
        internal static void SaveMemoryRestart(bool enabled, int gb)
        {
            var value = ReadWorkflow();
            gb = gb <= 0 ? 0 : Math.Min(512, Math.Max(WardrobeUploadResume.MinLimitGb, gb));
            if (value.restartOnHighMemory == enabled && value.restartMemoryGb == gb) return;
            value.restartOnHighMemory = enabled;
            value.restartMemoryGb = gb;
            WardrobeAtomicFile.WriteText(WorkflowPath, JsonUtility.ToJson(value, true));
        }
        private static WorkflowPreferences ReadWorkflow()
        {
            if (!File.Exists(WorkflowPath)) return new WorkflowPreferences { wardrobeMode = AvatarWardrobePresets.LegacySeparateAvatarUploads ? "multi-avatar" : "one-avatar" };
            return JsonUtility.FromJson<WorkflowPreferences>(File.ReadAllText(WorkflowPath)) ?? new WorkflowPreferences();
        }
        private static ResultDto SaveWorkflow(string mode, string selected)
        {
            var value = ReadWorkflow();
            if (mode != null && mode != "one-avatar" && mode != "multi-avatar")
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.unknown.avatar.workflow") };
            if (mode != null) value.wardrobeMode = mode;
            if (!string.IsNullOrEmpty(selected)) value.selectedPreset = selected;
            WardrobeAtomicFile.WriteText(WorkflowPath, JsonUtility.ToJson(value, true));
            return new ResultDto { ok = 1 };
        }

        internal static System.Collections.Generic.List<AvatarWardrobePresets.WardrobePreset> CurrentLooks()
        {
            AvatarWardrobePresets.CurrentBase(out var key, out _);
            return AvatarWardrobePresets.PresetsForBase(key);
        }

        // The stored choice belongs to one avatar. On any other (another scene, a copy) it is the Look that is visible there.
        internal static string SelectedLook()
        {
            var stored = ReadWorkflow().selectedPreset;
            if (SceneAvatar == null) return stored;
            var looks = CurrentLooks();
            if (looks.Count == 0 || looks.Any(l => l.id == stored)) return stored;
            var foreign = AvatarWardrobePresets.GetPreset(stored) != null;
            if (stored == AvatarWardrobePresets.CommonTarget && !foreign) return stored;
            var visible = looks.FirstOrDefault(l => !string.IsNullOrEmpty(l.legacyPath) && SceneAvatar.transform.Find(l.legacyPath)?.gameObject.activeInHierarchy == true);
            return visible?.id ?? AvatarWardrobePresets.CommonTarget;
        }

        internal static ResultDto SwitchLook(string id)
        {
            if (UploadTargetLocked || ShiroTools.OutfitBatchUploader.BatchActiveNow)
                return new ResultDto { message = WardrobeStrings.T("server.finish.the.upload.or.batch.before.editing.the.avatar") };
            try
            {
                AvatarWardrobePresets.ShowInUnity(id, SceneAvatar, false);
                return SaveWorkflow(null, id);
            }
            catch (Exception ex) { return new ResultDto { message = ex.Message }; }
        }

        // select=false creates a Look without switching to it (the item panel's "New look").
        internal static ResultDto SavePreset(string id, string name, bool select = true)
        {
            var saved = AvatarWardrobePresets.SavePreset(id ?? string.Empty, name ?? string.Empty);
            if (!saved.ok) return new ResultDto { message = saved.message };
            if (select && string.IsNullOrEmpty(id) && ReadWorkflow().wardrobeMode == "multi-avatar")
            {
                AvatarWardrobePresets.ShowInUnity(saved.preset.id, SceneAvatar, false);
                SaveWorkflow(null, saved.preset.id);
            }
            InvalidateInstalled();
            return new ResultDto { ok = 1, message = WardrobeStrings.T("preset.saved", saved.preset.name), id = saved.preset.id };
        }

        private static AvatarWardrobePresets.UploadLinksDto LookLinks(string id)
        {
            using (ShiroTools.OutfitProjectData.ReadOnly())
                return new AvatarWardrobePresets.UploadLinksDto { links = AvatarWardrobePresets.UploadLinks(id) };
        }

        // from = a Look id to share its VRChat avatar, "suggested" to do that for each of the given Looks that has an
        // obvious match, "" to give the Look a VRChat avatar of its own.
        internal static ResultDto LinkLooks(string ids, string from)
        {
            if (SceneAvatar == null) return new ResultDto { message = WardrobeStrings.T("install.noavatar") };
            var targets = (ids ?? "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return EditAvatar("Set VRChat avatar of a Look", () =>
            {
                var changed = 0;
                foreach (var id in targets)
                {
                    if (string.IsNullOrEmpty(from)) AvatarWardrobePresets.SeparateUpload(id);
                    else
                    {
                        var source = from == "suggested" ? AvatarWardrobePresets.UploadLinks(id).FirstOrDefault(l => l.suggested == 1)?.id : from;
                        if (source == null) continue;
                        AvatarWardrobePresets.LinkUpload(id, source);
                    }
                    changed++;
                }
                return new ResultDto { ok = 1, message = changed.ToString() };
            }, trackUploadSettingsInUndo: true);
        }

        private static ResultDto DeletePreset(string id)
        {
            if (SceneAvatar == null || string.IsNullOrEmpty(id) || id == AvatarWardrobePresets.CommonTarget)
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.select.a.named.preset.to.remove") };
            AvatarWardrobePresets.CurrentBase(out var key, out var unused);
            var preset = AvatarWardrobePresets.GetPreset(id);
            if (preset == null || preset.baseKey != key) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("preset.notfound") };
            return EditAvatar("Remove wardrobe preset", () =>
            {
                foreach (var root in AvatarWardrobePresets.SceneMembers(preset, SceneAvatar))
                    if (root != null) AvatarWardrobeCatalog.Remove(root);
                var deleted = AvatarWardrobePresets.DeletePreset(id);
                if (!deleted.ok) return new ResultDto { message = deleted.message };
                return new ResultDto { ok = 1, message = WardrobeStrings.T("preset.deleted", deleted.preset.name) };
            });
        }

        private static AvatarWardrobePresets.PresetCopySources GetPresetCopySources()
        {
            return AvatarWardrobePresets.FindCopySources(SceneAvatar, SceneTargets());
        }

        private static AvatarWardrobePresets.PresetCopyResult CopyPresetsFrom(string sourceInstanceId)
        {
            var source = SceneTargets().FirstOrDefault(avatar =>
                avatar.GetInstanceID().ToString() == sourceInstanceId);
            if (source == null)
                return new AvatarWardrobePresets.PresetCopyResult { message = "The source avatar is no longer available. Refresh and try again." };

            AvatarWardrobePresets.PresetCopyResult copied = null;
            var edit = EditAvatar("Copy wardrobe presets", () =>
            {
                copied = AvatarWardrobePresets.CopyPresets(SceneAvatar, source);
                return new ResultDto { ok = copied.ok, message = copied.message };
            }, trackUploadSettingsInUndo: true);
            if (edit.ok != 1)
                return new AvatarWardrobePresets.PresetCopyResult { message = edit.message };
            return copied ?? new AvatarWardrobePresets.PresetCopyResult { message = "Preset copy did not return a result." };
        }

        private static ResultDto AssignPreset(string guid, string target)
        {
            if (SceneAvatar == null)
                return new ResultDto { message = WardrobeStrings.T("install.noavatar") };
            var outfit = AvatarWardrobeCatalog.GetRecord(guid);
            if (outfit == null) return new ResultDto { message = WardrobeStrings.T("err.notfound") };
            if (!AvatarWardrobeCatalog.IsBrowsablePrefab(outfit))
                return new ResultDto { message = WardrobeStrings.T("install.onlyoutfits") };
            string baseKey;
            string baseName;
            AvatarWardrobePresets.CurrentBase(out baseKey, out baseName);
            var clean = (target ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(clean) && clean != AvatarWardrobePresets.CommonTarget)
            {
                var preset = AvatarWardrobePresets.GetPreset(clean);
                if (preset == null || preset.baseKey != baseKey)
                    return new ResultDto { message = WardrobeStrings.T("preset.notfound") };
            }
            AvatarWardrobePresets.SetAssignment(guid, baseKey, clean);
            InvalidateInstalled();
            return new ResultDto { ok = 1, message = WardrobeStrings.T("preset.assigned") };
        }

        private static ResultDto Install(string guid, bool allow, bool createToggles, bool switchVariant, string target, string menuGroup = "", string replaceId = "", bool addCopy = false, bool followBody = false, string replaceGuid = "")
        {
            if (SceneAvatar == null)
                return new ResultDto { message = WardrobeStrings.T("install.noavatar") };
            var outfit = AvatarWardrobeCatalog.GetRecord(guid);
            if (outfit == null) return new ResultDto { message = WardrobeStrings.T("err.notfound") };
            if (!AvatarWardrobeCatalog.IsBrowsablePrefab(outfit))
                return new ResultDto { message = WardrobeStrings.T("install.onlyoutfits") };
            var cleanTarget = (target ?? string.Empty).Trim();
            string assignBaseKey = string.Empty;
            if (!string.IsNullOrEmpty(cleanTarget))
            {
                string assignBaseName;
                AvatarWardrobePresets.CurrentBase(out assignBaseKey, out assignBaseName);
                if (cleanTarget != AvatarWardrobePresets.CommonTarget)
                {
                    var preset = AvatarWardrobePresets.GetPreset(cleanTarget);
                    if (preset == null || preset.baseKey != assignBaseKey)
                        return new ResultDto { message = WardrobeStrings.T("preset.notfound") };
                }
            }
            if (!string.IsNullOrEmpty(menuGroup) &&
                !AvatarWardrobePresets.MenuGroups(cleanTarget).Any(group => group.id == menuGroup))
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.selected.menu.group.no.longer.exists.select.a.group") };
            GameObject replaced = null;
            if (switchVariant)
            {
                var family = CachedFamilies().FirstOrDefault(candidate => candidate.variants.Any(v => v.guid == guid));
                if (family != null && !string.IsNullOrEmpty(replaceId))
                    replaced = family.variants.SelectMany(v => AvatarWardrobePresets.PrefabInstances(SceneAvatar, v.guid))
                        .FirstOrDefault(item => item.GetInstanceID().ToString() == replaceId && AvatarWardrobePresets.ItemPreset(item, SceneAvatar) == cleanTarget);
                // Queued pages describe the intent ("replace the worn variant X"), resolved now:
                // the instance may not have existed yet when the change was queued.
                if (replaced == null && family != null && !string.IsNullOrEmpty(replaceGuid) && family.variants.Any(v => v.guid == replaceGuid))
                    replaced = AvatarWardrobePresets.PrefabInstances(SceneAvatar, replaceGuid)
                        .FirstOrDefault(item => AvatarWardrobePresets.ItemPreset(item, SceneAvatar) == cleanTarget);
                // Nothing left to replace: wearing the new variant is still what was asked for.
                if (replaced == null && !string.IsNullOrEmpty(replaceGuid)) switchVariant = false;
                else if (replaced == null) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.choose.the.exact.worn.variant.to.replace.refresh.if.it") };
            }
            return EditAvatar("Wear wardrobe outfit", () =>
            {
                if (!string.IsNullOrEmpty(cleanTarget) && cleanTarget != AvatarWardrobePresets.CommonTarget)
                    AvatarWardrobePresets.EnsureSceneHolder(cleanTarget);
                var result = AvatarWardrobeCatalog.Install(SceneAvatar, outfit, allow, false, false,
                    string.IsNullOrEmpty(cleanTarget) ? null : cleanTarget, addCopy || switchVariant);
                if (!result.success) return new ResultDto { message = result.message };
                if (replaced != null)
                {
                    var old = replaced.transform;
                    var next = result.instance.transform;
                    Undo.SetTransformParent(next, old.parent, "Replace wardrobe variant");
                    Undo.RecordObject(next, "Preserve placement");
                    next.localPosition = old.localPosition; next.localRotation = old.localRotation; next.localScale = old.localScale;
                    next.SetSiblingIndex(old.GetSiblingIndex());
                    result.instance.name = replaced.name;
                    result.instance.SetActive(replaced.activeSelf);
                    AvatarWardrobeCatalog.Remove(replaced);
                }
                // Explicit Add to preset actions place the item in that group. Mode changes never reparent items.
                if (result.instance != null && !string.IsNullOrEmpty(cleanTarget))
                {
                    Transform parent = SceneAvatar.transform;
                    if (cleanTarget != AvatarWardrobePresets.CommonTarget)
                    {
                        var preset = AvatarWardrobePresets.GetPreset(cleanTarget);
                        if (!string.IsNullOrEmpty(preset.legacyPath))
                        {
                            parent = AvatarWardrobePresets.EnsureHolderTransform(cleanTarget);
                            if (parent == null) throw new InvalidOperationException("The preset folder is missing from this scene.");
                        }
                    }
                    if (result.instance.transform != parent && !parent.IsChildOf(result.instance.transform) &&
                        result.instance.transform.parent != parent)
                    {
                        // Generated per-item controls store hierarchy paths. Remove those controls
                        // before this explicit move; the preset selector is rebuilt below.
                        OutfitToggleGenerator.RemoveWardrobeOutfit(SceneAvatar, result.instance);
                        Undo.SetTransformParent(result.instance.transform, parent, "Add to preset");
                    }
                }
                // Settings are saved last; failures revert scene edits as well.
                if (!string.IsNullOrEmpty(cleanTarget))
                    AvatarWardrobePresets.SetAssignment(guid, assignBaseKey, cleanTarget);
                OutfitToggleGenerator.SyncPresetSelection(SceneAvatar);
                if (!string.IsNullOrEmpty(menuGroup))
                    AvatarWardrobePresets.UpdateMenuGroup(cleanTarget, menuGroup, null,
                        AnimationUtility.CalculateTransformPath(result.instance.transform, SceneAvatar.transform), guid, "assign");
                OutfitToggleGenerator.SyncMenuGroups(SceneAvatar);
                if (createToggles) OutfitToggleGenerator.GeneratePartToggles(SceneAvatar, result.instance);
                else OutfitToggleGenerator.RemovePartToggles(result.instance);
                if (followBody) OutfitToggleGenerator.EnsureBlendshapeSync(SceneAvatar, result.instance);
                // Show the Look that was just dressed. Left hidden (or on top of another Look), the change could not be seen.
                if (!string.IsNullOrEmpty(cleanTarget) && cleanTarget != AvatarWardrobePresets.CommonTarget && ReadWorkflow().wardrobeMode == "multi-avatar")
                {
                    AvatarWardrobePresets.ShowInUnity(cleanTarget, SceneAvatar, false);
                    SaveWorkflow(null, cleanTarget);
                }
                InvalidateInstalled();
                return new ResultDto { ok = 1, message = result.message };
            });
        }

        private static ResultDto SetPartToggles(string guid, string target, bool enabled)
        {
            if (SceneAvatar == null) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.select.an.avatar.first") };
            var instances = AvatarWardrobePresets.PrefabInstances(SceneAvatar, guid)
                .Where(item => AvatarWardrobePresets.ItemPreset(item, SceneAvatar) == target).ToList();
            if (instances.Count == 0) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.prefab.is.not.installed.in.this.preset") };
            return EditAvatar(enabled ? "Generate prefab part toggles" : "Remove prefab part toggles", () =>
            {
                foreach (var instance in instances)
                    if (enabled) OutfitToggleGenerator.GeneratePartToggles(SceneAvatar, instance);
                    else OutfitToggleGenerator.RemovePartToggles(instance);
                return new ResultDto { ok = 1, message = enabled ? "Part toggles generated." : "Part toggles removed." };
            });
        }

        internal static ResultDto SetItemSettings(string guid, string target, bool hasGroup, string groupId, bool hasToggles, bool toggles)
        {
            if (SceneAvatar == null) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.select.an.avatar.first") };
            if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(target)) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.item.and.preset.are.required") };
            if (!hasGroup && !hasToggles) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.specify.a.menu.group.or.part.toggle.setting") };
            var instances = AvatarWardrobePresets.PrefabInstances(SceneAvatar, guid)
                .Where(item => AvatarWardrobePresets.ItemPreset(item, SceneAvatar) == target).ToList();
            if (instances.Count == 0) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.prefab.is.not.installed.in.this.preset") };
            if (hasGroup)
            {
                var duplicatePath = instances.GroupBy(item => AnimationUtility.CalculateTransformPath(item.transform, SceneAvatar.transform))
                    .FirstOrDefault(group => group.Count() > 1);
                if (duplicatePath != null || instances.Any(item => SceneAvatar.transform.Find(AnimationUtility.CalculateTransformPath(item.transform, SceneAvatar.transform)) != item.transform))
                    return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.item.copies.have.the.same.transform.path.rename.the.copies") };
            }
            if (hasGroup && !string.IsNullOrEmpty(groupId) && !AvatarWardrobePresets.MenuGroups(target).Any(group => group.id == groupId))
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.menu.group.not.found") };
            return EditAvatar("Apply wardrobe item settings", () =>
            {
                foreach (var instance in instances)
                {
                    var path = AnimationUtility.CalculateTransformPath(instance.transform, SceneAvatar.transform);
                    if (hasGroup) AvatarWardrobePresets.UpdateMenuGroup(target, groupId ?? "", null, path, guid, "assign");
                    if (hasToggles)
                    {
                        if (toggles) OutfitToggleGenerator.GeneratePartToggles(SceneAvatar, instance);
                        else OutfitToggleGenerator.RemovePartToggles(instance);
                    }
                }
                return new ResultDto { ok = 1, message = global::OutfitToggleGenerator.WardrobeStrings.T("server.item.settings.applied") };
            });
        }

        private static ResultDto RemovePresetItem(string guid, string target, string itemPath, string instanceId, bool latest = false)
        {
            if (SceneAvatar == null) return new ResultDto { message = WardrobeStrings.T("install.noavatar") };
            if (string.IsNullOrEmpty(target)) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.select.a.preset.to.remove.the.item.from") };
            var instances = AvatarWardrobePresets.PrefabInstances(SceneAvatar, guid)
                .Where(item => AvatarWardrobePresets.ItemPreset(item, SceneAvatar) == target).ToList();
            var exact = !string.IsNullOrEmpty(instanceId) && !string.IsNullOrEmpty(itemPath);
            // Queued pages may remove a copy that was still being worn when they asked:
            // "latest" resolves to the most recently added copy of this variant in the look.
            if (exact && latest && WardrobeEditPolicy.ExactInstance(instances, instanceId, candidate => candidate.GetInstanceID()) == null) exact = false;
            if (!exact && !latest)
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.choose.the.exact.worn.copy.before.removing.it") };
            if (!exact)
            {
                if (instances.Count > 1) instances = new List<GameObject> { instances[instances.Count - 1] };
            }
            else
            {
                var item = WardrobeEditPolicy.ExactInstance(instances, instanceId, candidate => candidate.GetInstanceID())?.transform;
                if (item != null && AnimationUtility.CalculateTransformPath(item, SceneAvatar.transform) != itemPath)
                    return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.item.moved.refresh.before.removing.it") };
                if (item == null || item == SceneAvatar.transform || AvatarWardrobePresets.ItemPreset(item.gameObject, SceneAvatar) != target)
                    return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.item.is.no.longer.in.this.preset") };
                if (!string.IsNullOrEmpty(guid) && AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject)) != guid)
                    return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.the.item.changed.refresh.the.preset.before.removing.it") };
                instances = new List<GameObject> { item.gameObject };
            }
            if (instances.Count == 0) return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.this.prefab.is.not.installed.in.the.selected.preset") };
            // Never let an item action delete the preset container itself.
            var preset = AvatarWardrobePresets.GetPreset(target);
            if (preset != null && instances.Any(item => AnimationUtility.CalculateTransformPath(item.transform, SceneAvatar.transform) == preset.legacyPath))
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.remove.items.inside.the.preset.not.the.preset.folder") };
            return EditAvatar("Remove item from preset", () =>
            {
                var paths = instances.Select(item => AnimationUtility.CalculateTransformPath(item.transform, SceneAvatar.transform)).ToList();
                foreach (var instance in instances) AvatarWardrobeCatalog.Remove(instance);
                paths.RemoveAll(path => SceneAvatar.GetComponentsInChildren<Transform>(true)
                    .Any(t => AnimationUtility.CalculateTransformPath(t, SceneAvatar.transform) == path));
                AvatarWardrobePresets.ForgetRemovedItems(target, paths);
                OutfitToggleGenerator.SyncPresetSelection(SceneAvatar);
                OutfitToggleGenerator.SyncMenuGroups(SceneAvatar);
                return new ResultDto { ok = 1, message = global::OutfitToggleGenerator.WardrobeStrings.T("server.removed.from") + (target == "common" ? "Common Preset" : preset?.name ?? target) + "." };
            });
        }

        private static ResultDto Remove(string guid)
        {
            return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.choose.a.worn.copy.and.use.its.remove.action.guid") };
        }

        private static ShiroTools.OutfitBatchUploader.WebJobDto StartBatchRequest(string query, Func<ShiroTools.OutfitBatchUploader.WebJobDto> start)
        {
            AssertOperationsSettled();
            Query(query).TryGetValue("requestId", out var id);
            if (!string.IsNullOrEmpty(id) && !Guid.TryParseExact(id, "N", out _))
                return new ShiroTools.OutfitBatchUploader.WebJobDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.invalid.request.identity") };
            if (!string.IsNullOrEmpty(id) && ShiroTools.OutfitBatchUploader.HasWebJob(id))
                return new ShiroTools.OutfitBatchUploader.WebJobDto { ok = 1, job = id };
            ShiroTools.OutfitBatchUploader.WebRequestId = id;
            try { return start(); }
            finally { ShiroTools.OutfitBatchUploader.WebRequestId = null; }
        }

        internal static ResultDto EditAvatar(string label, Func<ResultDto> edit, bool migratePresets = true,
            bool trackUploadSettingsInUndo = false)
        {
            if (UploadTargetLocked || ShiroTools.OutfitBatchUploader.BatchActiveNow)
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.finish.the.upload.or.batch.before.editing.the.avatar") };
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.leave.play.mode.before.editing.the.avatar") };
            var settings = AvatarWardrobePresets.CaptureSettings();
            var overrides = AvatarWardrobeCatalog.CaptureOverrides();
            var uploadSettings = ShiroTools.OutfitProjectData.CaptureSettings();
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            try
            {
                WardrobeEditHistory.Begin(label, trackUploadSettingsInUndo);
                if (migratePresets) AvatarWardrobePresets.MigrateCurrentOwner();
                var result = edit();
                if (result.ok != 1)
                {
                    // Run every rollback even when another store or an Undo callback fails.
                    try { Undo.RevertAllDownToGroup(group); }
                    finally
                    {
                        try { AvatarWardrobePresets.RestoreSettings(settings); }
                        finally
                        {
                            try { AvatarWardrobeCatalog.RestoreOverrides(overrides); }
                            finally { ShiroTools.OutfitProjectData.RestoreSettings(uploadSettings); }
                        }
                    }
                    WardrobeEditHistory.Capture(trackUploadSettingsInUndo);
                }
                else { WardrobeEditHistory.Capture(trackUploadSettingsInUndo); Undo.CollapseUndoOperations(group); }
                return result;
            }
            catch (Exception error)
            {
                try { Undo.RevertAllDownToGroup(group); }
                catch (Exception rollback) { Debug.LogError("Wardrobe scene rollback failed: " + rollback); }
                try { AvatarWardrobePresets.RestoreSettings(settings); }
                catch (Exception rollback) { Debug.LogError("Wardrobe preset rollback failed: " + rollback); }
                try { ShiroTools.OutfitProjectData.RestoreSettings(uploadSettings); }
                catch (Exception rollback) { Debug.LogError("Wardrobe upload settings rollback failed: " + rollback); }
                try { AvatarWardrobeCatalog.RestoreOverrides(overrides); }
                catch (Exception rollback) { Debug.LogError("Wardrobe compatibility rollback failed: " + rollback); }
                WardrobeEditHistory.Capture(trackUploadSettingsInUndo);
                Debug.LogException(error);
                return new ResultDto { message = global::OutfitToggleGenerator.WardrobeStrings.T("server.avatar.edit.failed.and.rollback.was.attempted") + error.Message };
            }
            finally { InvalidateInstalled(); }
        }

        private static ResultDto StartIndex(bool full)
        {
            if (AvatarWardrobeCatalog.ExternalRunning)
                return new ResultDto { message = WardrobeStrings.T("index.running") };
            if (!AvatarWardrobeCatalog.RunExternalIndexer(full))
                return new ResultDto { message = AvatarWardrobeCatalog.LastIndexError ?? "Could not start the indexer." };
            return new ResultDto { ok = 1, message = WardrobeStrings.T(full ? "index.started.full" : "index.started.inc") };
        }

    }
}
