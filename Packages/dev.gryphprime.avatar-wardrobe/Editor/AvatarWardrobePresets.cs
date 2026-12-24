// Preset store for multi-avatar uploads: each preset is a named outfit set
// uploaded to its own avatar. Assignments (outfit guid to preset id or
// common) are scoped per parent avatar. Display names are labels only:
// avatarRootName, outfitName and scenePath are frozen at creation so renames
// never orphan Blueprint IDs. Copies of an avatar share avatarRootName and
// outfitName, so they update the same VRChat avatars; scenePath is per copy
// (see AvatarWardrobePresets.UploadLinks.cs).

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
        internal const string CommonTarget = "common";

        [Serializable]
        internal sealed class WardrobePreset
        {
            public string id = "";
            public string name = "";
            public string baseKey = "";
            public string baseName = "";
            public string avatarRootName = "";
            public string outfitName = "";
            public string scenePath = "";
            public string updated = "";
            // Optional, additive fields for presets discovered from existing scene folders.
            public string legacyScene = "";
            public string legacyPath = "";
            public string legacyObjectId = "";
            public List<MenuGroup> menuGroups = new List<MenuGroup>();
            // The user asked for a VRChat avatar of its own: don't offer to share one again.
            public bool ownUpload;
            // Optional versioned appearance metadata; legacy presets remain valid without it.
            public WardrobePresetAppearance.Recipe appearance;
        }

        [Serializable]
        internal sealed class MenuGroup
        {
            public string id = "";
            public string name = "";
            public List<string> paths = new List<string>();
        }

        [Serializable]
        internal sealed class PresetCopySource
        {
            public string id = "";
            public string name = "";
            public int presets;
        }

        [Serializable]
        internal sealed class PresetCopySources
        {
            public int ok = 1;
            public List<PresetCopySource> sources = new List<PresetCopySource>();
        }

        [Serializable]
        internal sealed class PresetCopyResult
        {
            public int ok;
            public string message = "";
            public int copied;
            public int skippedPresets;
            public int skippedAssignments;
            public int skippedGroups;
            public int skippedAppearances;
        }

        internal static List<MenuGroup> MenuGroups(string id)
        {
            CurrentBase(out var key, out var unused);
            return (id == CommonTarget ? CommonPreset(key) : GetPreset(id))?.menuGroups ?? new List<MenuGroup>();
        }

        internal static WardrobePreset CommonPreset(string baseKey)
        {
            return LoadFile().commonPresets.FirstOrDefault(p => p.baseKey == baseKey)
                ?? new WardrobePreset { id = CommonTarget, name = "Common Preset", baseKey = baseKey };
        }

        internal static void EnsureSceneHolder(string id)
        {
            CurrentBase(out var key, out var unused);
            var file = CloneFile(LoadFile());
            var preset = file.presets.FirstOrDefault(p => p.id == id && p.baseKey == key);
            if (preset == null || !string.IsNullOrEmpty(preset.legacyPath)) return;
            EnsureSceneHolder(preset);
            SaveFile(file);
        }

        // A preset's folder path lives in project settings but the folder itself lives in the scene. If the scene was
        // saved or reverted without it, recreate the empty folder at the recorded path instead of failing every edit
        // that targets the preset. Returns null when the preset belongs to another scene/avatar or has no folder.
        internal static Transform EnsureHolderTransform(string id)
        {
            var avatar = AvatarWardrobeServer.SceneAvatar;
            if (avatar == null) return null;
            CurrentBase(out var key, out var unused);
            var file = CloneFile(LoadFile());
            var preset = file.presets.FirstOrDefault(p => p.id == id && p.baseKey == key);
            if (preset == null || string.IsNullOrEmpty(preset.legacyPath)) return null;
            var holder = avatar.transform.Find(preset.legacyPath);
            if (holder != null && holder != avatar.transform) return holder;
            if (!string.IsNullOrEmpty(preset.legacyScene) && preset.legacyScene != avatar.gameObject.scene.path) return null;

            var segments = preset.legacyPath.Split('/');
            if (segments.Any(segment => string.IsNullOrEmpty(segment) || segment == "." || segment == "..")) return null;
            Transform current = avatar.transform;
            foreach (var segment in segments)
            {
                var next = current.Find(segment);
                if (next == null)
                {
                    var created = new GameObject(segment);
                    Undo.RegisterCreatedObjectUndo(created, "Recreate preset folder");
                    created.transform.SetParent(current, false);
                    next = created.transform;
                }
                current = next;
            }
            preset.legacyObjectId = string.IsNullOrEmpty(avatar.gameObject.scene.path) ? ""
                : GlobalObjectId.GetGlobalObjectIdSlow(current.gameObject).ToString();
            SaveFile(file);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
            Debug.Log("[Avatar Wardrobe] Recreated the missing preset folder '" + preset.legacyPath + "'.");
            return current;
        }

        private static string AllocateHolderName(Transform parent, string label, Transform exclude = null)
        {
            string name = label.Replace('/', '-');
            string unique = name;
            var siblings = parent.Cast<Transform>().Where(t => t != exclude).Select(t => t.name).ToHashSet();
            for (int n = 2; siblings.Contains(unique); n++) unique = name + " (" + n + ")";
            return unique;
        }

        private static void EnsureSceneHolder(WardrobePreset preset)
        {
            var avatar = AvatarWardrobeServer.SceneAvatar;
            if (avatar == null || !string.IsNullOrEmpty(preset.legacyPath)) return;
            var members = SceneMembers(preset, avatar);
            var parent = avatar.transform.Find("Outfits");
            if (parent == null)
            {
                var folder = new GameObject("Outfits");
                Undo.RegisterCreatedObjectUndo(folder, "Create preset folder");
                folder.transform.SetParent(avatar.transform, false);
                parent = folder.transform;
            }
            string unique = AllocateHolderName(parent, preset.name);
            var holder = new GameObject(unique);
            Undo.RegisterCreatedObjectUndo(holder, "Create preset folder");
            holder.transform.SetParent(parent, false);
            foreach (var member in members)
            {
                OutfitToggleGenerator.RemoveWardrobeOutfit(avatar, member);
                Undo.SetTransformParent(member.transform, holder.transform, "Organize preset items");
            }
            preset.legacyPath = AnimationUtility.CalculateTransformPath(holder.transform, avatar.transform);
            preset.legacyScene = avatar.gameObject.scene.path;
            preset.legacyObjectId = GlobalObjectId.GetGlobalObjectIdSlow(holder).ToString();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
        }

        internal static string UpdateMenuGroup(string presetId, string groupId, string name, string path, string guid, string op)
        {
            if (AvatarWardrobeServer.SceneAvatar == null) throw new InvalidOperationException("Select an avatar first.");
            CurrentBase(out var key, out var unused);
            var file = CloneFile(LoadFile());
            var preset = presetId == CommonTarget ? file.commonPresets.FirstOrDefault(p => p.baseKey == key)
                : file.presets.FirstOrDefault(p => p.id == presetId && p.baseKey == key);
            if (presetId == CommonTarget && preset == null)
            {
                preset = new WardrobePreset { id = CommonTarget, name = "Common Preset", baseKey = key };
                file.commonPresets.Add(preset);
            }
            if (preset == null) throw new InvalidOperationException("Select a preset first.");
            if (preset.menuGroups == null) preset.menuGroups = new List<MenuGroup>();
            var group = preset.menuGroups.FirstOrDefault(g => g.id == groupId);
            if (op == "save")
            {
                if (presetId != CommonTarget) EnsureSceneHolder(preset);
                name = (name ?? "").Trim();
                if (name.Length == 0) throw new InvalidOperationException("Enter a menu group name.");
                if (group == null) { group = new MenuGroup { id = Guid.NewGuid().ToString("N") }; preset.menuGroups.Add(group); }
                group.name = name;
            }
            else if (op == "delete")
            {
                if (group != null) preset.menuGroups.Remove(group);
            }
            else if (op == "assign")
            {
                var avatar = AvatarWardrobeServer.SceneAvatar;
                if (avatar == null) throw new InvalidOperationException("Select an avatar first.");
                Transform target = string.IsNullOrEmpty(path) ? null : avatar.transform.Find(path);
                if (target == null && !string.IsNullOrEmpty(guid))
                {
                    var instance = PrefabInstances(avatar, guid).FirstOrDefault(item => ItemPreset(item, avatar) == presetId);
                    if (instance != null) target = instance.transform;
                }
                if (target == null || target == avatar.transform)
                    throw new InvalidOperationException("The item must be installed under this preset.");
                if (presetId == CommonTarget)
                {
                    var namedRoots = PresetsForBase(key).SelectMany(p => SceneMembers(p, avatar));
                    if (namedRoots.Any(r => target == r.transform || target.IsChildOf(r.transform) || r.transform.IsChildOf(target)))
                        throw new InvalidOperationException("Move the item to Common Preset before grouping it here.");
                    var assetGuid = AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target.gameObject));
                    if (string.IsNullOrEmpty(assetGuid) || AvatarWardrobeCatalog.GetRecord(assetGuid) == null)
                        throw new InvalidOperationException("Choose an installed wardrobe item.");
                    // Explicitly shared assignment keeps previously unassigned items in every staged upload.
                    file.assignments.RemoveAll(a => a.baseKey == key && a.guid == assetGuid && a.target == CommonTarget);
                    file.assignments.Add(new WardrobePresetAssignment { baseKey = key, guid = assetGuid, target = CommonTarget });
                }
                else if (!SceneMembers(preset, avatar).Any(r => target == r.transform || target.IsChildOf(r.transform)))
                    throw new InvalidOperationException("The item must be installed under this preset.");
                path = AnimationUtility.CalculateTransformPath(target, avatar.transform);
                if (!string.IsNullOrEmpty(groupId) && group == null) throw new InvalidOperationException("Menu group not found.");
                // A parent and its child cannot be independent exclusive options.
                foreach (var other in preset.menuGroups.SelectMany(g => g.paths))
                    if (other != path && (other.StartsWith(path + "/", StringComparison.Ordinal) || path.StartsWith(other + "/", StringComparison.Ordinal)))
                        throw new InvalidOperationException("Group either the parent item or its children, not both.");
                foreach (var g in preset.menuGroups) g.paths.Remove(path);
                if (group != null) group.paths.Add(path);
            }
            SaveFile(file);
            OutfitToggleGenerator.RegeneratePresetToggles(AvatarWardrobeServer.SceneAvatar);
            return group?.id ?? "";
        }

        [Serializable]
        internal sealed class WardrobePresetAssignment
        {
            public string guid = "";
            public string baseKey = "";
            public string target = "";
        }

        [Serializable]
        private sealed class PresetFile
        {
            public bool separateAvatarUploads;
            public List<WardrobePreset> commonPresets = new List<WardrobePreset>();
            public List<WardrobePreset> presets = new List<WardrobePreset>();
            public List<WardrobePresetAssignment> assignments = new List<WardrobePresetAssignment>();
            // Which Look owner each avatar identity belongs to, so a copy can claim Looks while its original is closed.
            public List<IdentityRecord> identities = new List<IdentityRecord>();
        }

        [Serializable]
        private sealed class IdentityRecord
        {
            public string id = "";
            public string baseKey = "";
            public string sourceGuid = "";
        }

        internal sealed class PresetSaveResult
        {
            public bool ok;
            public string message = "";
            public WardrobePreset preset;
        }

        private static string PresetFilePath
        {
            get { return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ProjectSettings", "AvatarWardrobePresets.json"); }
        }

        private static readonly Dictionary<VRCAvatarDescriptor, string> instanceScopes = new Dictionary<VRCAvatarDescriptor, string>();

        private sealed class ScopeLookup
        {
            public string scenePath, key, name;
            public PresetFile migratedFile;
            public int migratedRevision = -1;
        }
        private static readonly Dictionary<VRCAvatarDescriptor, ScopeLookup> scopeLookups = new Dictionary<VRCAvatarDescriptor, ScopeLookup>();
        private static bool lookupEventsRegistered;
        internal static int HierarchyRevision { get; private set; }
        private static void WatchHierarchy()
        {
            if (lookupEventsRegistered) return;
            lookupEventsRegistered = true;
            EditorApplication.hierarchyChanged += InvalidateHierarchyLookups;
            Undo.undoRedoPerformed += InvalidateHierarchyLookups;
            EditorApplication.playModeStateChanged += InvalidatePlayModeLookups;
        }
        internal static void InvalidatePlayModeLookups(PlayModeStateChange state)
        {
            // Prefab instances can keep their managed wrapper, instance ID and scene
            // path while Unity changes their GlobalObjectId for Play Mode.
            scopeLookups.Clear();
            InvalidateHierarchyLookups();
        }
        private static void InvalidateHierarchyLookups()
        {
            HierarchyRevision++;
        }

        // Presets belong to a scene instance, not to the shared avatar prefab asset.
        internal static void CurrentBase(out string baseKey, out string baseName)
        {
            WatchHierarchy();
            var avatar = AvatarWardrobeServer.SceneAvatar;
            baseName = avatar == null ? string.Empty : avatar.gameObject.name;
            if (avatar == null) { baseKey = "none"; return; }
            // Read requests also run during Play Mode. Never cache a runtime ID or
            // expose it as an owner that could later be persisted by a migration.
            if (EditorApplication.isPlayingOrWillChangePlaymode) { baseKey = "none"; return; }
            ScopeLookup lookup;
            if (!scopeLookups.TryGetValue(avatar, out lookup)) scopeLookups[avatar] = lookup = new ScopeLookup();
            var scenePath = avatar.gameObject.scene.path;
            if (lookup.key == null || lookup.scenePath != scenePath)
            {
                lookup.scenePath = scenePath;
                lookup.key = BaseKeyForAvatar(avatar);
            }
            baseKey = lookup.key;
        }

        private static string BaseKeyForAvatar(VRCAvatarDescriptor avatar)
        {
            if (avatar == null || EditorApplication.isPlayingOrWillChangePlaymode) return "none";
            return string.IsNullOrEmpty(avatar.gameObject.scene.path)
                ? "scene-session:" + avatar.GetInstanceID()
                : "scene-object:" + GlobalObjectId.GetGlobalObjectIdSlow(avatar.gameObject);
        }

        private static bool HasNamedPresets(PresetFile file, string key)
        {
            return file.presets.Any(p => p != null && p.baseKey == key);
        }

        internal static PresetCopySources FindCopySources(VRCAvatarDescriptor destination,
            IEnumerable<VRCAvatarDescriptor> candidates)
        {
            var result = new PresetCopySources();
            if (destination == null || EditorApplication.isPlayingOrWillChangePlaymode) return result;
            var file = LoadFile();
            var destinationKey = BaseKeyForAvatar(destination);
            var sourceGuid = AvatarWardrobeCatalog.AvatarSourceGuid(destination);
            if (destinationKey == "none" || HasNamedPresets(file, destinationKey) || string.IsNullOrEmpty(sourceGuid)) return result;
            foreach (var avatar in candidates ?? Enumerable.Empty<VRCAvatarDescriptor>())
            {
                if (avatar == null || avatar == destination ||
                    AvatarWardrobeCatalog.AvatarSourceGuid(avatar) != sourceGuid) continue;
                var key = BaseKeyForAvatar(avatar);
                var count = file.presets.Count(p => p != null && p.baseKey == key);
                if (count == 0) continue;
                result.sources.Add(new PresetCopySource
                {
                    id = avatar.GetInstanceID().ToString(),
                    name = avatar.gameObject.name,
                    presets = count,
                });
            }
            result.sources = result.sources.OrderBy(s => s.name, StringComparer.OrdinalIgnoreCase).ToList();
            return result;
        }

        internal static PresetCopyResult CopyPresets(VRCAvatarDescriptor destination, VRCAvatarDescriptor source)
        {
            if (destination == null || source == null || destination == source)
                return new PresetCopyResult { message = "Choose another avatar as the preset source." };
            return CopyPresets(destination, BaseKeyForAvatar(source), AvatarWardrobeCatalog.AvatarSourceGuid(source));
        }

        // The source is a Look owner key plus its avatar prefab, so the original need not be loaded or in the same
        // scene: a copy opened anywhere can claim the Looks recorded for its identity.
        // identified: the copy carries the original's identity, which proves the relation even when the avatar was unpacked
        // or some of its folders were deleted. Looks without their folder are then left out instead of blocking the rest.
        internal static PresetCopyResult CopyPresets(VRCAvatarDescriptor destination, string sourceKey, string sourceGuid, bool identified = false)
        {
            if (destination == null || string.IsNullOrEmpty(sourceKey) || sourceKey == "none")
                return new PresetCopyResult { message = "Choose another avatar as the preset source." };
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return new PresetCopyResult { message = "Leave Play Mode before copying presets." };
            var destinationGuid = AvatarWardrobeCatalog.AvatarSourceGuid(destination);
            if (!identified && (string.IsNullOrEmpty(destinationGuid) || destinationGuid != sourceGuid))
                return new PresetCopyResult { message = "Presets can only be copied between instances of the same avatar prefab." };

            var destinationKey = BaseKeyForAvatar(destination);
            if (destinationKey == sourceKey)
                return new PresetCopyResult { message = "Choose another avatar as the preset source." };
            var file = CloneFile(LoadFile());
            if (HasNamedPresets(file, destinationKey))
                return new PresetCopyResult { message = "The selected avatar already has named presets. Copy was cancelled to avoid overwriting them." };
            var sourcePresets = file.presets.Where(p => p != null && p.baseKey == sourceKey).ToList();
            if (sourcePresets.Count == 0)
                return new PresetCopyResult { message = "The source avatar has no named presets to copy." };
            if (sourcePresets.Any(p => string.IsNullOrEmpty(p.id)) || sourcePresets.GroupBy(p => p.id).Any(g => g.Count() > 1))
                return new PresetCopyResult { message = "The source preset data has duplicate or missing identities. Repair it before copying." };
            bool FolderMissing(WardrobePreset p) => !string.IsNullOrEmpty(p.legacyPath) && destination.transform.Find(p.legacyPath) == null;
            var allSourceIds = new HashSet<string>(sourcePresets.Select(p => p.id));
            var skipped = identified ? sourcePresets.RemoveAll(FolderMissing) : 0;
            var missingFolder = sourcePresets.FirstOrDefault(FolderMissing);
            if (missingFolder != null)
                return new PresetCopyResult { message = "Preset folder '" + missingFolder.name + "' is missing on the selected avatar. Align the copied hierarchy before copying presets." };

            var generatedHosts = destination.GetComponentsInChildren<OutfitToggleGeneratedMenu>(true)
                .Where(m => m != null && m.generatedKind == "menu-groups" && m.transform.parent != null).ToArray();
            if (!identified && generatedHosts.Any(m => m.ownerId != CommonTarget && !allSourceIds.Contains(m.ownerId)))
                return new PresetCopyResult { message = "The copied avatar has a generated menu whose preset owner cannot be matched. Regenerate or repair that menu before copying." };

            var result = new PresetCopyResult { skippedPresets = skipped };
            var presetIds = new Dictionary<string, string>(StringComparer.Ordinal);
            var copiedPresets = new List<WardrobePreset>();
            var destinationName = destination.gameObject.name;
            foreach (var original in sourcePresets)
            {
                var copy = JsonUtility.FromJson<WardrobePreset>(JsonUtility.ToJson(original));
                if (string.IsNullOrEmpty(copy.legacyPath))
                {
                    copy.legacyScene = "";
                    copy.legacyObjectId = "";
                }
                else
                {
                    var holder = destination.transform.Find(copy.legacyPath);
                    copy.legacyScene = destination.gameObject.scene.path;
                    copy.legacyObjectId = GlobalObjectId.GetGlobalObjectIdSlow(holder.gameObject).ToString();
                }
                copy.id = UniqueId(file);
                copy.baseKey = destinationKey;
                copy.baseName = destinationName;
                copy.name = UniqueName(file, destinationKey, copy.name ?? "Preset", null);
                // avatarRootName and outfitName stay the original's: both copies update the same VRChat avatar.
                if (string.IsNullOrEmpty(copy.avatarRootName) || string.IsNullOrEmpty(copy.outfitName)) AssignNewUploadKeys(copy, destinationName);
                copy.scenePath = "Assets/Generated/WardrobeUploads/" + AvatarWardrobeUpload.Safe(destinationName) + "_" + copy.id + "/Upload.unity";
                if (copy.appearance != null) result.skippedAppearances++;
                copy.appearance = null;
                copy.menuGroups = CopyMenuGroups(original.menuGroups, destination, copy.legacyPath, result);
                presetIds.Add(original.id, copy.id);
                file.presets.Add(copy);
                copiedPresets.Add(copy);
            }
            if (copiedPresets.Count == 0)
                return new PresetCopyResult { message = "None of the source preset folders exist on the selected avatar." };

            var sourceCommon = file.commonPresets.FirstOrDefault(p => p != null && p.baseKey == sourceKey)
                ?? new WardrobePreset { id = CommonTarget, name = "Common Preset", baseKey = sourceKey };
            var common = file.commonPresets.FirstOrDefault(p => p != null && p.baseKey == destinationKey);
            if (common == null)
            {
                common = JsonUtility.FromJson<WardrobePreset>(JsonUtility.ToJson(sourceCommon));
                common.id = CommonTarget;
                common.baseKey = destinationKey;
                common.baseName = destinationName;
                common.avatarRootName = "";
                common.outfitName = "";
                common.scenePath = "";
                common.updated = "";
                if (common.appearance != null) result.skippedAppearances++;
                common.appearance = null;
                common.menuGroups = CopyMenuGroups(sourceCommon.menuGroups, destination, "", result);
                file.commonPresets.Add(common);
            }
            else
            {
                // A copied avatar may already have local common/shared items. Keep
                // that destination-specific setup and only inherit source groups
                // when the destination has none of its own.
                common.id = CommonTarget;
                common.baseName = destinationName;
                if (common.menuGroups == null) common.menuGroups = new List<MenuGroup>();
                if (common.menuGroups.Count == 0)
                    common.menuGroups = CopyMenuGroups(sourceCommon.menuGroups, destination, "", result);
                else
                    result.skippedGroups += sourceCommon.menuGroups?.Count ?? 0;
            }

            foreach (var assignment in file.assignments.Where(a => a != null && a.baseKey == sourceKey).ToList())
            {
                var mappedTarget = assignment.target == CommonTarget ? CommonTarget
                    : (assignment.target != null && presetIds.TryGetValue(assignment.target, out var mapped) ? mapped : null);
                if (mappedTarget == null)
                {
                    result.skippedAssignments++;
                    continue;
                }
                if (PrefabInstances(destination, assignment.guid).Count == 0)
                {
                    result.skippedAssignments++;
                    continue;
                }
                if (file.assignments.Any(existing => existing != null && existing.baseKey == destinationKey && existing.guid == assignment.guid))
                {
                    result.skippedAssignments++;
                    continue;
                }
                file.assignments.Add(new WardrobePresetAssignment
                {
                    baseKey = destinationKey,
                    guid = assignment.guid,
                    target = mappedTarget,
                });
            }
            foreach (var marker in generatedHosts)
            {
                string newOwner;
                if (marker.ownerId == CommonTarget) newOwner = CommonTarget;
                else if (!presetIds.TryGetValue(marker.ownerId, out newOwner)) continue;
                Undo.RecordObject(marker, "Copy wardrobe preset menu ownership");
                marker.ownerId = newOwner;
                EditorUtility.SetDirty(marker);
                PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
            }
            SaveFile(file);
            StampLookFolders(destination);
            OutfitToggleGenerator.RegeneratePresetToggles(destination);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(destination.gameObject.scene);
            result.ok = 1;
            result.copied = copiedPresets.Count;
            return result;
        }

        // Looks of any avatar in the scene, not only the selected one (Look copy reads the target's).
        internal static List<WardrobePreset> LooksOf(VRCAvatarDescriptor avatar)
        {
            var key = BaseKeyForAvatar(avatar);
            return key == "none" ? new List<WardrobePreset>() : LoadFile().presets.Where(p => p != null && p.baseKey == key).ToList();
        }

        // Item prefab guids a Look wears on the given avatar: its folder's items and its assignments.
        internal static HashSet<string> LookGuids(VRCAvatarDescriptor avatar, string lookId)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            var preset = GetPreset(lookId);
            if (avatar == null || preset == null) return result;
            var holder = string.IsNullOrEmpty(preset.legacyPath) ? null : avatar.transform.Find(preset.legacyPath);
            if (holder != null && holder != avatar.transform)
                foreach (var t in holder.GetComponentsInChildren<Transform>(true))
                {
                    var root = PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject);
                    if (root != null && root != avatar.gameObject && root.transform.IsChildOf(holder))
                        result.Add(AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root)));
                }
            foreach (var a in LoadFile().assignments.Where(a => a != null && a.baseKey == preset.baseKey && a.target == lookId))
                if (PrefabInstances(avatar, a.guid).Count > 0) result.Add(a.guid);
            return result;
        }

        // A copied Look starts with the source Look's upload settings and a blank VRChat ID.
        internal static void CopyLookUploadProfile(string sourceId, string destinationId)
        {
            var source = GetPreset(sourceId);
            var destination = GetPreset(destinationId);
            if (source == null || destination == null) return;
            CopyUploadProfile(source, destination, destination.baseName);
            ShiroTools.OutfitProjectData.Save();
        }

        private static List<MenuGroup> CopyMenuGroups(List<MenuGroup> groups, VRCAvatarDescriptor destination,
            string presetPath, PresetCopyResult result)
        {
            var copies = new List<MenuGroup>();
            foreach (var group in groups ?? new List<MenuGroup>())
            {
                var paths = group?.paths ?? new List<string>();
                if (paths.Count == 0 || paths.Any(path =>
                {
                    var target = string.IsNullOrEmpty(path) ? null : destination.transform.Find(path);
                    return target == null || target == destination.transform ||
                        (!string.IsNullOrEmpty(presetPath) && target != destination.transform.Find(presetPath) &&
                            !target.IsChildOf(destination.transform.Find(presetPath)));
                }))
                {
                    result.skippedGroups++;
                    continue;
                }
                copies.Add(new MenuGroup
                {
                    id = Guid.NewGuid().ToString("N"),
                    name = group.name,
                    paths = new List<string>(paths),
                });
            }
            return copies;
        }

        private static void CopyUploadProfile(WardrobePreset source, WardrobePreset destination, string destinationName)
        {
            string sourceDataJson;
            List<string> itemDefaults = null;
            List<string> itemDefaultsDecided = null;
            using (ShiroTools.OutfitProjectData.ReadOnly())
            {
                sourceDataJson = JsonUtility.ToJson(ShiroTools.OutfitProjectData.GetOutfit(source.avatarRootName, source.outfitName));
                var sourceAvatar = ShiroTools.OutfitProjectData.FindAvatar(source.avatarRootName);
                if (sourceAvatar != null)
                {
                    itemDefaults = new List<string>(sourceAvatar.itemDefaults ?? new List<string>());
                    itemDefaultsDecided = new List<string>(sourceAvatar.itemDefaultsDecided ?? new List<string>());
                }
            }
            var targetData = ShiroTools.OutfitProjectData.GetOutfit(destination.avatarRootName, destination.outfitName);
            JsonUtility.FromJsonOverwrite(sourceDataJson, targetData);
            targetData.name = destination.outfitName;
            targetData.displayName = destination.outfitName;
            targetData.sceneIdentity = "";
            targetData.blueprintId = "";
            targetData.lastUploadWindows = "";
            targetData.lastUploadAndroid = "";
            targetData.lastUploadIOS = "";

            if (itemDefaults == null) return;
            var targetAvatar = ShiroTools.OutfitProjectData.GetAvatar(destination.avatarRootName);
            targetAvatar.displayName = destinationName;
            targetAvatar.sceneIdentity = "";
            targetAvatar.itemDefaults = itemDefaults;
            targetAvatar.itemDefaultsDecided = itemDefaultsDecided;
        }

        internal static void MigrateCurrentOwner()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            CurrentBase(out var baseKey, out var baseName);
            var avatar = AvatarWardrobeServer.SceneAvatar;
            if (avatar == null) return;
            var lookup = scopeLookups[avatar];
            string previousScope;
            var sessionKey = "AvatarWardrobe.OwnerScope:" + Application.dataPath + ":" + avatar.GetInstanceID();
            if (!instanceScopes.TryGetValue(avatar, out previousScope))
                previousScope = SessionState.GetString(sessionKey, baseKey);
            if (previousScope != baseKey)
            {
                // Saving an unsaved scene gives the same live instance a durable identity.
                var file = CloneFile(LoadFile());
                foreach (var preset in file.presets.Concat(file.commonPresets).Where(p => p.baseKey == previousScope)) preset.baseKey = baseKey;
                foreach (var assignment in file.assignments.Where(a => a.baseKey == previousScope)) assignment.baseKey = baseKey;
                SaveFile(file);
            }
            instanceScopes[avatar] = baseKey;
            SessionState.SetString(sessionKey, baseKey);
            var fileSnapshot = LoadFile();
            if (!ReferenceEquals(lookup.migratedFile, fileSnapshot) || lookup.migratedRevision != HierarchyRevision || lookup.name != baseName)
            {
                MigrateLegacyOwner(avatar, baseKey, baseName);
                lookup.migratedFile = LoadFile();
                lookup.migratedRevision = HierarchyRevision;
                lookup.name = baseName;
            }
        }

        private static bool IsLegacyBaseKey(string key)
        {
            return key != null && (key.StartsWith("avatar:", StringComparison.Ordinal) || key.StartsWith("name:", StringComparison.Ordinal));
        }

        private static void MigrateLegacyOwner(VRCAvatarDescriptor avatar, string baseKey, string baseName)
        {
            RecoverSessionCommon(avatar, baseKey, baseName);
            var original = LoadFile();
            var owned = original.presets.Where(p => IsLegacyBaseKey(p.baseKey) && LegacyPresetBelongsTo(p, avatar)).ToList();
            // Common data had no owner identity. Copy it only when its concrete member paths
            // exist in this instance; retain the legacy record for other existing avatars.
            var common = original.commonPresets.FirstOrDefault(p => IsLegacyBaseKey(p.baseKey) &&
                (p.baseName == baseName || owned.Any(preset => preset.baseKey == p.baseKey)) &&
                p.menuGroups != null && p.menuGroups.SelectMany(g => g.paths).Any() &&
                p.menuGroups.SelectMany(g => g.paths).All(path => !string.IsNullOrEmpty(path) && avatar.transform.Find(path) != null));
            bool copyCommon = common != null && !original.commonPresets.Any(p => p.baseKey == baseKey);
            if (owned.Count == 0 && !copyCommon) return;
            var file = CloneFile(original);
            var ids = new HashSet<string>(owned.Select(p => p.id));
            foreach (var preset in file.presets.Where(p => ids.Contains(p.id)))
            {
                preset.baseKey = baseKey;
                preset.baseName = baseName;
            }
            foreach (var assignment in file.assignments.Where(a => IsLegacyBaseKey(a.baseKey) && ids.Contains(a.target))) assignment.baseKey = baseKey;
            if (copyCommon)
            {
                var copy = JsonUtility.FromJson<WardrobePreset>(JsonUtility.ToJson(common));
                copy.baseKey = baseKey; copy.baseName = baseName;
                file.commonPresets.Add(copy);
                foreach (var assignment in original.assignments.Where(a => a.baseKey == common.baseKey && a.target == CommonTarget))
                    file.assignments.Add(new WardrobePresetAssignment { baseKey = baseKey, target = CommonTarget, guid = assignment.guid });
            }
            // Staging keys, preset IDs, Blueprint IDs and engine configuration are unchanged.
            SaveFile(file);
        }

        // Group IDs in marked scene objects are evidence of ownership; names alone are not.
        private static void RecoverSessionCommon(VRCAvatarDescriptor avatar, string key, string name)
        {
            var original = LoadFile();
            if (original.commonPresets.Any(p => p.baseKey == key)) return;
            var ids = new HashSet<string>(avatar.GetComponentsInChildren<OutfitToggleGeneratedMenu>(true)
                .Where(m => m.generatedKind == "menu-group" && !string.IsNullOrEmpty(m.ownerId))
                .Select(m => m.ownerId));
            var candidates = original.commonPresets.Where(p => p.baseKey != key &&
                p.baseKey != null && p.baseKey.StartsWith("scene-session:", StringComparison.Ordinal) &&
                p.menuGroups != null && p.menuGroups.Count > 0 &&
                p.menuGroups.All(g => ids.Contains(g.id) && g.paths.Count > 0 &&
                    g.paths.All(path => !string.IsNullOrEmpty(path) && avatar.transform.Find(path) != null))).ToList();
            if (candidates.Count != 1) return;
            var source = candidates[0];
            var file = CloneFile(original);
            var copy = JsonUtility.FromJson<WardrobePreset>(JsonUtility.ToJson(source));
            copy.baseKey = key;
            copy.baseName = name;
            file.commonPresets.Add(copy);
            foreach (var assignment in original.assignments.Where(a => a.baseKey == source.baseKey && a.target == CommonTarget))
                file.assignments.Add(new WardrobePresetAssignment { baseKey = key, target = CommonTarget, guid = assignment.guid });
            SaveFile(file); // Preserve the old record as recovery data.
        }

        internal static bool HasStoredMenuOwner(string key, string owner)
        {
            var file = LoadFile();
            return (owner == CommonTarget ? file.commonPresets : file.presets)
                .Any(p => p.baseKey == key && p.id == owner);
        }

        private static bool LegacyPresetBelongsTo(WardrobePreset preset, VRCAvatarDescriptor avatar)
        {
            if (!string.IsNullOrEmpty(preset.legacyObjectId) && GlobalObjectId.TryParse(preset.legacyObjectId, out var id))
            {
                var holder = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as GameObject;
                return holder != null && holder != avatar.gameObject && holder.transform.IsChildOf(avatar.transform);
            }
            // Older records without object IDs require both the recorded avatar name and a live holder.
            return preset.baseName == avatar.gameObject.name && !string.IsNullOrEmpty(preset.legacyPath) &&
                (string.IsNullOrEmpty(preset.legacyScene) || preset.legacyScene == avatar.gameObject.scene.path) &&
                avatar.transform.Find(preset.legacyPath) != null;
        }

        internal static bool LegacySeparateAvatarUploads => LoadFile().separateAvatarUploads;
        internal static bool SeparateAvatarUploads => AvatarWardrobeServer.SeparateAvatarUploads;



        internal static List<GameObject> PrefabInstances(VRCAvatarDescriptor avatar, string guid)
        {
            if (avatar == null || string.IsNullOrEmpty(guid)) return new List<GameObject>();
            return avatar.GetComponentsInChildren<Transform>(true)
                .Select(t => PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject))
                .Where(root => root != null && root != avatar.gameObject && root.transform.IsChildOf(avatar.transform))
                .Distinct().Where(root => AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root)) == guid).ToList();
        }

        internal static string ItemPreset(GameObject item, VRCAvatarDescriptor avatar)
        {
            CurrentBase(out var key, out var unused);
            var path = AnimationUtility.CalculateTransformPath(item.transform, avatar.transform);
            var presets = PresetsForBase(key);
            var owner = presets.Where(p => !string.IsNullOrEmpty(p.legacyPath) &&
                (string.IsNullOrEmpty(p.legacyScene) || p.legacyScene == avatar.gameObject.scene.path) &&
                (path == p.legacyPath || path.StartsWith(p.legacyPath + "/", StringComparison.Ordinal)))
                .OrderByDescending(p => p.legacyPath.Length).FirstOrDefault();
            if (owner != null) return owner.id;
            var guid = AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item));
            var target = GetAssignment(guid, key);
            // Folder-backed presets are resolved by the actual instance, never a global GUID assignment.
            return presets.Any(p => p.id == target && string.IsNullOrEmpty(p.legacyPath)) ? target : CommonTarget;
        }

        internal static void ForgetRemovedItems(string target, IEnumerable<string> paths)
        {
            CurrentBase(out var key, out var unused);
            var file = CloneFile(LoadFile());
            var removed = paths.ToList();
            var preset = target == CommonTarget ? file.commonPresets.FirstOrDefault(p => p.baseKey == key)
                : file.presets.FirstOrDefault(p => p.id == target && p.baseKey == key);
            foreach (var group in preset?.menuGroups ?? new List<MenuGroup>())
                group.paths.RemoveAll(path => removed.Any(root => path == root || path.StartsWith(root + "/", StringComparison.Ordinal)));
            file.assignments.RemoveAll(a => a.baseKey == key && a.target == target &&
                !PrefabInstances(AvatarWardrobeServer.SceneAvatar, a.guid).Any(instance => ItemPreset(instance, AvatarWardrobeServer.SceneAvatar) == target));
            SaveFile(file);
        }

        internal static List<GameObject> SceneMembers(WardrobePreset preset, VRCAvatarDescriptor avatar)
        {
            var result = new List<GameObject>();
            if (preset == null || avatar == null) return result;
            if (!string.IsNullOrEmpty(preset.legacyPath) &&
                (string.IsNullOrEmpty(preset.legacyScene) || preset.legacyScene == avatar.gameObject.scene.path))
            {
                var holder = avatar.transform.Find(preset.legacyPath);
                if (holder != null && holder != avatar.transform) result.Add(holder.gameObject);
            }
            foreach (var assignment in AssignmentsForBase(preset.baseKey))
            {
                if (assignment.target != preset.id) continue;
                foreach (var instance in PrefabInstances(avatar, assignment.guid))
                    if (ItemPreset(instance, avatar) == preset.id && !result.Any(root => instance.transform.IsChildOf(root.transform))) result.Add(instance);
            }
            return result;
        }

        // focus also selects and pings the Look in the Hierarchy; switching Looks leaves the user's selection alone.
        internal static void ShowInUnity(string id, VRCAvatarDescriptor avatar, bool focus = true)
        {
            if (avatar == null) throw new InvalidOperationException("Select an avatar in the Unity launcher first.");
            CurrentBase(out var baseKey, out var baseName);
            var preset = GetPreset(id);
            bool commonOnly = id == CommonTarget;
            if (!commonOnly && (preset == null || preset.baseKey != baseKey))
                throw new InvalidOperationException("Preset does not belong to the selected avatar.");
            var selected = commonOnly ? new List<GameObject>() : SceneMembers(preset, avatar);
            if (!commonOnly && selected.Count == 0) throw new InvalidOperationException("This preset has no installed scene items.");
            // Resolve the current hierarchy on every click, including manually activated roots.
            var roots = PresetsForBase(baseKey).SelectMany(p => SceneMembers(p, avatar)).Distinct().ToList();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Show wardrobe preset");
            foreach (var root in roots)
            {
                bool active = selected.Any(item => item == root || item.transform.IsChildOf(root.transform));
                Undo.RecordObject(root, "Show wardrobe preset");
                root.SetActive(active);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            }
            foreach (var root in selected)
                for (var parent = root.transform.parent; parent != null && parent != avatar.transform; parent = parent.parent)
                {
                    if (parent.gameObject.activeSelf) continue;
                    Undo.RecordObject(parent.gameObject, "Show wardrobe preset");
                    parent.gameObject.SetActive(true);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(parent.gameObject);
                }
            Undo.CollapseUndoOperations(group);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
            if (!focus) return;
            var target = commonOnly ? avatar.gameObject : selected[0];
            Selection.activeGameObject = target;
            EditorGUIUtility.PingObject(target);
        }

        internal static WardrobePreset GetPreset(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return LoadFile().presets.FirstOrDefault(p => p != null && p.id == id);
        }

        internal static string GetPresetName(string id)
        {
            var preset = GetPreset(id);
            return preset == null ? string.Empty : preset.name ?? string.Empty;
        }

        private static PresetFile orderedPresetFile;
        private static VRCAvatarDescriptor orderedPresetAvatar;
        private static string orderedPresetKey;
        private static int orderedPresetRevision = -1;
        private static List<WardrobePreset> orderedPresets;
        internal static List<WardrobePreset> PresetsForBase(string baseKey)
        {
            var file = LoadFile();
            var currentAvatar = AvatarWardrobeServer.SceneAvatar;
            if (orderedPresets != null && ReferenceEquals(file, orderedPresetFile) && currentAvatar == orderedPresetAvatar &&
                orderedPresetKey == baseKey && orderedPresetRevision == HierarchyRevision)
                return new List<WardrobePreset>(orderedPresets);
            var presets = file.presets.Where(p => p != null && p.baseKey == baseKey).ToList();
            var avatar = AvatarWardrobeServer.SceneAvatar;
            if (avatar == null) return presets;
            // Transform traversal preserves Unity sibling order, including inactive presets.
            // Presets without a live holder retain their saved insertion order at the end.
            var hierarchy = avatar.GetComponentsInChildren<Transform>(true)
                .Select((transform, index) => new { transform, index })
                .ToDictionary(entry => entry.transform, entry => entry.index);
            orderedPresets = presets.OrderBy(p =>
            {
                var holder = string.IsNullOrEmpty(p.legacyPath) ||
                    (!string.IsNullOrEmpty(p.legacyScene) && p.legacyScene != avatar.gameObject.scene.path)
                    ? null : avatar.transform.Find(p.legacyPath);
                return holder != null && hierarchy.TryGetValue(holder, out var index) ? index : int.MaxValue;
            }).ToList();
            orderedPresetFile = file; orderedPresetAvatar = currentAvatar;
            orderedPresetKey = baseKey; orderedPresetRevision = HierarchyRevision;
            return new List<WardrobePreset>(orderedPresets);
        }

        internal static List<WardrobePresetAssignment> AssignmentsForBase(string baseKey)
        {
            return LoadFile().assignments
                .Where(a => a != null && a.baseKey == baseKey && !string.IsNullOrEmpty(a.guid))
                .ToList();
        }

        internal static string GetAssignment(string guid, string baseKey)
        {
            if (string.IsNullOrEmpty(guid)) return string.Empty;
            var found = LoadFile().assignments
                .FirstOrDefault(a => a != null && a.guid == guid && a.baseKey == baseKey);
            return found == null ? string.Empty : found.target ?? string.Empty;
        }

        internal static int CountAssigned(string presetId, string baseKey)
        {
            return LoadFile().assignments
                .Count(a => a != null && a.baseKey == baseKey && a.target == presetId);
        }

        internal static PresetSaveResult SavePreset(string id, string name)
        {
            string baseKey;
            string baseName;
            CurrentBase(out baseKey, out baseName);
            if (string.IsNullOrEmpty(baseName))
                return new PresetSaveResult { message = WardrobeStrings.T("install.noavatar") };
            var file = CloneFile(LoadFile());
            WardrobePreset preset = null;
            if (!string.IsNullOrEmpty(id))
                preset = file.presets.FirstOrDefault(p => p != null && p.id == id && p.baseKey == baseKey);
            if (!string.IsNullOrEmpty(id) && preset == null)
                return new PresetSaveResult { message = WardrobeStrings.T("preset.notfound") };
            var clean = (name ?? string.Empty).Trim();
            if (preset == null)
            {
                if (string.IsNullOrEmpty(clean))
                    clean = "Preset " + (file.presets.Count(p => p != null && p.baseKey == baseKey) + 1);
                clean = UniqueName(file, baseKey, clean, null);
                var newId = UniqueId(file);
                preset = new WardrobePreset
                {
                    id = newId,
                    name = clean,
                    baseKey = baseKey,
                    baseName = baseName,
                    avatarRootName = AvatarWardrobeUpload.Safe(baseName) + "_Wardrobe_" + newId,
                    outfitName = clean,
                    scenePath = "Assets/Generated/WardrobeUploads/"
                        + AvatarWardrobeUpload.Safe(baseName) + "_" + newId + "/Upload.unity",
                };
                file.presets.Add(preset);
                EnsureSceneHolder(preset);
            }
            else
            {
                if (string.IsNullOrEmpty(clean)) clean = preset.name;
                preset.name = UniqueName(file, preset.baseKey, clean, preset.id);
                EnsureSceneHolder(preset);
                var avatar = AvatarWardrobeServer.SceneAvatar;
                var holder = string.IsNullOrEmpty(preset.legacyPath) ? null : avatar.transform.Find(preset.legacyPath);
                if (holder != null)
                {
                    var oldPath = preset.legacyPath;
                    Undo.RecordObject(holder.gameObject, "Rename wardrobe preset");
                    holder.name = AllocateHolderName(holder.parent, preset.name, holder);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(holder.gameObject);
                    preset.legacyPath = AnimationUtility.CalculateTransformPath(holder, avatar.transform);
                    foreach (var g in preset.menuGroups ?? new List<MenuGroup>())
                        for (int i = 0; i < g.paths.Count; i++)
                            if (g.paths[i] == oldPath || g.paths[i].StartsWith(oldPath + "/", StringComparison.Ordinal))
                                g.paths[i] = preset.legacyPath + g.paths[i].Substring(oldPath.Length);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
                }
                // Staging keys stay fixed so Blueprint IDs and upload configuration survive renames.
            }
            SaveFile(file);
            OutfitToggleGenerator.SyncPresetSelection(AvatarWardrobeServer.SceneAvatar);
            OutfitToggleGenerator.SyncMenuGroups(AvatarWardrobeServer.SceneAvatar);
            return new PresetSaveResult { ok = true, preset = preset };
        }



        internal static WardrobePreset RegisterLegacy(GameObject source, string path,
            ShiroTools.OutfitProjectData.OutfitData sourceData)
        {
            string baseKey, baseName;
            CurrentBase(out baseKey, out baseName);
            if (source == null || string.IsNullOrEmpty(baseName)) return null;
            var scenePath = source.scene.path;
            // Unsaved scenes have no durable object identity; the hierarchy path is the fallback.
            var objectId = string.IsNullOrEmpty(scenePath) ? "" : GlobalObjectId.GetGlobalObjectIdSlow(source).ToString();
            var file = CloneFile(LoadFile());
            var preset = file.presets.FirstOrDefault(p => p != null && p.baseKey == baseKey &&
                !string.IsNullOrEmpty(p.legacyPath) &&
                ((!string.IsNullOrEmpty(objectId) && p.legacyObjectId == objectId) ||
                 (string.IsNullOrEmpty(p.legacyObjectId) && p.legacyPath == path &&
                  (p.legacyScene == scenePath || string.IsNullOrEmpty(p.legacyScene)))));
            if (preset != null)
            {
                if (preset.legacyPath != path || preset.legacyScene != scenePath || preset.legacyObjectId != objectId)
                {
                    preset.legacyPath = path; preset.legacyScene = scenePath; preset.legacyObjectId = objectId;
                    SaveFile(file);
                }
                return preset;
            }
            var id = UniqueId(file);
            preset = new WardrobePreset {
                id = id, name = UniqueName(file, baseKey, source.name, null),
                baseKey = baseKey, baseName = baseName,
                avatarRootName = AvatarWardrobeUpload.Safe(baseName) + "_Wardrobe_" + id,
                outfitName = source.name,
                scenePath = "Assets/Generated/WardrobeUploads/" + AvatarWardrobeUpload.Safe(baseName) + "_" + id + "/Upload.unity",
                legacyPath = path, legacyScene = scenePath, legacyObjectId = objectId
            };
            if (TakeFolderUploadKeys(file, baseKey, preset, source.transform))
            {
                // Copied from an avatar whose Look already has an upload record.
                file.presets.Add(preset);
                SaveFile(file);
                return preset;
            }
            // Copy the full engine record once. Subsequent scans never overwrite preset edits.
            var data = ShiroTools.OutfitProjectData.GetOutfit(preset.avatarRootName, preset.outfitName);
            if (sourceData != null) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(sourceData), data);
            data.name = preset.outfitName;
            var sourceAvatar = ShiroTools.OutfitProjectData.GetAvatar(baseName);
            var targetAvatar = ShiroTools.OutfitProjectData.GetAvatar(preset.avatarRootName);
            targetAvatar.itemDefaults = new List<string>(sourceAvatar.itemDefaults ?? new List<string>());
            targetAvatar.itemDefaultsDecided = new List<string>(sourceAvatar.itemDefaultsDecided ?? new List<string>());
            ShiroTools.OutfitProjectData.Save();
            file.presets.Add(preset);
            SaveFile(file);
            return preset;
        }

        internal static PresetSaveResult DeletePreset(string id)
        {
            string baseKey, baseName;
            CurrentBase(out baseKey, out baseName);
            var file = CloneFile(LoadFile());
            var preset = file.presets.FirstOrDefault(p => p != null && p.id == id && p.baseKey == baseKey);
            if (preset == null)
                return new PresetSaveResult { message = WardrobeStrings.T("preset.notfound") };
            file.presets.Remove(preset);
            file.assignments.RemoveAll(a => a != null && a.target == id);
            SaveFile(file);
            OutfitToggleGenerator.SyncPresetSelection(AvatarWardrobeServer.SceneAvatar);
            OutfitToggleGenerator.SyncMenuGroups(AvatarWardrobeServer.SceneAvatar);
            return new PresetSaveResult { ok = true, preset = preset };
        }

        // Overwrites any previous assignment for the guid. Assigning a
        // variant to a preset evicts its same-family siblings from that
        // preset (one variant per family per avatar). Common is shared and
        // never evicts.
        internal static void SetAssignment(string guid, string baseKey, string target)
        {
            if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(baseKey)) return;
            var file = CloneFile(LoadFile());
            if (!string.IsNullOrEmpty(target) && target != CommonTarget &&
                !file.presets.Any(p => p != null && p.id == target && p.baseKey == baseKey))
                throw new InvalidOperationException(WardrobeStrings.T("preset.notfound"));
            if (!string.IsNullOrEmpty(target) && file.assignments.Any(a => a.guid == guid && a.baseKey == baseKey && a.target == target)) return;
            var owners = new HashSet<string>(PrefabInstances(AvatarWardrobeServer.SceneAvatar, guid)
                .Select(item => ItemPreset(item, AvatarWardrobeServer.SceneAvatar)));
            file.assignments.RemoveAll(a => a != null && a.guid == guid && a.baseKey == baseKey &&
                (string.IsNullOrEmpty(target) || !owners.Contains(a.target)));
            if (!string.IsNullOrEmpty(target))
            {
                if (target != CommonTarget && owners.Contains(CommonTarget) &&
                    !file.assignments.Any(a => a.baseKey == baseKey && a.guid == guid && a.target == CommonTarget))
                    file.assignments.Add(new WardrobePresetAssignment { guid = guid, baseKey = baseKey, target = CommonTarget });
                file.assignments.Add(new WardrobePresetAssignment
                {
                    guid = guid,
                    baseKey = baseKey,
                    target = target,
                });
                if (!string.Equals(target, CommonTarget, StringComparison.Ordinal))
                    EvictSiblings(file, guid, baseKey, target);
            }
            SaveFile(file);
        }

        private static void EvictSiblings(PresetFile file, string guid, string baseKey, string presetId)
        {
            try
            {
                foreach (var family in AvatarWardrobeCatalog.Families())
                {
                    if (family == null || family.variants == null) continue;
                    if (!family.variants.Any(v => v != null && v.guid == guid)) continue;
                    var doomed = new HashSet<string>(family.variants
                        .Where(v => v != null && v.guid != guid)
                        .Select(v => v.guid));
                    // Variants explicitly managed by a menu group may coexist in one preset.
                    var grouped = new HashSet<string>();
                    var preset = file.presets.FirstOrDefault(p => p.id == presetId);
                    var avatar = AvatarWardrobeServer.SceneAvatar;
                    foreach (var group in preset?.menuGroups ?? new List<MenuGroup>())
                        foreach (var path in group.paths)
                        {
                            var item = avatar != null ? avatar.transform.Find(path) : null;
                            if (item != null) grouped.Add(AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject)));
                        }
                    file.assignments.RemoveAll(a => a != null && a.baseKey == baseKey &&
                        a.target == presetId && doomed.Contains(a.guid) && !grouped.Contains(a.guid));
                    return;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Avatar Wardrobe sibling eviction failed: " + exception.Message);
            }
        }

        private static string UniqueId(PresetFile file)
        {
            var taken = new HashSet<string>(file.presets.Where(p => p != null).Select(p => p.id));
            for (;;)
            {
                var candidate = Guid.NewGuid().ToString("N").Substring(0, 6);
                if (!taken.Contains(candidate)) return candidate;
            }
        }

        private static string UniqueName(PresetFile file, string baseKey, string want, string selfId)
        {
            var taken = new HashSet<string>(file.presets
                .Where(p => p != null && p.baseKey == baseKey && p.id != selfId)
                .Select(p => p.name ?? string.Empty), StringComparer.OrdinalIgnoreCase);
            if (!taken.Contains(want)) return want;
            for (var suffix = 2; ; suffix++)
            {
                var candidate = want + " (" + suffix + ")";
                if (!taken.Contains(candidate)) return candidate;
            }
        }

        private static PresetFile cachedFile;
        private static DateTime cachedStamp;
        private static long cachedLength;
        private static double nextStat;

        // Identity of the loaded preset settings; changes whenever they are reloaded or saved.
        internal static object FileSnapshot => LoadFile();

        private static PresetFile CloneFile(PresetFile file)
        {
            return JsonUtility.FromJson<PresetFile>(JsonUtility.ToJson(file));
        }

        private static PresetFile LoadFile()
        {
            // Called per variant when building the list. Stat at most once per second,
            // and never reparse unchanged settings thousands of times per query.
            if (cachedFile != null && EditorApplication.timeSinceStartup < nextStat) return cachedFile;
            var info = new FileInfo(PresetFilePath);
            if (cachedFile != null && (info.Exists ? info.LastWriteTimeUtc : DateTime.MinValue) == cachedStamp &&
                (info.Exists ? info.Length : 0) == cachedLength && (info.Exists || !File.Exists(PresetFilePath + ".bak")))
            { nextStat = EditorApplication.timeSinceStartup + 1; return cachedFile; }
            var json = WardrobeAtomicFile.ReadRecoverableText(PresetFilePath, text => ParseFile(text));
            var parsed = json == null ? new PresetFile() : ParseFile(json);
            info.Refresh();
            cachedFile = parsed;
            cachedStamp = info.Exists ? info.LastWriteTimeUtc : DateTime.MinValue;
            cachedLength = info.Exists ? info.Length : 0;
            nextStat = EditorApplication.timeSinceStartup + 1;
            return cachedFile;
        }

        private static PresetFile ParseFile(string json)
        {
            if (Newtonsoft.Json.Linq.JObject.Parse(json)["presets"]?.Type != Newtonsoft.Json.Linq.JTokenType.Array)
                throw new InvalidDataException("Missing wardrobe presets collection.");
            var parsed = JsonUtility.FromJson<PresetFile>(json);
            if (parsed == null) throw new InvalidDataException("Could not read wardrobe presets. Restore the file before editing it.");
            if (parsed.presets == null) parsed.presets = new List<WardrobePreset>();
            if (parsed.commonPresets == null) parsed.commonPresets = new List<WardrobePreset>();
            if (parsed.assignments == null) parsed.assignments = new List<WardrobePresetAssignment>();
            if (parsed.identities == null) parsed.identities = new List<IdentityRecord>();
            parsed.identities.RemoveAll(r => r == null || string.IsNullOrEmpty(r.id) || string.IsNullOrEmpty(r.baseKey));
            if (parsed.presets.Any(p => p == null || string.IsNullOrEmpty(p.id) || string.IsNullOrEmpty(p.baseKey)) ||
                parsed.commonPresets.Any(p => p == null) || parsed.assignments.Any(a => a == null))
                throw new InvalidDataException("Invalid wardrobe preset records.");
            return parsed;
        }

        private static void SaveFile(PresetFile file)
        {
            var json = JsonUtility.ToJson(file, true);
            ParseFile(json);
            WardrobeAtomicFile.RestoreText(PresetFilePath, json, text => ParseFile(text));
            cachedFile = file;
            var info = new FileInfo(PresetFilePath);
            cachedStamp = info.LastWriteTimeUtc;
            cachedLength = info.Length;
            nextStat = 0;
        }

        internal static string CaptureSettings()
        {
            return WardrobeAtomicFile.ReadRecoverableText(PresetFilePath, text => ParseFile(text));
        }

        internal static void RestoreSettings(string snapshot)
        {
            WardrobeAtomicFile.RestoreText(PresetFilePath, snapshot, text => ParseFile(text));
            cachedFile = null;
            nextStat = 0;
        }
    }
}
