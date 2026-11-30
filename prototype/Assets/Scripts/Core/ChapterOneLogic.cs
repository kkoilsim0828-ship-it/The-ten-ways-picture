using System;
using System.Globalization;

namespace OxSearch.Core
{
    public enum ChapterOneState
    {
        /// <summary>스와이프로 풍경을 넘기며 찾는 중. 기력이 줄어든다.</summary>
        Searching,

        /// <summary>기력 0. 손대지 않고 기다리면 열린다.</summary>
        Exhausted,

        /// <summary>매미 소리가 나고 실마리가 열림. 1장 종료.</summary>
        Solved
    }

    /// <summary>
    /// 1장 「심우」 규칙. Unity에 의존하지 않는 순수 C#이라 자동 테스트로 검증한다.
    /// 규칙(게임시나리오 1장, 시제품기획서 2-1절):
    /// - 스와이프할 때마다 기력이 1 준다. 기력이 0이 되면 Exhausted.
    /// - Exhausted에서 화면에 손대지 않고 waitSeconds가 지나면 Solved(매미 소리 + 약한 진동 1회).
    /// - Exhausted에서 화면을 건드리면 대기 시간은 처음부터 다시 센다.
    /// - 처음부터 가만히 있는 것으로는 열리지 않는다(기력을 다 쓴 뒤에만 대기가 시작됨).
    /// - 앱이 내려가 있는 동안은 시간이 멈춘다.
    /// </summary>
    public sealed class ChapterOneLogic
    {
        public const string ChapterId = "ch1";

        /// <summary>한 번의 Tick에서 인정하는 최대 시간(초). 프레임이 멈췄다가 몰아서 흐르는 것을 막는다.</summary>
        public const float MaxStep = 0.25f;

        /// <summary>매미 소리와 함께 오는 약한 진동 세기.</summary>
        public const float SolveHapticIntensity = 0.3f;

        private readonly ChapterOneTuning tuning;
        private readonly EventLog log;
        private float pulseTimer;

        /// <summary>진동 요청(세기 0~1).</summary>
        public event Action<float> HapticRequested;

        /// <summary>기력이 0이 됨(목동이 주저앉음).</summary>
        public event Action BecameExhausted;

        /// <summary>B안 노파 안내 표시.</summary>
        public event Action<string> HintShown;

        /// <summary>대기가 깨짐(화면을 건드림).</summary>
        public event Action WaitBroken;

        /// <summary>매미 소리, 1장 성공.</summary>
        public event Action Solved;

        public ChapterOneLogic(ChapterOneTuning tuning, EventLog log)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (log == null) throw new ArgumentNullException(nameof(log));
            tuning.Validate();
            this.tuning = tuning.Clone();
            this.log = log;
            StaminaLeft = this.tuning.staminaSwipes;
            State = ChapterOneState.Searching;
            Log("chapter_start", "variant=" + this.tuning.hintVariant + ";stamina=" + StaminaLeft + ";wait=" + F(this.tuning.waitSeconds));
        }

        public ChapterOneTuning Tuning => tuning;
        public ChapterOneState State { get; private set; }
        public int StaminaLeft { get; private set; }
        public float StaminaFraction => (float)StaminaLeft / tuning.staminaSwipes;

        /// <summary>현재 대기 경과 시간(초). Exhausted에서만 늘어난다.</summary>
        public float WaitElapsed { get; private set; }

        public float WaitProgress => Math.Min(1f, Math.Max(0f, WaitElapsed / tuning.waitSeconds));
        public int WaitBreaks { get; private set; }
        public bool HintAlreadyShown { get; private set; }
        public bool Paused { get; private set; }

        /// <summary>장 시작 후 경과 시간(초). 앱이 내려가 있던 시간은 빠진다.</summary>
        public double Clock { get; private set; }

        /// <summary>
        /// 손가락이 화면에 닿음. Exhausted에서는 대기를 깨뜨린다.
        /// 한 번의 터치마다 한 번만 부른다(터치 시작 시점).
        /// </summary>
        public void TouchBegan()
        {
            if (Paused || State != ChapterOneState.Exhausted) return;
            BreakWait("touch");
        }

        /// <summary>
        /// 스와이프 한 번. 풍경이 넘어가면 true.
        /// Exhausted에서는 풍경이 넘어가지 않는다(대기는 TouchBegan에서 이미 깨졌으므로 다시 깨지 않음).
        /// </summary>
        public bool Swipe(int direction)
        {
            if (Paused || State == ChapterOneState.Solved) return false;

            if (State == ChapterOneState.Exhausted)
            {
                Log("swipe_while_exhausted", "dir=" + Math.Sign(direction));
                return false;
            }

            StaminaLeft--;
            Log("swipe", "dir=" + Math.Sign(direction) + ";stamina=" + StaminaLeft);

            if (StaminaLeft <= 0)
            {
                StaminaLeft = 0;
                State = ChapterOneState.Exhausted;
                WaitElapsed = 0f;
                Log("stamina_zero");
                Log("wait_start");
                BecameExhausted?.Invoke();
            }
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            if (Paused || State == ChapterOneState.Solved) return;
            if (!(deltaSeconds > 0f)) return;
            float dt = Math.Min(deltaSeconds, MaxStep);
            Clock += dt;

            if (State == ChapterOneState.Searching)
            {
                if (tuning.presencePulseInterval > 0f)
                {
                    pulseTimer += dt;
                    if (pulseTimer >= tuning.presencePulseInterval)
                    {
                        pulseTimer -= tuning.presencePulseInterval;
                        HapticRequested?.Invoke(tuning.presencePulseIntensity);
                    }
                }
                return;
            }

            WaitElapsed += dt;
            if (WaitElapsed >= tuning.waitSeconds)
            {
                Solve();
            }
        }

        /// <summary>앱이 내려감(true) / 다시 올라옴(false). 내려가 있는 동안 시간이 멈춘다.</summary>
        public void SetPaused(bool paused)
        {
            if (paused == Paused) return;
            Paused = paused;
            Log(paused ? "app_paused" : "app_resumed", "state=" + State);
        }

        private void BreakWait(string cause)
        {
            Log("wait_broken", "cause=" + cause + ";elapsed=" + F(WaitElapsed));
            WaitElapsed = 0f;
            WaitBreaks++;
            WaitBroken?.Invoke();

            if (tuning.hintVariant == HintVariant.B_Elder && !HintAlreadyShown && WaitBreaks >= tuning.hintAfterBreaks)
            {
                HintAlreadyShown = true;
                Log("hint_shown", "breaks=" + WaitBreaks);
                HintShown?.Invoke(tuning.hintLine);
            }
            Log("wait_start");
        }

        private void Solve()
        {
            State = ChapterOneState.Solved;
            Log("cicada");
            Log("chapter_solved", "breaks=" + WaitBreaks);
            HapticRequested?.Invoke(SolveHapticIntensity);
            Solved?.Invoke();
        }

        private void Log(string name, string detail = "")
        {
            log.Add(Clock, ChapterId, name, detail);
        }

        private static string F(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
