using System.Collections;
using OxSearch.Core;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 1장 화면과 입력. 규칙 판단은 모두 ChapterOneLogic(Core)에 맡기고,
    /// 여기서는 터치를 읽어 전달하고 결과를 그린다.
    /// </summary>
    public sealed class ChapterOneView : MonoBehaviour
    {
        // 화면 배치(카메라 세로 10유닛 기준)
        private const float CircleCenterY = 0.6f;
        private const float SwipeThresholdFraction = 0.08f; // 화면 너비 대비 최소 이동 거리
        private const float HintSeconds = 3.5f;

        private ChapterOneLogic logic;
        private TesterPanel panel;

        private float diameter;
        private float tileWidth;
        private float scroll;
        private float scrollTarget;

        private Transform stripRoot;
        private Transform tileA;
        private Transform tileB;
        private Transform herder;
        private Vector3 herderBaseScale;
        private Vector3 herderBasePos;
        private LineRenderer staminaRing;
        private LineRenderer frameRing;
        private TextMesh titleText;
        private TextMesh hintText;
        private TextMesh resultText;
        private TextMesh testerText;
        private AudioSource cicada;
        private float hintTimer;
        private Coroutine shake;

        // 터치 추적
        private bool tracking;
        private Vector2 touchStart;
        private int lastTouchCount;

        public void Begin(ChapterOneTuning tuning, EventLog log, TesterPanel testerPanel)
        {
            panel = testerPanel;
            logic = new ChapterOneLogic(tuning, log);
            logic.HapticRequested += intensity => Haptics.Play(intensity);
            logic.BecameExhausted += OnExhausted;
            logic.HintShown += OnHint;
            logic.Solved += OnSolved;
            BuildScene();
        }

        public void SetAppPaused(bool paused)
        {
            if (logic != null) logic.SetPaused(paused);
            tracking = false;
        }

        private void Update()
        {
            if (logic == null) return;
            if (panel != null && panel.IsOpen)
            {
                // 설정 화면이 열려 있는 동안은 시간도 입력도 멈춘다.
                tracking = false;
                lastTouchCount = Input.touchCount;
                return;
            }

            ReadInput();
            logic.Tick(Time.unscaledDeltaTime);
            UpdateVisuals(Time.unscaledDeltaTime);
        }

        // ---------------- 입력 ----------------

        private void ReadInput()
        {
            // 휴대폰에서는 터치만 읽는다(터치가 마우스로도 흉내 내져 두 번 읽히는 것을 막음).
            if (Application.isMobilePlatform)
            {
                int count = Input.touchCount;
                // 손가락이 0개에서 1개 이상이 된 순간만 "닿음"으로 친다(여러 손가락이 대기를 여러 번 깨지 않도록).
                if (lastTouchCount == 0 && count > 0)
                {
                    PointerDown(Input.GetTouch(0).position);
                }
                else if (lastTouchCount > 0 && count == 0)
                {
                    // 마지막 손가락이 떨어짐: 첫 손가락의 끝 위치는 이미 사라졌으므로 직전 위치를 쓴다.
                    PointerUp(lastPointer);
                }
                if (count > 0) lastPointer = Input.GetTouch(0).position;
                lastTouchCount = count;
                return;
            }

            // 에디터·PC에서는 마우스로 시험
            if (Input.GetMouseButtonDown(0)) PointerDown(Input.mousePosition);
            if (Input.GetMouseButtonUp(0)) PointerUp(Input.mousePosition);
        }

        private Vector2 lastPointer;

        private void PointerDown(Vector2 pos)
        {
            tracking = true;
            touchStart = pos;
            lastPointer = pos;
            logic.TouchBegan();
        }

        private void PointerUp(Vector2 pos)
        {
            if (!tracking) return;
            tracking = false;
            Vector2 d = pos - touchStart;
            if (Mathf.Abs(d.x) < Screen.width * SwipeThresholdFraction || Mathf.Abs(d.x) < Mathf.Abs(d.y)) return;

            // 손가락을 왼쪽으로 밀면 풍경의 오른쪽이 나온다.
            int dir = d.x < 0 ? 1 : -1;
            bool moved = logic.Swipe(dir);
            if (moved)
            {
                scrollTarget += dir * diameter * 0.6f;
            }
            else if (logic.State == ChapterOneState.Exhausted &&
                     logic.Tuning.exhaustedSwipeFeedback == ExhaustedSwipeFeedback.Shake)
            {
                if (shake != null) StopCoroutine(shake);
                shake = StartCoroutine(Shake());
            }
        }

        // ---------------- 이벤트 ----------------

        private void OnExhausted()
        {
            // 목동이 털썩 주저앉음
            herder.localScale = new Vector3(herderBaseScale.x * 1.15f, herderBaseScale.y * 0.6f, 1f);
            herder.localPosition = herderBasePos + new Vector3(0f, -herderBaseScale.y * 0.2f, 0f);
        }

        private void OnHint(string line)
        {
            hintText.text = "노파: " + line;
            hintText.gameObject.SetActive(true);
            hintTimer = HintSeconds;
        }

        private void OnSolved()
        {
            cicada.Play();
            resultText.text = "늦은 매미 소리가 들린다\n\n실마리가 열렸다";
            resultText.gameObject.SetActive(true);
            titleText.gameObject.SetActive(false);
        }

        // ---------------- 그리기 ----------------

        private void UpdateVisuals(float dt)
        {
            // 풍경 스크롤(부드럽게 따라감)
            scroll = Mathf.Lerp(scroll, scrollTarget, 1f - Mathf.Exp(-10f * dt));
            float baseX = -Mathf.Repeat(scroll, tileWidth);
            tileA.localPosition = new Vector3(baseX, 0f, 0f);
            tileB.localPosition = new Vector3(baseX + tileWidth, 0f, 0f);

            // 기력 게이지(원 테두리)
            if (logic.State == ChapterOneState.Searching)
            {
                SetArc(staminaRing, logic.StaminaFraction, new Color(0.95f, 0.85f, 0.55f, 0.9f));
            }
            else if (logic.State == ChapterOneState.Exhausted && logic.Tuning.waitProgressGlow)
            {
                // 시험 B안: 대기 진행 표시(테두리가 아주 천천히 밝아짐)
                SetArc(staminaRing, 1f, new Color(1f, 1f, 1f, 0.05f + 0.45f * logic.WaitProgress));
            }
            else
            {
                staminaRing.enabled = false;
            }

            if (hintTimer > 0f)
            {
                hintTimer -= dt;
                if (hintTimer <= 0f) hintText.gameObject.SetActive(false);
            }
        }

        private IEnumerator Shake()
        {
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                stripRoot.localPosition = new Vector3(Mathf.Sin(t * 80f) * 0.06f * (1f - t / 0.25f), 0f, 0f);
                yield return null;
            }
            stripRoot.localPosition = Vector3.zero;
            shake = null;
        }

        private void BuildScene()
        {
            var cam = Camera.main;
            float halfH = cam != null ? cam.orthographicSize : 5f;
            float halfW = halfH * Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            diameter = Mathf.Min(halfW * 2f * 0.88f, halfH * 2f * 0.6f);

            transform.position = new Vector3(0f, CircleCenterY, 0f);
            var circleSprite = ProceduralArt.Circle(256, Color.white);

            // 원형 창(마스크)
            var mask = new GameObject("CircleMask").AddComponent<SpriteMask>();
            mask.transform.SetParent(transform, false);
            mask.sprite = circleSprite;
            mask.transform.localScale = new Vector3(diameter, diameter, 1f);

            // 풍경 띠 두 장(이어 붙여 무한 스크롤)
            var landscape = ProceduralArt.Landscape(256, 3, 7);
            stripRoot = new GameObject("Strip").transform;
            stripRoot.SetParent(transform, false);
            tileWidth = diameter * 3f;
            tileA = MakeMasked("TileA", landscape, stripRoot, new Vector3(diameter, diameter, 1f), 0);
            tileB = MakeMasked("TileB", landscape, stripRoot, new Vector3(diameter, diameter, 1f), 0);

            // 목동(작은 원)
            herder = MakeMasked("Herder", ProceduralArt.Circle(64, new Color(0.85f, 0.55f, 0.35f)), transform,
                new Vector3(diameter * 0.08f, diameter * 0.08f, 1f), 5);
            herderBaseScale = herder.localScale;
            herderBasePos = new Vector3(0f, -diameter * 0.3f, 0f);
            herder.localPosition = herderBasePos;

            // 원 테두리와 기력 게이지
            frameRing = MakeRing("Frame", diameter * 0.5f + 0.02f, 0.03f, 9);
            SetArc(frameRing, 1f, new Color(1f, 1f, 1f, 0.25f));
            staminaRing = MakeRing("Stamina", diameter * 0.5f + 0.09f, 0.07f, 10);

            // 글자
            var font = ProceduralArt.LoadBuiltinFont();
            titleText = MakeText("Title", "소를 찾으시오", new Vector3(0f, diameter * 0.5f + 0.7f, 0f), 0.06f, new Color(1f, 1f, 1f, 0.85f), font);
            hintText = MakeText("Hint", "", new Vector3(0f, -diameter * 0.5f - 0.7f, 0f), 0.055f, new Color(1f, 0.92f, 0.75f), font);
            hintText.gameObject.SetActive(false);
            resultText = MakeText("Result", "", Vector3.zero, 0.06f, Color.white, font);
            resultText.gameObject.SetActive(false);
            testerText = MakeText("TesterHint", "진행자: 세 손가락 탭 또는 F1 → 설정", new Vector3(0f, -halfH - CircleCenterY + 0.4f, 0f), 0.03f, new Color(1f, 1f, 1f, 0.25f), font);

            // 매미 소리
            cicada = gameObject.AddComponent<AudioSource>();
            cicada.playOnAwake = false;
            cicada.clip = ProceduralArt.Cicada(4f);
        }

        private Transform MakeMasked(string name, Sprite sprite, Transform parent, Vector3 scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return go.transform;
        }

        private LineRenderer MakeRing(string name, float radius, float width, int order)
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
            else Debug.LogWarning("원 테두리용 셰이더를 찾지 못했습니다. 테두리가 보이지 않을 수 있습니다.");
            lr.sortingOrder = order;
            lr.alignment = LineAlignment.View;
            ringRadius[lr] = radius;
            return lr;
        }

        private readonly System.Collections.Generic.Dictionary<LineRenderer, float> ringRadius =
            new System.Collections.Generic.Dictionary<LineRenderer, float>();

        /// <summary>12시 방향부터 시계 방향으로 fraction만큼 원호를 그린다.</summary>
        private void SetArc(LineRenderer lr, float fraction, Color color)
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

        private TextMesh MakeText(string name, string text, Vector3 localPos, float size, Color color, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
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
