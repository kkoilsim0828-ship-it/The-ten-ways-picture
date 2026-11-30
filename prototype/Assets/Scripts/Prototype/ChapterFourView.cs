using OxSearch.Core;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 4장 「득우」 화면과 입력. 원 아래 고삐 버튼 하나.
    /// 연타할수록 소가 더 세게 끌고(진동이 세짐), 손을 떼면 소가 멈춰 돌아본다.
    /// 규칙은 ChapterFourLogic(Core)에 있다.
    /// </summary>
    public sealed class ChapterFourView : ChapterView
    {
        private ChapterFourLogic logic;

        private Transform herder;
        private Transform ox;
        private Transform oxEye;
        private LineRenderer rope;
        private Transform button;
        private SpriteRenderer buttonRenderer;
        private TextMesh titleText;
        private TextMesh buttonText;
        private TextMesh resultText;
        private SpriteRenderer cloud;

        private float herderStartX;
        private float edgeX;
        private float oxGap;
        private float buttonRadius;
        private Vector2 buttonCenterLocal;
        private bool mouseHolding;

        public override int ChapterNumber => 4;

        public void Begin(ChapterFourTuning tuning, EventLog log, TesterPanel testerPanel)
        {
            InitLayout(testerPanel);
            logic = new ChapterFourLogic(tuning, log);
            logic.HapticRequested += intensity => Haptics.Play(intensity, 60);
            logic.PulledToEdge += () => cloud.gameObject.SetActive(true);
            logic.Restarted += () => cloud.gameObject.SetActive(false);
            logic.Solved += OnSolved;
            BuildScene();
        }

        public override void SetAppPaused(bool paused)
        {
            if (logic != null) logic.SetPaused(paused);
            mouseHolding = false;
        }

        private void Update()
        {
            if (logic == null) return;
            if (PanelOpen)
            {
                logic.SetHolding(false);
                mouseHolding = false;
                return;
            }

            if (!HandleAdvance()) ReadInput();
            logic.Tick(Time.unscaledDeltaTime);
            UpdateVisuals();
        }

        // ---------------- 입력 ----------------

        private void ReadInput()
        {
            bool holdingNow = false;

            if (Application.isMobilePlatform)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (!OnButton(t.position)) continue;
                    if (t.phase == TouchPhase.Began) logic.Tap();
                    if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) holdingNow = true;
                }
            }
            else
            {
                if (Input.GetMouseButtonDown(0) && OnButton(Input.mousePosition))
                {
                    logic.Tap();
                    mouseHolding = true;
                }
                if (Input.GetMouseButtonUp(0)) mouseHolding = false;
                holdingNow = mouseHolding && Input.GetMouseButton(0);
            }

            logic.SetHolding(holdingNow);
        }

        private bool OnButton(Vector2 screen)
        {
            Vector2 local = ScreenToLocal(screen);
            float dx = local.x - buttonCenterLocal.x;
            float dy = local.y - buttonCenterLocal.y;
            return dx * dx + dy * dy <= buttonRadius * buttonRadius;
        }

        // ---------------- 이벤트 ----------------

        private void OnSolved()
        {
            resultText.text = "소가 다가온다";
            resultText.gameObject.SetActive(true);
            titleText.gameObject.SetActive(false);
            button.gameObject.SetActive(false);
            buttonText.gameObject.SetActive(false);
            MarkFinished();
        }

        // ---------------- 그리기 ----------------

        private void UpdateVisuals()
        {
            // 목동 위치: 0=가운데 왼쪽 시작점, 1=오른쪽 가장자리. 소는 항상 목동보다 오른쪽.
            float hx = Mathf.Lerp(herderStartX, edgeX, logic.Position);
            float gap = oxGap;
            if (logic.State == ChapterFourState.OxTurned || logic.State == ChapterFourState.Solved)
            {
                // 소가 돌아본 뒤 목동 쪽으로 다가옴
                gap = Mathf.Lerp(oxGap, oxGap * 0.35f, logic.ApproachProgress);
            }
            herder.localPosition = new Vector3(hx, 0f, 0f);
            ox.localPosition = new Vector3(hx + gap, 0f, 0f);

            // 소의 눈: 끄는 동안은 오른쪽(바깥)을 봄, 돌아보면 왼쪽(목동)을 봄
            bool facingHerder = logic.State == ChapterFourState.OxTurned || logic.State == ChapterFourState.Solved;
            oxEye.localPosition = new Vector3(facingHerder ? -0.25f : 0.25f, 0.15f, 0f);

            // 고삐 줄: 당기는 힘이 셀수록 팽팽하고 밝게
            rope.positionCount = 2;
            rope.SetPosition(0, new Vector3(hx, 0f, 0f));
            rope.SetPosition(1, new Vector3(hx + gap, 0f, 0f));
            float a = 0.35f + 0.6f * logic.Effort;
            var ropeColor = new Color(0.9f, 0.8f, 0.6f, a);
            rope.startColor = ropeColor;
            rope.endColor = ropeColor;

            // 버튼: 누르고 있으면 진하게
            buttonRenderer.color = logic.Holding ? new Color(0.95f, 0.85f, 0.55f, 0.9f) : new Color(1f, 1f, 1f, 0.25f);
        }

        private void BuildScene()
        {
            MakeCircleMask();

            // 배경(원 안 들판)
            MakeSprite("Field", ProceduralArt.Circle(256, new Color(0.30f, 0.38f, 0.32f)), null,
                new Vector3(Diameter, Diameter, 1f), 0, true);

            float r = Diameter * 0.5f;
            herderStartX = -r * 0.45f;
            oxGap = r * 0.5f;
            // 목동이 이 위치에 오면 소가 원 밖으로 끌고 나간 것(가장자리)
            edgeX = r * 0.95f - oxGap;

            rope = MakeLine("Rope", 0.04f, 4);

            herder = MakeSprite("Herder", ProceduralArt.Circle(64, new Color(0.85f, 0.55f, 0.35f)), null,
                new Vector3(Diameter * 0.09f, Diameter * 0.09f, 1f), 5, true);
            ox = MakeSprite("Ox", ProceduralArt.Circle(64, new Color(0.15f, 0.15f, 0.15f)), null,
                new Vector3(Diameter * 0.2f, Diameter * 0.15f, 1f), 5, true);
            oxEye = MakeSprite("OxEye", ProceduralArt.Circle(32, Color.white), ox,
                new Vector3(0.15f, 0.2f, 1f), 6, true);

            MakeFrameRing();

            titleText = MakeText("Title", "고삐를 잡았다", new Vector3(0f, r + 0.7f, 0f), 0.06f, new Color(1f, 1f, 1f, 0.85f));
            resultText = MakeText("Result", "", new Vector3(0f, r * 0.45f, 0f), 0.06f, Color.white);
            resultText.gameObject.SetActive(false);

            // 고삐 버튼(원 아래, 엄지가 닿는 곳)
            buttonRadius = Mathf.Min(r * 0.45f, 0.9f);
            buttonCenterLocal = new Vector2(0f, -r - buttonRadius - 0.5f);
            button = MakeSprite("RopeButton", CircleSprite, null, new Vector3(buttonRadius * 2f, buttonRadius * 2f, 1f), 8, false);
            button.localPosition = new Vector3(buttonCenterLocal.x, buttonCenterLocal.y, 0f);
            buttonRenderer = button.GetComponent<SpriteRenderer>();
            buttonText = MakeText("RopeButtonLabel", "고삐", new Vector3(buttonCenterLocal.x, buttonCenterLocal.y, 0f), 0.05f, new Color(0.1f, 0.1f, 0.1f));

            // 구름(가장자리에 닿았을 때)
            cloud = MakeSprite("Cloud", ProceduralArt.Circle(256, new Color(0.92f, 0.92f, 0.95f, 0.95f)), null,
                new Vector3(Diameter, Diameter, 1f), 15, true).GetComponent<SpriteRenderer>();
            var cloudText = MakeText("CloudText", "구름 속으로…", Vector3.zero, 0.06f, new Color(0.3f, 0.3f, 0.35f));
            cloudText.transform.SetParent(cloud.transform, true);
            cloud.gameObject.SetActive(false);
        }
    }
}
