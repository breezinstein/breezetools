using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_2021_2_OR_NEWER
using DeviceScreen = UnityEngine.Device.Screen;
#else
using DeviceScreen = UnityEngine.Screen;
#endif
using SafeArea = Breezinstein.Tools.SafeArea;

namespace Breezinstein.Tools.Tests.PlayMode
{
    public class SafeAreaPlayTests
    {
        private GameObject host;

        [SetUp]
        public void SetUp()
        {
            SafeArea.SafeAreaProvider = null;
        }

        [TearDown]
        public void TearDown()
        {
            SafeArea.SafeAreaProvider = null;
            if (host != null) Object.Destroy(host);
        }

        private void CreateHost()
        {
            host = new GameObject("SafeAreaHost", typeof(RectTransform));
            host.AddComponent<SafeArea>();
        }

        /// <summary>Safe area of a device with no notch or home indicator.</summary>
        private static Rect FullScreen()
        {
            return new Rect(0f, 0f, DeviceScreen.width, DeviceScreen.height);
        }

        /// <summary>Portrait iPhone X style inset: 102px of chrome on a 2436px tall screen.</summary>
        private static Rect Notched()
        {
            const float insetRatio = 102f / 2436f;
            return new Rect(0f, DeviceScreen.height * insetRatio, DeviceScreen.width, DeviceScreen.height * (1f - insetRatio));
        }

        [UnityTest]
        public IEnumerator Awake_WithoutProvider_UsesCurrentScreenSafeArea()
        {
            CreateHost();

            yield return null;
            yield return null;

            var rt = host.GetComponent<RectTransform>();
            Rect safeArea = DeviceScreen.safeArea;

            Assert.AreEqual(safeArea.xMin / DeviceScreen.width, rt.anchorMin.x, 0.001f);
            Assert.AreEqual(safeArea.yMin / DeviceScreen.height, rt.anchorMin.y, 0.001f);
            Assert.AreEqual(safeArea.xMax / DeviceScreen.width, rt.anchorMax.x, 0.001f);
            Assert.AreEqual(safeArea.yMax / DeviceScreen.height, rt.anchorMax.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator Awake_WithNotchedProvider_AppliesInsetAnchors()
        {
            SafeArea.SafeAreaProvider = Notched;

            CreateHost();

            yield return null;
            yield return null;

            const float insetRatio = 102f / 2436f;
            var rt = host.GetComponent<RectTransform>();

            Assert.AreEqual(0f, rt.anchorMin.x, 0.001f,
                "A top inset must not move the panel horizontally.");
            Assert.AreEqual(insetRatio, rt.anchorMin.y, 0.01f,
                "anchorMin.y should match the inset reported by the provider.");
            Assert.AreEqual(1f, rt.anchorMax.x, 0.001f);
            Assert.AreEqual(1f, rt.anchorMax.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Refresh_PicksUpProviderChanges_BetweenFrames()
        {
            SafeArea.SafeAreaProvider = FullScreen;

            CreateHost();

            yield return null;
            yield return null;

            var rt = host.GetComponent<RectTransform>();
            Assert.AreEqual(0f, rt.anchorMin.y, 0.001f);

            // Swapping the provider mid-life should be picked up by the per-frame Refresh.
            SafeArea.SafeAreaProvider = Notched;

            yield return null;
            yield return null;

            Assert.AreEqual(102f / 2436f, rt.anchorMin.y, 0.01f,
                "Per-frame Refresh should re-apply anchors after the provider changes.");
        }
    }
}
