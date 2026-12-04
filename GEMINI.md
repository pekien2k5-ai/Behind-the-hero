# Behind the Hero — Project Guidelines

## Architecture Boundaries
- Keep `BTH.Core` (`Assets/_Project/Core/BTH.Core.asmdef`) pure C# with `"noEngineReferences": true`. Do not introduce `UnityEngine` references into `BTH.Core`.
- Keep Unity presentation, input, audio, and UI code in `BTH.Game` and `BTH.UI`, separated from core gameplay rules.

## Runtime UI Standard (uGUI)
- Build all new or migrated runtime game UI with **uGUI (`Canvas` + Prefab + TextMeshPro)** so screens and layouts are inspectable and editable directly in Unity Editor (Edit Mode).
- **Do not** add new runtime game UI using IMGUI (`OnGUI`, `GUI.*`, `GUIStyle`). Only touch existing `OnGUI` code when migrating away from it or fixing a critical bug in an unmigrated screen.
- Because the project uses `com.unity.inputsystem`, ensure the scene `EventSystem` uses `InputSystemUIInputModule` (never legacy `StandaloneInputModule`).
- All visible UI text is in **Vietnamese**: use TextMeshPro (`TMP_Text`) with a Vietnamese-capable TMP Font Asset (full Latin + Vietnamese Unicode ranges), never legacy `UnityEngine.UI.Text` and never default ASCII-only TMP fonts.
- Use fully qualified UI component types (`UnityEngine.UI.Image`, `UnityEngine.UI.Button`, etc.) in C# scripts to avoid namespace ambiguity.
- Disable `raycastTarget` on decorative/non-interactive UI elements and guard 2D board mouse clicks with `EventSystem.current.IsPointerOverGameObject()`.
