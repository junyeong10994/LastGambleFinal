#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastGamble.Presentation
{
    // A window-close request can arrive while URP and the table are still active.
    // Let Unity unload the gameplay scene on its regular player loop before shutting down.
    internal sealed class WindowsSceneExit : MonoBehaviour
    {
        private static bool draining, ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            Application.wantsToQuit -= Request;
            Application.wantsToQuit += Request;
        }

        private static bool Request()
        {
            if (ready) return true;
            if (draining) return false;
            if (SceneManager.GetActiveScene().name != "Game" || !Application.CanStreamedLevelBeLoaded("Title"))
                return true;
            draining = true;
            var owner = new GameObject("Finish scene shutdown");
            DontDestroyOnLoad(owner);
            owner.AddComponent<WindowsSceneExit>().StartCoroutine(Drain());
            return false;
        }

        private static IEnumerator Drain()
        {
            Debug.Log("[SceneExit] Closing active game");
            yield return null;
            var load = SceneManager.LoadSceneAsync("Title",LoadSceneMode.Single);
            if (load!=null) yield return load;
            yield return null;
            yield return null;
            Debug.Log("[SceneExit] Active scene after cleanup: " + SceneManager.GetActiveScene().name);
            ready=true;
            Application.wantsToQuit -= Request;
            Application.Quit();
        }
    }
}
#endif
