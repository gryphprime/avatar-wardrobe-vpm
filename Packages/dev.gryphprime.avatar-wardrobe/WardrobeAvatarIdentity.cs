using UnityEngine;

namespace OutfitToggleGenerator
{
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    // Stable identity for an avatar that has Looks. Unity copies it with the object, so a duplicated
    // avatar can be recognised as a copy and given its own Looks. Never a runtime avatar component.
    public sealed class WardrobeAvatarIdentity : MonoBehaviour, VRC.SDKBase.IEditorOnly
    {
        [HideInInspector] public string id;
    }
}
