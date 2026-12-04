# Air Drawing System

## Overview

The Air Drawing System allows users to draw freely in 3D space by sampling the position of a pen tip. Drawing and erasing are handled by independent components.

### Features

- Freehand drawing in 3D space.
- Two rendering modes: LineRenderer and tubular mesh.
- Catmull-Rom spline interpolation.
- Independent strokes.
- Configurable stroke color and width.
- Individual Undo functionality.
- Independent spatial stroke eraser.
- Configurable eraser radius.
- Support for multiple pen and eraser instances.
- Automatic pen detection.
- Custom Unity Inspector for desktop testing.

## Prefabs

Location: `Assets/WolfPainterVR/Prefabs/AirDrawing/`

### AirDrawingPen.prefab

- `AirDrawingPen`: root GameObject containing the main drawing component.
- `PenBody`: temporary visual representation of the pen.
- `PenTip`: transform used to sample drawing positions.

### AirDrawingEraser.prefab

- `AirDrawingEraser`: root GameObject containing the erasing component.
- `EraserBody`: temporary visual representation of the eraser.
- `EraserTip`: transform used for spatial stroke detection.

All required references and materials are already configured.

The two prefabs can be instantiated and used independently.

## Script architecture

| Script | Responsibility |
|---|---|
| AirDrawingPen.cs | Drawing logic, sampling, settings and individual stroke history. |
| AirDrawingEraser.cs | Automatic pen detection, closest stroke selection and erasing. |
| StrokeRenderer.cs | Abstract rendering strategy and stroke geometry storage. |
| LineStrokeRenderer.cs | LineRenderer-based stroke rendering. |
| TubeStrokeRenderer.cs | Tubular mesh-based stroke rendering. |
| TubeMeshGenerator.cs | Procedural tube mesh generation. |
| CatmullRomSpline.cs | Curve interpolation and smoothing. |
| StrokeGeometry.cs | Geometric distance computations for erasing. |
| AirDrawingPenEditor.cs | Custom Inspector for desktop testing. |

## Public API

### AirDrawingPen

| Method | Description |
|---|---|
| StartDrawing() | Start a new stroke. |
| StopDrawing() | Finish the current stroke. |
| SetColor(Color color) | Set the color of future strokes. |
| GetColor() | Return the current pen color. |
| SetWidth(float width) | Set the width of future strokes in world units. |
| GetWidth() | Return the current pen width. |
| Undo() | Remove the latest remaining completed stroke owned by this pen. |
| CanUndo() | Check whether Undo is currently available. |
| FindClosestStroke(Vector3 position, out float closestDistance) | Find the closest completed stroke owned by this pen. |
| RemoveStroke(StrokeRenderer stroke) | Remove a specific completed stroke from the history and scene. |

### AirDrawingEraser

| Method | Description |
|---|---|
| StartErasing() | Activate the eraser. |
| StopErasing() | Deactivate the eraser. |
| SetRadius(float radius) | Set the eraser detection radius in world units. |
| GetRadius() | Return the current eraser radius. |

## Multi-instance support

Each pen maintains its own stroke history.

When activated, an eraser automatically searches for all pens on active GameObjects in the loaded scenes. It queries each pen to find its closest completed stroke and selects the closest stroke across all pens.

If the selected stroke is within the eraser radius, the eraser asks its owner to remove it.

This ensures that:

- Any eraser can remove strokes created by any detected pen.
- Multiple pens and erasers can operate independently.
- Stroke histories remain consistent after external erasing.
- Undo remains specific to each pen.
- Newly instantiated active pens are automatically detected.

## VR integration

1. Instantiate the AirDrawingPen and AirDrawingEraser prefabs.
2. Attach each tool to the appropriate VR controller or tracked transform.
3. Adjust their local positions and rotations if necessary.
4. Connect controller input events to the public drawing and erasing methods.
5. Connect the user interface to the color, width, eraser radius and Undo methods.

The drawing and erasing systems are independent of the XR Interaction Toolkit.

Generated strokes remain in world space and do not follow the tools when they move.

## Desktop testing

Open the `AirDrawingTest` scene and enter Play Mode.

The scene contains two pen instances and one eraser instance.

### Drawing

- Move a pen using the Scene view.
- Toggle Is Drawing to start or stop drawing.
- Select the desired rendering mode.
- Adjust the color and width in the Inspector.
- Use the Undo Last Stroke button to remove the latest completed stroke owned by the selected pen.

### Erasing

- Select the AirDrawingEraser GameObject.
- Adjust the eraser radius in the Inspector.
- Toggle Is Erasing to activate or deactivate erasing.
- Move the eraser near completed strokes.
- Use the red Gizmo to visualize the detection radius in the Scene view.

The eraser can remove strokes created by either pen, regardless of the rendering mode.

## Current limitations

- The eraser removes entire strokes rather than individual stroke sections.
- Only completed strokes can be erased.
- Each eraser removes at most one stroke per frame.
- Erased strokes cannot be restored using Undo.
- Undo history is managed independently by each pen instance.
- Strokes belonging to inactive or destroyed pen GameObjects cannot be detected by the eraser.
- Pens are searched every frame while erasing.
- Stroke geometry is rebuilt during drawing.
- VR integration and performance benchmarking remain to be completed.