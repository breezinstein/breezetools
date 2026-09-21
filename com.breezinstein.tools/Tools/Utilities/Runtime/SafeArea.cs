using System;
using UnityEngine;
#if UNITY_2021_2_OR_NEWER
using SimScreen = UnityEngine.Device.Screen;
#else
using SimScreen = UnityEngine.Screen;
#endif

namespace Breezinstein.Tools
{
    /// <summary>
    /// Safe area implementation for notched mobile devices. Usage:
    ///  (1) Add this component to the top level of any GUI panel. 
    ///  (2) If the panel uses a full screen background image, then create an immediate child and put the component on that instead, with all other elements childed below it.
    ///      This will allow the background image to stretch to the full extents of the screen behind the notch, which looks nicer.
    ///  (3) For other cases that use a mixture of full horizontal and vertical background stripes, use the Conform X & Y controls on separate elements as needed.
    ///
    /// The component also runs at edit time. In the Editor, screen metrics are read from
    /// <see cref="UnityEngine.Device.Screen"/>, which returns the values of the active Unity Device Simulator
    /// (Game view dropdown > Simulator, or Window > General > Device Simulator). This lets panels be laid out for a
    /// given device, resolution and orientation without entering Play mode. When no device is being simulated the
    /// Editor reports a full screen, so the anchors are simply reset to the full rect.
    /// </summary>
    [ExecuteAlways]
    public class SafeArea : MonoBehaviour
    {
        #region Safe area source

        /// <summary>
        /// Optional override for the raw device safe area, in screen pixels. When null (the default) the safe area is
        /// read from <see cref="UnityEngine.Device.Screen"/>, which outside the Editor mirrors the real device and
        /// inside it reports the values of the active Unity Device Simulator.
        ///
        /// This is a seam for tests and Editor tooling: it makes notched layouts exercisable without a physically
        /// notched device. The delegate is evaluated on every refresh, so a provider that reads changing screen
        /// metrics is picked up automatically.
        /// </summary>
        internal static Func<Rect> SafeAreaProvider;

        #endregion

        private RectTransform Panel;
        private Rect LastSafeArea = new Rect(0, 0, 0, 0);
        private Vector2Int LastScreenSize = new Vector2Int(0, 0);
        private ScreenOrientation LastOrientation = ScreenOrientation.AutoRotation;
        [SerializeField] private bool ConformX = true;  // Conform to screen safe area on X-axis (default true, disable to ignore)
        [SerializeField] private bool ConformY = true;  // Conform to screen safe area on Y-axis (default true, disable to ignore)
        [SerializeField] private bool Logging = false;  // Conform to screen safe area on Y-axis (default true, disable to ignore)
        [SerializeField] private bool ApplyInEditMode = true;  // Update the anchors in the Editor without entering Play mode (uses the Unity Device Simulator values when one is active)

        private void Awake()
        {
            Panel = GetComponent<RectTransform>();

            if (Panel == null)
            {
                Debug.LogError("Cannot apply safe area - no RectTransform found on " + name, this);

                // Destroy() is not allowed outside of Play mode, so at edit time the component just switches itself off
                // rather than destroying the user's GameObject.
                if (Application.isPlaying)
                    Destroy(gameObject);
                else
                    enabled = false;

                return;
            }

            Refresh();
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            // The Device Simulator can change the simulated device, resolution or orientation at any moment, including
            // while the application is not playing and while the Simulator view is not repainting. Tick on every editor
            // update so the layout always tracks the simulated device without a Play mode session.
            UnityEditor.EditorApplication.update += EditorTick;
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= EditorTick;
#endif
        }

#if UNITY_EDITOR
        private void EditorTick()
        {
            if (Application.isPlaying)
                return;  // Update() drives the component while playing.

            Refresh();
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
                Refresh();
        }

        private bool ShouldApplyInEditMode()
        {
            if (!ApplyInEditMode || !isActiveAndEnabled)
                return false;

            var scene = gameObject.scene;

            // Only touch objects that live in a real, loaded scene. Preview scenes (prefab preview windows and the
            // prefab stage) hold throwaway instances whose changes are never persisted, so editing them is pointless.
            if (!scene.IsValid() || !scene.isLoaded)
                return false;

            return !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene);
        }
#endif

        private void Update()
        {
            if (Application.isPlaying)
                Refresh();
        }

        private void Refresh()
        {
            if (Panel == null)
                Panel = GetComponent<RectTransform>();

            if (Panel == null)
                return;

            // At edit time the anchors are only touched when the component is explicitly allowed to do so.
            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                if (!ShouldApplyInEditMode())
                    return;
#else
                return;
#endif
            }

            Rect safeArea = GetSafeArea();

            if (safeArea != LastSafeArea
                || SimScreen.width != LastScreenSize.x
                || SimScreen.height != LastScreenSize.y
                || SimScreen.orientation != LastOrientation)
            {
                // Fix for having auto-rotate off and manually forcing a screen orientation.
                // See https://forum.unity.com/threads/569236/#post-4473253 and https://forum.unity.com/threads/569236/page-2#post-5166467
                LastScreenSize.x = SimScreen.width;
                LastScreenSize.y = SimScreen.height;
                LastOrientation = SimScreen.orientation;

                ApplySafeArea(safeArea);
            }
        }

        private static Rect GetSafeArea()
        {
            // A provider supplied by tests or Editor tooling takes precedence. Otherwise Device.Screen mirrors Screen
            // outside of the Editor and returns the simulated values inside it, so the Unity Device Simulator drives
            // the layout both in Play mode and at edit time.
            Func<Rect> provider = SafeAreaProvider;

            return provider != null ? provider() : SimScreen.safeArea;
        }

        private void ApplySafeArea(Rect r)
        {
            LastSafeArea = r;

            int screenWidth = SimScreen.width;
            int screenHeight = SimScreen.height;

            // Ignore x-axis?
            if (!ConformX)
            {
                r.x = 0;
                r.width = screenWidth;
            }

            // Ignore y-axis?
            if (!ConformY)
            {
                r.y = 0;
                r.height = screenHeight;
            }

            // Check for invalid screen startup state on some Samsung devices (see below)
            if (screenWidth > 0 && screenHeight > 0)
            {
                // Convert safe area rectangle from absolute pixels to normalised anchor coordinates
                Vector2 anchorMin = r.position;
                Vector2 anchorMax = r.position + r.size;
                anchorMin.x /= screenWidth;
                anchorMin.y /= screenHeight;
                anchorMax.x /= screenWidth;
                anchorMax.y /= screenHeight;

                // Fix for some Samsung devices (e.g. Note 10+, A71, S20) where Refresh gets called twice and the first time returns NaN anchor coordinates
                // See https://forum.unity.com/threads/569236/page-2#post-6199352
                if (anchorMin.x >= 0 && anchorMin.y >= 0 && anchorMax.x >= 0 && anchorMax.y >= 0)
                {
                    // Only write when the value actually changes, otherwise the Editor would mark the scene dirty on
                    // every tick while a device is being simulated.
                    if (Panel.anchorMin != anchorMin || Panel.anchorMax != anchorMax)
                    {
                        Panel.anchorMin = anchorMin;
                        Panel.anchorMax = anchorMax;
                    }
                }
            }

            if (Logging)
            {
                Debug.LogFormat("New safe area applied to {0}: x={1}, y={2}, w={3}, h={4} on full extents w={5}, h={6}",
                name, r.x, r.y, r.width, r.height, screenWidth, screenHeight);
            }
        }
    }
}
