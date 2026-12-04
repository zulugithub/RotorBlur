# Unity 6.5 Project Instructions

## Environment \& Stack

- **Engine:** Unity 6.5 (6000.5.x)
- **Render Pipeline:** Universal Render Pipeline (URP) \*(update if using HDRP or Built-in)\*
- **Input System:** Unity Input System (`UnityEngine.InputSystem`) — avoid legacy `UnityEngine.Input`
- **Scripting Backend:** C# (.NET Standard 2.1 / .NET)

## Folder Structure

- `Assets/\_Project/Scripts/` — All custom C# scripts (organized by feature/system)
- `Assets/\_Project/Prefabs/` — Reusable GameObjects
- `Assets/\_Project/Scenes/` — Game scenes
- `Assets/\_Project/ScriptableObjects/` — Data containers and configs
- `Assets/\_Project/Art/` — Materials, textures, models, animations

## C# Coding Conventions

- **Naming:** `PascalCase` for classes, methods, properties, and public fields; `\_camelCase` for private fields; `camelCase` for local variables and parameters.

- **Serialization:** Keep fields `private` and expose them to the Inspector with `\[SerializeField]` instead of making fields `public`.

- **Null Safety:** Avoid C# null-conditional (`?.`) or null-coalescing (`??`) operators on `UnityEngine.Object` subclasses (Components, GameObjects) because they bypass Unity's destroyed-object checks. Use explicit `if (obj != null)` checks.

- **Performance:** Never call `GetComponent`, `FindObjectOfType`, `Camera.main`, or allocate memory inside `Update()`, `FixedUpdate()`, or `LateUpdate()`. Cache references in `Awake()` or `Start()`.

- **Unity 6 APIs:** Prefer `Object.FindFirstObjectByType<T>()` or `Object.FindAnyObjectByType<T>()` over deprecated `FindObjectOfType<T>()`. Use `Rigidbody.linearVelocity` instead of deprecated `Rigidbody.velocity`.

## MCP \& Unity Editor Safety Rules

- **Verify Compilation:** After creating or modifying C# scripts, always check the Unity Console via MCP (`read\_console`) for compiler errors before attempting to modify scenes or run PlayMode.

- **Scene \& Prefab Edits:** Summarize structural changes to scenes or prefabs before applying major bulk modifications. Save the active scene (`manage\_scene`) after making verified hierarchy changes.

- **Asset Generation:** Do not overwrite existing `.meta` files manually; always create, rename, or move assets through Unity MCP tools or inside the Unity Editor so GUID references stay intact.

