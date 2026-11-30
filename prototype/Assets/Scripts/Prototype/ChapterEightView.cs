using OxSearch.Core;
using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 8장 「인우구망」 화면과 입력. 원 안이 완전히 비어 있고, 장 제목도 버튼도 없다.
    /// - 아무 데나 탭: 대기가 처음부터(표시 없음)
    /// - 새가 물고 온 꽃 탭: 꽃이 퍼졌다가 사라지고 대기가 처음부터
    /// - 일시정지 메뉴: 뒤로 가기(안드로이드), Esc(에디터), 또는 화면 모서리를 1초 길게 누르기
    /// 규칙은 ChapterEightLogic(Core)에 있다.
    /// </summary>
    public sealed class ChapterEightView : ChapterView
    {
        private const float CornerFraction = 0.15f;   // 모서리 영역 크기(화면 너비 대비)
        private const float CornerHoldSeconds = 1f;
        private const int FlowerCount = 24;
        private const float PutDownFadeIn = 1f, PutDownHold = 3f, PutDownFadeOut = 1f;
        private const float RevealFadeSeconds = 3f;

        private ChapterEightLogic logic;

        private Transform bird;
        private float birdRadius;
        private bool birdLeftToRight = true;
        private Transform[] flowers;
        private SpriteRenderer[] flowerRenderers;
        private Vector3[] flowerTargets;
        private TextMesh putDownText;
        private float putDownTimer = -1f;
        private Transform revealRoot;
        private SpriteRenderer[] revealRenderers;
        private float revealTimer = -1f;
        private TextMesh endText;
        private AudioSource wind;

        // 모서리 길게 누르기
        private bool cornerHolding;
        private float cornerTimer;

        public override int ChapterNumber => 8;

        public void Begin(ChapterEightTuning tuning, EventLog log, TesterPanel testerPanel)
        {
            InitLayout(testerPanel);
            logic = new ChapterEightLogic(tuning, log);
            logic.BirdArrived += OnBirdArrived;
            logic.BirdLeft += () => bird.gameObject.SetActive(false);
            logic.Bloomed += OnBloomed;
            logic.BloomEnded += () => SetFlowersActive(false);
            logic.PutDownMessage += () => putDownTimer = 0f;
            logic.Revealed += OnRevealed;
            logic.Stopped += OnStopped;
            BuildScene();
        }

        public override void SetAppPaused(bool paused)
        {
            if (logic != null) logic.SetPaused(paused);
            cornerHolding = false;
            if (wind != null)
            {
                if (paused) wind.Pause();
                else if (!logic.IsFinished) wind.UnPause();
            }
        }

        private void Update()
        {
            if (logic == null) return;
            float dt = Time.unscaledDeltaTime;
            if (PanelOpen)
            {
                cornerHolding = false;
                return;
            }

            if (!HandleAdvance() && logic.State != ChapterEightState.MenuOpen) ReadInput(dt);
            logic.Tick(dt);
            UpdateVisuals(dt);
        }

        // ---------------- 입력 ----------------

        private void ReadInput(float dt)
        {
            // 뒤로 가기(안드로이드) / Esc(에디터) → 일시정지 메뉴
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                logic.OpenMenu();
                cornerHolding = false;
                return;
            }

            if (Application.isMobilePlatform)
            {
                bool anyDown = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began) PointerDown(t.position);
                    if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) anyDown = true;
                }
                if (!anyDown) PointerReleased();
            }
            else
            {
                if (Input.GetMouseButtonDown(0)) PointerDown(Input.mousePosition);
                if (!Input.GetMouseButton(0)) PointerReleased();
            }

            if (cornerHolding)
            {
                cornerTimer += dt;
                if (cornerTimer >= CornerHoldSeconds)
                {
                    cornerHolding = false;
                    logic.OpenMenu();
                }
            }
        }

        private void PointerDown(Vector2 screen)
        {
            if (logic.BirdVisible && OnBird(screen))
            {
                logic.TapFlower();
                return;
            }
            if (InCorner(screen))
            {
                // 모서리는 1초를 기다려 메뉴인지 일반 탭인지 가른다(대기가 두 번 깨지지 않게).
                cornerHolding = true;
                cornerTimer = 0f;
                return;
            }
            logic.Touch();
        }

        private void PointerReleased()
        {
            if (!cornerHolding) return;
            // 1초 전에 뗌: 일반 탭으로 친다.
            cornerHolding = false;
            logic.Touch();
        }

        private static bool InCorner(Vector2 screen)
        {
            float size = Screen.width * CornerFraction;
            bool left = screen.x <= size, right = screen.x >= Screen.width - size;
            bool bottom = screen.y <= size, top = screen.y >= Screen.height - size;
            return (left || right) && (bottom || top);
        }

        private bool OnBird(Vector2 screen)
        {
            Vector2 local = ScreenToLocal(screen);
            float dx = local.x - bird.localPosition.x;
            float dy = local.y - bird.localPosition.y;
            float r = birdRadius * 1.8f; // 손가락이 닿기 쉽게 넉넉히
            return dx * dx + dy * dy <= r * r;
        }

        // ---------------- 일시정지 메뉴 ----------------

        private void OnGUI()
        {
            if (logic == null || logic.State != ChapterEightState.MenuOpen || PanelOpen) return;

            float scale = Mathf.Max(1f, Screen.height / 1100f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            float bw = Mathf.Min(320f, w - 40f);

            GUILayout.BeginArea(new Rect((w - bw) * 0.5f, h * 0.5f - 70f, bw, 140f));
            if (GUILayout.Button("여기서 멈추기", GUILayout.Height(60))) logic.ChooseStop();
            GUILayout.Space(12);
            if (GUILayout.Button("돌아가기", GUILayout.Height(60))) logic.ChooseReturn();
            GUILayout.EndArea();
        }

        // ---------------- 이벤트 ----------------

        private void OnBirdArrived()
        {
            birdLeftToRight = !birdLeftToRight;
            bird.gameObject.SetActive(true);
        }

        private void OnBloomed()
        {
            bird.gameObject.SetActive(false);
            var rnd = new System.Random();
            float r = Diameter * 0.45f;
            for (int i = 0; i < FlowerCount; i++)
            {
                float a = (float)(rnd.NextDouble() * Mathf.PI * 2.0);
                float d = Mathf.Sqrt((float)rnd.NextDouble()) * r;
                flowerTargets[i] = new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0f);
                flowers[i].localPosition = bird.localPosition;
            }
            SetFlowersActive(true);
        }

        private void OnRevealed()
        {
            bird.gameObject.SetActive(false);
            SetFlowersActive(false);
            wind.Stop();
            revealRoot.gameObject.SetActive(true);
            revealTimer = 0f;
            MarkFinished();
        }

        private void OnStopped()
        {
            bird.gameObject.SetActive(false);
            SetFlowersActive(false);
            wind.Stop();
            endText.text = "「빈 원」\n\n끝";
            endText.gameObject.SetActive(true);
            MarkFinished();
        }

        // ---------------- 그리기 ----------------

        private void UpdateVisuals(float dt)
        {
            float r = Diameter * 0.5f;

            // 새: 원을 가로질러 날아감
            if (bird.gameObject.activeSelf)
            {
                float p = logic.BirdProgress;
                float x = Mathf.Lerp(-r * 0.9f, r * 0.9f, birdLeftToRight ? p : 1f - p);
                float y = r * 0.25f + Mathf.Sin(p * Mathf.PI * 3f) * r * 0.08f;
                bird.localPosition = new Vector3(x, y, 0f);
            }

            // 꽃: 퍼졌다가 끝 무렵 옅어짐
            if (logic.State == ChapterEightState.Blooming)
            {
                float p = logic.BloomProgress;
                float spread = Mathf.Clamp01(p * 10f);       // 처음 1초 동안 퍼짐
                float alpha = 1f - Mathf.Clamp01((p - 0.7f) / 0.3f);
                for (int i = 0; i < FlowerCount; i++)
                {
                    flowers[i].localPosition = Vector3.Lerp(flowers[i].localPosition, flowerTargets[i], spread);
                    flowerRenderers[i].color = new Color(1f, 0.7f, 0.8f, alpha);
                }
            }

            // "휴대폰을 내려놓아도 됩니다"
            if (putDownTimer >= 0f)
            {
                putDownTimer += dt;
                float a;
                if (putDownTimer < PutDownFadeIn) a = putDownTimer / PutDownFadeIn;
                else if (putDownTimer < PutDownFadeIn + PutDownHold) a = 1f;
                else a = 1f - (putDownTimer - PutDownFadeIn - PutDownHold) / PutDownFadeOut;
                a = Mathf.Clamp01(a);
                putDownText.color = new Color(1f, 1f, 1f, 0.6f * a);
                putDownText.gameObject.SetActive(a > 0f);
                if (putDownTimer > PutDownFadeIn + PutDownHold + PutDownFadeOut) putDownTimer = -1f;
            }

            // 드러남: 1장·4장 장면이 원 안에 겹쳐 보임
            if (revealTimer >= 0f)
            {
                revealTimer += dt;
                float a = Mathf.Clamp01(revealTimer / RevealFadeSeconds) * 0.7f;
                foreach (var sr in revealRenderers)
                {
                    var c = sr.color;
                    sr.color = new Color(c.r, c.g, c.b, a);
                }
            }
        }

        private void SetFlowersActive(bool active)
        {
            for (int i = 0; i < FlowerCount; i++) flowers[i].gameObject.SetActive(active);
        }

        private void BuildScene()
        {
            MakeCircleMask();
            MakeSprite("Empty", ProceduralArt.Circle(256, new Color(0.11f, 0.11f, 0.12f)), null,
                new Vector3(Diameter, Diameter, 1f), 0, true);
            MakeFrameRing();

            // 새(꽃을 문 작은 새)
            birdRadius = Diameter * 0.05f;
            bird = MakeSprite("Bird", ProceduralArt.Circle(64, new Color(0.75f, 0.75f, 0.78f)), null,
                new Vector3(birdRadius * 2f, birdRadius * 1.4f, 1f), 6, true);
            MakeSprite("Flower", ProceduralArt.Circle(32, new Color(1f, 0.6f, 0.75f)), bird,
                new Vector3(0.45f, 0.6f, 1f), 7, true).localPosition = new Vector3(0.55f, -0.1f, 0f);
            bird.gameObject.SetActive(false);

            // 퍼지는 꽃
            var petal = ProceduralArt.Circle(32, Color.white);
            flowers = new Transform[FlowerCount];
            flowerRenderers = new SpriteRenderer[FlowerCount];
            flowerTargets = new Vector3[FlowerCount];
            for (int i = 0; i < FlowerCount; i++)
            {
                float s = Diameter * (0.06f + 0.04f * (i % 3));
                flowers[i] = MakeSprite("Petal" + i, petal, null, new Vector3(s, s, 1f), 8, true);
                flowerRenderers[i] = flowers[i].GetComponent<SpriteRenderer>();
            }
            SetFlowersActive(false);

            putDownText = MakeText("PutDown", "휴대폰을 내려놓아도 됩니다", new Vector3(0f, -Diameter * 0.5f - 0.7f, 0f), 0.045f, new Color(1f, 1f, 1f, 0f));
            putDownText.gameObject.SetActive(false);

            // 드러남: 1장 풍경 + 4장 목동과 소
            revealRoot = new GameObject("Reveal").transform;
            revealRoot.SetParent(transform, false);
            var land = MakeSprite("RevealLandscape", ProceduralArt.Landscape(256, 3, 7), revealRoot, new Vector3(Diameter, Diameter, 1f), 2, true);
            var herder = MakeSprite("RevealHerder", ProceduralArt.Circle(64, new Color(0.85f, 0.55f, 0.35f)), revealRoot,
                new Vector3(Diameter * 0.09f, Diameter * 0.09f, 1f), 3, true);
            herder.localPosition = new Vector3(-Diameter * 0.12f, -Diameter * 0.2f, 0f);
            var ox = MakeSprite("RevealOx", ProceduralArt.Circle(64, new Color(0.15f, 0.15f, 0.15f)), revealRoot,
                new Vector3(Diameter * 0.2f, Diameter * 0.15f, 1f), 3, true);
            ox.localPosition = new Vector3(Diameter * 0.08f, -Diameter * 0.2f, 0f);
            revealRenderers = revealRoot.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in revealRenderers)
            {
                var c = sr.color;
                sr.color = new Color(c.r, c.g, c.b, 0f);
            }
            land.gameObject.SetActive(true);
            revealRoot.gameObject.SetActive(false);

            endText = MakeText("End", "", Vector3.zero, 0.06f, new Color(1f, 1f, 1f, 0.85f));
            endText.gameObject.SetActive(false);

            // 아주 낮은 바람 소리
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = ProceduralArt.Wind(8f);
            wind.loop = true;
            wind.volume = 0.35f;
            wind.Play();
        }
    }
}
