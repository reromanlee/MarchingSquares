using reromanlee.MarchingSquares.Components;
using UnityEditor;
using UnityEngine;

namespace reromanlee.MarchingSquares.Editor
{
    /// <summary>
    /// Editor creation helpers for adding Marching Squares runtime components to scenes.
    /// </summary>
    public static class MarchingSquaresEditorMenu
    {
        [MenuItem("GameObject/2D Object/Marching Squares/Chunk View", false, 10)]
        public static void CreateChunkViewObject(MenuCommand menuCommand)
        {
            GameObject host = new GameObject("MarchingSquaresChunkView");
            host.AddComponent<MarchingSquaresChunkView>();
            GameObjectUtility.SetParentAndAlign(host, menuCommand != null ? menuCommand.context as GameObject : null);
            Undo.RegisterCreatedObjectUndo(host, "Create Marching Squares Chunk View");
            Selection.activeObject = host;
        }

        [MenuItem("GameObject/2D Object/Marching Squares/Contour View", false, 11)]
        public static void CreateContourViewObject(MenuCommand menuCommand)
        {
            GameObject host = new GameObject("MarchingSquaresContourView");
            host.AddComponent<MarchingSquaresContourView>();
            GameObjectUtility.SetParentAndAlign(host, menuCommand != null ? menuCommand.context as GameObject : null);
            Undo.RegisterCreatedObjectUndo(host, "Create Marching Squares Contour View");
            Selection.activeObject = host;
        }
    }
}
