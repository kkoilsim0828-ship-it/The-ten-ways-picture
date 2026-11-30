using System;
using System.Globalization;
using OxSearch.Core;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 시험 진행자용 설정 화면(시제품기획서 2절: 모든 판정 값은 시험 중 조정 가능).
    /// 여는 법: 세 손가락으로 동시에 탭(휴대폰) 또는 F1(에디터).
    /// 열려 있는 동안은 1장의 시간과 입력이 멈춘다.
    /// 주의: 세 손가락 탭의 첫 손가락은 1장에서 "화면을 건드림"으로 기록된다.
    /// </summary>
    public sealed class TesterPanel : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        private string stamina, wait, hintBreaks, pulseInterval, pulseIntensity;
        private int variant, exhaustedFeedback;
        private bool glow;
        private string message = "";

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
            var t = PrototypeApp.Instance.Tuning;
            stamina = t.staminaSwipes.ToString(CultureInfo.InvariantCulture);
            wait = t.waitSeconds.ToString(CultureInfo.InvariantCulture);
            hintBreaks = t.hintAfterBreaks.ToString(CultureInfo.InvariantCulture);
            pulseInterval = t.presencePulseInterval.ToString(CultureInfo.InvariantCulture);
            pulseIntensity = t.presencePulseIntensity.ToString(CultureInfo.InvariantCulture);
            variant = (int)t.hintVariant;
            exhaustedFeedback = (int)t.exhaustedSwipeFeedback;
            glow = t.waitProgressGlow;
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
            GUILayout.Label("시험 진행자 설정 — 1장");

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

            GUILayout.Space(10);
            if (GUILayout.Button("적용하고 1장 처음부터", GUILayout.Height(44))) Apply();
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

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(260));
            value = GUILayout.TextField(value ?? "", GUILayout.MinWidth(80));
            GUILayout.EndHorizontal();
            return value;
        }

        private void Apply()
        {
            try
            {
                var t = new ChapterOneTuning
                {
                    staminaSwipes = int.Parse(stamina, CultureInfo.InvariantCulture),
                    waitSeconds = float.Parse(wait, CultureInfo.InvariantCulture),
                    hintVariant = (HintVariant)variant,
                    hintAfterBreaks = int.Parse(hintBreaks, CultureInfo.InvariantCulture),
                    exhaustedSwipeFeedback = (ExhaustedSwipeFeedback)exhaustedFeedback,
                    presencePulseInterval = float.Parse(pulseInterval, CultureInfo.InvariantCulture),
                    presencePulseIntensity = float.Parse(pulseIntensity, CultureInfo.InvariantCulture),
                    waitProgressGlow = glow
                };
                t.Validate();
                PrototypeApp.Instance.Tuning = t;
                PrototypeApp.Instance.StartChapterOne();
                IsOpen = false;
            }
            catch (Exception e)
            {
                message = "값 오류: " + e.Message;
            }
        }
    }
}
