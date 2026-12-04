
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AirDrawingPen))]
public class AirDrawingPenEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Display the default inspector.
        DrawDefaultInspector();

        AirDrawingPen pen = (AirDrawingPen)target;

        // Only display Undo in drawing mode during Play Mode.
        if (!Application.isPlaying ||
            pen.GetPenMode() != PenMode.Draw)
        {
            return;
        }

        EditorGUILayout.Space();

        // Disable Undo when no stroke can be removed.
        using (new EditorGUI.DisabledScope(!pen.CanUndo()))
        {
            if (GUILayout.Button("Undo Last Stroke"))
            {
                pen.Undo();
            }
        }
    }

    // Refresh the inspector during Play Mode.
    public override bool RequiresConstantRepaint()
    {
        return Application.isPlaying;
    }
}
