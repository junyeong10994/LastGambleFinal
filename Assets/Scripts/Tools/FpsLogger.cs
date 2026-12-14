using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastGamble.Tools
{
    public sealed class FpsLogger : MonoBehaviour
    {
        [SerializeField] private Key toggleKey = Key.F9;
        [SerializeField] private float autoDuration = 30f;

        private readonly List<float> _frameTimes = new List<float>(20000);
        private bool _recording;
        private float _autoStartAt = -1f;
        private float _autoStopAt = -1f;
        private string _lastResult;
        private GUIStyle _style;

        private void Start()
        {
            string arg = CaptureUtil.GetCommandLineArg("-fpslog");
            if (arg != null && float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out float delay))
            {
                _autoStartAt = Time.realtimeSinceStartup + Mathf.Max(0f, delay);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
            {
                if (_recording)
                {
                    StopAndSave();
                }
                else
                {
                    Begin();
                }
            }

            if (_autoStartAt > 0f && Time.realtimeSinceStartup >= _autoStartAt)
            {
                _autoStartAt = -1f;
                Begin();
                _autoStopAt = Time.realtimeSinceStartup + autoDuration;
            }

            if (_recording)
            {
                _frameTimes.Add(Time.unscaledDeltaTime);
                if (_autoStopAt > 0f && Time.realtimeSinceStartup >= _autoStopAt)
                {
                    _autoStopAt = -1f;
                    StopAndSave();
                }
            }
        }

        public void Begin()
        {
            _frameTimes.Clear();
            _recording = true;
            _lastResult = null;
        }

        public string StopAndSave()
        {
            _recording = false;
            if (_frameTimes.Count < 10)
            {
                _lastResult = "프레임이 너무 적어 저장하지 않았다";
                return null;
            }

            double total = 0;
            foreach (float dt in _frameTimes)
            {
                total += dt;
            }

            double averageFps = _frameTimes.Count / total;
            var sorted = new List<float>(_frameTimes);
            sorted.Sort((a, b) => b.CompareTo(a));
            int slowCount = Mathf.Max(1, sorted.Count / 100);
            double slowTotal = 0;
            for (int i = 0; i < slowCount; i++)
            {
                slowTotal += sorted[i];
            }

            double onePercentLow = slowCount / slowTotal;

            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "FpsLogs");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "fps_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
            var csv = new StringBuilder();
            csv.AppendLine("# Last Gamble FPS log");
            csv.AppendLine("# date," + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            csv.AppendLine("# cpu," + Escape(SystemInfo.processorType) + " (" + SystemInfo.processorCount + " threads)");
            csv.AppendLine("# gpu," + Escape(SystemInfo.graphicsDeviceName) + " (" + SystemInfo.graphicsMemorySize + " MB)");
            csv.AppendLine("# ram_mb," + SystemInfo.systemMemorySize);
            csv.AppendLine("# resolution," + Screen.width + "x" + Screen.height + " @ " + Screen.currentResolution.refreshRateRatio.value.ToString("F0", CultureInfo.InvariantCulture) + "Hz");
            csv.AppendLine("# vsync," + QualitySettings.vSyncCount + ",target_frame_rate," + Application.targetFrameRate);
            csv.AppendLine("# frames," + _frameTimes.Count + ",seconds," + total.ToString("F2", CultureInfo.InvariantCulture));
            csv.AppendLine("# average_fps," + averageFps.ToString("F1", CultureInfo.InvariantCulture));
            csv.AppendLine("# one_percent_low_fps," + onePercentLow.ToString("F1", CultureInfo.InvariantCulture));
            csv.AppendLine("frame,frame_time_ms");
            for (int i = 0; i < _frameTimes.Count; i++)
            {
                csv.AppendLine(i + "," + (_frameTimes[i] * 1000f).ToString("F3", CultureInfo.InvariantCulture));
            }

            File.WriteAllText(path, csv.ToString(), new UTF8Encoding(false));
            _lastResult = "평균 " + averageFps.ToString("F1") + " FPS · 1% Low " + onePercentLow.ToString("F1") + " FPS · " + _frameTimes.Count + "프레임";
            Debug.Log("[FpsLogger] " + _lastResult + " → " + path);
            return path;
        }

        private void OnGUI()
        {
            if (!_recording && _lastResult == null)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                _style.normal.textColor = new Color(1f, 0.8f, 0.5f);
            }

            string text = _recording ? "● FPS 기록 중 (" + _frameTimes.Count + "프레임) — F9로 정지" : "FPS: " + _lastResult;
            GUI.Label(new Rect(12f, Screen.height - 30f, 700f, 24f), text, _style);
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace(",", " ");
        }
    }
}
