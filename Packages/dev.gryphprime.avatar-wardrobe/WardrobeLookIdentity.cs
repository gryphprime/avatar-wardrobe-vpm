using UnityEngine;

namespace OutfitToggleGenerator
{
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    // Which VRChat avatar a Look's folder uploads to, kept on the folder itself. Unity copies it with the object, so
    // a copied avatar (or a folder moved to another scene) keeps updating the same VRChat avatar instead of creating
    // a new one. The keys name the record in ProjectSettings/ShiroOutfit_data.json. Never a runtime avatar component.
    public sealed class WardrobeLookIdentity : MonoBehaviour, VRC.SDKBase.IEditorOnly
    {
        [HideInInspector] public string uploadAvatar = "";
        [HideInInspector] public string uploadLook = "";
    }
}
