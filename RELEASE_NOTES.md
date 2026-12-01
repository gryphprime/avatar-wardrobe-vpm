The Outfits folder and the Looks now stay in step.

- A folder under `Outfits` that holds wardrobe items gets a Look automatically, so a copied or moved avatar never has outfits the Looks page doesn't know about. Duplicating a Look's folder in Unity makes a new Look.
- Deleting a Look's folder in Unity removes the Look. Undo the deletion, or put a folder back at the same path, and the Look returns with its menu groups. Before the first removal Wardrobe saves a copy of its Look settings next to them as `AvatarWardrobePresets.json.pre-folder-sync`.
- Renaming a folder in Unity keeps its Look.
- Copying an avatar into another scene, or while the original's scene is closed, still brings its menu groups and upload settings across.

View-only license; see LICENSE and THIRD_PARTY_NOTICES.md.
