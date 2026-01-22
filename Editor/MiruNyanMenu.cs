#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace MiruNyan.Editor
{
    public static class MiruNyanMenu
    {
        [MenuItem("GameObject/MiruNyan/Add Tracker", false, 10)]
        private static void AddTracker(MenuCommand menuCommand)
        {
            // Create a new GameObject
            GameObject go = new GameObject("MiruNyan Tracker");

            // Add the MiruNyanTracker component
            go.AddComponent<MiruNyanTracker>();

            // Parent to the context object if there is one
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);

            // Register undo
            Undo.RegisterCreatedObjectUndo(go, "Create MiruNyan Tracker");

            // Select the new object
            Selection.activeObject = go;
        }

        [MenuItem("GameObject/MiruNyan/Add Tracker", true)]
        private static bool ValidateAddTracker()
        {
            // Always allow adding tracker
            return true;
        }
    }
}
#endif
