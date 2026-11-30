using System;
using System.Globalization;

namespace OxSearch.Core
{
    public enum ChapterEightState
    {
        /// <summary>빈 원 앞에서 기다리는 중.</summary>
        Waiting,

        /// <summary>새의 꽃을 탭해 꽃이 퍼져 있음. 끝나면 대기를 처음부터 다시 센다.</summary>
        Blooming,

        /// <summary>일시정지 메뉴("여기서 멈추기 / 돌아가기")가 열려 있음. 시간이 흐르지 않는다.</summary>
        MenuOpen,

        /// <summary>대기를 마쳐 1·4장 장면이 겹쳐 드러남. 8장 성공.</summary>
        Revealed,

        /// <summary>"여기서 멈추기"를 골라 엔딩 「빈 원」.</summary>
        Stopped
    }

    /// <summary>
    /// 8장 「인우구망」 규칙(게임시나리오 8장, 확정 결정 E·F-1, 시제품기획서 2-3절).
    /// - waitSeconds 동안 아무것도 하지 않으면 드러남(성공).
    /// - 어디를 탭해도 대기는 처음부터 다시 센다(표시는 없음).
    /// - 새가 꽃을 물고 주기적으로 온다. 꽃을 탭하면 꽃이 bloomSeconds 동안 퍼지고, 끝난 뒤 대기를 처음부터 센다.
    /// - 대기가 putDownMessageAfterSeconds만큼 이어지면 "휴대폰을 내려놓아도 됩니다"를 한 번만 띄운다.
    /// - 일시정지 메뉴를 여는 것도 화면을 건드린 것이라 대기가 처음부터. 메뉴가 열려 있는 동안 시간은 흐르지 않는다.
    /// - "여기서 멈추기" → 엔딩 「빈 원」. 앱이 내려가거나 꺼지는 것은 엔딩이 아니다(시간만 멈춤).
    /// </summary>
    public sealed class ChapterEightLogic
    {
        public const string ChapterId = "ch8";
        public const float MaxStep = 0.25f;

        private readonly ChapterEightTuning tuning;
        private readonly EventLog log;

        private float birdTimer;
        private float birdVisibleTimer;
        private float bloomTimer;
        private bool putDownShown;

        public event Action BirdArrived;
        public event Action BirdLeft;
        public event Action Bloomed;
        public event Action BloomEnded;
        public event Action PutDownMessage;
        public event Action WaitReset;
        public event Action MenuOpened;
        public event Action MenuClosed;
        public event Action Revealed;
        public event Action Stopped;

        public ChapterEightLogic(ChapterEightTuning tuning, EventLog log)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (log == null) throw new ArgumentNullException(nameof(log));
            tuning.Validate();
            this.tuning = tuning.Clone();
            this.log = log;
            State = ChapterEightState.Waiting;
            Log("chapter_start", "wait=" + F(this.tuning.waitSeconds) + ";bird_interval=" + F(this.tuning.birdIntervalSeconds));
            Log("wait_start");
        }

        public ChapterEightTuning Tuning => tuning;
        public ChapterEightState State { get; private set; }
        public bool Paused { get; private set; }
        public double Clock { get; private set; }
        public float WaitElapsed { get; private set; }
        public bool BirdVisible { get; private set; }
        public int FlowerTaps { get; private set; }
        public int WaitBreaks { get; private set; }

        /// <summary>새가 들어온 뒤 머문 시간의 비율(0~1). 화면에서 새를 움직이는 데 쓴다.</summary>
        public float BirdProgress => BirdVisible ? Math.Min(1f, birdVisibleTimer / tuning.birdVisibleSeconds) : 0f;

        /// <summary>꽃이 퍼진 뒤 지난 비율(0~1).</summary>
        public float BloomProgress => State == ChapterEightState.Blooming ? Math.Min(1f, bloomTimer / tuning.bloomSeconds) : 0f;

        public bool IsFinished => State == ChapterEightState.Revealed || State == ChapterEightState.Stopped;

        /// <summary>새(꽃)가 아닌 곳을 탭함. 대기가 처음부터.</summary>
        public void Touch()
        {
            if (Paused || State != ChapterEightState.Waiting) return;
            ResetWait("touch");
        }

        /// <summary>새가 물고 온 꽃을 탭함. 새가 없으면 일반 탭으로 친다.</summary>
        public void TapFlower()
        {
            if (Paused || State != ChapterEightState.Waiting) return;
            if (!BirdVisible)
            {
                ResetWait("touch");
                return;
            }

            FlowerTaps++;
            Log("flower_tapped", "count=" + FlowerTaps + ";elapsed=" + F(WaitElapsed));
            WaitBreaks++;
            WaitElapsed = 0f;
            BirdVisible = false;
            birdVisibleTimer = 0f;
            State = ChapterEightState.Blooming;
            bloomTimer = 0f;
            WaitReset?.Invoke();
            Bloomed?.Invoke();
        }

        /// <summary>일시정지 메뉴를 엶(뒤로 가기 또는 모서리 길게 누르기).</summary>
        public void OpenMenu()
        {
            if (Paused || IsFinished || State == ChapterEightState.MenuOpen) return;
            if (State == ChapterEightState.Waiting)
            {
                WaitBreaks++;
                Log("wait_broken", "cause=pause_menu;elapsed=" + F(WaitElapsed));
                WaitElapsed = 0f;
                WaitReset?.Invoke();
            }
            else if (State == ChapterEightState.Blooming)
            {
                EndBloom(false);
            }
            Log("pause_menu_open");
            State = ChapterEightState.MenuOpen;
            MenuOpened?.Invoke();
        }

        /// <summary>메뉴에서 "돌아가기". 대기를 처음부터 센다.</summary>
        public void ChooseReturn()
        {
            if (State != ChapterEightState.MenuOpen) return;
            Log("pause_menu_return");
            State = ChapterEightState.Waiting;
            WaitElapsed = 0f;
            Log("wait_start");
            MenuClosed?.Invoke();
        }

        /// <summary>메뉴에서 "여기서 멈추기". 엔딩 「빈 원」.</summary>
        public void ChooseStop()
        {
            if (State != ChapterEightState.MenuOpen) return;
            State = ChapterEightState.Stopped;
            BirdVisible = false;
            Log("stop_here", "ending=empty_circle;flower_taps=" + FlowerTaps + ";breaks=" + WaitBreaks);
            Stopped?.Invoke();
        }

        public void SetPaused(bool paused)
        {
            if (paused == Paused) return;
            Paused = paused;
            Log(paused ? "app_paused" : "app_resumed", "state=" + State);
        }

        public void Tick(float deltaSeconds)
        {
            if (Paused || IsFinished || State == ChapterEightState.MenuOpen) return;
            if (!(deltaSeconds > 0f)) return;
            float dt = Math.Min(deltaSeconds, MaxStep);
            Clock += dt;

            if (State == ChapterEightState.Blooming)
            {
                bloomTimer += dt;
                if (bloomTimer >= tuning.bloomSeconds) EndBloom(true);
                return;
            }

            // Waiting
            WaitElapsed += dt;

            if (tuning.putDownMessageEnabled && !putDownShown && WaitElapsed >= tuning.putDownMessageAfterSeconds)
            {
                putDownShown = true;
                Log("putdown_message");
                PutDownMessage?.Invoke();
            }

            if (WaitElapsed >= tuning.waitSeconds)
            {
                State = ChapterEightState.Revealed;
                BirdVisible = false;
                Log("chapter_solved", "flower_taps=" + FlowerTaps + ";breaks=" + WaitBreaks);
                Revealed?.Invoke();
                return;
            }

            if (BirdVisible)
            {
                birdVisibleTimer += dt;
                if (birdVisibleTimer >= tuning.birdVisibleSeconds)
                {
                    BirdVisible = false;
                    birdVisibleTimer = 0f;
                    Log("bird_left");
                    BirdLeft?.Invoke();
                }
            }
            else
            {
                birdTimer += dt;
                if (birdTimer >= tuning.birdIntervalSeconds)
                {
                    birdTimer -= tuning.birdIntervalSeconds;
                    BirdVisible = true;
                    birdVisibleTimer = 0f;
                    Log("bird_arrived");
                    BirdArrived?.Invoke();
                }
            }
        }

        private void ResetWait(string cause)
        {
            WaitBreaks++;
            Log("wait_broken", "cause=" + cause + ";elapsed=" + F(WaitElapsed));
            WaitElapsed = 0f;
            Log("wait_start");
            WaitReset?.Invoke();
        }

        private void EndBloom(bool backToWaiting)
        {
            bloomTimer = 0f;
            Log("bloom_end");
            BloomEnded?.Invoke();
            if (backToWaiting)
            {
                State = ChapterEightState.Waiting;
                WaitElapsed = 0f;
                birdTimer = 0f;
                Log("wait_start");
            }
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
