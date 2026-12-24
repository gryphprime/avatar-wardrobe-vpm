// Keeps the Looks in project settings in step with the Outfits folder on the avatar. The settings file stays the
// store (names, menu groups, upload data), but the scene decides which Looks exist:
//   - a folder under Outfits that holds wardrobe items and has no Look gets one, so an avatar that was copied or
//     moved never has outfits the Looks page doesn't know about;
//   - a Look whose folder was deleted is removed. Its record is kept for this editor session, so Undoing the
//     deletion (or putting a folder back at the same path) brings the Look back with its menu groups;
//   - a folder renamed in Unity keeps its Look.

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
        private const string LooksRoot = "Outfits";
        private const string DeletedLooksKey = "AvatarWardrobe.DeletedLooks";

        [Serializable]
        private sealed class DeletedLook
        {
            public string baseKey = "";
            public string objectId = "";
            public string path = "";
            public string preset = "";
        }

        [Serializable]
        private sealed class DeletedLooks
        {
            public List<DeletedLook> items = new List<DeletedLook>();
        }

        private static DeletedLooks LoadDeletedLooks()
        {
            try
            {
                var json = SessionState.GetString(DeletedLooksKey, "");
                return (string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<DeletedLooks>(json)) ?? new DeletedLooks();
            }
            catch (Exception) { return new DeletedLooks(); }
        }

        private static void SaveDeletedLooks(DeletedLooks deleted)
        {
            if (deleted.items.Count > 30) deleted.items.RemoveRange(0, deleted.items.Count - 30);
            SessionState.SetString(DeletedLooksKey, JsonUtility.ToJson(deleted));
        }

        // Plain objects directly under Outfits. An item prefab placed there directly is not a Look folder.
        private static List<Transform> LookFolders(VRCAvatarDescriptor avatar)
        {
            var result = new List<Transform>();
            var root = avatar.transform.Find(LooksRoot);
            if (root == null) return result;
            foreach (Transform child in root)
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject)) result.Add(child);
            return result;
        }

        // Only a folder that holds a wardrobe item becomes a Look, so an unrelated "Outfits" object of the creator's own
        // is left alone.
        private static bool HoldsWardrobeItem(VRCAvatarDescriptor avatar, Transform folder)
        {
            foreach (var t in folder.GetComponentsInChildren<Transform>(true))
            {
                var root = PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject);
                if (root == null || root == avatar.gameObject || !root.transform.IsChildOf(folder)) continue;
                var guid = AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root));
                if (AvatarWardrobeCatalog.IsBrowsablePrefab(AvatarWardrobeCatalog.GetRecord(guid))) return true;
            }
            return false;
        }

        private static string ObjectIdOf(VRCAvatarDescriptor avatar, Transform folder) =>
            string.IsNullOrEmpty(avatar.gameObject.scene.path) ? "" : GlobalObjectId.GetGlobalObjectIdSlow(folder.gameObject).ToString();

        private static void BackUpBeforeFolderSync()
        {
            try
            {
                var backup = PresetFilePath + ".pre-folder-sync";
                if (File.Exists(PresetFilePath) && !File.Exists(backup)) File.Copy(PresetFilePath, backup);
            }
            catch (Exception) { /* a missing backup must not block the sync */ }
        }

        // Returns how many Looks it added, removed or moved.
        internal static int ReconcileFolders(VRCAvatarDescriptor avatar)
        {
            var key = BaseKeyForAvatar(avatar);
            if (key == "none") return 0;
            var file = CloneFile(LoadFile());
            var folders = LookFolders(avatar);
            if (folders.Count == 0 && !file.presets.Any(p => p != null && p.baseKey == key)) return 0;
            string PathOf(Transform t) => AnimationUtility.CalculateTransformPath(t, avatar.transform);

            Dictionary<string, Transform> byObjectId = null;
            Transform FolderWithObjectId(string objectId)
            {
                if (string.IsNullOrEmpty(objectId)) return null;
                if (byObjectId == null)
                {
                    byObjectId = new Dictionary<string, Transform>();
                    foreach (var folder in folders)
                    {
                        var id = ObjectIdOf(avatar, folder);
                        if (id != "" && !byObjectId.ContainsKey(id)) byObjectId[id] = folder;
                    }
                }
                byObjectId.TryGetValue(objectId, out var found);
                return found;
            }

            var changed = 0;
            var menusChanged = false;
            var deleted = LoadDeletedLooks();
            var removed = new List<WardrobePreset>();
            foreach (var preset in file.presets.Where(p => p != null && p.baseKey == key && !string.IsNullOrEmpty(p.legacyPath) &&
                p.legacyPath.StartsWith(LooksRoot + "/", StringComparison.Ordinal)).ToList())
            {
                var holder = avatar.transform.Find(preset.legacyPath);
                if (holder != null && holder != avatar.transform) continue;
                var renamed = FolderWithObjectId(preset.legacyObjectId);
                if (renamed == null) { removed.Add(preset); continue; }
                // Renamed or moved inside Outfits in Unity: the Look follows it.
                var oldPath = preset.legacyPath;
                preset.legacyPath = PathOf(renamed);
                foreach (var group in preset.menuGroups ?? new List<MenuGroup>())
                    for (var i = 0; i < group.paths.Count; i++)
                        if (group.paths[i] == oldPath || group.paths[i].StartsWith(oldPath + "/", StringComparison.Ordinal))
                            group.paths[i] = preset.legacyPath + group.paths[i].Substring(oldPath.Length);
                menusChanged = true;
                changed++;
            }

            foreach (var preset in removed)
            {
                deleted.items.RemoveAll(d => d.baseKey == key && d.path == preset.legacyPath);
                deleted.items.Add(new DeletedLook { baseKey = key, objectId = preset.legacyObjectId ?? "", path = preset.legacyPath, preset = JsonUtility.ToJson(preset) });
                file.presets.Remove(preset);
                file.assignments.RemoveAll(a => a != null && a.target == preset.id);
                if (preset.menuGroups != null && preset.menuGroups.Count > 0) menusChanged = true;
                changed++;
                Debug.Log("[Avatar Wardrobe] Removed the Look '" + preset.name + "' on '" + avatar.name +
                    "' because its folder '" + preset.legacyPath + "' was deleted. Undo the deletion to bring it back.");
            }

            var accounted = new HashSet<string>(file.presets.Where(p => p != null && p.baseKey == key && !string.IsNullOrEmpty(p.legacyPath)).Select(p => p.legacyPath));
            foreach (var folder in folders)
            {
                var path = PathOf(folder);
                if (accounted.Contains(path)) continue;
                var objectId = ObjectIdOf(avatar, folder);
                var tombstone = deleted.items.LastOrDefault(d => d.baseKey == key && (d.path == path || (objectId != "" && d.objectId == objectId)));
                WardrobePreset preset = null;
                if (tombstone != null)
                {
                    preset = JsonUtility.FromJson<WardrobePreset>(tombstone.preset);
                    deleted.items.Remove(tombstone);
                    if (preset != null && (string.IsNullOrEmpty(preset.id) || file.presets.Any(p => p != null && p.id == preset.id))) preset = null;
                }
                if (preset != null)
                {
                    preset.name = UniqueName(file, key, preset.name ?? folder.name, preset.id);
                    if (preset.menuGroups != null && preset.menuGroups.Count > 0) menusChanged = true;
                }
                else
                {
                    if (!HoldsWardrobeItem(avatar, folder)) continue;
                    var id = UniqueId(file);
                    var name = UniqueName(file, key, folder.name, null);
                    preset = new WardrobePreset
                    {
                        id = id,
                        name = name,
                        avatarRootName = AvatarWardrobeUpload.Safe(avatar.name) + "_Wardrobe_" + id,
                        outfitName = name,
                        scenePath = "Assets/Generated/WardrobeUploads/" + AvatarWardrobeUpload.Safe(avatar.name) + "_" + id + "/Upload.unity",
                    };
                    // A folder that came from a copied avatar keeps updating its VRChat avatar; duplicating a folder
                    // inside one avatar makes a new Look with an avatar of its own.
                    TakeFolderUploadKeys(file, key, preset, folder);
                }
                preset.baseKey = key;
                preset.baseName = avatar.name;
                preset.legacyPath = path;
                preset.legacyScene = avatar.gameObject.scene.path;
                preset.legacyObjectId = objectId;
                file.presets.Add(preset);
                accounted.Add(path);
                changed++;
            }

            if (changed == 0) return StampLookFolders(avatar);
            if (removed.Count > 0) BackUpBeforeFolderSync();
            SaveDeletedLooks(deleted);
            SaveFile(file);
            StampLookFolders(avatar);
            if (menusChanged)
                AvatarWardrobeServer.WithSceneAvatar(avatar, () =>
                {
                    OutfitToggleGenerator.SyncPresetSelection(avatar);
                    OutfitToggleGenerator.SyncMenuGroups(avatar);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
                });
            return changed;
        }
    }
}
