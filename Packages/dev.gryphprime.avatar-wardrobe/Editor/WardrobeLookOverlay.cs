// Scene view overlay for Looks: see which one is on, switch to another, take its photo, open the wardrobe page.
// Turn it off or move it like any other overlay (the Scene view's overlay menu, "Looks").

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace OutfitToggleGenerator
{
    [Overlay(typeof(SceneView), Id, "Looks", true)]
    internal sealed class WardrobeLookOverlay : Overlay
    {
        private const string Id = "avatar-wardrobe-looks";
        private Button name, previous, next, photo;
        private Label empty;
        private VisualElement row;
        private string shown;

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement();
            empty = new Label { style = { paddingLeft = 4, paddingRight = 4, paddingTop = 2, paddingBottom = 2 } };
            row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            previous = Icon("tab_prev@2x", "overlay.previous", () => Step(-1));
            name = new Button(OpenMenu) { tooltip = WardrobeStrings.T("overlay.choose") };
            name.style.minWidth = 130; name.style.maxWidth = 220; name.style.height = 22;
            name.style.overflow = Overflow.Hidden; name.style.textOverflow = TextOverflow.Ellipsis;
            next = Icon("tab_next@2x", "overlay.next", () => Step(1));
            photo = Icon("Camera Gizmo", "overlay.photo", TakePhoto);
            foreach (var child in new VisualElement[] { previous, name, next, photo, Icon("d_BuildSettings.Web.Small", "overlay.open", OpenPage) }) row.Add(child);
            root.Add(empty);
            root.Add(row);
            shown = null;
            Refresh();
            root.schedule.Execute(Refresh).Every(400);
            return root;
        }

        private static Button Icon(string icon, string tip, Action click)
        {
            var button = new Button(click) { tooltip = WardrobeStrings.T(tip) };
            button.style.width = 26; button.style.height = 22; button.style.paddingLeft = 3; button.style.paddingRight = 3;
            button.Add(new Image { image = EditorGUIUtility.IconContent(icon).image, scaleMode = ScaleMode.ScaleToFit, style = { flexGrow = 1 } });
            return button;
        }

        private void Refresh()
        {
            string message = null, label = "", key;
            var count = 0;
            try
            {
                if (AvatarWardrobeServer.SceneAvatar == null) message = WardrobeStrings.T("overlay.noavatar");
                else if (!AvatarWardrobeServer.SeparateAvatarUploads) message = WardrobeStrings.T("overlay.oneavatar");
                else
                {
                    var looks = AvatarWardrobeServer.CurrentLooks();
                    count = looks.Count;
                    var current = AvatarWardrobeServer.SelectedLook();
                    label = looks.FirstOrDefault(l => l.id == current)?.name ?? WardrobeStrings.T("overlay.none");
                    if (count == 0) message = WardrobeStrings.T("overlay.empty");
                }
            }
            catch (Exception) { message = ""; }
            key = message + "|" + label + "|" + count;
            if (key == shown) return;
            shown = key;
            empty.text = message ?? "";
            empty.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
            row.style.display = message == null ? DisplayStyle.Flex : DisplayStyle.None;
            name.text = label;
            previous.SetEnabled(count > 1); next.SetEnabled(count > 1);
        }

        private void Notify(string text) => (containerWindow as SceneView)?.ShowNotification(new GUIContent(text), 2.5);

        private void Switch(string id)
        {
            var result = AvatarWardrobeServer.SwitchLook(id);
            if (result.ok != 1) Notify(result.message);
            Refresh();
        }

        private void Step(int by)
        {
            var looks = AvatarWardrobeServer.CurrentLooks();
            if (looks.Count == 0) return;
            var at = looks.FindIndex(l => l.id == AvatarWardrobeServer.SelectedLook());
            Switch(looks[at < 0 ? (by > 0 ? 0 : looks.Count - 1) : (at + by + looks.Count) % looks.Count].id);
        }

        private void OpenMenu()
        {
            var menu = new GenericMenu();
            var current = AvatarWardrobeServer.SelectedLook();
            foreach (var look in AvatarWardrobeServer.CurrentLooks())
            {
                var id = look.id;
                // A slash would open a submenu.
                menu.AddItem(new GUIContent((look.name ?? "").Replace('/', '∕')), id == current, () => Switch(id));
            }
            menu.DropDown(name.worldBound);
        }

        private void TakePhoto()
        {
            var id = AvatarWardrobeServer.SelectedLook();
            if (AvatarWardrobePresets.GetPreset(id) == null) { Notify(WardrobeStrings.T("overlay.choose")); return; }
            var taken = ShiroTools.OutfitBatchUploader.WebPhotoTake(id, null, null);
            Notify(taken.ok == 1 ? WardrobeStrings.T(taken.used == 1 ? "overlay.taken" : "overlay.taken.own") : taken.message);
        }

        private void OpenPage()
        {
            if (AvatarWardrobeServer.Running || AvatarWardrobeServer.Start()) Application.OpenURL(AvatarWardrobeServer.Url + "v2");
            else Notify(WardrobeStrings.T("win.servefail"));
        }
    }
}
