// Keeps Looks with an avatar that is duplicated in the scene. Looks are stored in project settings under
// the avatar's scene object ID, which a duplicate does not inherit. An avatar that has Looks carries a
// WardrobeAvatarIdentity component; Unity copies it with the object, so two avatars sharing one identity
// means one was copied from the other. The copy gets the original's Looks (the same remap the manual
// "copy Looks from another instance" button does) and then its own identity, so it can be copied in turn.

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

        // Stamps avatars that have Looks, then hands the Looks of an original to each of its copies.
        // Returns how many avatars it changed. Idempotent: a second pass finds nothing to do.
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

            var groups = entries.Where(e => e.identity != null && !string.IsNullOrEmpty(e.identity.id))
                .GroupBy(e => e.identity.id).Where(g => g.Count() > 1).ToList();
            foreach (var group in groups)
            {
                var sources = group.Where(e => e.hasLooks).ToList();
                var keeper = sources.Count > 0 ? sources[0] : group.First();
                foreach (var copy in group.Where(e => e != keeper).ToList())
                {
                    // Only an unambiguous original can hand its Looks over; the copy never overwrites its own.
                    if (!copy.hasLooks && sources.Count == 1)
                    {
                        var message = AvatarWardrobeServer.RestoreCopiedLooks(copy.avatar, keeper.avatar);
                        if (string.IsNullOrEmpty(message))
                            Debug.Log("[Avatar Wardrobe] '" + copy.avatar.name + "' is a copy of '" + keeper.avatar.name + "'. Its Looks were copied.");
                        else
                            Debug.LogWarning("[Avatar Wardrobe] '" + copy.avatar.name + "' is a copy of '" + keeper.avatar.name +
                                "' but its Looks were not copied: " + message + " Use Copy Looks from another instance in the upload panel once that is fixed.");
                    }
                    SetIdentity(copy, Guid.NewGuid().ToString("N"));
                    changed++;
                }
            }
            return changed;
        }
    }
}
