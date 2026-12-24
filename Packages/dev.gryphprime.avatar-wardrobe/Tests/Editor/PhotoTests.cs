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
    // Look photos: albums, retakes, and own pictures that nothing replaces. Needs graphics (no -nographics).
    public sealed class PhotoTests
    {
        private Scene previousScene, scene;
        private VRCAvatarDescriptor previousAvatar, avatar;
        private string folder, settings, uploads;
        private GameObject red, blue;

        [SetUp] public void SetUp()
        {
            previousScene = WardrobeTestSceneFixture.RequireSavedActiveScene();
            previousAvatar = AvatarWardrobeServer.SceneAvatar;
            settings = AvatarWardrobePresets.CaptureSettings();
            uploads = OutfitProjectData.CaptureSettings();
            folder = "Assets/PhotoFixture_" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root = new GameObject("Photo avatar", typeof(Animator), typeof(VRCAvatarDescriptor));
            avatar = root.GetComponent<VRCAvatarDescriptor>();
            avatar.ViewPosition = new Vector3(0f, 1.5f, 0.1f);
            root.transform.position = new Vector3(3f, 0f, 2f);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var outfits = new GameObject("Outfits"); outfits.transform.SetParent(root.transform, false);
            red = Dress(outfits.transform, "Red", Color.red); blue = Dress(outfits.transform, "Blue", Color.blue);
            blue.SetActive(false);
            EditorSceneManager.SaveScene(scene, folder + "/Scene.unity");
            AvatarWardrobeServer.SceneAvatar = avatar;
            AvatarWardrobePresets.CurrentBase(out var owner, out _);
            string Look(string id) => "{\"id\":\"" + id + "\",\"name\":\"" + id + "\",\"baseKey\":\"" + owner + "\",\"avatarRootName\":\"Photo_" + id +
                "\",\"outfitName\":\"" + id + "\",\"scenePath\":\"" + folder + "/" + id + ".unity\",\"legacyPath\":\"Outfits/" + id + "\"}";
            AvatarWardrobePresets.RestoreSettings("{\"presets\":[" + Look("Red") + "," + Look("Blue") + "],\"assignments\":[]}");
        }

        [TearDown] public void TearDown()
        {
            foreach (var id in new[] { "Red", "Blue" })
                foreach (var photo in Photos(id).ToList()) OutfitBatchUploader.WebPhotoUse(id, photo.file, true);
            OutfitBatchUploader.CloseStudio();
            AvatarWardrobeServer.SceneAvatar = previousAvatar;
            if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.DeleteAsset(folder);
            AvatarWardrobePresets.RestoreSettings(settings);
            OutfitProjectData.RestoreSettings(uploads);
        }

        private static GameObject Dress(Transform parent, string name, Color color)
        {
            var holder = new GameObject(name); holder.transform.SetParent(parent, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(holder.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f); body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            body.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = color };
            return holder;
        }

        private static System.Collections.Generic.List<OutfitProjectData.LookPhoto> Photos(string id) => OutfitProjectData.GetOutfit("Photo_" + id, id).thumb.photos;
        private static OutfitProjectData.ThumbSettings Thumb(string id) => OutfitProjectData.GetOutfit("Photo_" + id, id).thumb;

        private static Color Center(byte[] image, float x = 0.5f, float y = 0.6f)
        {
            var tex = new Texture2D(2, 2);
            try { Assert.IsTrue(tex.LoadImage(image)); return tex.GetPixel((int)(x * tex.width), (int)((1f - y) * tex.height)); }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        private static byte[] Own()
        {
            var tex = new Texture2D(40, 30);
            try { tex.SetPixels(Enumerable.Repeat(Color.green, 1200).ToArray()); tex.Apply(); return tex.EncodeToPNG(); }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        [Test] public void AHiddenLookIsPhotographedWithoutTouchingTheScene()
        {
            var shot = OutfitBatchUploader.WebLookShot("Blue", null, 480, true);
            var center = Center(shot);
            Assert.Greater(center.b, 0.6f); Assert.Less(center.r, 0.4f, "The other Look is not in the picture.");
            Assert.IsTrue(red.activeSelf); Assert.IsFalse(blue.activeSelf);
            Assert.IsFalse(scene.isDirty);
        }

        [Test] public void TheBackgroundIsTheOneChosen()
        {
            var shot = OutfitBatchUploader.WebLookShot("Red", "{\"bg\":\"gradient\",\"color\":\"#00FF00\",\"color2\":\"#0000FF\",\"zoom\":0.6}", 480, true);
            var top = Center(shot, 0.02f, 0.03f); var bottom = Center(shot, 0.02f, 0.97f);
            Assert.Greater(top.g, 0.8f); Assert.Less(top.b, 0.3f);
            Assert.Greater(bottom.b, 0.8f); Assert.Less(bottom.g, 0.3f);
        }

        [Test] public void ATakenPhotoIsKeptAndSentWithTheNextUpload()
        {
            var taken = OutfitBatchUploader.WebPhotoTake("Red", null, null);
            Assert.AreEqual(1, taken.ok, taken.message); Assert.AreEqual(1, taken.used);
            var thumb = Thumb("Red");
            Assert.AreEqual("image", thumb.source); Assert.AreEqual("always", thumb.update); Assert.AreEqual(taken.file, thumb.original);
            Assert.IsTrue(File.Exists(Path.Combine(OutfitBatchUploader.ThumbStoreDir, taken.file)));
            OutfitProjectData.RestoreSettings(OutfitProjectData.CaptureSettings());
            Assert.AreEqual(1, Photos("Red").Count, "The album survives a reload.");
        }

        [Test] public void AnOwnPictureIsNeverReplaced()
        {
            var own = OutfitBatchUploader.WebPhotoAdd("Red", Own(), false);
            Assert.AreEqual(1, own.ok, own.message);
            var taken = OutfitBatchUploader.WebPhotoTake("Red", null, null);
            Assert.AreEqual(1, taken.ok, taken.message); Assert.AreEqual(0, taken.used);
            Assert.AreEqual(own.file, Thumb("Red").original);
            Assert.AreEqual(2, Photos("Red").Count);
            Assert.AreEqual(0, OutfitBatchUploader.WebPhotoTake("Red", null, own.file).ok, "Retake refuses an own picture.");
            Assert.IsTrue(File.Exists(Path.Combine(OutfitBatchUploader.ThumbStoreDir, own.file)));
            Assert.AreEqual(1, OutfitBatchUploader.WebPhotoUse("Red", taken.file, false).ok);
            Assert.AreEqual(taken.file, Thumb("Red").original);
            Assert.AreEqual(2, Photos("Red").Count, "Switching away keeps the own picture.");
        }

        [Test] public void APictureFromBeforeAlbumsCountsAsTheUsersOwn()
        {
            var thumb = Thumb("Red");
            thumb.source = "image"; thumb.original = OutfitBatchUploader.StoreThumbOriginal(Own());
            OutfitProjectData.Save();
            var before = thumb.original;
            var taken = OutfitBatchUploader.WebPhotoTake("Red", null, null);
            Assert.AreEqual(0, taken.used);
            Assert.AreEqual(before, Thumb("Red").original);
            Assert.IsTrue(Photos("Red").Single(p => p.file == before).own);
        }

        [Test] public void RetakeReplacesOnlyThatPhotoAndKeepsItsSettings()
        {
            var first = OutfitBatchUploader.WebPhotoTake("Red", "{\"framing\":\"face\",\"yaw\":25}", null);
            var second = OutfitBatchUploader.WebPhotoTake("Red", "{\"framing\":\"body\"}", null);
            var again = OutfitBatchUploader.WebPhotoTake("Red", null, first.file);
            Assert.AreEqual(1, again.ok, again.message);
            Assert.AreEqual(new[] { again.file, second.file }, Photos("Red").Select(p => p.file).ToArray());
            Assert.AreEqual("face", Photos("Red")[0].studio.framing); Assert.AreEqual(25f, Photos("Red")[0].studio.yaw);
            Assert.AreEqual(second.file, Thumb("Red").original, "The photo in use stays in use.");
            Assert.IsFalse(File.Exists(Path.Combine(OutfitBatchUploader.ThumbStoreDir, first.file)));
        }

        [Test] public void RemovingTheUsedPhotoFallsBackToTheNewestKeptOne()
        {
            var first = OutfitBatchUploader.WebPhotoTake("Red", null, null);
            var second = OutfitBatchUploader.WebPhotoTake("Red", null, null);
            Assert.AreEqual(1, OutfitBatchUploader.WebPhotoUse("Red", second.file, true).ok);
            Assert.AreEqual(first.file, Thumb("Red").original);
            Assert.AreEqual(1, OutfitBatchUploader.WebPhotoUse("Red", first.file, true).ok);
            Assert.IsTrue(OutfitBatchUploader.EffectiveThumb(OutfitProjectData.GetOutfit("Photo_Red", "Red")).inherited);
        }

        [Test] public void AFreshPhotoOnEveryUploadUsesTheSavedSettings()
        {
            Assert.AreEqual(1, OutfitBatchUploader.WebStudioSave("Red", "{\"bg\":\"color\",\"color\":\"#00FF00\"}", "1").ok);
            var data = OutfitProjectData.GetOutfit("Photo_Red", "Red");
            var path = OutfitBatchUploader.ResolveUploadThumbnail(avatar.gameObject, data, "Red", false, "avtr_x", Color.black, out var hash);
            Assert.IsNotNull(path); Assert.IsNotNull(hash);
            try { Assert.Greater(Center(File.ReadAllBytes(path), 0.02f, 0.03f).g, 0.8f); }
            finally { File.Delete(path); }
            OutfitBatchUploader.WebPhotoTake("Red", null, null);
            Assert.AreEqual(1, OutfitBatchUploader.WebStudioSave("Red", "", "1").ok);
            Assert.AreEqual("auto", Thumb("Red").source);
            Assert.AreEqual(1, OutfitBatchUploader.WebStudioSave("Red", "", "0").ok);
            Assert.AreEqual("image", Thumb("Red").source);
        }

        [Test] public void DressingAHiddenLookShowsIt()
        {
            AvatarWardrobePresets.ShowInUnity("Blue", avatar, false);
            Assert.IsTrue(blue.activeSelf); Assert.IsFalse(red.activeSelf);
            Assert.AreEqual(1, AvatarWardrobeServer.SwitchLook("Red").ok);
            Assert.IsTrue(red.activeSelf); Assert.IsFalse(blue.activeSelf);
            Assert.AreEqual("Red", AvatarWardrobeServer.SelectedLook());
        }
    }
}
