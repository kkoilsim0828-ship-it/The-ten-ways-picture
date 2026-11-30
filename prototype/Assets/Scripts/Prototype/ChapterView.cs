using System.Collections.Generic;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 장(chapter) 화면의 공통 부분: 원형 창 배치, 원 테두리, 글자, 성공 뒤 "탭하면 다음 장".
    /// </summary>
    public abstract class ChapterView : MonoBehaviour
    {
        protected const float CircleCenterY = 0.6f;

        /// <summary>성공 뒤 다음 장으로 넘어가는 탭을 받기 전 기다리는 시간(초). 실수로 바로 넘어가지 않게.</summary>
        private const float AdvanceDelaySeconds = 2f;

        protected TesterPanel Panel { get; private set; }
        protected float Diameter { get; private set; }
        protected float HalfHeight { get; private set; }
        protected Font UiFont { get; private set; }
        protected Sprite CircleSprite { get; private set; }

        private readonly Dictionary<LineRenderer, float> ringRadius = new Dictionary<LineRenderer, float>();
        private bool finished;
        private float finishedAt;
        private TextMesh advanceText;

        /// <summary>장 번호(1, 4, 8).</summary>
        public abstract int ChapterNumber { get; }

        /// <summary>앱이 내려감(true) / 다시 올라옴(false).</summary>
        public abstract void SetAppPaused(bool paused);

        protected void InitLayout(TesterPanel panel)
        {
            Panel = panel;
            var cam = Camera.main;
            HalfHeight = cam != null ? cam.orthographicSize : 5f;
            float halfW = HalfHeight * Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            Diameter = Mathf.Min(halfW * 2f * 0.88f, HalfHeight * 2f * 0.6f);
            transform.position = new Vector3(0f, CircleCenterY, 0f);
            UiFont = ProceduralArt.LoadBuiltinFont();
            CircleSprite = ProceduralArt.Circle(256, Color.white);

            MakeText("TesterHint", "진행자: 세 손가락 탭 또는 F1 → 설정",
                new Vector3(0f, -HalfHeight - CircleCenterY + 0.4f, 0f), 0.03f, new Color(1f, 1f, 1f, 0.25f));
            advanceText = MakeText("Advance", "", new Vector3(0f, -Diameter * 0.5f - 1.3f, 0f), 0.04f, new Color(1f, 1f, 1f, 0.5f));
            advanceText.gameObject.SetActive(false);
        }

        protected bool PanelOpen => Panel != null && Panel.IsOpen;

        /// <summary>이 장을 마쳤는지(성공 또는 엔딩).</summary>
        public bool IsFinished => finished;

        /// <summary>장을 마쳤음을 표시. 잠시 뒤부터 화면을 탭하면 다음 장으로 넘어간다.</summary>
        protected void MarkFinished()
        {
            finished = true;
            finishedAt = Time.unscaledTime;
        }

        /// <summary>성공 뒤 다음 장 넘어가기를 처리한다. 처리했으면 true(이번 프레임의 다른 입력은 무시).</summary>
        protected bool HandleAdvance()
        {
            if (!finished) return false;
            if (Time.unscaledTime - finishedAt < AdvanceDelaySeconds) return true;

            int next = PrototypeApp.NextChapterAfter(ChapterNumber);
            if (!advanceText.gameObject.activeSelf)
            {
                advanceText.text = next > 0 ? "탭하면 다음: " + next + "장" : "시제품에 준비된 장을 모두 마쳤습니다";
                advanceText.gameObject.SetActive(true);
            }
            if (next > 0 && PointerPressedThisFrame())
            {
                PrototypeApp.Instance.StartChapter(next);
            }
            return true;
        }

        protected static bool PointerPressedThisFrame()
        {
            if (Application.isMobilePlatform)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
                }
                return false;
            }
            return Input.GetMouseButtonDown(0);
        }

        /// <summary>화면 좌표를 이 장의 로컬 좌표(원 중심 기준, 유닛)로 바꾼다.</summary>
        protected Vector2 ScreenToLocal(Vector2 screen)
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.zero;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            return new Vector2(world.x - transform.position.x, world.y - transform.position.y);
        }

        protected SpriteMask MakeCircleMask()
        {
            var mask = new GameObject("CircleMask").AddComponent<SpriteMask>();
            mask.transform.SetParent(transform, false);
            mask.sprite = CircleSprite;
            mask.transform.localScale = new Vector3(Diameter, Diameter, 1f);
            return mask;
        }

        protected Transform MakeSprite(string name, Sprite sprite, Transform parent, Vector3 scale, int order, bool masked)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.maskInteraction = masked ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
            return go.transform;
        }

        protected LineRenderer MakeLine(string name, float width, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.widthMultiplier = width;
            lr.numCapVertices = 4;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader != null) lr.material = new Material(shader);
            else Debug.LogWarning("선 그리기용 셰이더를 찾지 못했습니다. 선이 보이지 않을 수 있습니다.");
            lr.sortingOrder = order;
            lr.alignment = LineAlignment.View;
            return lr;
        }

        protected LineRenderer MakeRing(string name, float radius, float width, int order)
        {
            var lr = MakeLine(name, width, order);
            ringRadius[lr] = radius;
            return lr;
        }

        /// <summary>12시 방향부터 시계 방향으로 fraction만큼 원호를 그린다.</summary>
        protected void SetArc(LineRenderer lr, float fraction, Color color)
        {
            fraction = Mathf.Clamp01(fraction);
            if (fraction <= 0f)
            {
                lr.enabled = false;
                return;
            }
            lr.enabled = true;
            lr.startColor = color;
            lr.endColor = color;
            float radius = ringRadius[lr];
            int segments = Mathf.Max(2, Mathf.CeilToInt(96 * fraction) + 1);
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 0.5f - (float)i / (segments - 1) * fraction * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }
        }

        /// <summary>원 테두리(얇은 회색)를 그린다.</summary>
        protected void MakeFrameRing()
        {
            var frame = MakeRing("Frame", Diameter * 0.5f + 0.02f, 0.03f, 9);
            SetArc(frame, 1f, new Color(1f, 1f, 1f, 0.25f));
        }

        protected TextMesh MakeText(string name, string text, Vector3 localPos, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            if (UiFont != null)
            {
                tm.font = UiFont;
                go.GetComponent<MeshRenderer>().sharedMaterial = UiFont.material;
            }
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sortingOrder = 20;
            return tm;
        }
    }
}
