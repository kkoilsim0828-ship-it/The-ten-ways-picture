using System;
using System.IO;
using OxSearch.Core;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 시제품 전체를 잡는 객체.
    /// - 화면 꺼짐 방지, 세로 고정
    /// - 장 전환(1장 → 4장 → 8장)
    /// - 사건 기록(EventLog) 보관과 CSV 내보내기
    /// - 앱이 내려감/올라옴을 현재 장에 전달
    /// </summary>
    public sealed class PrototypeApp : MonoBehaviour
    {
        /// <summary>시제품에 들어 있는 장(시험 순서대로).</summary>
        public static readonly int[] Chapters = { 1, 4 };

        public static PrototypeApp Instance { get; private set; }

        public EventLog Log { get; } = new EventLog();
        public ChapterOneTuning TuningOne { get; set; } = new ChapterOneTuning();
        public ChapterFourTuning TuningFour { get; set; } = new ChapterFourTuning();
        public string LastExportPath { get; private set; }
        public int CurrentChapter => current != null ? current.ChapterNumber : 0;

        private ChapterView current;
        private TesterPanel panel;
        private string sessionId;

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // 시제품기획서 2-3절: 화면 꺼짐은 반드시 막는다(대기 판정의 전제).
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
            Application.targetFrameRate = 60;

            sessionId = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            EnsureCamera();
            panel = gameObject.AddComponent<TesterPanel>();
            StartChapter(Chapters[0]);
        }

        /// <summary>다음 장 번호. 없으면 0.</summary>
        public static int NextChapterAfter(int chapter)
        {
            int i = Array.IndexOf(Chapters, chapter);
            return i >= 0 && i + 1 < Chapters.Length ? Chapters[i + 1] : 0;
        }

        public void StartChapter(int chapter)
        {
            if (current != null) Destroy(current.gameObject);
            current = null;

            var go = new GameObject("Chapter" + chapter);
            switch (chapter)
            {
                case 1:
                    var one = go.AddComponent<ChapterOneView>();
                    one.Begin(TuningOne, Log, panel);
                    current = one;
                    break;
                case 4:
                    var four = go.AddComponent<ChapterFourView>();
                    four.Begin(TuningFour, Log, panel);
                    current = four;
                    break;
                default:
                    Destroy(go);
                    Debug.LogError("시제품에 없는 장입니다: " + chapter);
                    break;
            }
        }

        public string ExportLog()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "oxsearch_log_" + sessionId + ".csv");
                File.WriteAllText(path, Log.ToCsv());
                LastExportPath = path;
                return path;
            }
            catch (Exception e)
            {
                Debug.LogError("로그 내보내기 실패: " + e.Message);
                LastExportPath = "실패: " + e.Message;
                return null;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (current != null) current.SetAppPaused(paused);
            // 앱이 내려가는 순간 운영체제가 앱을 정리할 수 있으므로, 그때마다 로그를 파일로 남긴다.
            if (paused) ExportLog();
        }

        private void OnApplicationQuit()
        {
            ExportLog();
        }

        private static void EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.09f);
        }
    }
}
