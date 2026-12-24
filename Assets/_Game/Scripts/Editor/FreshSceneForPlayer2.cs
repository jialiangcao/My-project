using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Works around a Unity problem: the Player 2 test window can keep an old copy of the scene after
    /// you edit it. This reloads the scene there just before play starts. Never part of the real game.
    /// </summary>
    [InitializeOnLoad]
    static class FreshSceneForPlayer2
    {
        static FreshSceneForPlayer2() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            // Extra players run from their own folder inside Library/VP. Leave your main editor alone.
            bool isExtraPlayer = Application.dataPath.Contains("/Library/VP/");
            if (!isExtraPlayer || change != PlayModeStateChange.ExitingEditMode) return;

            string path = SceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(path)) EditorSceneManager.OpenScene(path);
        }
    }
}
