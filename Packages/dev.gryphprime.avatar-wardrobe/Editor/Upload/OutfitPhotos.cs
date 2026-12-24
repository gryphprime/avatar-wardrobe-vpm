// The photos kept for each Look, and the studio that takes them (web API).
//
// A Look's album holds photos taken in the studio and pictures the user added. The one in use is ThumbSettings.original
// with source "image". Rules that keep the user in charge:
//   - a new photo is put to use, unless the Look uses the user's own picture: then it only joins the album;
//   - an own picture is never retaken, replaced or removed except by the user;
//   - Retake replaces one taken photo in place, with that photo's own settings.
// Choosing a photo also turns on sending it to VRChat; an unchanged photo is not sent twice (thumbSentHash).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OutfitToggleGenerator;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using LookPhoto = ShiroTools.OutfitProjectData.LookPhoto;
using StudioSettings = ShiroTools.OutfitProjectData.StudioSettings;
using ThumbSettings = ShiroTools.OutfitProjectData.ThumbSettings;

namespace ShiroTools
{
    public partial class OutfitBatchUploader
    {
        [Serializable] public class WebPhotoDto
        {
            public string file = "", taken = "", studio = "";
            public int own, current;
            public float cropX = 0.5f, cropY = 0.5f, cropZoom = 1f;
        }
        [Serializable] public class WebClipDto { public string id = "", name = ""; }
        [Serializable] public class WebStudioDto
        {
            public string settings = "";      // StudioSettings as JSON
            public string background = "";    // the project's plain background colour
            public int saved;                 // 1 = this Look has its own settings
            public List<string> poses = new List<string>(), hands = new List<string>(), lights = new List<string>();
            public List<WebClipDto> faces = new List<WebClipDto>();
        }
        [Serializable] public class WebPhotoTakenDto { public int ok; public string message = "", file = ""; public int used; }

        private static bool UsesFile(ThumbSettings s, string name) => s.original == name || s.studio?.bgImage == name ||
            (s.photos != null && s.photos.Any(p => p != null && (p.file == name || p.studio?.bgImage == name)));

        // The Look's own settings, else the project default, else the built-in ones.
        internal static StudioSettings StudioFor(ThumbSettings own)
        {
            if (own?.studio != null && own.studio.saved) return own.studio;
            var def = OutfitProjectData.ThumbDefault.studio;
            return def != null && def.saved ? def : new StudioSettings();
        }

        // Pictures kept before albums existed were all chosen by the user.
        private static List<LookPhoto> Album(ThumbSettings s)
        {
            var photos = s?.photos ?? new List<LookPhoto>();
            if (s == null || string.IsNullOrEmpty(s.original) || !StoreName.IsMatch(s.original) || photos.Any(p => p.file == s.original)) return photos;
            return photos.Prepend(new LookPhoto { file = s.original, own = true, cropX = s.cropX, cropY = s.cropY, cropZoom = s.cropZoom }).ToList();
        }

        private static bool UsesOwnPicture(ThumbSettings s) =>
            s.source == "image" && Album(s).Any(p => p.own && p.file == s.original) && ThumbOriginalPath(s.original) != null;

        private static StudioSettings ParseStudio(string json, StudioSettings fallback)
        {
            if (string.IsNullOrWhiteSpace(json)) return fallback.Copy();
            var s = JsonUtility.FromJson<StudioSettings>(json) ?? throw new InvalidOperationException("Unreadable studio settings.");
            float Clean(float v, float min, float max, float other) => float.IsNaN(v) || float.IsInfinity(v) ? other : Mathf.Clamp(v, min, max);
            s.yaw = Clean(s.yaw, -3600f, 3600f, 0f); s.pitch = Clean(s.pitch, -80f, 80f, 0f); s.roll = Clean(s.roll, -180f, 180f, 0f);
            s.panX = Clean(s.panX, -10f, 10f, 0f); s.panY = Clean(s.panY, -10f, 10f, 0f);
            s.zoom = Clean(s.zoom, 0.2f, 6f, 1f); s.fov = Clean(s.fov, 8f, 80f, 24f);
            s.lightYaw = Clean(s.lightYaw, -360f, 360f, 0f); s.lightPower = Clean(s.lightPower, 0.1f, 3f, 1f); s.poseTime = Clean(s.poseTime, 0f, 1f, 0f);
            if (!string.IsNullOrEmpty(s.bgImage) && !StoreName.IsMatch(s.bgImage)) s.bgImage = "";
            return s;
        }

        private static void FillPhotos(WebLookThumbDto r, ThumbSettings s)
        {
            var studio = StudioFor(s);
            r.studio.settings = JsonUtility.ToJson(studio);
            r.studio.saved = s?.studio != null && s.studio.saved ? 1 : 0;
            r.studio.poses = WardrobePhotoStudio.Poses.Select(p => p.id).ToList();
            r.studio.hands = WardrobePhotoStudio.Hands.Where(h => WardrobePhotoStudio.ProxyClip(h.clip) != null).Select(h => h.id).ToList();
            r.studio.lights = WardrobePhotoStudio.Lights.ToList();
            var root = WebParentAvatar();
            r.studio.faces = WardrobePhotoStudio.Expressions(root == null ? null : root.GetComponent<VRCAvatarDescriptor>())
                .Select(f => new WebClipDto { id = f.id, name = f.name }).ToList();
            foreach (var photo in Album(s))
            {
                if (ThumbOriginalPath(photo.file) == null) continue;
                r.photos.Add(new WebPhotoDto
                {
                    file = photo.file, own = photo.own ? 1 : 0, taken = photo.taken ?? "",
                    current = r.source == "image" && r.inherited == 0 && s.original == photo.file ? 1 : 0,
                    studio = photo.own ? "" : JsonUtility.ToJson(photo.studio),
                    cropX = photo.cropX, cropY = photo.cropY, cropZoom = photo.cropZoom,
                });
            }
        }

        // What the Look's card shows: the photo in use, else the newest one kept.
        internal static LookPhoto CoverPhoto(OutfitProjectData.OutfitData data, ThumbPlan plan)
        {
            if (plan.source == "image" && !plan.inherited && ThumbOriginalPath(plan.original) != null)
                return new LookPhoto { file = plan.original, cropX = plan.cropX, cropY = plan.cropY, cropZoom = plan.cropZoom };
            return Album(data?.thumb).LastOrDefault(p => ThumbOriginalPath(p.file) != null);
        }

        // ============================================================
        //  Studio session: one prepared copy, reused while the page is adjusting a shot
        // ============================================================
        private const double StudioIdleSeconds = 90;
        private static WardrobePhotoStudio _studio;
        private static string _studioKey = "";
        private static double _studioUsed;

        [InitializeOnLoadMethod]
        private static void WatchStudio()
        {
            AssemblyReloadEvents.beforeAssemblyReload += CloseStudio;
            EditorApplication.quitting += CloseStudio;
            EditorApplication.playModeStateChanged += _ => CloseStudio();
            EditorApplication.update += () =>
            {
                if (_studio != null && EditorApplication.timeSinceStartup - _studioUsed > StudioIdleSeconds) CloseStudio();
            };
        }

        internal static void CloseStudio()
        {
            var studio = _studio;
            _studio = null; _studioKey = "";
            studio?.Dispose();
        }

        private static WardrobePhotoStudio StudioFor(string lookId, bool fresh)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException(WardrobeStrings.T("server.leave.play.mode.before.editing.the.avatar"));
            var avatar = AvatarWardrobeServer.SceneAvatar;
            if (avatar == null) throw new InvalidOperationException(WardrobeStrings.T("install.noavatar"));
            var preset = AvatarWardrobePresets.GetPreset(lookId);
            AvatarWardrobePresets.CurrentBase(out var baseKey, out _);
            if (preset == null || preset.baseKey != baseKey) throw new InvalidOperationException(WardrobeStrings.T("preset.notfound"));
            var key = lookId + "|" + avatar.GetInstanceID() + "|" + AvatarWardrobePresets.HierarchyRevision;
            if (fresh || _studio == null || !_studio.Alive || _studioKey != key)
            {
                CloseStudio();
                _studio = new WardrobePhotoStudio(avatar.gameObject, (source, copy) => PrepareLook(preset, avatar, source, copy));
                _studioKey = key;
            }
            _studioUsed = EditorApplication.timeSinceStartup;
            return _studio;
        }

        // Leaves the copy as the Look would upload: its own folder on, other Looks and unassigned outfits gone, this
        // Look's items and blendshapes applied. Mirrors EnsurePresetStaging + ActivateOutfit without a staging scene.
        private static void PrepareLook(AvatarWardrobePresets.WardrobePreset preset, VRCAvatarDescriptor avatar, Transform source, Transform copy)
        {
            Transform Twin(Transform t) => WardrobeTryOnWorker.AtSiblingPath(copy, WardrobeTryOnWorker.SiblingPath(source, t));
            var keep = AvatarWardrobePresets.SceneMembers(preset, avatar);
            bool Kept(Transform t) => keep.Any(k => t == k.transform || t.IsChildOf(k.transform) || k.transform.IsChildOf(t));
            var keepTwins = keep.Select(k => Twin(k.transform)).ToList();
            var drop = new List<Transform>();
            foreach (var other in AvatarWardrobePresets.PresetsForBase(preset.baseKey).Where(p => p.id != preset.id))
                foreach (var member in AvatarWardrobePresets.SceneMembers(other, avatar))
                    if (!Kept(member.transform)) drop.Add(Twin(member.transform));
            var wanted = new HashSet<string>(AvatarWardrobePresets.AssignmentsForBase(preset.baseKey)
                .Where(a => a.target == preset.id || a.target == AvatarWardrobePresets.CommonTarget).Select(a => a.guid));
            foreach (var item in source.GetComponentsInChildren<Transform>(true).Select(t => PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject))
                .Where(r => r != null && r != avatar.gameObject && r.transform.IsChildOf(source)).Distinct())
            {
                if (Kept(item.transform)) continue;
                var guid = AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item));
                if (string.IsNullOrEmpty(guid) || wanted.Contains(guid)) continue;
                var record = AvatarWardrobeCatalog.GetRecord(guid);
                if (record != null && AvatarWardrobeCatalog.EffectiveKind(record) == WardrobeAssetKind.Outfit) drop.Add(Twin(item.transform));
            }
            using (OutfitProjectData.ReadOnly())
            {
                var engine = WebEngine();
                var items = FindDeepChild(source, engine._itemsParentName);
                if (items != null && items != source && !Kept(items))
                    foreach (Transform item in items)
                    {
                        if (OutfitProjectData.GetItemIncluded(preset.avatarRootName, preset.outfitName, item.name)) Twin(item).gameObject.tag = "Untagged";
                        else drop.Add(Twin(item));
                    }
                var skin = engine._skinRenderer;
                if (skin != null && skin.sharedMesh != null && skin.transform.IsChildOf(source))
                {
                    var twin = Twin(skin.transform).GetComponent<SkinnedMeshRenderer>();
                    void Set(string shape, float value)
                    {
                        var index = string.IsNullOrEmpty(shape) ? -1 : twin.sharedMesh.GetBlendShapeIndex(shape);
                        if (index >= 0) twin.SetBlendShapeWeight(index, value);
                    }
                    var shapes = OutfitProjectData.GetOutfit(preset.avatarRootName, preset.outfitName).blendShapes;
                    foreach (var shape in shapes) Set(shape.name, shape.value);
                }
            }
            foreach (var twin in keepTwins)
                for (var t = twin; t != null && t != copy; t = t.parent)
                {
                    t.gameObject.SetActive(true);
                    if (t.CompareTag("EditorOnly")) t.gameObject.tag = "Untagged";
                }
            foreach (var t in drop) if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        private static byte[] ShootStudio(GameObject root, StudioSettings settings, Color background)
        {
            using (var studio = new WardrobePhotoStudio(root))
            {
                var shot = studio.Shoot(settings, ThumbWidth, background);
                try { return shot.EncodeToPNG(); }
                finally { UnityEngine.Object.DestroyImmediate(shot); }
            }
        }

        private static byte[] Shoot(string id, StudioSettings settings, int width, bool fresh)
        {
            var engine = WebEngine();
            engine.LoadNewSetupDefaults();
            if (settings.framing == "camera") return ShootSceneCamera(id, settings.camera, engine._nsBgColor);
            var shot = StudioFor(id, fresh).Shoot(settings, width, engine._nsBgColor);
            try { return shot.EncodeToJPG(width >= ThumbWidth ? 95 : 82); }
            finally { UnityEngine.Object.DestroyImmediate(shot); }
        }

        // A camera in the scene sees the real backdrop, so the Look is staged in the scene like an upload would.
        private static byte[] ShootSceneCamera(string id, string cameraId, Color background)
        {
            var preset = AvatarWardrobePresets.GetPreset(id);
            if (preset == null) throw new InvalidOperationException(WardrobeStrings.T("preset.notfound"));
            var start = WardrobePlayModeTest.Start(id, false);
            if (start == null || start.ok == 0) throw new InvalidOperationException(start?.message ?? "Could not stage the look.");
            try
            {
                var root = AvatarWardrobePresets.FindStagedRoot(UnityEngine.SceneManagement.SceneManager.GetSceneByPath(preset.scenePath));
                if (root == null) throw new InvalidOperationException("Could not stage the look.");
                var path = RenderThumbnail(root, new ThumbPlan { source = "camera", camera = cameraId }, background, false, out _, out var warning);
                if (path == null) throw new InvalidOperationException(warning ?? "Could not render the photo.");
                try { return File.ReadAllBytes(path); }
                finally { CleanupTempThumb(path); }
            }
            finally { WardrobePlayModeTest.Restore(); }
        }

        // ============================================================
        //  Web API
        // ============================================================

        /// <summary>Live preview of a shot with the given settings (JPEG or PNG bytes). Throws with a readable message.</summary>
        internal static byte[] WebLookShot(string id, string json, int width, bool fresh)
        {
            using var readScope = OutfitProjectData.ReadOnly();
            if (!LookThumbSettings(id, false, out var s, out _, out var message)) throw new InvalidOperationException(message);
            return Shoot(id, ParseStudio(json, StudioFor(s)), Mathf.Clamp(width, 160, ThumbWidth), fresh);
        }

        /// <summary>Takes a photo and keeps it. <paramref name="retake"/> replaces that taken photo in place.</summary>
        internal static WebPhotoTakenDto WebPhotoTake(string id, string json, string retake)
        {
            try
            {
                if (id == DefaultLookId || !LookThumbSettings(id, true, out var s, out _, out var message))
                    return new WebPhotoTakenDto { message = WardrobeStrings.T("preset.notfound") };
                s.photos = Album(s);
                var index = string.IsNullOrEmpty(retake) ? -1 : s.photos.FindIndex(p => p.file == retake);
                if (!string.IsNullOrEmpty(retake) && index < 0) return new WebPhotoTakenDto { message = WardrobeStrings.T("photo.gone") };
                if (index >= 0 && s.photos[index].own) return new WebPhotoTakenDto { message = WardrobeStrings.T("photo.own.kept") };
                var settings = ParseStudio(json, index >= 0 ? s.photos[index].studio : StudioFor(s));
                settings.saved = true;
                var photo = new LookPhoto
                {
                    file = StoreThumbOriginal(Shoot(id, settings, ThumbWidth, true)),
                    taken = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    studio = settings,
                };
                var own = UsesOwnPicture(s);
                var use = index >= 0 ? s.original == retake : !own;
                if (index >= 0) s.photos[index] = photo; else s.photos.Add(photo);
                if (index < 0 || use) s.studio = settings.Copy();
                if (use) UsePhoto(s, photo);
                OutfitProjectData.Save();
                if (index >= 0) DeleteUnreferencedOriginal(retake);
                return new WebPhotoTakenDto { ok = 1, file = photo.file, used = use ? 1 : 0 };
            }
            catch (Exception ex) { return new WebPhotoTakenDto { message = ex.Message }; }
        }

        private static void UsePhoto(ThumbSettings s, LookPhoto photo)
        {
            s.source = "image"; s.update = "always"; s.original = photo.file;
            s.cropX = photo.cropX; s.cropY = photo.cropY; s.cropZoom = photo.cropZoom;
        }

        /// <summary>Adds the user's own picture and uses it. For "background" the file is only stored.</summary>
        internal static WebPhotoTakenDto WebPhotoAdd(string id, byte[] body, bool background)
        {
            try
            {
                if (!IsPng(body) && !IsJpeg(body)) return new WebPhotoTakenDto { message = WardrobeStrings.T("photo.format") };
                if (!LookThumbSettings(id, true, out var s, out _, out var message)) return new WebPhotoTakenDto { message = message };
                var file = StoreThumbOriginal(body);
                if (background) return new WebPhotoTakenDto { ok = 1, file = file };
                s.photos = Album(s);
                var photo = new LookPhoto { file = file, own = true, taken = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) };
                s.photos.Add(photo);
                UsePhoto(s, photo);
                OutfitProjectData.Save();
                return new WebPhotoTakenDto { ok = 1, file = file, used = 1 };
            }
            catch (Exception ex) { return new WebPhotoTakenDto { message = ex.Message }; }
        }

        internal static WebResultDto WebPhotoUse(string id, string file, bool remove)
        {
            try
            {
                if (!LookThumbSettings(id, true, out var s, out _, out var message)) return new WebResultDto { message = message };
                s.photos = Album(s);
                var photo = s.photos.FirstOrDefault(p => p.file == file);
                if (photo == null) return new WebResultDto { message = WardrobeStrings.T("photo.gone") };
                if (!remove) UsePhoto(s, photo);
                else
                {
                    s.photos.Remove(photo);
                    if (s.original == file)
                    {
                        s.original = "";
                        var next = s.photos.LastOrDefault();
                        // Nothing left to show: follow the project default again, and leave VRChat's picture as it is.
                        if (s.source == "image") { if (next != null) UsePhoto(s, next); else { s.source = ""; s.update = ""; } }
                    }
                }
                OutfitProjectData.Save();
                if (remove) DeleteUnreferencedOriginal(file);
                return new WebResultDto { ok = 1 };
            }
            catch (Exception ex) { return new WebResultDto { message = ex.Message }; }
        }

        /// <summary>Saves studio settings for Looks (newline-separated ids, or "default" for every Look without its own).
        /// auto "1" also takes a fresh photo on every upload; "0" goes back to the newest kept photo.</summary>
        internal static WebResultDto WebStudioSave(string ids, string json, string auto)
        {
            try
            {
                var targets = SplitNames(ids);
                if (targets.Count == 0) return new WebResultDto { message = WardrobeStrings.T("preset.notfound") };
                foreach (var id in targets)
                {
                    if (!LookThumbSettings(id, true, out var s, out _, out var message)) return new WebResultDto { message = message };
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        s.studio = ParseStudio(json, s.studio);
                        s.studio.saved = true;
                    }
                    if (auto == "1")
                    {
                        var studio = StudioFor(s);
                        s.photos = Album(s);
                        s.source = studio.framing == "camera" ? "camera" : "auto";
                        s.camera = studio.camera ?? "";
                        s.update = "always";
                    }
                    else if (auto == "0")
                    {
                        var latest = Album(s).LastOrDefault();
                        if (latest != null) UsePhoto(s, latest); else { s.source = id == DefaultLookId ? "auto" : ""; s.update = ""; }
                    }
                }
                OutfitProjectData.Save();
                return new WebResultDto { ok = 1 };
            }
            catch (Exception ex) { return new WebResultDto { message = ex.Message }; }
        }

        /// <summary>The animation clip selected in the Project window, for a pose of the user's own.</summary>
        internal static WebClipDto WebSelectedClip()
        {
            var clip = Selection.GetFiltered<AnimationClip>(SelectionMode.Assets).FirstOrDefault();
            return clip == null ? new WebClipDto() : new WebClipDto { id = WardrobePhotoStudio.ClipId(clip), name = clip.name };
        }

        internal static string PhotoPath(string file) => StoreName.IsMatch(file ?? "") ? ThumbOriginalPath(file) : null;
    }
}
