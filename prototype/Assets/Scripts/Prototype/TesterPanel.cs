using System;
using System.Globalization;
using OxSearch.Core;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 시험 진행자용 설정 화면(시제품기획서 2절: 모든 판정 값은 시험 중 조정 가능).
    /// 여는 법: 세 손가락으로 동시에 탭(휴대폰) 또는 F1(에디터).
    /// 열려 있는 동안은 장의 시간과 입력이 멈춘다.
    /// 주의: 1장에서는 세 손가락 탭의 첫 손가락이 "화면을 건드림"으로 기록된다.
    /// </summary>
    public sealed class TesterPanel : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        private int chapterIndex;
        private string message = "";

        // 1장
        private string stamina, wait, hintBreaks, pulseInterval, pulseIntensity;
        private int variant, exhaustedFeedback;
        private bool glow;

        // 4장
        private string mult, idleForce, releaseAccept, approachHold, dragToEdge, refTaps, holdEffort, maxHaptic, cloudSecs;

        // 8장
        private string wait8, birdInterval, birdVisible, bloom, putDownAfter;
        private bool putDownEnabled;

        private static readonly string[] VariantLabels = { "A안 (안내 없음)", "B안 (노파 한마디)" };
        private static readonly string[] FeedbackLabels = { "흔들림", "무반응" };

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) Toggle();

            if (Input.touchCount >= 3)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    if (Input.GetTouch(i).phase == TouchPhase.Began)
                    {
                        Toggle();
                        break;
                    }
                }
            }
        }

        private void Toggle()
        {
            IsOpen = !IsOpen;
            if (IsOpen) LoadFields();
        }

        private void LoadFields()
        {
            var app = PrototypeApp.Instance;
            chapterIndex = Math.Max(0, Array.IndexOf(PrototypeApp.Chapters, app.CurrentChapter));

            var t1 = app.TuningOne;
            stamina = S(t1.staminaSwipes);
            wait = S(t1.waitSeconds);
            hintBreaks = S(t1.hintAfterBreaks);
            pulseInterval = S(t1.presencePulseInterval);
            pulseIntensity = S(t1.presencePulseIntensity);
            variant = (int)t1.hintVariant;
            exhaustedFeedback = (int)t1.exhaustedSwipeFeedback;
            glow = t1.waitProgressGlow;

            var t4 = app.TuningFour;
            mult = S(t4.oxForceMultiplier);
            idleForce = S(t4.idleOxForce);
            releaseAccept = S(t4.releaseAcceptSeconds);
            approachHold = S(t4.approachHoldSeconds);
            dragToEdge = S(t4.dragToEdgeSeconds);
            refTaps = S(t4.referenceTapsPerSecond);
            holdEffort = S(t4.holdEffort);
            maxHaptic = S(t4.maxHapticIntensity);
            cloudSecs = S(t4.cloudSeconds);

            var t8 = app.TuningEight;
            wait8 = S(t8.waitSeconds);
            birdInterval = S(t8.birdIntervalSeconds);
            birdVisible = S(t8.birdVisibleSeconds);
            bloom = S(t8.bloomSeconds);
            putDownAfter = S(t8.putDownMessageAfterSeconds);
            putDownEnabled = t8.putDownMessageEnabled;

            message = "";
        }

        private void OnGUI()
        {
            if (!IsOpen) return;

            float scale = Mathf.Max(1f, Screen.height / 1100f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            GUILayout.BeginArea(new Rect(12, 12, w - 24, h - 24), GUI.skin.box);
            GUILayout.Label("시험 진행자 설정 (지금: " + PrototypeApp.Instance.CurrentChapter + "장)");

            var labels = new string[PrototypeApp.Chapters.Length];
            for (int i = 0; i < labels.Length; i++) labels[i] = PrototypeApp.Chapters[i] + "장";
            chapterIndex = GUILayout.Toolbar(chapterIndex, labels);
            int chapter = PrototypeApp.Chapters[chapterIndex];

            GUILayout.Space(6);
            if (chapter == 1) DrawChapterOne();
            else if (chapter == 4) DrawChapterFour();
            else if (chapter == 8) DrawChapterEight();

            GUILayout.Space(10);
            if (GUILayout.Button("적용하고 " + chapter + "장 처음부터", GUILayout.Height(44))) Apply(chapter);
            if (GUILayout.Button("로그 내보내기", GUILayout.Height(44)))
            {
                string path = PrototypeApp.Instance.ExportLog();
                message = path != null ? "저장: " + path : PrototypeApp.Instance.LastExportPath;
            }
            if (GUILayout.Button("닫기 (설정 적용 안 함)", GUILayout.Height(44))) IsOpen = false;

            GUILayout.Space(6);
            GUILayout.Label("기록된 사건: " + PrototypeApp.Instance.Log.Entries.Count + "건");
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            GUILayout.EndArea();
        }

        private void DrawChapterOne()
        {
            stamina = Field("기력 총량 (스와이프 횟수, 20~80)", stamina);
            wait = Field("대기 시간 (초, 10~40)", wait);
            GUILayout.Label("안내");
            variant = GUILayout.Toolbar(variant, VariantLabels);
            hintBreaks = Field("B안: 대기를 몇 번 깨면 안내", hintBreaks);
            GUILayout.Label("기력 0 이후 스와이프 반응");
            exhaustedFeedback = GUILayout.Toolbar(exhaustedFeedback, FeedbackLabels);
            pulseInterval = Field("존재 진동 간격 (초, 0=끔)", pulseInterval);
            pulseIntensity = Field("존재 진동 세기 (0~1)", pulseIntensity);
            glow = GUILayout.Toggle(glow, "대기 진행 표시 (테두리가 천천히 밝아짐)");
        }

        private void DrawChapterFour()
        {
            mult = Field("소의 힘 배율 (1.1~2.0)", mult);
            idleForce = Field("손 뗐을 때 소의 힘 (0~0.5)", idleForce);
            releaseAccept = Field("손 뗌 인정 시간 (초, 0.5~3)", releaseAccept);
            approachHold = Field("소가 다가오기까지 (초, 1~5)", approachHold);
            dragToEdge = Field("가장자리까지 끌려가는 시간 (초, 5~15)", dragToEdge);
            refTaps = Field("최대 힘이 되는 연타 속도 (초당)", refTaps);
            holdEffort = Field("누르고만 있을 때 힘 (0~1)", holdEffort);
            maxHaptic = Field("진동 최대 세기 (0~1)", maxHaptic);
            cloudSecs = Field("구름 화면 시간 (초)", cloudSecs);
        }

        private void DrawChapterEight()
        {
            wait8 = Field("대기 시간 (초, 30~120)", wait8);
            birdInterval = Field("새 등장 간격 (초, 10~30)", birdInterval);
            birdVisible = Field("새가 머무는 시간 (초)", birdVisible);
            bloom = Field("꽃 연출 길이 (초, 5~15)", bloom);
            putDownEnabled = GUILayout.Toggle(putDownEnabled, "\"휴대폰을 내려놓아도 됩니다\" 문구 사용");
            putDownAfter = Field("문구 시점 (대기 시작 후 초, 10~40)", putDownAfter);
        }

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(280));
            value = GUILayout.TextField(value ?? "", GUILayout.MinWidth(80));
            GUILayout.EndHorizontal();
            return value;
        }

        private void Apply(int chapter)
        {
            try
            {
                var app = PrototypeApp.Instance;
                if (chapter == 1)
                {
                    var t = new ChapterOneTuning
                    {
                        staminaSwipes = I(stamina),
                        waitSeconds = Fl(wait),
                        hintVariant = (HintVariant)variant,
                        hintAfterBreaks = I(hintBreaks),
                        exhaustedSwipeFeedback = (ExhaustedSwipeFeedback)exhaustedFeedback,
                        presencePulseInterval = Fl(pulseInterval),
                        presencePulseIntensity = Fl(pulseIntensity),
                        waitProgressGlow = glow
                    };
                    t.Validate();
                    app.TuningOne = t;
                }
                else if (chapter == 8)
                {
                    var t = new ChapterEightTuning
                    {
                        waitSeconds = Fl(wait8),
                        birdIntervalSeconds = Fl(birdInterval),
                        birdVisibleSeconds = Fl(birdVisible),
                        bloomSeconds = Fl(bloom),
                        putDownMessageEnabled = putDownEnabled,
                        putDownMessageAfterSeconds = Fl(putDownAfter)
                    };
                    t.Validate();
                    app.TuningEight = t;
                }
                else
                {
                    var t = new ChapterFourTuning
                    {
                        oxForceMultiplier = Fl(mult),
                        idleOxForce = Fl(idleForce),
                        releaseAcceptSeconds = Fl(releaseAccept),
                        approachHoldSeconds = Fl(approachHold),
                        dragToEdgeSeconds = Fl(dragToEdge),
                        referenceTapsPerSecond = Fl(refTaps),
                        holdEffort = Fl(holdEffort),
                        maxHapticIntensity = Fl(maxHaptic),
                        cloudSeconds = Fl(cloudSecs)
                    };
                    t.Validate();
                    app.TuningFour = t;
                }
                app.StartChapter(chapter);
                IsOpen = false;
            }
            catch (Exception e)
            {
                message = "값 오류: " + e.Message;
            }
        }

        private static string S(int v) => v.ToString(CultureInfo.InvariantCulture);
        private static string S(float v) => v.ToString(CultureInfo.InvariantCulture);
        private static int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);
        private static float Fl(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
