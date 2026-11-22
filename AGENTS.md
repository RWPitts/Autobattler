# Autobattler

Shattered Realms, a 2D roguelike autobattler made in Unity 6000.6 with URP 2D. The game design document is
`Docs/GDD.md`: read the section you need before any design or gameplay work.

## Code rules

- **Naming:** PascalCase for types, methods, properties and events; camelCase for fields and locals; UPPER_SNAKE for
  constants; events are named `OnSomething`.
- **Fields:** private, with `[SerializeField]` when the Inspector needs them. Tuning values sit on components or
  settings assets, each with a `[Tooltip]`.
- **Namespaces:** game code is in `Autobattler`; editor-only code is in `Autobattler.EditorTools`.
- **Small, readable classes:** one job per class, clear names over comments, no dead code left behind.

## Scenes, prefabs and assets

- **No builder scripts** that generate scenes or prefabs. Edit scenes and prefabs directly; they are the source of
  truth. A small editor tool is fine only when it's a button a person would use. A temporary
  `Assets/Editor/Temp_*.cs` generator is fine for a big one-off job if it is deleted before committing.
- **Stand-in assets** are named `Temp_*` so it's easy to see what still needs a real asset. When the real one arrives,
  keep the GUID (overwrite the file, then rename to drop the prefix) or reassign every use.
- **Project map:** keep `Assets/README.md` current when adding folders or scenes (create it with the first game
  folders).

## Player-facing text

- All player-facing text (UI, unit and item names, prompts) comes from
  `Assets/StreamingAssets/Localization/Text.csv` through `GameText.Get(key)`, never a literal string.
- File format: `key,en,...`, one column per language; a `language.name` row holds each language's own name. Missing
  cells fall back to English, and unknown keys show as `#key`.
- `GameText` doesn't exist in this project yet. Before the first player-facing text, propose building it. Reading the
  file with File IO only works on desktop; Android and WebGL need UnityWebRequest, so settle the target platforms then.
