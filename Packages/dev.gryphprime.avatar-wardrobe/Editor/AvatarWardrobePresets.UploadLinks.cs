// Which VRChat avatar a Look uploads to. Upload data (Blueprint ID, platforms, photos, blendshapes) is stored under
// avatarRootName + outfitName. Copies of an avatar share those keys, so the same Look updates the same VRChat avatar
// from every scene. The keys are also kept on the Look's folder (WardrobeLookIdentity), so they survive a copy that
// Wardrobe has no other record of.
//   Separate: gives one Look its own keys, for a copy that should be a different VRChat avatar.
//   Link:     points a Look at another Look's VRChat avatar, for copies made before keys were shared.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace OutfitToggleGenerator
{
    internal static partial class AvatarWardrobePresets
    {
        [Serializable]
        internal sealed class UploadLinkDto
        {
            public string id = "";          // Look to link to
            public string name = "";
            public string avatar = "";
            public string scene = "";
            public string blueprintId = "";
            public string lastUpload = "";
            public int suggested;           // same avatar, same Look name
        }

        [Serializable]
        internal sealed class UploadLinksDto
        {
            public int ok = 1;
            public string message = "";
            public List<UploadLinkDto> links = new List<UploadLinkDto>();
        }

        private static bool SameUpload(WardrobePreset a, WardrobePreset b) =>
            a.avatarRootName == b.avatarRootName && a.outfitName == b.outfitName && !string.IsNullOrEmpty(a.avatarRootName);

        private static void AssignNewUploadKeys(WardrobePreset preset, string avatarName)
        {
            preset.avatarRootName = AvatarWardrobeUpload.Safe(avatarName) + "_Wardrobe_" + preset.id;
            if (string.IsNullOrEmpty(preset.outfitName)) preset.outfitName = preset.name;
        }

        // Only a Look folder carries the marker, and only one marker per avatar may claim a given upload.
        private static bool TakeFolderUploadKeys(PresetFile file, string baseKey, WardrobePreset preset, Transform folder)
        {
            var marker = folder.GetComponent<WardrobeLookIdentity>();
            if (marker == null || string.IsNullOrEmpty(marker.uploadAvatar) || string.IsNullOrEmpty(marker.uploadLook)) return false;
            if (file.presets.Any(p => p != null && p.baseKey == baseKey && p.id != preset.id &&
                p.avatarRootName == marker.uploadAvatar && p.outfitName == marker.uploadLook)) return false;
            preset.avatarRootName = marker.uploadAvatar;
            preset.outfitName = marker.uploadLook;
            return true;
        }

        // Writes each Look's keys onto its folder. Returns how many folders changed.
        private static int StampLookFolders(VRCAvatarDescriptor avatar)
        {
            var key = BaseKeyForAvatar(avatar);
            if (key == "none") return 0;
            var changed = 0;
            foreach (var preset in LoadFile().presets.Where(p => p != null && p.baseKey == key && !string.IsNullOrEmpty(p.legacyPath) &&
                !string.IsNullOrEmpty(p.avatarRootName) && !string.IsNullOrEmpty(p.outfitName)))
            {
                var folder = avatar.transform.Find(preset.legacyPath);
                if (folder == null || folder == avatar.transform) continue;
                var marker = folder.GetComponent<WardrobeLookIdentity>();
                if (marker != null && marker.uploadAvatar == preset.avatarRootName && marker.uploadLook == preset.outfitName) continue;
                // Derived data: rewritten whenever it differs, so it stays out of the Undo history.
                if (marker == null) marker = folder.gameObject.AddComponent<WardrobeLookIdentity>();
                marker.uploadAvatar = preset.avatarRootName;
                marker.uploadLook = preset.outfitName;
                EditorUtility.SetDirty(marker);
                PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
                changed++;
            }
            if (changed > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
            return changed;
        }

        private static string SceneLabel(WardrobePreset preset)
        {
            var path = preset.legacyScene;
            if (string.IsNullOrEmpty(path) && GlobalObjectId.TryParse((preset.baseKey ?? "").Replace("scene-object:", ""), out var id))
                path = AssetDatabase.GUIDToAssetPath(id.assetGUID.ToString());
            return string.IsNullOrEmpty(path) ? "" : Path.GetFileNameWithoutExtension(path);
        }

        // Scenes of the other Looks that update the same VRChat avatar.
        internal static List<string> SharedUploadScenes(WardrobePreset preset) =>
            LoadFile().presets.Where(p => p != null && p.id != preset.id && SameUpload(p, preset))
                .Select(SceneLabel).Where(s => s != "").Distinct().OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();

        private static string SourceGuidOf(PresetFile file, string baseKey) =>
            file.identities.FirstOrDefault(r => r.baseKey == baseKey)?.sourceGuid ?? "";

        // "Avatar (1)" and "Avatar(Clone)" are copies of "Avatar".
        private static string PlainName(string name) =>
            System.Text.RegularExpressions.Regex.Replace(name ?? "", @"\s*(\(\d+\)|\(Clone\))+$", "").Trim();

        private static bool SameSourceAvatar(PresetFile file, WardrobePreset a, WardrobePreset b)
        {
            string left = SourceGuidOf(file, a.baseKey), right = SourceGuidOf(file, b.baseKey);
            return left != "" && right != "" ? left == right : PlainName(a.baseName) != "" && PlainName(a.baseName) == PlainName(b.baseName);
        }

        private static ShiroTools.OutfitProjectData.OutfitData StoredUpload(WardrobePreset preset) =>
            ShiroTools.OutfitProjectData.FindAvatar(preset.avatarRootName)?.outfits.FirstOrDefault(o => o != null && o.name == preset.outfitName);

        // Uploaded Looks this one could update instead, best match first.
        internal static List<UploadLinkDto> UploadLinks(string id)
        {
            var file = LoadFile();
            var preset = file.presets.FirstOrDefault(p => p != null && p.id == id);
            var result = new List<UploadLinkDto>();
            if (preset == null) return result;
            var own = StoredUpload(preset)?.blueprintId ?? "";
            foreach (var other in file.presets.Where(p => p != null && p.baseKey != preset.baseKey && !SameUpload(p, preset)))
            {
                var data = StoredUpload(other);
                if (data == null || string.IsNullOrEmpty(data.blueprintId) || data.blueprintId == own) continue;
                if (result.Any(r => r.blueprintId == data.blueprintId)) continue;
                result.Add(new UploadLinkDto
                {
                    id = other.id, name = other.name ?? "", avatar = other.baseName ?? "", scene = SceneLabel(other),
                    blueprintId = data.blueprintId, lastUpload = data.lastUploadWindows ?? "",
                    suggested = own == "" && !preset.ownUpload && string.Equals(other.name, preset.name, StringComparison.OrdinalIgnoreCase) && SameSourceAvatar(file, preset, other) ? 1 : 0,
                });
            }
            return result.OrderByDescending(r => r.suggested).ThenByDescending(r => r.lastUpload, StringComparer.Ordinal)
                .ThenBy(r => r.name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Points a Look at the VRChat avatar of another one: from then on both share one upload record.
        internal static void LinkUpload(string id, string sourceId)
        {
            CurrentBase(out var key, out _);
            var file = CloneFile(LoadFile());
            var preset = file.presets.FirstOrDefault(p => p != null && p.id == id && p.baseKey == key);
            var source = file.presets.FirstOrDefault(p => p != null && p.id == sourceId);
            if (preset == null || source == null) throw new InvalidOperationException(WardrobeStrings.T("preset.notfound"));
            if (file.presets.Any(p => p != null && p.id != id && p.baseKey == key && SameUpload(p, source)))
                throw new InvalidOperationException(WardrobeStrings.T("look.link.taken"));
            preset.avatarRootName = source.avatarRootName;
            preset.outfitName = source.outfitName;
            preset.updated = source.updated;
            preset.ownUpload = false;
            SaveFile(file);
            StampLookFolders(AvatarWardrobeServer.SceneAvatar);
        }

        // Gives a Look its own upload record. It keeps every setting except the VRChat avatar, so the next upload
        // creates a new one and the Looks it was shared with are left alone.
        internal static void SeparateUpload(string id)
        {
            CurrentBase(out var key, out var name);
            var file = CloneFile(LoadFile());
            var preset = file.presets.FirstOrDefault(p => p != null && p.id == id && p.baseKey == key);
            if (preset == null) throw new InvalidOperationException(WardrobeStrings.T("preset.notfound"));
            var before = JsonUtility.FromJson<WardrobePreset>(JsonUtility.ToJson(preset));
            preset.avatarRootName = AvatarWardrobeUpload.Safe(name) + "_Wardrobe_" + preset.id;
            // The Look may already have been separated once and linked again since.
            if (SameUpload(before, preset) || ShiroTools.OutfitProjectData.FindAvatar(preset.avatarRootName) != null)
                preset.avatarRootName += "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            preset.updated = "";
            preset.ownUpload = true;
            CopyUploadProfile(before, preset, name);
            ShiroTools.OutfitProjectData.Save();
            SaveFile(file);
            StampLookFolders(AvatarWardrobeServer.SceneAvatar);
        }
    }
}
