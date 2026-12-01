using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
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
        private string folder, settings, owner;

        [SetUp] public void SetUp()
        {
            previousScene = WardrobeTestSceneFixture.RequireSavedActiveScene();
            previousAvatar = AvatarWardrobeServer.SceneAvatar;
            settings = AvatarWardrobePresets.CaptureSettings();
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
    }
}
