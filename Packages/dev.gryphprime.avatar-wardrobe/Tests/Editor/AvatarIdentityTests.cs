using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ShiroTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;

namespace OutfitToggleGenerator
{
    // A duplicated avatar keeps the original's Looks, then gets an identity of its own.
    public sealed class AvatarIdentityTests
    {
        private Scene previousScene, scene;
        private VRCAvatarDescriptor previousAvatar, avatar;
        private string folder, settings, uploads, owner;

        [SetUp] public void SetUp()
        {
            previousScene = WardrobeTestSceneFixture.RequireSavedActiveScene();
            previousAvatar = AvatarWardrobeServer.SceneAvatar;
            settings = AvatarWardrobePresets.CaptureSettings();
            uploads = OutfitProjectData.CaptureSettings();
            folder = "Assets/AvatarIdentityFixture_" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var source = new GameObject("Identity avatar", typeof(Animator), typeof(VRCAvatarDescriptor));
            SceneManager.MoveGameObjectToScene(source, scene);
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, folder + "/Avatar.prefab");
            UnityEngine.Object.DestroyImmediate(source);
            avatar = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<VRCAvatarDescriptor>();
            EditorSceneManager.SaveScene(scene, folder + "/Scene.unity");
            AvatarWardrobeServer.SceneAvatar = avatar;
            AvatarWardrobePresets.CurrentBase(out owner, out _);
        }

        [TearDown] public void TearDown()
        {
            AvatarWardrobeServer.SceneAvatar = previousAvatar;
            if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
            var loaded = SceneManager.GetSceneByPath(folder + "/Scene.unity");
            if (loaded.IsValid()) EditorSceneManager.CloseScene(loaded, true);
            AssetDatabase.DeleteAsset(folder);
            AvatarWardrobePresets.RestoreSettings(settings);
            OutfitProjectData.RestoreSettings(uploads);
        }

        private void GiveLooks() => AvatarWardrobePresets.RestoreSettings(
            "{\"presets\":[{\"id\":\"first\",\"name\":\"First\",\"baseKey\":\"" + owner + "\"}],\"assignments\":[]}");

        private VRCAvatarDescriptor Duplicate()
        {
            var copy = UnityEngine.Object.Instantiate(avatar.gameObject);
            SceneManager.MoveGameObjectToScene(copy, scene);
            return copy.GetComponent<VRCAvatarDescriptor>();
        }

        [Test] public void AvatarWithLooksIsStampedOnce()
        {
            GiveLooks();
            AvatarWardrobePresets.ReconcileIdentities();
            var id = avatar.GetComponent<WardrobeAvatarIdentity>().id;
            Assert.IsNotEmpty(id);
            Assert.AreEqual(0, AvatarWardrobePresets.ReconcileIdentities());
            Assert.AreEqual(id, avatar.GetComponent<WardrobeAvatarIdentity>().id);
        }

        [Test] public void AvatarWithoutLooksIsNotStamped()
        {
            AvatarWardrobePresets.ReconcileIdentities();
            Assert.IsNull(avatar.GetComponent<WardrobeAvatarIdentity>());
        }

        [Test] public void DuplicateReceivesLooksAndItsOwnIdentity()
        {
            GiveLooks();
            AvatarWardrobePresets.ReconcileIdentities();
            var originalId = avatar.GetComponent<WardrobeAvatarIdentity>().id;
            var copy = Duplicate();
            Assert.AreEqual(originalId, copy.GetComponent<WardrobeAvatarIdentity>().id);

            AvatarWardrobePresets.ReconcileIdentities();

            Assert.AreEqual(originalId, avatar.GetComponent<WardrobeAvatarIdentity>().id);
            Assert.AreNotEqual(originalId, copy.GetComponent<WardrobeAvatarIdentity>().id);
            Assert.AreEqual(1, AvatarWardrobePresets.LooksOf(avatar).Count);
            var copied = AvatarWardrobePresets.LooksOf(copy);
            Assert.AreEqual(1, copied.Count);
            Assert.AreEqual("First", copied[0].name);
            Assert.AreNotEqual("first", copied[0].id);
        }

        [Test] public void DuplicateThatAlreadyHasLooksKeepsThem()
        {
            GiveLooks();
            AvatarWardrobePresets.ReconcileIdentities();
            var copy = Duplicate();
            AvatarWardrobeServer.SceneAvatar = copy;
            AvatarWardrobePresets.CurrentBase(out var copyKey, out _);
            AvatarWardrobeServer.SceneAvatar = avatar;
            AvatarWardrobePresets.RestoreSettings(
                "{\"presets\":[{\"id\":\"first\",\"name\":\"First\",\"baseKey\":\"" + owner + "\"}," +
                "{\"id\":\"mine\",\"name\":\"Mine\",\"baseKey\":\"" + copyKey + "\"}],\"assignments\":[]}");

            AvatarWardrobePresets.ReconcileIdentities();

            var looks = AvatarWardrobePresets.LooksOf(copy);
            Assert.AreEqual(1, looks.Count);
            Assert.AreEqual("Mine", looks[0].name);
            Assert.AreNotEqual(avatar.GetComponent<WardrobeAvatarIdentity>().id, copy.GetComponent<WardrobeAvatarIdentity>().id);
        }

        [Test] public void CopyClaimsLooksWhenTheOriginalIsNoLongerLoaded()
        {
            GiveLooks();
            AvatarWardrobePresets.ReconcileIdentities();
            var copy = Duplicate();
            UnityEngine.Object.DestroyImmediate(avatar.gameObject);

            AvatarWardrobePresets.ReconcileIdentities();

            var copied = AvatarWardrobePresets.LooksOf(copy);
            Assert.AreEqual(1, copied.Count);
            Assert.AreEqual("First", copied[0].name);
        }

        [Test] public void DuplicateInAnotherSceneReceivesLooks()
        {
            GiveLooks();
            AvatarWardrobePresets.ReconcileIdentities();
            var other = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var copy = Duplicate();
                SceneManager.MoveGameObjectToScene(copy.gameObject, other);

                AvatarWardrobePresets.ReconcileIdentities();

                var copied = AvatarWardrobePresets.LooksOf(copy);
                Assert.AreEqual(1, copied.Count);
                Assert.AreEqual("First", copied[0].name);
                Assert.AreEqual(1, AvatarWardrobePresets.LooksOf(avatar).Count);
            }
            finally { EditorSceneManager.CloseScene(other, true); }
        }

        private Transform MakeFolder(string name)
        {
            var root = avatar.transform.Find("Outfits");
            if (root == null)
            {
                var created = new GameObject("Outfits");
                created.transform.SetParent(avatar.transform, false);
                root = created.transform;
            }
            var folder = new GameObject(name);
            folder.transform.SetParent(root, false);
            return folder.transform;
        }

        private void GiveFolderLook(string folderName) => AvatarWardrobePresets.RestoreSettings(
            "{\"presets\":[{\"id\":\"first\",\"name\":\"First\",\"baseKey\":\"" + owner + "\",\"legacyPath\":\"Outfits/" + folderName + "\"}],\"assignments\":[]}");

        [Test] public void LookStaysWhileItsFolderExists()
        {
            MakeFolder("Coat");
            GiveFolderLook("Coat");
            AvatarWardrobePresets.ReconcileFolders(avatar);
            Assert.AreEqual(1, AvatarWardrobePresets.LooksOf(avatar).Count);
        }

        [Test] public void DeletingTheFolderRemovesTheLook()
        {
            var folder = MakeFolder("Coat");
            GiveFolderLook("Coat");
            UnityEngine.Object.DestroyImmediate(folder.gameObject);

            AvatarWardrobePresets.ReconcileFolders(avatar);

            Assert.AreEqual(0, AvatarWardrobePresets.LooksOf(avatar).Count);
        }

        [Test] public void PuttingTheFolderBackBringsTheLookBack()
        {
            var folder = MakeFolder("Coat");
            GiveFolderLook("Coat");
            UnityEngine.Object.DestroyImmediate(folder.gameObject);
            AvatarWardrobePresets.ReconcileFolders(avatar);

            MakeFolder("Coat");
            AvatarWardrobePresets.ReconcileFolders(avatar);

            var looks = AvatarWardrobePresets.LooksOf(avatar);
            Assert.AreEqual(1, looks.Count);
            Assert.AreEqual("first", looks[0].id);
            Assert.AreEqual("First", looks[0].name);
        }

        [Test] public void FolderWithoutWardrobeItemsIsNotMadeALook()
        {
            MakeFolder("Creator's own folder");
            AvatarWardrobePresets.ReconcileFolders(avatar);
            Assert.AreEqual(0, AvatarWardrobePresets.LooksOf(avatar).Count);
        }

        private const string Uploaded = "avtr_11111111-1111-1111-1111-111111111111";

        // A Look with a folder and an avatar on VRChat.
        private Transform GiveUploadedLook(string folderName = "Coat")
        {
            var made = MakeFolder(folderName);
            AvatarWardrobePresets.RestoreSettings("{\"presets\":[{\"id\":\"first\",\"name\":\"First\",\"baseKey\":\"" + owner +
                "\",\"avatarRootName\":\"Avatar_Wardrobe_first\",\"outfitName\":\"First\",\"scenePath\":\"Assets/Generated/WardrobeUploads/first/Upload.unity\"," +
                "\"legacyPath\":\"Outfits/" + folderName + "\"}],\"assignments\":[]}");
            OutfitProjectData.GetOutfit("Avatar_Wardrobe_first", "First").blueprintId = Uploaded;
            OutfitProjectData.Save();
            AvatarWardrobePresets.ReconcileIdentities();
            return made;
        }

        [Test] public void ACopyInAnotherSceneUpdatesTheSameVRChatAvatar()
        {
            GiveUploadedLook();
            var other = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var copy = Duplicate();
                SceneManager.MoveGameObjectToScene(copy.gameObject, other);
                AvatarWardrobePresets.ReconcileIdentities();

                var look = AvatarWardrobePresets.LooksOf(copy).Single();
                Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
                Assert.AreNotEqual(AvatarWardrobePresets.GetPreset("first").scenePath, look.scenePath, "Each copy stages in a scene of its own.");

                // Uploaded first from the copy: the original updates that avatar too.
                OutfitProjectData.GetOutfit(look.avatarRootName, look.outfitName).blueprintId = Uploaded.Replace('1', '2');
                OutfitProjectData.Save();
                Assert.AreEqual(Uploaded.Replace('1', '2'), AvatarWardrobePresets.GetPresetStatus("first").blueprintId);
            }
            finally { EditorSceneManager.CloseScene(other, true); }
        }

        [Test] public void ACopyOfACopyStillUpdatesTheSameVRChatAvatar()
        {
            GiveUploadedLook();
            var copy = Duplicate();
            AvatarWardrobePresets.ReconcileIdentities();
            UnityEngine.Object.DestroyImmediate(avatar.gameObject);
            var second = UnityEngine.Object.Instantiate(copy.gameObject);
            SceneManager.MoveGameObjectToScene(second, scene);
            AvatarWardrobePresets.ReconcileIdentities();
            var look = AvatarWardrobePresets.LooksOf(second.GetComponent<VRCAvatarDescriptor>()).Single();
            Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
        }

        [Test] public void ADeletedFolderOnTheCopyDoesNotLoseTheOtherLooks()
        {
            GiveUploadedLook();
            var file = AvatarWardrobePresets.CaptureSettings();
            MakeFolder("Dress");
            AvatarWardrobePresets.RestoreSettings(file.Replace("\"presets\": [", "\"presets\": [{\"id\":\"second\",\"name\":\"Second\",\"baseKey\":\"" + owner +
                "\",\"avatarRootName\":\"Avatar_Wardrobe_second\",\"outfitName\":\"Second\",\"legacyPath\":\"Outfits/Dress\"},"));
            Assert.AreEqual(2, AvatarWardrobePresets.LooksOf(avatar).Count);
            var copy = Duplicate();
            UnityEngine.Object.DestroyImmediate(copy.transform.Find("Outfits/Dress").gameObject);
            AvatarWardrobePresets.ReconcileIdentities();
            var look = AvatarWardrobePresets.LooksOf(copy).Single();
            Assert.AreEqual("First", look.name);
            Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
        }

        [Test] public void AnUnpackedCopyKeepsItsLooks()
        {
            GiveUploadedLook();
            var copy = Duplicate();
            Assert.IsEmpty(AvatarWardrobeCatalog.AvatarSourceGuid(copy), "The copy has no prefab to compare.");
            AvatarWardrobePresets.ReconcileIdentities();
            Assert.AreEqual(1, AvatarWardrobePresets.LooksOf(copy).Count);
        }

        [Test] public void TheFolderAloneRemembersItsVRChatAvatar()
        {
            var made = GiveUploadedLook();
            Assert.AreEqual("Avatar_Wardrobe_first", made.GetComponent<WardrobeLookIdentity>().uploadAvatar);
            // Only the folder travels to an avatar Wardrobe has no record of.
            var host = new GameObject("Other avatar", typeof(Animator), typeof(VRCAvatarDescriptor));
            SceneManager.MoveGameObjectToScene(host, scene);
            var moved = UnityEngine.Object.Instantiate(made.gameObject, host.transform);
            moved.name = "Coat";
            EditorSceneManager.SaveScene(scene);
            AvatarWardrobeServer.SceneAvatar = host.GetComponent<VRCAvatarDescriptor>();
            var look = AvatarWardrobePresets.RegisterLegacy(moved, "Coat", null);
            Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
        }

        [Test] public void DuplicatingAFolderOnOneAvatarMakesALookOfItsOwn()
        {
            var made = GiveUploadedLook();
            var twin = UnityEngine.Object.Instantiate(made.gameObject, made.parent);
            twin.name = "Coat 2";
            EditorSceneManager.SaveScene(scene);
            var look = AvatarWardrobePresets.RegisterLegacy(twin, "Outfits/Coat 2", null);
            Assert.IsEmpty(AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
            AvatarWardrobePresets.ReconcileFolders(avatar);
            Assert.AreEqual(look.avatarRootName, twin.GetComponent<WardrobeLookIdentity>().uploadAvatar);
            Assert.AreEqual("Avatar_Wardrobe_first", made.GetComponent<WardrobeLookIdentity>().uploadAvatar);
        }

        // Copies made by earlier versions got upload records of their own.
        [Test] public void AnOlderCopyIsOfferedTheAvatarItWasCopiedFrom()
        {
            GiveUploadedLook();
            var copy = Duplicate();
            AvatarWardrobePresets.ReconcileIdentities();
            var look = AvatarWardrobePresets.LooksOf(copy).Single();
            var file = AvatarWardrobePresets.CaptureSettings();
            const string shared = "\"avatarRootName\": \"Avatar_Wardrobe_first\"";
            var at = file.LastIndexOf(shared, StringComparison.Ordinal);
            file = file.Substring(0, at) + "\"avatarRootName\": \"Avatar_Wardrobe_" + look.id + "\"" + file.Substring(at + shared.Length);
            var unnamed = file.IndexOf("\"baseName\": \"\"", StringComparison.Ordinal);
            AvatarWardrobePresets.RestoreSettings(file.Substring(0, unnamed) + "\"baseName\": \"Identity avatar\"" + file.Substring(unnamed + "\"baseName\": \"\"".Length));
            Assert.IsEmpty(AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
            AvatarWardrobeServer.SceneAvatar = copy;
            Assert.AreEqual(1, AvatarWardrobeServer.LinkLooks(look.id, "suggested").ok);
            Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
        }

        [Test] public void ALookCanLeaveTheSharedAvatarAndJoinItAgain()
        {
            GiveUploadedLook();
            var copy = Duplicate();
            AvatarWardrobePresets.ReconcileIdentities();
            AvatarWardrobeServer.SceneAvatar = copy;
            var look = AvatarWardrobePresets.LooksOf(copy).Single();

            Assert.AreEqual(1, AvatarWardrobeServer.LinkLooks(look.id, "").ok);
            Assert.IsEmpty(AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
            Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus("first").blueprintId);
            var offered = AvatarWardrobePresets.UploadLinks(look.id).Single();
            Assert.AreEqual("first", offered.id);
            Assert.AreEqual(0, offered.suggested, "Separating was the user's choice; it is not undone by a suggestion.");

            Assert.AreEqual(1, AvatarWardrobeServer.LinkLooks(look.id, "first").ok);
            Assert.AreEqual(Uploaded, AvatarWardrobePresets.GetPresetStatus(look.id).blueprintId);
            Assert.AreEqual(AvatarWardrobePresets.GetPreset(look.id).avatarRootName,
                copy.transform.Find("Outfits/Coat").GetComponent<WardrobeLookIdentity>().uploadAvatar);
        }
    }
}
