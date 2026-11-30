using System;
using System.Collections.Generic;
using System.Globalization;

namespace OxSearch.Core
{
    public enum ChapterFourState
    {
        /// <summary>아직 고삐를 당기지 않음(장 시작 또는 구름에서 돌아온 직후).</summary>
        Idle,

        /// <summary>당기는 중. 누를수록 소가 더 세게 끌고 목동이 가장자리로 밀린다.</summary>
        Tugging,

        /// <summary>손을 떼고 충분히 지나 소가 멈춰 돌아봄. 이대로 더 두면 소가 다가온다.</summary>
        OxTurned,

        /// <summary>가장자리에 닿아 구름 속으로 떨어짐. 잠시 뒤 Idle로 돌아간다.</summary>
        Fallen,

        /// <summary>소가 목동에게 다가옴. 4장 성공.</summary>
        Solved
    }

    /// <summary>
    /// 4장 「득우」 규칙. 연타할수록 지고, 손을 떼면 이긴다(게임시나리오 4장, 시제품기획서 2-2절).
    /// - 누르는 동안 플레이어 힘 e(0~1)는 연타 속도로 정해지고, 소는 e × 배율로 끈다. 소가 항상 더 세다.
    /// - 목동 위치(0=가운데, 1=가장자리)는 (배율-1)에 비례한 속도로 밀려난다. 1에 닿으면 실패(구름).
    /// - 한 번이라도 당긴 뒤 손을 떼고 releaseAcceptSeconds가 지나면 소가 돌아본다.
    /// - 돌아본 뒤 approachHoldSeconds 동안 손대지 않으면 성공. 그 사이 다시 누르면 줄다리기로 돌아간다.
    /// - 처음부터 아무것도 안 하는 것으로는 이기지 못한다(한 번은 당겨 봐야 함).
    /// </summary>
    public sealed class ChapterFourLogic
    {
        public const string ChapterId = "ch4";
        public const float MaxStep = 0.25f;

        /// <summary>연타 속도를 재는 구간(초).</summary>
        public const float TapWindowSeconds = 1f;

        /// <summary>줄다리기 중 진동을 보내는 간격(초).</summary>
        public const float HapticInterval = 0.1f;

        /// <summary>배율 1.3일 때 dragToEdgeSeconds가 그대로 맞도록 하는 기준값.</summary>
        private const float ReferenceExcess = 0.3f;

        private readonly ChapterFourTuning tuning;
        private readonly EventLog log;
        private readonly Queue<double> recentTaps = new Queue<double>();

        private bool holding;
        private float releaseTimer;
        private float approachTimer;
        private float fallTimer;
        private float hapticTimer;
        private int segmentTaps;
        private double segmentStart;

        public event Action<float> HapticRequested;
        public event Action TugStarted;
        public event Action OxTurned;
        public event Action Regrabbed;
        public event Action PulledToEdge;
        public event Action Restarted;
        public event Action Solved;

        public ChapterFourLogic(ChapterFourTuning tuning, EventLog log)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (log == null) throw new ArgumentNullException(nameof(log));
            tuning.Validate();
            this.tuning = tuning.Clone();
            this.log = log;
            State = ChapterFourState.Idle;
            Log("chapter_start", "multiplier=" + F(this.tuning.oxForceMultiplier) + ";release=" + F(this.tuning.releaseAcceptSeconds));
        }

        public ChapterFourTuning Tuning => tuning;
        public ChapterFourState State { get; private set; }
        public bool Paused { get; private set; }
        public double Clock { get; private set; }

        /// <summary>목동 위치. 0=원 가운데, 1=원 가장자리.</summary>
        public float Position { get; private set; }

        /// <summary>현재 플레이어 힘(0~1). 손을 떼고 있으면 0.</summary>
        public float Effort { get; private set; }

        /// <summary>가장자리까지 끌려간 횟수(실패 수).</summary>
        public int Failures { get; private set; }

        /// <summary>소가 돌아본 뒤 다가오는 진행도(0~1).</summary>
        public float ApproachProgress => State == ChapterFourState.Solved ? 1f : Math.Min(1f, approachTimer / tuning.approachHoldSeconds);

        /// <summary>손을 뗀 뒤 인정까지의 진행도(0~1).</summary>
        public float ReleaseProgress => Math.Min(1f, releaseTimer / tuning.releaseAcceptSeconds);

        public bool Holding => holding;

        /// <summary>고삐 버튼에 손가락이 새로 닿음(연타 한 번).</summary>
        public void Tap()
        {
            if (Paused || State == ChapterFourState.Fallen || State == ChapterFourState.Solved) return;

            recentTaps.Enqueue(Clock);
            segmentTaps++;
            holding = true;
            releaseTimer = 0f;

            if (State == ChapterFourState.Idle)
            {
                BeginSegment();
                TugStarted?.Invoke();
            }
            else if (State == ChapterFourState.OxTurned)
            {
                Log("regrabbed", "approach=" + F(ApproachProgress));
                approachTimer = 0f;
                BeginSegment();
                Regrabbed?.Invoke();
            }
        }

        /// <summary>고삐 버튼에 손가락이 남아 있는지. 매 프레임 알려 준다.</summary>
        public void SetHolding(bool isHolding)
        {
            if (Paused || State == ChapterFourState.Fallen || State == ChapterFourState.Solved) return;
            holding = isHolding;
        }

        public void SetPaused(bool paused)
        {
            if (paused == Paused) return;
            Paused = paused;
            if (paused) holding = false;
            Log(paused ? "app_paused" : "app_resumed", "state=" + State);
        }

        public void Tick(float deltaSeconds)
        {
            if (Paused || State == ChapterFourState.Solved) return;
            if (!(deltaSeconds > 0f)) return;
            float dt = Math.Min(deltaSeconds, MaxStep);
            Clock += dt;

            while (recentTaps.Count > 0 && Clock - recentTaps.Peek() > TapWindowSeconds) recentTaps.Dequeue();

            switch (State)
            {
                case ChapterFourState.Tugging:
                    TickTugging(dt);
                    break;
                case ChapterFourState.OxTurned:
                    Effort = 0f;
                    approachTimer += dt;
                    if (approachTimer >= tuning.approachHoldSeconds) Solve();
                    break;
                case ChapterFourState.Fallen:
                    fallTimer += dt;
                    if (fallTimer >= tuning.cloudSeconds)
                    {
                        State = ChapterFourState.Idle;
                        Position = 0f;
                        Log("restart", "failures=" + Failures);
                        Restarted?.Invoke();
                    }
                    break;
                default:
                    Effort = 0f;
                    break;
            }
        }

        private void TickTugging(float dt)
        {
            float tapFactor = Math.Min(1f, recentTaps.Count / (tuning.referenceTapsPerSecond * TapWindowSeconds));
            Effort = holding ? Math.Max(tuning.holdEffort, tapFactor) : 0f;

            float excessScale = (tuning.oxForceMultiplier - 1f) / ReferenceExcess;
            float speed = excessScale * Effort / tuning.dragToEdgeSeconds;
            if (!holding) speed += tuning.idleOxForce / tuning.dragToEdgeSeconds;
            Position += speed * dt;

            if (Effort > 0f)
            {
                hapticTimer += dt;
                if (hapticTimer >= HapticInterval)
                {
                    hapticTimer -= HapticInterval;
                    HapticRequested?.Invoke(tuning.maxHapticIntensity * Effort);
                }
            }
            else
            {
                hapticTimer = 0f;
            }

            if (Position >= 1f)
            {
                Position = 1f;
                Failures++;
                EndSegment();
                Log("pulled_to_edge", "failures=" + Failures);
                State = ChapterFourState.Fallen;
                fallTimer = 0f;
                holding = false;
                releaseTimer = 0f;
                recentTaps.Clear();
                Effort = 0f;
                PulledToEdge?.Invoke();
                return;
            }

            if (holding)
            {
                releaseTimer = 0f;
                return;
            }

            releaseTimer += dt;
            if (releaseTimer >= tuning.releaseAcceptSeconds)
            {
                EndSegment();
                Log("release_accepted", "attempt=" + (Failures + 1) + ";position=" + F(Position));
                State = ChapterFourState.OxTurned;
                approachTimer = 0f;
                releaseTimer = 0f;
                OxTurned?.Invoke();
            }
        }

        private void BeginSegment()
        {
            State = ChapterFourState.Tugging;
            segmentStart = Clock;
            segmentTaps = 1;
            hapticTimer = 0f;
            Log("tug_start", "attempt=" + (Failures + 1));
        }

        private void EndSegment()
        {
            double duration = Clock - segmentStart;
            double rate = duration > 0 ? segmentTaps / duration : 0;
            Log("tug_end", "taps=" + segmentTaps + ";seconds=" + F((float)duration) + ";taps_per_sec=" + F((float)rate));
        }

        private void Solve()
        {
            State = ChapterFourState.Solved;
            Log("chapter_solved", "failures=" + Failures);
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
