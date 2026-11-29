// ============================================================
//  VRC Preset Batch Uploader — New Preset Setup module
//  (partial class — lives alongside OutfitBatchUploader.cs)
//
//  Adds an "Express / Advanced" one-click setup for presets that
//  do not have a Blueprint ID yet:
//    1. Clears the PipelineManager blueprint ID so the VRChat SDK
//       treats the avatar in the scene as a brand-new avatar.
//    2. Captures / assigns a thumbnail (scene camera with a filled
//       background, or a fixed default image).
//    3. Applies a default description, release status and content
//       warning tags (with optional SPS/DPS auto-detection that
//       adds the "Sexually Suggestive" tag automatically).
//    4. Optionally accepts the auto-fixes the VRChat SDK proposes
//       in its build alerts (best-effort, see TryApplySdkAutoFixes).
//    5. Builds + uploads as a NEW avatar and writes the freshly
//       created Blueprint ID back into the tool automatically.
//
//  Defaults are configured in the "New Preset Setup" section and
//  stored in EditorPrefs so they persist across sessions.
// ============================================================

using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VRC.Core;
using VRC.SDK3A.Editor;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.Api;

namespace ShiroTools
{
    public partial class OutfitBatchUploader
    {
        // ---- The five VRChat content-warning tags (exact SDK strings) ----
        private static readonly string[] CONTENT_TAGS =
            { "content_sex", "content_adult", "content_violence", "content_gore", "content_horror" };

        private static string ContentTagLabel(string tag) => tag switch
        {
            "content_sex"      => "Sexually Suggestive",
            "content_adult"    => "Adult Language and Themes",
            "content_violence" => "Graphic Violence",
            "content_gore"     => "Excessive Gore",
            "content_horror"   => "Extreme Horror",
            _                  => tag
        };

        // ---- Defaults prefs keys ----
        private const string NS_DESC        = "ShiroNewOutfit_DescTemplate";
        private const string NS_NAME        = "ShiroNewOutfit_NameTemplate";
        private const string NS_RELEASE     = "ShiroNewOutfit_Release";          // "private" / "public"
        // Legacy global thumbnail mode; read once as the default Look thumbnail (OutfitThumbnails.cs).
        private const string NS_THUMB_MODE  = "ShiroNewOutfit_ThumbMode";        // "scene" / "sceneview" / "image"
        private const string NS_THUMB_IMG   = "ShiroNewOutfit_ThumbImagePath";   // asset or absolute path
        private const string NS_BG_COLOR    = "ShiroNewOutfit_BgColor";          // html RGBA
        private const string NS_AUTO_SPS    = "ShiroNewOutfit_AutoDetectSps";
        private const string NS_AUTO_FIX    = "ShiroNewOutfit_AutoApplyFixes";
        private const string NS_AUTO_CONSENT = "ShiroNewOutfit_AutoConsent";
        private const string NS_TAG_PREFIX  = "ShiroNewOutfit_Tag_";             // + content tag

        // ---- Express resume (domain-reload-safe) ----
        private const string SESSION_EXPRESS_PENDING = "Shiro_Express_Pending";
        private const string SESSION_EXPRESS_OUTFIT  = "Shiro_Express_Outfit";
        private const string SESSION_EXPRESS_THUMB   = "Shiro_Express_Thumb";
        private const string SESSION_EXPRESS_DESC    = "Shiro_Express_Desc";
        private const string SESSION_EXPRESS_NAME    = "Shiro_Express_Name";
        private const string SESSION_EXPRESS_TAGS    = "Shiro_Express_Tags";
        private const string SESSION_EXPRESS_RELEASE = "Shiro_Express_Release";

        // ---- Runtime defaults (loaded lazily) ----
        private bool   _nsLoaded;
        private string _nsDescTemplate;
        private string _nsNameTemplate;
        private string _nsRelease;
        private Color  _nsBgColor = new Color(0.10f, 0.10f, 0.12f, 1f);
        private bool   _nsAutoSps;
        private bool   _nsAutoFix;
        private bool   _nsAutoConsent;
        private readonly Dictionary<string, bool> _nsTagDefaults = new Dictionary<string, bool>();

        // ---- UI state ----
        private bool _nsSectionExpanded;
        private Vector2 _nsDefaultsScroll;
        private string _nsAdvancedOutfit;           // which preset's advanced panel is open
        private readonly Dictionary<string, AdvancedDraft> _nsDrafts = new Dictionary<string, AdvancedDraft>();

        internal class AdvancedDraft
        {
            public string Name;
            public string Description;
            public string Release = "private";
            public readonly Dictionary<string, bool> Tags = new Dictionary<string, bool>();
        }

        // ============================================================
        //  Defaults persistence
        // ============================================================
        private static string NormalizeUploadRelease(string value)
        {
            return value == "public" || value == "hidden" ? value : "private";
        }

        private void LoadNewSetupDefaults()
        {
            if (_nsLoaded) return;
            _nsLoaded = true;

            _nsDescTemplate   = EditorPrefs.GetString(NS_DESC, "");
            _nsNameTemplate   = EditorPrefs.GetString(NS_NAME, "{outfit}");
            _nsRelease        = NormalizeUploadRelease(EditorPrefs.GetString(NS_RELEASE, "private"));
            _nsAutoSps        = EditorPrefs.GetBool(NS_AUTO_SPS, true);
            _nsAutoFix        = EditorPrefs.GetBool(NS_AUTO_FIX, true);
            _nsAutoConsent    = EditorPrefs.GetBool(NS_AUTO_CONSENT, true);

            string col = EditorPrefs.GetString(NS_BG_COLOR, "1A1A1FFF");
            if (ColorUtility.TryParseHtmlString("#" + col, out var parsed)) _nsBgColor = parsed;

            _nsTagDefaults.Clear();
            foreach (var tag in CONTENT_TAGS)
                _nsTagDefaults[tag] = EditorPrefs.GetBool(NS_TAG_PREFIX + tag, false);
        }

        private void SaveNewSetupDefaults()
        {
            EditorPrefs.SetString(NS_DESC, _nsDescTemplate ?? "");
            EditorPrefs.SetString(NS_NAME, string.IsNullOrWhiteSpace(_nsNameTemplate) ? "{outfit}" : _nsNameTemplate);
            EditorPrefs.SetString(NS_RELEASE, _nsRelease);
            EditorPrefs.SetBool(NS_AUTO_SPS, _nsAutoSps);
            EditorPrefs.SetBool(NS_AUTO_FIX, _nsAutoFix);
            EditorPrefs.SetBool(NS_AUTO_CONSENT, _nsAutoConsent);
            EditorPrefs.SetString(NS_BG_COLOR, ColorUtility.ToHtmlStringRGBA(_nsBgColor));
            foreach (var tag in CONTENT_TAGS)
                EditorPrefs.SetBool(NS_TAG_PREFIX + tag, _nsTagDefaults.TryGetValue(tag, out var b) && b);
        }

        // ============================================================
        //  GUI — drawn from OnGUI via DrawNewOutfitSetupSection()
        // ============================================================
        private void DrawNewOutfitSetupSection(bool standalone = false)
        {
            LoadNewSetupDefaults();

            int newCount = _outfits.Count(o => o.Go != null && string.IsNullOrWhiteSpace(o.BlueprintId));

            if (!standalone)
            {
                _nsSectionExpanded = EditorGUILayout.Foldout(
                    _nsSectionExpanded,
                    newCount > 0
                        ? $"New Preset Defaults  ({newCount} preset(s) need setup — use ⚡/⚙ on each above)"
                        : "New Preset Defaults",
                    true, EditorStyles.foldoutHeader);

                if (!_nsSectionExpanded) return;
            }
            else
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("New Preset Defaults", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (newCount > 0)
                        EditorGUILayout.LabelField($"{newCount} need setup", EditorStyles.miniLabel, GUILayout.Width(92));
                }
            }

            // Keep the complete defaults page usable in short editor windows. Individual
            // nested lists retain their own scroll views; wheel routing is registered so
            // the main preset list's momentum scrolling does not steal this section's input.
            float scrollHeight = Mathf.Clamp(position.height - 220f, 180f, 520f);
            _nsDefaultsScroll = standalone
                ? EditorGUILayout.BeginScrollView(_nsDefaultsScroll, GUILayout.ExpandHeight(true))
                : EditorGUILayout.BeginScrollView(_nsDefaultsScroll, GUILayout.Height(scrollHeight));
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.HelpBox(
                    "These defaults are applied by the ⚡ Express button shown on each preset that has no Blueprint ID yet. " +
                    "Use ⚙ Advanced on an preset to override them per upload.",
                    MessageType.Info);
                DrawDefaultsConfig();
                DrawTextureOptDefaults();
                DrawItemDefaultsConfig();

                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("Backup", EditorStyles.miniBoldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Export settings…", EditorStyles.miniButton))
                        ExportAllSettings();
                    if (GUILayout.Button("Import settings…", EditorStyles.miniButton))
                        ImportAllSettings();
                }
                EditorGUILayout.LabelField(
                    "Exports/imports all per-avatar data (Blueprint IDs, blendshapes, items, FaceEmo, versions) " +
                    "as one JSON file — for backups or moving to another project.",
                    EditorStyles.wordWrappedMiniLabel);
            }
            EditorGUILayout.EndScrollView();
            RegisterNestedScrollRect();
        }

        private void DrawDefaultsConfig()
        {
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField("Avatar name template", EditorStyles.miniBoldLabel);
            _nsNameTemplate = EditorGUILayout.TextField(_nsNameTemplate);
            EditorGUILayout.LabelField("Tokens: {preset}, {avatar} ({outfit} still works)", EditorStyles.miniLabel);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Description template", EditorStyles.miniBoldLabel);
            _nsDescTemplate = EditorGUILayout.TextArea(_nsDescTemplate ?? "", GUILayout.MinHeight(40));

            EditorGUILayout.Space(2);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Release status", GUILayout.Width(110));
                int relIdx = _nsRelease == "public" ? 1 : 0;
                relIdx = EditorGUILayout.Popup(relIdx, new[] { "private", "public" });
                _nsRelease = relIdx == 1 ? "public" : "private";
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Default content warnings", EditorStyles.miniBoldLabel);
            foreach (var tag in CONTENT_TAGS)
            {
                bool cur = _nsTagDefaults.TryGetValue(tag, out var b) && b;
                _nsTagDefaults[tag] = EditorGUILayout.ToggleLeft(ContentTagLabel(tag), cur);
            }
            _nsAutoSps = EditorGUILayout.ToggleLeft(
                "Auto-detect SPS/DPS → add \"Sexually Suggestive\" automatically", _nsAutoSps);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Thumbnail", EditorStyles.miniBoldLabel);
            DrawThumbnailSummary("Default", ThumbPlanLabel(ToPlan(EffectiveThumbDefault(), false)));
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Background", GUILayout.Width(110));
                _nsBgColor = EditorGUILayout.ColorField(_nsBgColor);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(114);
                using (new EditorGUI.DisabledScope(_avatarRoot == null))
                {
                    if (GUILayout.Button("👁 Preview portrait", EditorStyles.miniButton, GUILayout.Width(140)))
                    {
                        string p = CaptureSceneThumbnail();
                        if (p != null) ThumbPreviewWindow.Open(p);
                        else SetStatus("Thumbnail preview failed — see Console.", MessageType.Error);
                    }
                }
            }

            EditorGUILayout.Space(4);
            _nsAutoFix = EditorGUILayout.ToggleLeft(
                "Auto-accept the fixes the VRChat SDK proposes in its alerts (best-effort)", _nsAutoFix);
            _nsAutoConsent = EditorGUILayout.ToggleLeft(
                "Auto-confirm the SDK's copyright/ownership dialog (you still confirm once in this tool)", _nsAutoConsent);

            if (EditorGUI.EndChangeCheck())
                SaveNewSetupDefaults();
        }

        /// <summary>Drawn inside the normal preset row (from DrawOutfitRow) when the preset has no
        /// Blueprint ID yet — gives the Express / Advanced first-time-setup buttons right there.</summary>
        private void DrawInlineNewOutfitButtons(OutfitEntry entry)
        {
            LoadNewSetupDefaults();

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("First-time setup:", GUILayout.Width(96));

                using (new EditorGUI.DisabledScope(_isBatchUploading || _isExpressBusy))
                {
                    var old = GUI.backgroundColor;
                    GUI.backgroundColor = new Color(0.4f, 0.75f, 1f);
                    if (GUILayout.Button("⚡ Express setup", GUILayout.Height(22)))
                        _ = ExpressSetupAsync(entry);
                    GUI.backgroundColor = old;

                    bool advOpen = _nsAdvancedOutfit == entry.Name;
                    if (GUILayout.Button(advOpen ? "⚙ Advanced ▲" : "⚙ Advanced ▼", GUILayout.Width(110), GUILayout.Height(22)))
                    {
                        _nsAdvancedOutfit = advOpen ? null : entry.Name;
                        if (_nsAdvancedOutfit == entry.Name) EnsureDraft(entry);
                    }
                }
            }

            if (_nsAdvancedOutfit == entry.Name)
                DrawAdvancedPanel(entry);
        }

        private void EnsureDraft(OutfitEntry entry)
        {
            if (_nsDrafts.ContainsKey(entry.Name)) return;
            var d = new AdvancedDraft
            {
                Name        = ApplyTokens(_nsNameTemplate, entry),
                Description = ApplyTokens(_nsDescTemplate, entry),
                Release     = _nsRelease
            };
            foreach (var tag in CONTENT_TAGS)
                d.Tags[tag] = _nsTagDefaults.TryGetValue(tag, out var b) && b;
            if (_nsAutoSps && DetectSpsOrDps(entry)) d.Tags["content_sex"] = true;
            _nsDrafts[entry.Name] = d;
        }

        private void DrawAdvancedPanel(OutfitEntry entry)
        {
            if (!_nsDrafts.TryGetValue(entry.Name, out var d)) { EnsureDraft(entry); d = _nsDrafts[entry.Name]; }

            EditorGUILayout.Space(2);
            d.Name        = EditorGUILayout.TextField("Avatar name", d.Name);
            EditorGUILayout.LabelField("Description", EditorStyles.miniBoldLabel);
            d.Description = EditorGUILayout.TextArea(d.Description ?? "", GUILayout.MinHeight(36));

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Release status", GUILayout.Width(110));
                int relIdx = d.Release == "public" ? 1 : 0;
                relIdx = EditorGUILayout.Popup(relIdx, new[] { "private", "public" });
                d.Release = relIdx == 1 ? "public" : "private";
            }

            EditorGUILayout.LabelField("Content warnings", EditorStyles.miniBoldLabel);
            foreach (var tag in CONTENT_TAGS)
                d.Tags[tag] = EditorGUILayout.ToggleLeft(ContentTagLabel(tag),
                    d.Tags.TryGetValue(tag, out var b) && b);

            DrawThumbnailSummary("Thumbnail", ThumbPlanLabel(EffectiveThumb(entry.Data)));

            EditorGUILayout.Space(2);
            using (new EditorGUI.DisabledScope(_isBatchUploading || _isExpressBusy))
            {
                if (GUILayout.Button("Create & Upload as new avatar", GUILayout.Height(26)))
                    _ = ExpressSetupAsync(entry, d);
            }
        }

        // ============================================================
        //  Express / new-avatar creation flow
        // ============================================================
        private bool _isExpressBusy;
        private bool _expressSucceeded;
        private string _expressRemoteId;
        private bool _expressPlaceholderThumb;   // last Express create went up with a placeholder thumbnail
        private bool _expressQuietMode;   // true while the Upload-All gate runs several Express setups (one sound at the end instead of one per preset)

        private async Task ExpressSetupAsync(OutfitEntry entry, AdvancedDraft draft = null, bool skipConfirm = false)
        {
            using var uploadUpdates = UploadUpdatePump.Begin();
            _expressSucceeded = false;
            _expressRemoteId = null;
            _expressPlaceholderThumb = false;
            _expressQuietMode = skipConfirm;
            // Another live instance owns a running batch/express: never touch
            // the shared avatar state or resume record underneath it.
            if ((BatchActiveNow && !_isBatchUploading) ||
                (SessionState.GetBool(SESSION_EXPRESS_PENDING, false) && !_isExpressBusy))
            {
                SetStatus("Another upload is already running in the other uploader view.", MessageType.Warning);
                return;
            }
            if (_avatarRoot == null) { SetStatus("No avatar root selected.", MessageType.Error); return; }
            if (_outfitsParent == null) { SetStatus("No Outfits parent found.", MessageType.Error); return; }

            if (!TryGetWardrobeBuilder(out var builder))
            {
                SetStatus("VRC SDK builder not available — open the VRChat SDK window first.", MessageType.Error);
                return;
            }
            if (!APIUser.IsLoggedIn)
            {
                SetStatus("Not logged in. Open the VRChat SDK Control Panel and log in first.", MessageType.Error);
                return;
            }

            // Activate the target outfit FIRST (this outfit → Untagged, all others → EditorOnly)
            // so SPS/DPS auto-detection and tags reflect exactly what will be uploaded.
            ActivateOutfit(entry);

            // Headless uploads may start before the Defaults UI has ever drawn.
            LoadNewSetupDefaults();
            // Resolve the values to use (Advanced draft overrides defaults)
            string name = draft?.Name ?? ApplyTokens(_nsNameTemplate, entry);
            if (string.IsNullOrWhiteSpace(name)) name = entry.Name;
            string desc = draft?.Description ?? ApplyTokens(_nsDescTemplate, entry);
            string release = NormalizeUploadRelease(draft?.Release ?? _nsRelease);
            var tags = ComputeContentTags(entry, draft);

            // One ownership confirmation (skipped when the batch setup-gate already confirmed)
            bool confirmed = WardrobeHeadless || skipConfirm || EditorUtility.DisplayDialog(
                "Create new avatar",
                $"This will register \"{entry.Name}\" as a BRAND-NEW VRChat avatar:\n\n" +
                $"• Name: {name}\n" +
                $"• Release: {release}\n" +
                $"• Tags: {(tags.Count == 0 ? "none" : string.Join(", ", tags.Select(ContentTagLabel)))}\n\n" +
                "Do you confirm that all content belongs to you and you have the rights to upload it?",
                "Yes, create it", "Cancel");
            if (!confirmed) { SetStatus("New-avatar setup cancelled.", MessageType.Warning); return; }

            _isExpressBusy = true;
            SetStatus($"Setting up new avatar for '{entry.Name}'…", MessageType.Info);
            Repaint();

            try
            {
                // (Preset already activated above so detection/tags matched the upload.)

                // 1b) Optionally optimize this preset's textures (VRAM) before uploading
                MaybeOptimizeDuringExpress(entry);

                // 2) Resolve a thumbnail before clearing the shared PipelineManager state.
                string thumbPath = ResolveThumbnailPath(entry, draft);
                if (string.IsNullOrEmpty(thumbPath))
                {
                    SetStatus("Could not produce a thumbnail — aborting.", MessageType.Error);
                    _isExpressBusy = false;
                    return;
                }

                // 3) Persist the complete resume record BEFORE any operation that may trigger
                // a domain reload (scene save, asset refresh or SDK auto-fix).
                SessionState.SetBool(SESSION_EXPRESS_PENDING, true);
                ClaimResumeOwnership(); // live-owner mark so a second view defers (see OutfitBatchUploader)
                SessionState.SetString(SESSION_EXPRESS_OUTFIT, entry.Name);
                SessionState.SetString(SESSION_EXPRESS_THUMB, thumbPath);
                SessionState.SetString(SESSION_EXPRESS_THUMB_HASH, HashThumbFile(thumbPath) ?? "");
                SessionState.SetString(SESSION_EXPRESS_DESC, desc ?? "");
                SessionState.SetString(SESSION_EXPRESS_NAME, name);
                SessionState.SetString(SESSION_EXPRESS_TAGS, string.Join(";", tags));
                SessionState.SetString(SESSION_EXPRESS_RELEASE, release);

                // 4) Clear the Blueprint ID so the SDK creates a NEW avatar.
                ClearBlueprintId();

                // 5) Save the scene so the SDK sees the changes.
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();

                // 6) Optionally accept SDK auto-fixes (best-effort).
                if (_nsAutoFix)
                {
                    int fixes = TryApplySdkAutoFixes(builder);
                    if (fixes > 0)
                    {
                    SetStatus($"Applied {fixes} SDK auto-fix(es). Refreshing…", MessageType.Info);
                        Repaint();
                        AssetDatabase.Refresh();
                        await Task.Delay(800);
                    }
                }

                await ContinueExpressUploadAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError("[OutfitBatchUploader] Express setup failed: " + ex);
                SetStatus("Express setup failed: " + Truncate(ex.Message, 140), MessageType.Error);
                CleanupTempThumb(SessionState.GetString(SESSION_EXPRESS_THUMB, ""));
                ClearExpressState();
                _isExpressBusy = false;
                Repaint();
            }
        }

        /// <summary>Performs the actual new-avatar build+upload from the resume record,
        /// then writes the freshly created Blueprint ID back into the tool.</summary>
        private async Task ContinueExpressUploadAsync()
        {
            using var uploadUpdates = UploadUpdatePump.Begin();
            if (!SessionState.GetBool(SESSION_EXPRESS_PENDING, false)) { _isExpressBusy = false; return; }

            // Make sure defaults (incl. _nsAutoConsent) are loaded — after a domain reload
            // this runs BEFORE the GUI has drawn once, so they'd otherwise still be unset.
            LoadNewSetupDefaults();

            if (!TryGetWardrobeBuilder(out var builder))
            {
                SetStatus("VRC SDK builder not available.", MessageType.Error); _isExpressBusy = false; return;
            }

            string outfitName = SessionState.GetString(SESSION_EXPRESS_OUTFIT, "");
            string thumbPath  = SessionState.GetString(SESSION_EXPRESS_THUMB, "");
            string desc       = SessionState.GetString(SESSION_EXPRESS_DESC, "");
            string name       = SessionState.GetString(SESSION_EXPRESS_NAME, outfitName);
            string release    = NormalizeUploadRelease(SessionState.GetString(SESSION_EXPRESS_RELEASE, "private"));
            var tags = SessionState.GetString(SESSION_EXPRESS_TAGS, "")
                        .Split(';').Where(s => !string.IsNullOrWhiteSpace(s)).ToList();

            var pm = _avatarRoot != null ? _avatarRoot.GetComponentInChildren<PipelineManager>() : null;
            if (pm == null)
            {
                SetStatus("No PipelineManager on the avatar.", MessageType.Error);
                ClearExpressState(); _isExpressBusy = false; return;
            }

            _isExpressBusy = true;
            SetStatus($"Uploading new avatar '{name}'…", MessageType.Info);
            Repaint();

            var newAvatar = new VRCAvatar
            {
                Name          = name,
                Description   = desc ?? "",
                Tags          = tags,
                ReleaseStatus = release
            };

            // Auto-confirm the SDK's copyright/ownership modal that pops up for a brand-new
            // avatar (its content ID is only reserved mid-upload, so it can't be pre-agreed).
            if (WardrobeHeadless || _nsAutoConsent)
                StartConsentWatcher(_webPresetCancellation?.Token ?? CancellationToken.None);

            string placeholderPath = null;
            // Last SDK upload progress of this attempt. CreateNewAvatar reports the bundle
            // in 0–0.5 and the thumbnail in 0.5–1, so a failure above 0.5 is the thumbnail.
            float uploadProgress = -1f;
            void ResetProgress(object sender, EventArgs args) => uploadProgress = -1f;
            void TrackProgress(object sender, (string status, float percentage) p)
            {
                if (!float.IsNaN(p.percentage)) uploadProgress = p.percentage;
            }
            builder.OnSdkUploadStart += ResetProgress;
            builder.OnSdkUploadProgress += TrackProgress;
            try
            {
                ValidateWardrobeBuildTarget();
                AutoFixUploadTextures(_avatarRoot);
                BeginSdkValidationCapture();
                try
                {
                    try
                    {
                        await builder.BuildAndUpload(_avatarRoot, newAvatar, thumbPath,
                            cancellationToken: _webPresetCancellation?.Token ?? CancellationToken.None);
                    }
                    catch (Exception ex) when (IsThumbnailUploadFailure(ex, uploadProgress))
                    {
                        // VRChat refused the thumbnail (usually its image check) after the bundle
                        // went up. Drop the half-created record and create the avatar again with
                        // a plain placeholder, so one picture doesn't block the whole avatar.
                        Debug.LogWarning("[OutfitBatchUploader] VRChat refused the thumbnail for '" + outfitName +
                                         "'. Retrying with a placeholder thumbnail. " + ex.Message);
                        LogUpload($"WARN  {outfitName} (Express new avatar): thumbnail refused; retrying with a placeholder.");
                        SetStatus($"VRChat refused the thumbnail for '{name}'. Retrying with a placeholder…", MessageType.Warning);
                        Repaint();
                        await DiscardReservedAvatarAsync();
                        LoadNewSetupDefaults();
                        placeholderPath = WritePlaceholderThumbnail(_nsBgColor);
                        var retryAvatar = new VRCAvatar
                        {
                            Name = name, Description = desc ?? "", Tags = tags, ReleaseStatus = release
                        };
                        _sdkValidationErrors.Clear();
                        await builder.BuildAndUpload(_avatarRoot, retryAvatar, placeholderPath,
                            cancellationToken: _webPresetCancellation?.Token ?? CancellationToken.None);
                        _expressPlaceholderThumb = true;
                    }
                }
                finally { EndSdkValidationCapture(); }

                // The SDK writes the new ID onto the PipelineManager after a successful create.
                // On some SDK versions that happens a moment AFTER BuildAndUpload returns,
                // so poll for up to ~5 seconds (and re-resolve the component each try).
                string newId = null;
                for (int i = 0; i < 25 && string.IsNullOrWhiteSpace(newId); i++)
                {
                    var pmNow = _avatarRoot != null ? _avatarRoot.GetComponentInChildren<PipelineManager>() : pm;
                    newId = pmNow != null ? pmNow.blueprintId : null;
                    if (string.IsNullOrWhiteSpace(newId)) await Task.Delay(200);
                }

                if (!string.IsNullOrWhiteSpace(newId))
                {
                    _expressRemoteId = newId;
                    // Persist straight into the project store — works even if the preset list
                    // was rebuilt in the meantime and the UI entry object is stale/gone.
                    var entry = _outfits.FirstOrDefault(o => o.Name == outfitName);
                    var data = entry?.Data ?? (_avatarRoot != null
                        ? OutfitProjectData.GetOutfit(UploadAvatarKey, UploadOutfitKey(outfitName))
                        : null);
                    if (entry != null) entry.BlueprintId = newId;
                    if (data != null)
                    {
                        data.blueprintId = newId;
                        if (_expressPlaceholderThumb)
                        {
                            // VRChat never accepted the rendered picture: don't record it as sent.
                            data.thumbSentHash = HashThumbFile(placeholderPath) ?? "";
                            data.thumbSentBlueprint = newId;
                        }
                        else if (!string.IsNullOrEmpty(thumbPath))
                        {
                            data.thumbSentHash = SessionState.GetString(SESSION_EXPRESS_THUMB_HASH, "");
                            data.thumbSentBlueprint = newId;
                        }
                        OutfitProjectData.MarkUploaded(data, GetCurrentPlatform().ToString());
                        _expressSucceeded = true;
                    }
                    LogUpload($"OK    {outfitName} (Express new avatar{(_expressPlaceholderThumb ? ", placeholder thumbnail" : "")}) → {newId}");
                    if (_expressPlaceholderThumb)
                        SetStatus($"Created '{outfitName}' with a placeholder thumbnail →  {newId}. " +
                                  "VRChat refused the generated one. Pick a new thumbnail and set it to update on upload.",
                                  MessageType.Warning);
                    else
                        SetStatus($"✓ Created new avatar for '{outfitName}'  →  {newId}", MessageType.Info);
                    if (_soundEnabled && !_expressQuietMode) PlayConfirmSound();
                }
                else
                {
                    LogUpload($"WARN   (Express new avatar): upload finished but no Blueprint ID appeared on the PipelineManager.");
                    SetStatus($"Upload finished but no new Blueprint ID was detected. " +
                              "Use the ▾ picker (☁ fetches your avatars) or paste the ID manually.", MessageType.Warning);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("[OutfitBatchUploader] New-avatar upload failed: " + ex);
                string reason = _sdkValidationErrors.Count > 0 ? string.Join(" ", _sdkValidationErrors.Distinct()) : ex.Message;
                LogUpload($"FAIL  {outfitName} (Express new avatar): {reason}");
                SetStatus("New-avatar upload failed: " + Truncate(reason, 240), MessageType.Error);
            }
            finally
            {
                builder.OnSdkUploadStart -= ResetProgress;
                builder.OnSdkUploadProgress -= TrackProgress;
                StopConsentWatcher();
                ClearExpressState();
                _isExpressBusy = false;
                CleanupTempThumb(thumbPath);
                CleanupTempThumb(placeholderPath);
                Repaint();
            }
        }

        /// <summary>True when a new-avatar upload failed while sending the thumbnail
        /// (the bundle had already gone up), not for validation, build or bundle errors.</summary>
        internal static bool IsThumbnailUploadFailure(Exception ex, float lastUploadProgress)
        {
            if (ex == null || lastUploadProgress <= 0.5f) return false;
            if (ex is TaskCanceledException || ex is OperationCanceledException) return false;
            for (var e = ex; e != null; e = e.InnerException)
                if (e is UploadException && (e.Message ?? "").IndexOf("Failed to upload file", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        /// <summary>Deletes the avatar record the SDK reserved for a failed first upload
        /// and clears its ID, so the next BuildAndUpload reserves a fresh one.</summary>
        private async Task DiscardReservedAvatarAsync()
        {
            var pm = _avatarRoot != null ? _avatarRoot.GetComponentInChildren<PipelineManager>() : null;
            string reserved = pm != null ? pm.blueprintId : null;
            if (!string.IsNullOrWhiteSpace(reserved))
            {
                try { await VRCApi.DeleteAvatar(reserved); }
                catch (Exception ex)
                {
                    Debug.LogWarning("[OutfitBatchUploader] Could not delete the unused avatar record " + reserved + ": " + ex.Message);
                }
            }
            ClearBlueprintId();
        }

        // ============================================================
        //  Auto-confirm the SDK copyright/ownership modal
        // ============================================================
        private bool _consentWatcherActive;
        private CancellationToken _consentWatcherCancellation;

        private void StartConsentWatcher(CancellationToken cancellation = default)
        {
            if (_consentWatcherActive)
            {
                _consentWatcherCancellation = cancellation;
                return;
            }
            _consentWatcherActive = true;
            _consentWatcherCancellation = cancellation;
            EditorApplication.update += ConsentWatcherTick;
        }

        private void StopConsentWatcher()
        {
            if (!_consentWatcherActive) return;
            _consentWatcherActive = false;
            _consentWatcherCancellation = default;
            EditorApplication.update -= ConsentWatcherTick;
        }

        private void ConsentWatcherTick()
        {
            // The awaiting upload owns this watcher and releases it in finally.
            // Long builds/API calls must not expire it before the dialog appears.
            if (_consentWatcherCancellation.IsCancellationRequested)
            {
                StopConsentWatcher();
                return;
            }
            try { TryAutoConfirmCopyrightModal(); }
            catch (Exception ex)
            {
                Debug.LogWarning("[OutfitBatchUploader] Auto-consent tick failed: " + ex.Message);
            }
        }

        /// <summary>Finds a visible "copyright / ownership" modal in the SDK panel and clicks its OK button.
        /// Best-effort: relies on SDK UI internals, wrapped so failure is harmless (you click OK yourself).</summary>
        // Single-avatar uploads reuse the exact batch dialog handler without opening
        // a batch window. Disposal bounds confirmation to the user's upload operation.
        internal static IDisposable BeginSceneUploadConsent()
        {
            return new SceneUploadConsentScope();
        }

        private sealed class SceneUploadConsentScope : IDisposable
        {
            private bool disposed;
            internal SceneUploadConsentScope() { EditorApplication.update += Tick; }
            private void Tick()
            {
                try { TryAutoConfirmCopyrightModal(); }
                catch (Exception error) { Debug.LogWarning("Avatar upload consent handler: " + error.Message); }
            }
            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                EditorApplication.update -= Tick;
            }
        }

        private static void TryAutoConfirmCopyrightModal()
        {
            foreach (var panel in Resources.FindObjectsOfTypeAll<VRCSdkControlPanel>())
            {
                if (TryConfirmCopyrightInRoot(panel.rootVisualElement))
                {
                    Debug.Log("[OutfitBatchUploader] Auto-confirmed the SDK copyright/ownership dialog.");
                    return;
                }
            }
        }

        internal static bool TryConfirmCopyrightInRoot(VisualElement root)
        {
            if (root == null) return false;
            foreach (var modal in root.Query<VRC.SDKBase.Editor.Elements.Modal>().ToList())
            {
                // IsOpen is SDK state, unlike resolvedStyle/panel which depend
                // on the docked tab being visible and attached to a UI panel.
                if (!modal.IsOpen || modal.ClassListContains("d-none")) continue;
                if (!string.Equals(modal.Q<Label>("modal-title")?.text,
                    "Copyright ownership agreement", StringComparison.Ordinal)) continue;
                var button = modal.Q<Button>("modal-action-button");
                if (button == null || !button.enabledInHierarchy || button.text != "OK") continue;
                bool confirmed = InvokeButtonClick(button);
                lock (_webJobsLock)
                    if (_webJobs.TryGetValue(_webPresetJob, out var job) && !job.done)
                    {
                        var stage = confirmed ? "Ownership confirmed; preparing build" :
                            "Waiting for SDK ownership confirmation in Unity";
                        if (job.stage != stage) { job.stage = stage; job.lastProgress = DateTime.UtcNow.Ticks; }
                    }
                if (confirmed) return true;
            }
            return false;
        }

        /// <summary>Invokes a UIElements Button's click handlers via its Clickable manipulator.</summary>
        private static bool InvokeButtonClick(Button btn)
        {
            try
            {
                var clickableProp = typeof(Button).GetProperty("clickable",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var clickable = clickableProp?.GetValue(btn);
                if (clickable == null) return false;

                // Clickable.clicked is a field-like event → backing delegate field named "clicked"
                var clickedField = clickable.GetType().GetField("clicked",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (clickedField?.GetValue(clickable) is Action clicked)
                {
                    clicked.Invoke();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[OutfitBatchUploader] Could not invoke modal OK button: " + ex.Message);
            }
            return false;
        }

        private void ClearExpressState()
        {
            SessionState.EraseBool(SESSION_EXPRESS_PENDING);
            SessionState.EraseString(SESSION_EXPRESS_OUTFIT);
            SessionState.EraseString(SESSION_EXPRESS_THUMB);
            SessionState.EraseString(SESSION_EXPRESS_THUMB_HASH);
            SessionState.EraseString(SESSION_EXPRESS_DESC);
            SessionState.EraseString(SESSION_EXPRESS_NAME);
            SessionState.EraseString(SESSION_EXPRESS_TAGS);
            SessionState.EraseString(SESSION_EXPRESS_RELEASE);
        }

        /// <summary>Called from OnEnable (in the main file) to resume a new-avatar upload
        /// if a domain reload interrupted the flow.</summary>
        private void TryResumeExpress()
        {
            if (!SessionState.GetBool(SESSION_EXPRESS_PENDING, false)) return;
            if (SessionState.GetBool(SESSION_BATCH_ACTIVE, false)) return; // batch takes priority
            if (!ClaimResumeOwnership()) return; // single-flight per domain (see OutfitBatchUploader)
            _isExpressBusy = true;
            EditorApplication.update += HandleResumeExpress;
        }

        private void HandleResumeExpress()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!TryGetWardrobeBuilder(out _)) return;
            if (!APIUser.IsLoggedIn) { SetStatus("Waiting for VRChat SDK login…", MessageType.Info); Repaint(); return; }

            EditorApplication.update -= HandleResumeExpress;
            _ = ContinueExpressUploadAsync();
        }

        // ============================================================
        //  Helpers
        // ============================================================
        private void ClearBlueprintId()
        {
            var pm = _avatarRoot.GetComponentInChildren<PipelineManager>();
            if (pm == null) return;
            Undo.RecordObject(pm, "Clear Blueprint ID for new avatar");
            pm.blueprintId = "";
            // Best-effort: reset the "completed setup" flag if it exists on this SDK version
            var f = pm.GetType().GetField("completedSDK3Setup");
            if (f != null && f.FieldType == typeof(bool)) f.SetValue(pm, false);
            EditorUtility.SetDirty(pm);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        private List<string> ComputeContentTags(OutfitEntry entry, AdvancedDraft draft)
        {
            var tags = new List<string>();
            foreach (var tag in CONTENT_TAGS)
            {
                bool on = draft != null
                    ? (draft.Tags.TryGetValue(tag, out var b) && b)
                    : (_nsTagDefaults.TryGetValue(tag, out var d) && d);
                if (on) tags.Add(tag);
            }

            if (draft == null && _nsAutoSps && DetectSpsOrDps(entry) && !tags.Contains("content_sex"))
                tags.Add("content_sex");

            return tags.Distinct().ToList();
        }

        private string ApplyTokens(string template, OutfitEntry entry)
        {
            if (string.IsNullOrEmpty(template)) return "";
            string avatarName = _avatarRoot != null ? _avatarRoot.name : "";
            return template.Replace("{outfit}", entry.Name).Replace("{preset}", entry.Name).Replace("{avatar}", avatarName);
        }

        private static string Truncate(string s, int n) =>
            string.IsNullOrEmpty(s) ? s : (s.Length > n ? s.Substring(0, n) + "…" : s);

        /// <summary>Detects VRChat SPS (VRCFury Haptic Plug/Socket) or DPS markers that will actually
        /// be uploaded for this outfit — i.e. not on an "EditorOnly" (do-not-upload) subtree and not
        /// inside a different preset. Call AFTER the target preset has been activated.</summary>
        private bool DetectSpsOrDps(OutfitEntry target)
        {
            if (_avatarRoot == null) return false;

            // SPS — VRCFury haptic components (internal types, matched by name)
            foreach (var comp in _avatarRoot.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                string tn = comp.GetType().Name;
                if (tn == "VRCFuryHapticSocket" || tn == "VRCFuryHapticPlug" || tn == "VRCFuryHapticTouchReceiver")
                    if (IsUploadRelevant(comp.transform, target))
                    {
                        Debug.Log($"[OutfitBatchUploader] SPS auto-detection: {tn} on '{comp.gameObject.name}' → adding \"Sexually Suggestive\" tag.");
                        return true;
                    }
            }

            // DPS — name heuristic on GameObjects. "dps" only matches as its own word
            // (so e.g. "HandPSprite" or "SoundPS" can't trigger a false positive).
            foreach (var t in _avatarRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                bool hit = n.Contains("penetrator") || n.Contains("orifice") ||
                           System.Text.RegularExpressions.Regex.IsMatch(n, @"(?<![a-z0-9])dps(?![a-z0-9])");
                if (hit && IsUploadRelevant(t, target))
                {
                    Debug.Log($"[OutfitBatchUploader] DPS auto-detection: object name '{t.name}' → adding \"Sexually Suggestive\" tag.");
                    return true;
                }
            }
            return false;
        }

        /// <summary>True if this transform is part of what gets uploaded for the target preset:
        /// not under an EditorOnly tag, and not inside a different outfit.</summary>
        private bool IsUploadRelevant(Transform t, OutfitEntry target)
        {
            if (_outfitsParent != null)
            {
                var owner = DirectChildUnder(_outfitsParent.transform, t);
                if (owner != null)
                    return owner.gameObject == target?.Go && !IsUnderEditorOnlyBelowOwner(t, owner);
            }

            EnsureItemsBuilt();
            if (_itemsParent != null)
            {
                var owner = DirectChildUnder(_itemsParent.transform, t);
                if (owner != null)
                    return target != null && ItemIncludedFor(target.Name, owner.name) &&
                           !IsUnderEditorOnlyBelowOwner(t, owner);
            }

            return !IsUnderEditorOnly(t);
        }

        /// <summary>True if the transform or any ancestor (up to the avatar root) is tagged "EditorOnly".</summary>
        private bool IsUnderEditorOnly(Transform t)
        {
            Transform cur = t;
            Transform rootT = _avatarRoot != null ? _avatarRoot.transform : null;
            while (cur != null)
            {
                if (cur.CompareTag("EditorOnly")) return true;
                if (cur == rootT) break;
                cur = cur.parent;
            }
            return false;
        }

        /// <summary>True if the transform lives inside a sibling preset (a direct child of the
        /// Outfits parent object) that is NOT the target preset. Shared/body objects return false.</summary>
        private bool BelongsToOtherOutfit(Transform t, OutfitEntry target)
        {
            if (_outfitsParent == null || target?.Go == null) return false;
            Transform parentT = _outfitsParent.transform;

            Transform cur = t;
            while (cur != null && cur.parent != parentT)
                cur = cur.parent;

            if (cur == null) return false;          // not under the Outfits parent → shared, keep
            return cur.gameObject != target.Go;     // under a different preset's root
        }

        // ---- Thumbnail ----
        /// <summary>Renders this Look's thumbnail plan (see OutfitThumbnails.cs) for a
        /// new avatar or a manual thumbnail update. Falls back to the portrait when
        /// the Look's camera or image is unavailable. Returns a temp PNG path or null.</summary>
        private string ResolveThumbnailPath(OutfitEntry entry, AdvancedDraft draft)
        {
            LoadNewSetupDefaults();
            string path = RenderThumbnail(_avatarRoot, EffectiveThumb(entry?.Data), _nsBgColor, true, out _, out var warning);
            if (warning != null)
                Debug.LogWarning("[OutfitBatchUploader] Thumbnail for '" + entry?.Name + "': " + warning + " Using the automatic portrait.");
            return path;
        }

        /// <summary>Automatic portrait of the selected avatar as a temp PNG (IMGUI preview).</summary>
        private string CaptureSceneThumbnail()
        {
            try
            {
                var png = RenderPortraitThumbnail(_avatarRoot, _nsBgColor, null);
                string path = Path.Combine(Path.GetTempPath(), "shiro_thumb_" + DateTime.Now.Ticks + ".png");
                File.WriteAllBytes(path, png);
                return path;
            }
            catch (Exception ex)
            {
                Debug.LogError("[OutfitBatchUploader] Thumbnail capture failed: " + ex);
                return null;
            }
        }

        private static string ThumbPlanLabel(ThumbPlan plan)
        {
            string source = plan.source == "camera" ? "Camera" : plan.source == "image" ? "Image" : "Auto";
            return source + (plan.update == "always" ? " · update on upload" : " · keep on re-upload") + (plan.inherited ? " (default)" : "");
        }

        private static void DrawThumbnailSummary(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(110));
                EditorGUILayout.LabelField(value, EditorStyles.miniLabel);
                if (GUILayout.Button("Edit in Wardrobe", EditorStyles.miniButton, GUILayout.Width(110)))
                {
                    if (global::OutfitToggleGenerator.AvatarWardrobeServer.Running || global::OutfitToggleGenerator.AvatarWardrobeServer.Start())
                        Application.OpenURL(global::OutfitToggleGenerator.AvatarWardrobeServer.Url + "v2");
                }
            }
        }

        private static void FrameThumbnailPortrait(Camera camera, GameObject root)
        {
            Bounds bounds = ComputeRenderBounds(root);
            var animator = root.GetComponentInChildren<Animator>();
            var headBone = animator != null && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var descriptor = root.GetComponent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>();
            Vector3 head = headBone != null ? headBone.position :
                descriptor != null && descriptor.ViewPosition.sqrMagnitude > 0.001f
                    ? root.transform.TransformPoint(descriptor.ViewPosition)
                    : new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.85f, bounds.center.z);

            // Use head-to-floor height rather than full renderer width: arms,
            // skirts and props should not pull the camera back to a full-body shot.
            float height = Mathf.Max(0.1f, head.y - bounds.min.y);
            float top = Mathf.Clamp(bounds.max.y, head.y + height * 0.15f, head.y + height * 0.35f);
            float bottom = head.y - height * 0.35f;
            Vector3 center = new Vector3(head.x, (top + bottom) * 0.5f, head.z);
            float halfHeight = (top - bottom) * 0.5f * 1.1f;
            float distance = halfHeight / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 forward = Vector3.ProjectOnPlane(root.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            camera.transform.position = center + forward * distance;
            camera.transform.LookAt(center, Vector3.up);
            camera.farClipPlane = Mathf.Max(camera.farClipPlane, distance + bounds.size.magnitude);
        }

        // Staging scenes are additive and overlap their source avatar. Limit
        // the synchronous camera render to the intended hierarchy without
        // deactivating objects (which would run component lifecycle callbacks).
        internal sealed class ThumbnailIsolationScope : IDisposable
        {
            private readonly List<Renderer> hidden = new List<Renderer>();

            internal ThumbnailIsolationScope(GameObject avatarRoot)
            {
                if (avatarRoot == null) throw new ArgumentNullException(nameof(avatarRoot));
                try
                {
                    foreach (var renderer in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
                    {
                        if (renderer == null || renderer.forceRenderingOff ||
                            renderer.transform.IsChildOf(avatarRoot.transform)) continue;
                        hidden.Add(renderer);
                        renderer.forceRenderingOff = true;
                    }
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                foreach (var renderer in hidden)
                    if (renderer != null) renderer.forceRenderingOff = false;
                hidden.Clear();
            }
        }

        private static Bounds ComputeRenderBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(false)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (renderers.Length == 0)
                return new Bounds(root.transform.position + Vector3.up, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static void CleanupTempThumb(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
                string fullPath = Path.GetFullPath(path);
                string tempRoot = Path.GetFullPath(Path.GetTempPath())
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string parent = Path.GetDirectoryName(fullPath)?.TrimEnd(
                    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string fileName = Path.GetFileName(fullPath);
                if (string.Equals(parent, tempRoot, StringComparison.OrdinalIgnoreCase) &&
                    fileName.StartsWith("shiro_thumb_", StringComparison.Ordinal) &&
                    fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    File.Delete(fullPath);
            }
            catch { /* ignore */ }
        }

        /// <summary>Small window that shows exactly what the captured VRChat thumbnail will look like.</summary>
        internal class ThumbPreviewWindow : EditorWindow
        {
            private Texture2D _tex;
            private string _path;
            private Action _onUpload;   // optional: shown as an "Upload" button (used by the per-preset Thumb update)

            internal static void Open(string pngPath, Action onUpload = null)
            {
                try
                {
                    var bytes = File.ReadAllBytes(pngPath);
                    var tex = new Texture2D(2, 2);
                    if (!tex.LoadImage(bytes)) { DestroyImmediate(tex); return; }

                    var w = GetWindow<ThumbPreviewWindow>(true, "Thumbnail preview");
                    if (w._tex != null) DestroyImmediate(w._tex);
                    CleanupTempThumb(w._path);
                    w._tex = tex;
                    w._path = pngPath;
                    w._onUpload = onUpload;
                    w.minSize = new Vector2(430, 400);
                    w.Show();
                }
                catch (Exception ex)
                {
                    Debug.LogError("[OutfitBatchUploader] Could not open thumbnail preview: " + ex.Message);
                }
            }

            private void OnGUI()
            {
                if (_tex == null) { Close(); return; }

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("This is exactly what the VRChat thumbnail will look like:", EditorStyles.miniBoldLabel);
                EditorGUILayout.Space(2);

                float aspect = (float)_tex.width / _tex.height;
                Rect r = GUILayoutUtility.GetAspectRect(aspect);
                GUI.DrawTexture(r, _tex, ScaleMode.ScaleToFit);

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField(
                    "Not happy? Adjust the Scene view (or the background color) and press Preview again.",
                    EditorStyles.wordWrappedMiniLabel);

                if (_onUpload != null)
                {
                    var old = GUI.backgroundColor;
                    GUI.backgroundColor = new Color(0.4f, 0.75f, 1f);
                    if (GUILayout.Button("⬆ Upload this thumbnail", GUILayout.Height(28)))
                    {
                        var cb = _onUpload;
                        _path = null;      // keep the file — the upload needs it (it cleans up itself)
                        Close();
                        cb();
                        return;
                    }
                    GUI.backgroundColor = old;
                }
                if (GUILayout.Button(_onUpload != null ? "Cancel" : "Close", GUILayout.Height(24))) Close();
            }

            private void OnDestroy()
            {
                if (_tex != null) DestroyImmediate(_tex);
                CleanupTempThumb(_path);
            }
        }

        // ---- SDK auto-fix (best-effort, reflection) ----
        /// <summary>
        /// Walks the SDK builder's internal alert lists (GUIErrors/GUIWarnings) and invokes
        /// each issue's auto-fix action. This relies on SDK internals and is intentionally
        /// defensive: any failure is swallowed and the normal (manual) SDK flow still works.
        /// Returns the number of fixes invoked.
        /// </summary>
        private int TryApplySdkAutoFixes(object builder)
        {
            int applied = 0;
            try
            {
                // The builder instance derives from VRCSdkControlPanelBuilder which holds the dicts.
                Type t = builder.GetType();
                FieldInfo errF = null, warnF = null;
                while (t != null && (errF == null || warnF == null))
                {
                    errF  ??= t.GetField("GUIErrors",   BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    warnF ??= t.GetField("GUIWarnings", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    t = t.BaseType;
                }

                applied += InvokeFixesFromDict(errF?.GetValue(builder));
                applied += InvokeFixesFromDict(warnF?.GetValue(builder));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[OutfitBatchUploader] Auto-fix pass skipped (SDK internals changed?): " + ex.Message);
            }
            return applied;
        }

        private int InvokeFixesFromDict(object dictObj)
        {
            int n = 0;
            if (dictObj is not System.Collections.IDictionary dict) return 0;

            foreach (System.Collections.DictionaryEntry kv in dict)
            {
                if (kv.Value is not System.Collections.IEnumerable list) continue;
                foreach (var issueObj in list)
                {
                    if (issueObj == null) continue;
                    var fixField = issueObj.GetType().GetField("fixThisIssue");
                    if (fixField?.GetValue(issueObj) is Action fix)
                    {
                        try { fix(); n++; }
                        catch (Exception ex)
                        {
                            Debug.LogWarning("[OutfitBatchUploader] An SDK auto-fix threw: " + ex.Message);
                        }
                    }
                }
            }
            return n;
        }
    }
}
