using VRC.SDK3.Avatars.Components;

namespace OutfitToggleGenerator
{
    internal static partial class AvatarWardrobeServer
    {
        // Hands a duplicated avatar the Looks of the avatar it was copied from, as one Undo step. Runs as if the
        // copy were selected, and puts the selection back afterwards. Returns an empty string on success.
        internal static string RestoreCopiedLooks(VRCAvatarDescriptor copy, VRCAvatarDescriptor original)
        {
            var previous = SceneAvatar;
            SceneAvatar = copy;
            try
            {
                AvatarWardrobePresets.PresetCopyResult copied = null;
                var edit = EditAvatar("Copy wardrobe Looks to duplicated avatar", () =>
                {
                    copied = AvatarWardrobePresets.CopyPresets(copy, original);
                    return new ResultDto { ok = copied.ok, message = copied.message };
                }, trackUploadSettingsInUndo: true);
                if (edit.ok != 1) return string.IsNullOrEmpty(edit.message) ? "The copy failed." : edit.message;
                return copied != null && copied.ok == 1 ? "" : (copied?.message ?? "The copy failed.");
            }
            finally { SceneAvatar = previous; }
        }
    }
}
