# Rendering a cut sail

- [Unity Mesh.SetVertices](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.SetVertices.html) updates the vertices of a procedural mesh. The moving line and the editable paper are separate. Keep the sail geometry until the print changes.
- [Unity Mesh.MarkDynamic](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.MarkDynamic.html) covers data updated each frame. Use reusable buffers for the line.
- [Unity Texture2D.SetPixels32](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Texture2D.SetPixels32.html) is a possible raster approach for a design preview. A mesh with actual holes also works in the existing camera and avoids two render paths.
- Local code references include [PopupStock](../../unity/Assets/Flyleaf/PopupStock.cs) for layered paper cuts, [ExploreJournal](../../unity/Assets/Exploration/ExploreJournal.cs) for the 1280 by 720 layout, and [LocalRecords](../../unity/Assets/Community/LocalRecords.cs) for per-profile storage.

## A path made by walking

- [LineRenderer.useWorldSpace](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/LineRenderer-useWorldSpace.html) separates tracks on campus from the local coordinates inside the theatre. [LineRenderer.SetPositions](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/LineRenderer.SetPositions.html) takes a reusable buffer after the active point count has been set.
- [Camera.WorldToViewportPoint](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.WorldToViewportPoint.html) supplies a position relative to the photo camera. Recompute after the player turns it, including on a close shot.
- [Time.captureDeltaTime](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Time-captureDeltaTime.html) provides the capture interval. A paused campus uses unscaled time during ordinary play. Check the second letter in a player at regular speed in addition to recording.
- [The existing folded joints](../../unity/Assets/Exploration/ExploreWalkerPaper.cs) and [the campus ground](../../unity/Assets/Exploration/ExploreTrail.cs) provide the local materials and the final, collision-resolved position. Use that position to build the trace, never a predicted movement vector.

## Input and recording

- [ScreenCapture.CaptureScreenshotAsTexture](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ScreenCapture.CaptureScreenshotAsTexture.html) runs after the frame is drawn. The local Apple Silicon build needs a visible player for the back buffer. In the project history an attempted batch capture returned a null texture, so batch runs are used for controls only.
- The installed Input System 6.7.0 exposes `InputSystem.onAfterUpdate` in `InputSystem/Runtime/InputSystem.cs`. The opt-in player test can reselect its synthetic mouse and keyboard there, after the devices process events. A real focus change still pauses play. No other application or hardware device is modified.

## Quick strokes

The [Input System events manual](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/Events.html) describes input changes arriving as a series of device events. In the installed 6.7 package, `FastMouse.partial.cs` can merge adjacent motion reports and `InputManager.cs` preserves button transitions when a merge is not possible. At the end of a slow frame the most recent position can differ from the position where the button went down. An initial button action missed the first press on a newly attached test mouse. Keep the lifetime of [LibraryKeys](../../unity/Assets/LibraryTour/LibraryKeys.cs), subscribing directly to mouse state events only while the book is open. The actual down event is retained even if a button poll at the end of the frame reports no press.

A real macOS drag on blank paper could still leave only its last three marks. The native state stream can start with the button already down, so even the first held position can merge with a later held sample. [InputSettings.disableRedundantEventsMerging](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/api/UnityEngine.InputSystem.InputSettings.html#UnityEngine_InputSystem_InputSettings_disableRedundantEventsMerging) trades higher mouse event volume for individual reports. Use this only for the foreground paper activity and restore the exact previous value on exit. Test a press with no prior pointer movement as well as a drag after pointer movement.
