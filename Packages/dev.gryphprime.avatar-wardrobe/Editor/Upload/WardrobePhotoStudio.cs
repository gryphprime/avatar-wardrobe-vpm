// Takes a Look's photo. The avatar is copied into a preview scene of its own, so posing, lighting and framing never
// touch the user's scene, and the same code renders the live preview, the photo and the shot taken during an upload.
//
// Outfits normally follow the body only after Modular Avatar has merged them at build time. Before a pose is applied
// the copy gets the same treatment cheaply: outfit bones are parented to the body bones they merge into.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;
using StudioSettings = ShiroTools.OutfitProjectData.StudioSettings;

namespace ShiroTools
{
    internal sealed class WardrobePhotoStudio : IDisposable
    {
        internal const string ProxyFolder = "Packages/com.vrchat.avatars/Samples/AV3 Demo Assets/Animation/ProxyAnim/";

        // One arm of a pose. Directions are the avatar's own (x = towards that arm's side, y = up, z = forward) and
        // distances are in arm lengths from the anchor, so a pose fits any proportions.
        internal sealed class Arm
        {
            public string anchor;      // shoulder | head | hips | chest
            public Vector3 wrist, elbow, fingers, palm;
            public string hand;
            public Arm(string anchor, Vector3 wrist, Vector3 elbow, Vector3 fingers, Vector3 palm, string hand)
            { this.anchor = anchor; this.wrist = wrist; this.elbow = elbow; this.fingers = fingers; this.palm = palm; this.hand = hand; }
        }

        internal sealed class Pose
        {
            public string id;
            public Arm right, left;    // null = hanging, as in the standing pose
            public float tilt, nod;    // head, in degrees
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        // The SDK's own emote clips are one-frame placeholders, so apart from standing the poses are defined here.
        internal static readonly Pose[] Poses =
        {
            new Pose { id = "stand" },
            new Pose { id = "hips", right = OnHip, left = OnHip, tilt = -4f },
            new Pose { id = "wave", right = new Arm("shoulder", V(0.34f, 0.42f, 0.3f), V(0.7f, -1f, 0f), V(0.12f, 1f, 0f), V(0f, 0f, 1f), "open"), tilt = 6f },
            new Pose { id = "peace", right = new Arm("head", V(0.36f, -0.04f, 0.3f), V(0.7f, -1f, 0f), V(-0.2f, 1f, 0f), V(0f, 0f, 1f), "peace"), left = OnHip, tilt = 8f },
            new Pose { id = "cheer", right = Up, left = Up, nod = -5f },
            new Pose { id = "paws", right = Paw, left = Paw, tilt = 7f },
            new Pose { id = "shy", right = Clasp, left = Clasp, tilt = 5f, nod = 6f },
            new Pose { id = "think", right = new Arm("head", V(0.1f, -0.26f, 0.32f), V(0.45f, -1f, 0.1f), V(-0.3f, 1f, -0.15f), V(-0.2f, 0f, -1f), "point"),
                left = new Arm("chest", V(-0.1f, -0.42f, 0.36f), V(0.6f, -0.8f, -0.2f), V(-1f, 0.05f, 0.1f), V(0f, 1f, 0f), "relaxed"), tilt = -7f },
            new Pose { id = "salute", right = new Arm("head", V(0.36f, 0.12f, 0.2f), V(1f, -0.35f, 0f), V(-0.85f, 0.5f, 0f), V(0f, -0.6f, 0.8f), "open") },
            new Pose { id = "reach", right = new Arm("shoulder", V(-0.12f, -0.02f, 0.86f), V(0.5f, -1f, 0f), V(0f, 0.15f, 1f), V(-0.2f, 1f, 0f), "open"), tilt = 4f },
        };
        private static Arm OnHip => new Arm("hips", V(0.42f, 0.22f, 0.02f), V(1f, 0.1f, -0.5f), V(-0.35f, -0.45f, 0.75f), V(-1f, 0f, -0.3f), "relaxed");
        private static Arm Up => new Arm("shoulder", V(0.36f, 0.84f, 0.12f), V(1f, -0.4f, 0f), V(0.1f, 1f, 0f), V(-0.2f, 0f, 1f), "open");
        private static Arm Paw => new Arm("head", V(0.2f, -0.24f, 0.4f), V(0.6f, -1f, 0f), V(0f, -0.35f, 1f), V(0f, -1f, -0.35f), "fist");
        private static Arm Clasp => new Arm("hips", V(0.1f, -0.02f, 0.4f), V(1f, 0.2f, -0.5f), V(-0.55f, -0.8f, 0f), V(0f, 0f, -1f), "relaxed");

        internal static readonly (string id, string clip)[] Hands =
        {
            ("relaxed", "proxy_hands_idle"), ("open", "proxy_hands_open"), ("fist", "proxy_hands_fist"), ("peace", "proxy_hands_peace"),
            ("point", "proxy_hands_point"), ("thumbsup", "proxy_hands_thumbs_up"), ("rock", "proxy_hands_rock"), ("gun", "proxy_hands_gun"),
        };
        internal static readonly string[] Framings = { "face", "bust", "body" };
        internal static readonly string[] Lights = { "soft", "studio", "dramatic", "warm", "neon", "scene" };
        internal static readonly string[] Backgrounds = { "color", "gradient", "image" };

        internal static AnimationClip ProxyClip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(ProxyFolder + name + ".anim");

        private Scene scene;
        private readonly GameObject root;
        private readonly Animator animator;
        private readonly Camera camera;
        private readonly GameObject lightRig;
        private readonly GameObject sceneLights;
        private readonly Vector3 homePosition;
        private readonly Quaternion homeRotation;
        private bool bonesMerged;
        private string posed = "";

        private struct Rest { public Transform t; public Vector3 p, s; public Quaternion r; }
        private Rest[] rest;
        private readonly Dictionary<SkinnedMeshRenderer, float[]> restShapes = new Dictionary<SkinnedMeshRenderer, float[]>();

        internal GameObject Root => root;

        /// <param name="source">Avatar to copy. It is never changed.</param>
        /// <param name="prepare">Runs on the copy (with the source) before anything else, for example to drop other Looks.</param>
        internal WardrobePhotoStudio(GameObject source, Action<Transform, Transform> prepare = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            scene = EditorSceneManager.NewPreviewScene();
            try
            {
                // Copied under an inactive parent: no component callbacks run until the copy is trimmed.
                var host = new GameObject("Studio") { hideFlags = HideFlags.HideAndDontSave };
                host.SetActive(false);
                SceneManager.MoveGameObjectToScene(host, scene);
                root = Object.Instantiate(source, host.transform, false);
                root.name = source.name;
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = source.transform.lossyScale;
                prepare?.Invoke(source.transform, root.transform);
                foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t != null && t != root.transform && t.CompareTag("EditorOnly")).ToArray())
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                foreach (var extra in root.GetComponentsInChildren<Camera>(true)) extra.enabled = false;
                // Bone parents are resolved while the copy still has the avatar's own hierarchy.
                merge = CollectMerges(root.transform);
                root.transform.SetParent(null, true);
                root.SetActive(true);
                Object.DestroyImmediate(host);

                homePosition = root.transform.position;
                homeRotation = root.transform.rotation;
                animator = root.GetComponent<Animator>();
                if (animator != null) { animator.runtimeAnimatorController = null; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    skin.updateWhenOffscreen = true;
                    // Several shots can fall in one editor frame; Unity would skin only the first.
                    skin.forceMatrixRecalculationPerRender = true;
                    if (skin.sharedMesh == null) continue;
                    restShapes[skin] = Enumerable.Range(0, skin.sharedMesh.blendShapeCount).Select(skin.GetBlendShapeWeight).ToArray();
                }

                var camGo = Create("Studio camera");
                camera = camGo.AddComponent<Camera>();
                camera.enabled = false;
                camera.scene = scene;
                camera.clearFlags = CameraClearFlags.Depth;
                camera.allowMSAA = false;
                camera.allowHDR = false;
                lightRig = Create("Studio lights");
                sceneLights = Create("Scene lights");
                foreach (var light in Object.FindObjectsOfType<Light>())
                {
                    if (light == null || !light.enabled || light.transform.IsChildOf(source.transform) || light.type == LightType.Area) continue;
                    var copy = Create("Light");
                    copy.transform.SetParent(sceneLights.transform, false);
                    // The copy stands at the origin; keep each light where it is relative to the avatar.
                    copy.transform.SetPositionAndRotation(
                        Quaternion.Inverse(source.transform.rotation) * (light.transform.position - source.transform.position),
                        Quaternion.Inverse(source.transform.rotation) * light.transform.rotation);
                    EditorUtility.CopySerialized(light, copy.AddComponent<Light>());
                }
            }
            catch { Dispose(); throw; }
        }

        private GameObject Create(string name)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        public void Dispose()
        {
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            scene = default;
        }

        internal bool Alive => scene.IsValid() && root != null && camera != null;

        // ============================================================
        //  Pose and expression
        // ============================================================
        private readonly List<(Transform bone, Transform parent, bool snap)> merge;

        private static List<(Transform, Transform, bool)> CollectMerges(Transform root)
        {
            var result = new List<(Transform, Transform, bool)>();
            var claimed = new HashSet<Transform>();
            void Walk(Transform outfit, Transform body, string prefix, string suffix)
            {
                foreach (Transform child in outfit)
                {
                    var name = child.name;
                    if (!name.StartsWith(prefix, StringComparison.Ordinal) || !name.EndsWith(suffix, StringComparison.Ordinal) ||
                        name.Length <= prefix.Length + suffix.Length) continue;
                    var match = body.Find(name.Substring(prefix.Length, name.Length - prefix.Length - suffix.Length));
                    if (match == null || !claimed.Add(child)) continue;
                    result.Add((child, match, false));
                    Walk(child, match, prefix, suffix);
                }
            }
            foreach (var armature in root.GetComponentsInChildren<ModularAvatarMergeArmature>(true))
            {
                var target = armature.mergeTargetObject;
                if (target == null || !target.transform.IsChildOf(root) || !claimed.Add(armature.transform)) continue;
                result.Add((armature.transform, target.transform, false));
                Walk(armature.transform, target.transform, armature.prefix ?? "", armature.suffix ?? "");
            }
            foreach (var proxy in root.GetComponentsInChildren<ModularAvatarBoneProxy>(true))
            {
                var target = proxy.target;
                if (target == null || !target.IsChildOf(root) || target.IsChildOf(proxy.transform) || !claimed.Add(proxy.transform)) continue;
                result.Add((proxy.transform, target, proxy.attachmentMode == BoneProxyAttachmentMode.AsChildAtRoot));
            }
            // Outfits set up with another tool: a skinned bone with exactly the name of a body bone goes with it.
            var animator = root.GetComponent<Animator>();
            var hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (hips == null) return result;
            var body = new Dictionary<string, Transform>();
            foreach (var bone in hips.GetComponentsInChildren<Transform>(true)) if (!body.ContainsKey(bone.name)) body[bone.name] = bone;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var bone in skin.bones)
                    if (bone != null && !bone.IsChildOf(hips) && body.TryGetValue(bone.name, out var match) && claimed.Add(bone))
                        result.Add((bone, match, false));
            return result;
        }

        private void MergeBones()
        {
            if (bonesMerged) return;
            bonesMerged = true;
            foreach (var (bone, parent, snap) in merge)
            {
                if (bone == null || parent == null || parent.IsChildOf(bone)) continue;
                bone.SetParent(parent, true);
                if (snap) { bone.localPosition = Vector3.zero; bone.localRotation = Quaternion.identity; }
            }
            rest = root.GetComponentsInChildren<Transform>(true)
                .Select(t => new Rest { t = t, p = t.localPosition, r = t.localRotation, s = t.localScale }).ToArray();
        }

        private void RestorePose()
        {
            if (rest == null) return;
            foreach (var item in rest)
            {
                if (item.t == null) continue;
                item.t.localPosition = item.p; item.t.localRotation = item.r; item.t.localScale = item.s;
            }
        }

        internal static AnimationClip LoadClip(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("clip:", StringComparison.Ordinal)) return null;
            var parts = id.Split(':');
            var path = parts.Length < 3 ? "" : AssetDatabase.GUIDToAssetPath(parts[1]);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out _, out long file) && file.ToString() == parts[2]);
        }

        internal static string ClipId(AnimationClip clip) =>
            clip != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out var guid, out long file) ? "clip:" + guid + ":" + file : "";

        private void Sample(AnimationClip clip, float time)
        {
            clip.SampleAnimation(root, Mathf.Clamp01(time) * clip.length);
            // Clips that travel move the root; the photo keeps the avatar in its place.
            root.transform.SetPositionAndRotation(homePosition, homeRotation);
        }

        private void ApplyPose(StudioSettings s)
        {
            var key = s.pose + "|" + s.poseTime.ToString("R") + "|" + s.hands;
            if (key == posed) return;
            posed = key;
            var human = animator != null && animator.isHuman && animator.avatar != null;
            var pose = human ? Poses.FirstOrDefault(p => p.id == s.pose) : null;
            var clip = pose != null ? ProxyClip("proxy_stand_still") : LoadClip(s.pose);
            if (!human && clip != null && clip.humanMotion) clip = null;
            // "" lets the pose choose the fingers; a pose from the scene or a clip then keeps its own.
            string Hand(Arm arm) => !string.IsNullOrEmpty(s.hands) ? s.hands : pose == null ? "" : arm?.hand ?? "relaxed";
            var rightHand = human ? HandClip(Hand(pose?.right)) : null;
            var leftHand = human ? HandClip(Hand(pose?.left)) : null;
            if (clip == null && rightHand == null && leftHand == null) { RestorePose(); return; }
            MergeBones();
            RestorePose();
            if (clip != null) Sample(clip, Mathf.Max(0f, s.poseTime));
            if (rightHand != null || leftHand != null) ApplyFingers(leftHand, rightHand);
            if (pose == null) return;
            PlaceArm(pose.right, true);
            PlaceArm(pose.left, false);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) head.rotation = root.transform.rotation * Quaternion.Euler(pose.nod, 0f, pose.tilt) * Quaternion.Inverse(root.transform.rotation) * head.rotation;
        }

        private static AnimationClip HandClip(string id)
        {
            var hand = Hands.FirstOrDefault(h => h.id == id);
            return hand.id == null ? null : ProxyClip(hand.clip);
        }

        // Finger muscles only: the hand clips would otherwise put the whole body in their own pose.
        private void ApplyFingers(AnimationClip left, AnimationClip right)
        {
            using (var handler = new HumanPoseHandler(animator.avatar, root.transform))
            {
                HumanPose body = default;
                handler.GetHumanPose(ref body);
                var before = root.GetComponentsInChildren<Transform>(true).Select(t => (t, t.localPosition, t.localRotation)).ToArray();
                void Take(AnimationClip clip, HumanBodyBones first, HumanBodyBones last)
                {
                    if (clip == null) return;
                    HumanPose fingers = default;
                    Sample(clip, 0f);
                    handler.GetHumanPose(ref fingers);
                    for (var i = 0; i < HumanTrait.MuscleCount; i++)
                    {
                        var bone = HumanTrait.BoneFromMuscle(i);
                        if (bone >= (int)first && bone <= (int)last) body.muscles[i] = fingers.muscles[i];
                    }
                }
                Take(left, HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftLittleDistal);
                Take(right, HumanBodyBones.RightThumbProximal, HumanBodyBones.RightLittleDistal);
                foreach (var (t, p, r) in before) { t.localPosition = p; t.localRotation = r; }
                handler.SetHumanPose(ref body);
                root.transform.SetPositionAndRotation(homePosition, homeRotation);
            }
        }

        private void PlaceArm(Arm arm, bool right)
        {
            if (arm == null) return;
            Transform Bone(HumanBodyBones r, HumanBodyBones l) => animator.GetBoneTransform(right ? r : l);
            var upper = Bone(HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperArm);
            var lower = Bone(HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm);
            var hand = Bone(HumanBodyBones.RightHand, HumanBodyBones.LeftHand);
            var opposite = animator.GetBoneTransform(right ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (upper == null || lower == null || hand == null || hips == null || head == null || opposite == null) return;
            var side = right ? 1f : -1f;
            Vector3 World(Vector3 v) => root.transform.rotation * new Vector3(v.x * side, v.y, v.z);
            float upperLength = Vector3.Distance(upper.position, lower.position), lowerLength = Vector3.Distance(lower.position, hand.position);
            var length = upperLength + lowerLength;
            if (length < 1e-4f) return;
            var anchor = arm.anchor == "head" ? head.position : arm.anchor == "hips" ? hips.position
                : arm.anchor == "chest" ? (upper.position + opposite.position) * 0.5f : upper.position;
            var target = anchor + World(arm.wrist) * length;
            var reach = target - upper.position;
            var distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + length * 0.02f, length * 0.985f);
            var aim = reach.normalized;
            target = upper.position + aim * distance;
            var cos = Mathf.Clamp((upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance), -1f, 1f);
            var bend = Vector3.ProjectOnPlane(World(arm.elbow), aim).normalized;
            var elbow = upper.position + aim * (cos * upperLength) + bend * (Mathf.Sqrt(1f - cos * cos) * upperLength);
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;

            // Which way the hand points is read from its fingers, because hand bones have no common axes.
            var middle = Bone(HumanBodyBones.RightMiddleProximal, HumanBodyBones.LeftMiddleProximal);
            var index = Bone(HumanBodyBones.RightIndexProximal, HumanBodyBones.LeftIndexProximal);
            var little = Bone(HumanBodyBones.RightLittleProximal, HumanBodyBones.LeftLittleProximal);
            if (middle == null) middle = index;
            if (little == null) little = Bone(HumanBodyBones.RightRingProximal, HumanBodyBones.LeftRingProximal);
            if (middle == null || index == null || little == null) return;
            Quaternion Turn()
            {
                var fingers = middle.position - hand.position;
                var palm = Vector3.Cross(fingers, index.position - little.position) * side;
                return Quaternion.LookRotation(World(arm.fingers), World(arm.palm)) * Quaternion.Inverse(Quaternion.LookRotation(fingers, palm));
            }
            // Half of the twist goes to the forearm, as it does in a real arm; all of it in the wrist would pinch the sleeve.
            var axis = (hand.position - lower.position).normalized;
            var turn = Turn();
            var along = Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), axis);
            var twist = 2f * Mathf.Atan2(along, turn.w) * Mathf.Rad2Deg;
            lower.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(0f, twist) * 0.5f, axis) * lower.rotation;
            hand.rotation = Turn() * hand.rotation;
        }

        private string expression = "";
        private void ApplyExpression(StudioSettings s)
        {
            var wanted = s.face ?? "";
            if (wanted == expression) return;
            foreach (var pair in restShapes)
                if (pair.Key != null) for (var i = 0; i < pair.Value.Length; i++) pair.Key.SetBlendShapeWeight(i, pair.Value[i]);
            var clip = LoadClip(wanted);
            if (clip != null)
                foreach (var binding in ShapeBindings(clip))
                {
                    var skin = root.transform.Find(binding.path)?.GetComponent<SkinnedMeshRenderer>();
                    var index = skin == null || skin.sharedMesh == null ? -1 : skin.sharedMesh.GetBlendShapeIndex(binding.propertyName.Substring("blendShape.".Length));
                    if (index >= 0) skin.SetBlendShapeWeight(index, AnimationUtility.GetEditorCurve(clip, binding).Evaluate(clip.length));
                }
            expression = wanted;
        }

        private static IEnumerable<EditorCurveBinding> ShapeBindings(AnimationClip clip) =>
            AnimationUtility.GetCurveBindings(clip).Where(b => b.type == typeof(SkinnedMeshRenderer) && b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal));

        /// <summary>The avatar's own expressions: clips in its FX controller that move the face mesh's blendshapes.</summary>
        internal static List<(string id, string name)> Expressions(VRCAvatarDescriptor avatar)
        {
            var result = new List<(string, string)>();
            if (avatar == null || avatar.baseAnimationLayers == null) return result;
            var face = avatar.VisemeSkinnedMesh != null ? avatar.VisemeSkinnedMesh : avatar.customEyeLookSettings.eyelidsSkinnedMesh;
            var facePath = face == null ? null : AnimationUtility.CalculateTransformPath(face.transform, avatar.transform);
            foreach (var layer in avatar.baseAnimationLayers.Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX && l.animatorController != null))
                foreach (var clip in layer.animatorController.animationClips.Where(c => c != null).Distinct())
                {
                    var shapes = ShapeBindings(clip).ToArray();
                    if (shapes.Length == 0 || shapes.Length != AnimationUtility.GetCurveBindings(clip).Length) continue;
                    if (facePath != null && shapes.All(b => b.path != facePath)) continue;
                    // A clip that leaves every shape at zero is the reset pose, not an expression.
                    if (shapes.All(b => Mathf.Abs(AnimationUtility.GetEditorCurve(clip, b).Evaluate(clip.length)) < 0.5f)) continue;
                    var id = ClipId(clip);
                    if (id != "") result.Add((id, clip.name));
                }
            return result.GroupBy(r => r.Item1).Select(g => g.First()).OrderBy(r => r.Item2, StringComparer.OrdinalIgnoreCase).Take(300).ToList();
        }

        // ============================================================
        //  Framing, light, background
        // ============================================================
        private void Frame(StudioSettings s)
        {
            Transform Bone(HumanBodyBones bone) => animator != null && animator.isHuman ? animator.GetBoneTransform(bone) : null;
            var bounds = VisibleBounds();
            var descriptor = root.GetComponent<VRCAvatarDescriptor>();
            var headBone = Bone(HumanBodyBones.Head);
            var head = headBone != null ? headBone.position
                : descriptor != null && descriptor.ViewPosition.sqrMagnitude > 0.001f ? root.transform.TransformPoint(descriptor.ViewPosition)
                : new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.85f, bounds.center.z);
            var hips = Bone(HumanBodyBones.Hips);
            // Standing height of this avatar, from its rest size: it must not change with the pose.
            var tall = Mathf.Max(0.1f, StandingHeadHeight());
            // Room for hair and hats, but not for a tall prop.
            var top = Mathf.Clamp(bounds.max.y, head.y + tall * 0.16f, head.y + tall * (s.framing == "body" ? 0.65f : 0.34f));
            Vector3 center; float half;
            if (s.framing == "face")
            {
                center = new Vector3(head.x, head.y + tall * 0.075f, head.z);
                half = tall * 0.155f;
            }
            else if (s.framing == "body")
            {
                var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(Bone).Where(b => b != null).Select(b => b.position.y).DefaultIfEmpty(bounds.min.y).Min();
                var low = Mathf.Min(feet - tall * 0.07f, hips != null ? hips.position.y - tall * 0.12f : feet);
                center = new Vector3(hips != null ? (hips.position.x + head.x) * 0.5f : bounds.center.x, (top + low) * 0.5f, hips != null ? hips.position.z : bounds.center.z);
                half = (top - low) * 0.5f * 1.06f;
            }
            else
            {
                var low = head.y - tall * 0.35f;
                center = new Vector3(head.x, (top + low) * 0.5f, head.z);
                half = (top - low) * 0.5f * 1.1f;
            }
            half /= Mathf.Clamp(s.zoom, 0.2f, 6f);
            camera.fieldOfView = Mathf.Clamp(s.fov, 8f, 80f);
            var rotation = Quaternion.Euler(Mathf.Clamp(s.pitch, -80f, 80f), 180f + s.yaw, 0f);
            center += rotation * new Vector3(s.panX, s.panY, 0f) * half;
            var distance = half / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation * Quaternion.Euler(0f, 0f, s.roll));
            camera.nearClipPlane = Mathf.Max(0.005f, distance * 0.02f);
            camera.farClipPlane = distance + Mathf.Max(20f, tall * 10f);
        }

        private float standingHead = -1f;
        private float StandingHeadHeight()
        {
            if (standingHead > 0f) return standingHead;
            var descriptor = root.GetComponent<VRCAvatarDescriptor>();
            standingHead = descriptor != null && descriptor.ViewPosition.y > 0.05f ? descriptor.ViewPosition.y * root.transform.lossyScale.y * 0.94f
                : animator != null && animator.isHuman && animator.GetBoneTransform(HumanBodyBones.Head) != null ? animator.GetBoneTransform(HumanBodyBones.Head).position.y
                : VisibleBounds().size.y * 0.85f;
            return standingHead;
        }

        private Bounds VisibleBounds()
        {
            var bounds = new Bounds(root.transform.position + Vector3.up, Vector3.one);
            var first = true;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                if (first) { bounds = renderer.bounds; first = false; } else bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        private static readonly Dictionary<string, (Color ambient, (float yaw, float pitch, float power, Color color)[] lights)> Rigs =
            new Dictionary<string, (Color, (float, float, float, Color)[])>
        {
            ["soft"] = (new Color(0.52f, 0.52f, 0.54f), new[] { (20f, 35f, 0.85f, Color.white) }),
            ["studio"] = (new Color(0.36f, 0.36f, 0.39f), new[] { (-35f, 30f, 1.0f, new Color(1f, 0.98f, 0.95f)), (155f, 25f, 0.8f, new Color(0.85f, 0.92f, 1f)) }),
            ["dramatic"] = (new Color(0.13f, 0.13f, 0.17f), new[] { (70f, 25f, 1.05f, new Color(1f, 0.95f, 0.88f)), (-145f, 20f, 0.8f, new Color(0.6f, 0.75f, 1f)) }),
            ["warm"] = (new Color(0.44f, 0.37f, 0.33f), new[] { (-40f, 18f, 0.95f, new Color(1f, 0.82f, 0.62f)), (150f, 15f, 0.7f, new Color(1f, 0.7f, 0.45f)) }),
            ["neon"] = (new Color(0.2f, 0.16f, 0.3f), new[] { (-60f, 15f, 0.95f, new Color(1f, 0.35f, 0.75f)), (65f, 15f, 0.9f, new Color(0.3f, 0.65f, 1f)) }),
        };

        // RenderSettings belong to the active scene; the values are put back right after the shot.
        private sealed class AmbientScope : IDisposable
        {
            private readonly AmbientMode mode = RenderSettings.ambientMode;
            private readonly Color light = RenderSettings.ambientLight;
            private readonly float intensity = RenderSettings.ambientIntensity;
            private readonly SphericalHarmonicsL2 probe = RenderSettings.ambientProbe;
            private readonly bool fog = RenderSettings.fog;
            internal AmbientScope(Color? ambient)
            {
                RenderSettings.fog = false;
                if (!ambient.HasValue) return;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = ambient.Value;
                RenderSettings.ambientIntensity = 1f;
            }
            public void Dispose()
            {
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientLight = light;
                RenderSettings.ambientIntensity = intensity;
                RenderSettings.ambientProbe = probe;
                RenderSettings.fog = fog;
            }
        }

        private Color? Light(StudioSettings s)
        {
            var power = Mathf.Clamp(s.lightPower, 0.1f, 3f);
            var asInScene = s.light == "scene";
            sceneLights.SetActive(asInScene);
            foreach (Transform child in lightRig.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            if (asInScene) return null;
            if (!Rigs.TryGetValue(s.light ?? "", out var rig)) rig = Rigs["soft"];
            foreach (var (yaw, pitch, strength, color) in rig.lights)
            {
                var go = Create("Light");
                go.transform.SetParent(lightRig.transform, false);
                // Directions are given for a light standing in front of the avatar, turned by the light dial.
                go.transform.rotation = Quaternion.Euler(pitch, 180f + yaw + s.lightYaw, 0f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = color;
                light.intensity = strength * power;
                light.shadows = LightShadows.None;
            }
            return rig.ambient * power;
        }

        internal static Color ParseColor(string hex, Color fallback) =>
            !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#", StringComparison.Ordinal) ? hex : "#" + hex, out var parsed) ? parsed : fallback;

        private static Texture2D BackgroundTexture(StudioSettings s, Color fallback)
        {
            if (s.bg == "image")
            {
                var file = OutfitBatchUploader.ThumbOriginalPath(s.bgImage);
                if (file != null)
                {
                    var image = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (image.LoadImage(File.ReadAllBytes(file), false)) { image.wrapMode = TextureWrapMode.Clamp; return image; }
                    Object.DestroyImmediate(image);
                }
            }
            var top = ParseColor(s.color, fallback);
            var bottom = s.bg == "gradient" ? ParseColor(s.color2, top) : top;
            const int steps = 256;
            var ramp = new Texture2D(1, steps, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (var y = 0; y < steps; y++) ramp.SetPixel(0, y, Color.Lerp(bottom, top, y / (float)(steps - 1)));
            ramp.Apply(false);
            return ramp;
        }

        /// <summary>Renders one 4:3 shot. The caller owns the returned texture.</summary>
        internal Texture2D Shoot(StudioSettings s, int width, Color fallbackBackground)
        {
            var height = width * OutfitBatchUploader.ThumbHeight / OutfitBatchUploader.ThumbWidth;
            ApplyExpression(s);
            ApplyPose(s);
            Frame(s);
            var ambient = Light(s);
            var active = RenderTexture.active;
            var background = BackgroundTexture(s, fallbackBackground);
            var big = RenderTexture.GetTemporary(width * 2, height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            var small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            try
            {
                float cx = 0.5f, cy = 0.5f, u = 1f, v = 1f;
                if (s.bg == "image") OutfitBatchUploader.ThumbCropWindow(background.width, background.height, 1f, ref cx, ref cy, out u, out v);
                Graphics.Blit(background, big, new Vector2(u, v), new Vector2(cx - u * 0.5f, cy - v * 0.5f));
                camera.targetTexture = big;
                camera.aspect = (float)width / height;
                using (new AmbientScope(ambient)) camera.Render();
                Graphics.Blit(big, small);
                RenderTexture.active = small;
                var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                shot.Apply();
                return shot;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(big);
                RenderTexture.ReleaseTemporary(small);
                Object.DestroyImmediate(background);
            }
        }
    }
}
