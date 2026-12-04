\# Air Drawing System



\## Overview



The Air Drawing System allows users to draw freely in 3D space by sampling the position of a pen tip.



\### Features



\- Freehand drawing in 3D space.

\- Two rendering modes: LineRenderer and tubular mesh.

\- Catmull-Rom spline interpolation.

\- Independent strokes.

\- Configurable stroke color and width.

\- Undo functionality.

\- Spatial stroke eraser.

\- Custom Unity Inspector for desktop testing.



\## Prefab



Location: `Assets/WolfPainterVR/Prefabs/AirDrawing/AirDrawingPen.prefab`



The prefab contains:



\- `AirDrawingPen`: root GameObject containing the main drawing component.

\- `PenBody`: temporary visual representation of the pen.

\- `PenTip`: transform used to sample drawing positions.



All required references and materials are already configured.



\## Script architecture



| Script | Responsibility |

|---|---|

| AirDrawingPen.cs | Drawing logic, sampling, settings, stroke history and erasing. |

| StrokeRenderer.cs | Abstract rendering strategy and stroke geometry storage. |

| LineStrokeRenderer.cs | LineRenderer-based stroke rendering. |

| TubeStrokeRenderer.cs | Tubular mesh-based stroke rendering. |

| TubeMeshGenerator.cs | Procedural tube mesh generation. |

| CatmullRomSpline.cs | Curve interpolation and smoothing. |

| StrokeGeometry.cs | Geometric distance computations for erasing. |

| AirDrawingPenEditor.cs | Custom Inspector for desktop testing. |



\## Public API



| Method | Description |

|---|---|

| StartDrawing() | Start a new stroke. |

| StopDrawing() | Finish the current stroke. |

| SetColor(Color color) | Set the color of future strokes. |

| GetColor() | Return the current pen color. |

| SetWidth(float width) | Set the width of future strokes in world units. |

| GetWidth() | Return the current pen width. |

| Undo() | Remove the latest remaining completed stroke. |

| CanUndo() | Check whether Undo is currently available. |

| SetPenMode(PenMode mode) | Switch between drawing and erasing. |

| GetPenMode() | Return the current pen mode. |

| StartErasing() | Activate the eraser. |

| StopErasing() | Deactivate the eraser. |



\## VR integration



1\. Instantiate the AirDrawingPen prefab.

2\. Attach it to the appropriate VR controller or tracked transform.

3\. Adjust the local position and rotation of the pen if necessary.

4\. Connect controller input events to the public drawing and erasing methods.

5\. Connect the user interface to the color, width, mode and Undo methods.



The drawing system is independent of the XR Interaction Toolkit.



Generated strokes remain in world space and do not follow the pen when it moves.



\## Desktop testing



Open the `AirDrawingTest` scene and enter Play Mode.



\- Move the pen using the Scene view.

\- Toggle Is Drawing to start or stop drawing.

\- Select the desired rendering mode.

\- Adjust the color and width in the Inspector.

\- Use the Undo Last Stroke button to remove the latest completed stroke.

\- Select Erase mode and toggle Is Erasing to erase strokes.



\## Current limitations



\- The eraser removes entire strokes rather than individual stroke sections.

\- Erased strokes cannot be restored using Undo.

\- Stroke history is managed independently by each pen instance.

\- Stroke geometry is rebuilt during drawing.

\- VR integration and performance benchmarking remain to be completed.

