// Keeps Looks with an avatar that is duplicated in the scene. Looks are stored in project settings under
// the avatar's scene object ID, which a duplicate does not inherit. An avatar that has Looks carries a
// WardrobeAvatarIdentity component; Unity copies it with the object, so an avatar whose identity belongs to
// another avatar is a copy. The original is found among the loaded avatars, in any loaded scene, or else
// through the identity record kept in project settings, so the copy can be made in a scene where the original
// is closed. The copy gets the original's Looks (the same remap the manual "copy Looks from another instance"
// button does) and then its own identity, so it can be copied in turn. Both keep updating the same VRChat avatars
// (AvatarWardrobePresets.UploadLinks.cs).

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace OutfitToggleGenerator
{
    internal static partial class AvatarWardrobePresets
    {
        private sealed class IdentityEntry
        {
            public VRCAvatarDescriptor avatar;
            public string key;
            public bool hasLooks;
            public WardrobeAvatarIdentity identity;
        }

        private static bool identityPassQueued;

        [InitializeOnLoadMethod]
        private static void WatchIdentity()
        {
            EditorApplication.hierarchyChanged += QueueIdentityPass;
            QueueIdentityPass();
        }

        // Hierarchy changes arrive in bursts; one pass after they settle is enough.
        private static void QueueIdentityPass()
        {
            if (identityPassQueued) return;
            identityPassQueued = true;
            EditorApplication.delayCall += () =>
            {
                identityPassQueued = false;
                try { ReconcileIdentities(); }
                catch (Exception error) { Debug.LogWarning("[Avatar Wardrobe] Could not check copied avatars for Looks: " + error.Message); }
            };
        }

        private static List<IdentityEntry> IdentityEntries()
        {
            var file = LoadFile();
            var keysWithLooks = new HashSet<string>(file.presets.Where(p => p != null).Select(p => p.baseKey));
            return AvatarWardrobeServer.SceneTargets().Select(avatar =>
            {
                var key = BaseKeyForAvatar(avatar);
                return new IdentityEntry
                {
                    avatar = avatar,
                    key = key,
                    hasLooks = key != "none" && keysWithLooks.Contains(key),
                    identity = avatar.GetComponent<WardrobeAvatarIdentity>(),
                };
            }).ToList();
        }

        private static void SetIdentity(IdentityEntry entry, string id)
        {
            if (entry.identity == null)
                entry.identity = Undo.AddComponent<WardrobeAvatarIdentity>(entry.avatar.gameObject);
            Undo.RecordObject(entry.identity, "Set wardrobe avatar identity");
            entry.identity.id = id;
            EditorUtility.SetDirty(entry.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(entry.identity);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(entry.avatar.gameObject.scene);
        }

        private static string Describe(VRCAvatarDescriptor avatar) =>
            "'" + avatar.name + "' (" + (string.IsNullOrEmpty(avatar.gameObject.scene.path) ? "unsaved scene" : avatar.gameObject.scene.name) + ")";

        // Stamps avatars that have Looks, hands the Looks of an original to each of its copies, and records which
        // Look owner each identity belongs to. Returns how many avatars it changed. Idempotent.
        internal static int ReconcileIdentities()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return 0;
            if (AvatarWardrobeServer.UploadTargetLocked || ShiroTools.OutfitBatchUploader.BatchActiveNow) return 0;
            var entries = IdentityEntries();
            var changed = 0;
            foreach (var entry in entries.Where(e => e.hasLooks && (e.identity == null || string.IsNullOrEmpty(e.identity.id))))
            {
                SetIdentity(entry, Guid.NewGuid().ToString("N"));
                changed++;
            }

            var loadedKeys = new HashSet<string>(entries.Select(e => e.key));
            var groups = entries.Where(e => e.identity != null && !string.IsNullOrEmpty(e.identity.id))
                .GroupBy(e => e.identity.id).ToList();
            foreach (var group in groups)
            {
                var file = LoadFile();
                var record = file.identities.FirstOrDefault(r => r.id == group.Key);
                // The record's owner when that avatar is not loaded: its Looks are still in project settings.
                var closedOwnerKey = record != null && !loadedKeys.Contains(record.baseKey) && HasNamedPresets(file, record.baseKey) ? record.baseKey : null;
                var owners = group.Where(e => e.hasLooks && (record == null || record.baseKey == e.key || closedOwnerKey == null))
                    .OrderByDescending(e => record != null && record.baseKey == e.key).ToList();
                // The avatar that keeps this identity: the original, or, with nothing to tell them apart, the first.
                var keeper = closedOwnerKey != null ? null : (owners.Count > 0 ? owners[0] : group.First());
                var copies = group.Where(e => e != keeper).ToList();
                if (copies.Count == 0) continue;
                string sourceKey = null, sourceGuid = null, sourceName = null;
                if (keeper != null && keeper.hasLooks && owners.Count == 1)
                {
                    sourceKey = keeper.key;
                    sourceGuid = AvatarWardrobeCatalog.AvatarSourceGuid(keeper.avatar);
                    sourceName = Describe(keeper.avatar);
                }
                else if (keeper == null)
                {
                    sourceKey = closedOwnerKey;
                    sourceGuid = record.sourceGuid;
                    sourceName = "an avatar in a scene that is not open";
                }
                foreach (var copy in copies)
                {
                    // Only an unambiguous original hands its Looks over; a copy never overwrites its own.
                    if (!copy.hasLooks && sourceKey != null)
                    {
                        var message = AvatarWardrobeServer.RestoreCopiedLooks(copy.avatar, sourceKey, sourceGuid);
                        if (string.IsNullOrEmpty(message))
                            Debug.Log("[Avatar Wardrobe] " + Describe(copy.avatar) + " is a copy of " + sourceName + ". Its Looks were copied.");
                        else
                            Debug.LogWarning("[Avatar Wardrobe] " + Describe(copy.avatar) + " is a copy of " + sourceName +
                                " but its Looks were not copied: " + message + " Use Copy Looks from another instance in the upload panel once that is fixed.");
                    }
                    SetIdentity(copy, Guid.NewGuid().ToString("N"));
                    changed++;
                }
            }
            foreach (var entry in IdentityEntries()) changed += ReconcileFolders(entry.avatar);
            RecordIdentities();
            return changed;
        }

        // Remembers which Look owner each identity belongs to (saved scenes only: an unsaved scene's key changes when
        // it is saved), so a copy can claim the Looks later even when the original's scene is closed.
        private static void RecordIdentities()
        {
            var entries = IdentityEntries().Where(e => e.hasLooks && e.identity != null && !string.IsNullOrEmpty(e.identity.id) &&
                e.key.StartsWith("scene-object:", StringComparison.Ordinal)).ToList();
            if (entries.Count == 0) return;
            var file = CloneFile(LoadFile());
            var changed = 0;
            foreach (var entry in entries)
            {
                var guid = AvatarWardrobeCatalog.AvatarSourceGuid(entry.avatar);
                var record = file.identities.FirstOrDefault(r => r.id == entry.identity.id);
                if (record == null) file.identities.Add(record = new IdentityRecord { id = entry.identity.id });
                else if (record.baseKey == entry.key && record.sourceGuid == guid) continue;
                record.baseKey = entry.key;
                record.sourceGuid = guid;
                changed++;
            }
            if (changed > 0) SaveFile(file);
        }
    }
}
