using System;
using System.Collections.Generic;
using System.IO;
using LastGamble.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastGamble.Tools
{
    public static class CaptureUtil
    {
        public static void Capture(Camera camera, string path, int width = 1600, int height = 900)
        {
            if (camera == null)
            {
                throw new InvalidOperationException("캡처할 카메라가 없다.");
            }

            var lowRes = camera.GetComponent<LastGamble.Presentation.LowResCamera>();
            if (lowRes != null && lowRes.LowResEnabled && lowRes.OutputCamera != null)
            {
                lowRes.RenderNow(width / (float)height);
                camera = lowRes.OutputCamera;
            }

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previousTarget = camera.targetTexture;
            camera.targetTexture = target;

            var restore = new List<(Canvas canvas, RenderMode mode, Camera worldCamera, float plane)>();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas)
                {
                    continue;
                }

                restore.Add((canvas, canvas.renderMode, canvas.worldCamera, canvas.planeDistance));
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.01f;
                var fonts = canvas.GetComponent<KoreanFontApplier>();
                if (fonts != null && !Application.isPlaying)
                {
                    fonts.Apply();
                }

                Refresh(canvas);
            }

            Canvas.ForceUpdateCanvases();
            Render(camera, target);

            RenderTexture previousActive = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = previousActive;
            camera.targetTexture = previousTarget;

            foreach ((Canvas canvas, RenderMode mode, Camera worldCamera, float plane) in restore)
            {
                canvas.renderMode = mode;
                canvas.worldCamera = worldCamera;
                canvas.planeDistance = plane;
                Refresh(canvas);
            }

            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            target.Release();
            Object.DestroyImmediate(target);
            Debug.Log("[Capture] " + path);
        }

        private static void Render(Camera camera, RenderTexture target)
        {
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
            }
            else
            {
                camera.Render();
            }
        }

        private static void Refresh(Canvas canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.enabled = false;
                scaler.enabled = true;
            }
        }

        public static string GetCommandLineArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }
}
