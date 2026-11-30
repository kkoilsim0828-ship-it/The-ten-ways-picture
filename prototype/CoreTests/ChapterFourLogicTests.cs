using System;
using System.Linq;
using OxSearch.Core;
using Xunit;

namespace OxSearch.Core.Tests
{
    public class ChapterFourLogicTests
    {
        private const float Step = 0.05f;

        private static ChapterFourTuning Tuning()
        {
            return new ChapterFourTuning
            {
                oxForceMultiplier = 1.3f,
                idleOxForce = 0f,
                releaseAcceptSeconds = 1.5f,
                approachHoldSeconds = 2f,
                dragToEdgeSeconds = 8f,
                referenceTapsPerSecond = 6f,
                holdEffort = 0.4f,
                cloudSeconds = 2f
            };
        }

        private static void Run(ChapterFourLogic logic, float seconds)
        {
            int frames = (int)Math.Round(seconds / Step);
            for (int i = 0; i < frames; i++) logic.Tick(Step);
        }

        /// <summary>손가락을 대고만 있기.</summary>
        private static void Hold(ChapterFourLogic logic, float seconds)
        {
            logic.Tap();
            int frames = (int)Math.Round(seconds / Step);
            for (int i = 0; i < frames; i++)
            {
                logic.SetHolding(true);
                logic.Tick(Step);
            }
        }

        /// <summary>초당 tapsPerSecond로 연타(누른 채 있는 시간 절반, 뗀 시간 절반).</summary>
        private static void Mash(ChapterFourLogic logic, float seconds, float tapsPerSecond)
        {
            float period = 1f / tapsPerSecond;
            float t = 0f, next = 0f;
            while (t < seconds && logic.State != ChapterFourState.Fallen)
            {
                if (t >= next)
                {
                    logic.Tap();
                    next += period;
                }
                bool down = (t - (next - period)) < period * 0.5f;
                logic.SetHolding(down);
                logic.Tick(Step);
                t += Step;
            }
        }

        private static void Release(ChapterFourLogic logic, float seconds)
        {
            int frames = (int)Math.Round(seconds / Step);
            for (int i = 0; i < frames; i++)
            {
                logic.SetHolding(false);
                logic.Tick(Step);
            }
        }

        [Fact]
        public void Default_values_match_prototype_spec()
        {
            var t = new ChapterFourTuning();
            Assert.Equal(1.3f, t.oxForceMultiplier);
            Assert.Equal(0f, t.idleOxForce);
            Assert.Equal(1.5f, t.releaseAcceptSeconds);
            Assert.Equal(2f, t.approachHoldSeconds);
            Assert.Equal(8f, t.dragToEdgeSeconds);
        }

        [Fact]
        public void Doing_nothing_from_the_start_never_wins()
        {
            var logic = new ChapterFourLogic(Tuning(), new EventLog());
            Run(logic, 60f);
            Assert.Equal(ChapterFourState.Idle, logic.State);
            Assert.Equal(0f, logic.Position);
        }

        [Fact]
        public void Pulling_always_loses_ground()
        {
            var logic = new ChapterFourLogic(Tuning(), new EventLog());
            Hold(logic, 2f);
            Assert.Equal(ChapterFourState.Tugging, logic.State);
            Assert.True(logic.Position > 0f);
        }

        [Fact]
        public void Faster_mashing_is_dragged_faster()
        {
            var slow = new ChapterFourLogic(Tuning(), new EventLog());
            var fast = new ChapterFourLogic(Tuning(), new EventLog());
            Mash(slow, 2f, 2f);
            Mash(fast, 2f, 8f);
            Assert.True(fast.Position > slow.Position);
        }

        [Fact]
        public void Full_force_reaches_edge_in_about_drag_to_edge_seconds()
        {
            var tuning = Tuning();
            tuning.holdEffort = 1f; // 누르고만 있어도 최대 힘
            var logic = new ChapterFourLogic(tuning, new EventLog());
            Hold(logic, 7.9f);
            Assert.Equal(ChapterFourState.Tugging, logic.State);
            Hold(logic, 0.2f);
            Assert.Equal(ChapterFourState.Fallen, logic.State);
        }

        [Fact]
        public void Higher_multiplier_drags_faster()
        {
            var a = Tuning();
            var b = Tuning();
            b.oxForceMultiplier = 2f;
            var la = new ChapterFourLogic(a, new EventLog());
            var lb = new ChapterFourLogic(b, new EventLog());
            Hold(la, 2f);
            Hold(lb, 2f);
            Assert.True(lb.Position > la.Position * 2f);
        }

        [Fact]
        public void Releasing_stops_drift_immediately_when_idle_force_is_zero()
        {
            var logic = new ChapterFourLogic(Tuning(), new EventLog());
            Hold(logic, 2f);
            float before = logic.Position;
            Release(logic, 1f);
            Assert.Equal(before, logic.Position);
        }

        [Fact]
        public void Idle_force_keeps_dragging_after_release()
        {
            var tuning = Tuning();
            tuning.idleOxForce = 0.5f;
            var logic = new ChapterFourLogic(tuning, new EventLog());
            Hold(logic, 1f);
            float before = logic.Position;
            Release(logic, 1f);
            Assert.True(logic.Position > before);
        }

        [Fact]
        public void Short_lifts_between_taps_are_not_a_release()
        {
            var logic = new ChapterFourLogic(Tuning(), new EventLog());
            Mash(logic, 3f, 4f);
            Assert.Equal(ChapterFourState.Tugging, logic.State);
        }

        [Fact]
        public void Letting_go_turns_the_ox_then_it_approaches_and_wins()
        {
            var log = new EventLog();
            var logic = new ChapterFourLogic(Tuning(), log);
            int turned = 0, solved = 0;
            logic.OxTurned += () => turned++;
            logic.Solved += () => solved++;

            Mash(logic, 2f, 6f);
            Hold(logic, 0.1f); // 마지막에 손가락이 닿은 상태로 맞춰 둠
            Release(logic, 1.4f);
            Assert.Equal(ChapterFourState.Tugging, logic.State);
            Release(logic, 0.2f); // 1.5초에 돌아보고, 남은 약 0.1초는 다가오는 시간으로 쌓임
            Assert.Equal(ChapterFourState.OxTurned, logic.State);
            Assert.Equal(1, turned);

            Release(logic, 1.7f);
            Assert.Equal(ChapterFourState.OxTurned, logic.State);
            Release(logic, 0.3f);
            Assert.Equal(ChapterFourState.Solved, logic.State);
            Assert.Equal(1, solved);
            Assert.Contains(log.Entries, e => e.Name == "release_accepted" && e.Detail.StartsWith("attempt=1"));
        }

        [Fact]
        public void Grabbing_again_after_ox_turns_restarts_the_tug()
        {
            var log = new EventLog();
            var logic = new ChapterFourLogic(Tuning(), log);
            Hold(logic, 1f);
            Release(logic, 1.6f);
            Assert.Equal(ChapterFourState.OxTurned, logic.State);
            Release(logic, 1f);

            logic.Tap();

            Assert.Equal(ChapterFourState.Tugging, logic.State);
            Assert.Equal(0f, logic.ApproachProgress);
            Assert.Contains(log.Entries, e => e.Name == "regrabbed");
        }

        [Fact]
        public void Reaching_the_edge_counts_a_failure_and_restarts_after_the_cloud()
        {
            var log = new EventLog();
            var tuning = Tuning();
            tuning.holdEffort = 1f;
            var logic = new ChapterFourLogic(tuning, log);
            int restarted = 0;
            logic.Restarted += () => restarted++;

            Hold(logic, 8.1f); // 약 8초에 가장자리, 남은 약 0.1초는 구름 시간으로 쌓임
            Assert.Equal(ChapterFourState.Fallen, logic.State);
            Assert.Equal(1, logic.Failures);

            logic.Tap(); // 구름 속에서는 입력 무시
            Run(logic, 1.7f);
            Assert.Equal(ChapterFourState.Fallen, logic.State);
            Run(logic, 0.3f);
            Assert.Equal(ChapterFourState.Idle, logic.State);
            Assert.Equal(0f, logic.Position);
            Assert.Equal(1, restarted);
            Assert.Contains(log.Entries, e => e.Name == "pulled_to_edge" && e.Detail == "failures=1");
        }

        [Fact]
        public void Attempt_number_counts_previous_failures()
        {
            var log = new EventLog();
            var tuning = Tuning();
            tuning.holdEffort = 1f;
            var logic = new ChapterFourLogic(tuning, log);
            Hold(logic, 8.2f);
            Run(logic, 2.1f);
            Hold(logic, 1f);
            Release(logic, 1.6f);
            Assert.Contains(log.Entries, e => e.Name == "release_accepted" && e.Detail.StartsWith("attempt=2"));
        }

        [Fact]
        public void Haptics_scale_with_effort_and_stop_when_released()
        {
            var logic = new ChapterFourLogic(Tuning(), new EventLog());
            float max = 0f;
            int count = 0;
            logic.HapticRequested += i => { max = Math.Max(max, i); count++; };

            Hold(logic, 1f);
            Assert.True(count > 0);
            Assert.Equal(0.4f, max, 3); // 누르고만 있으면 holdEffort

            count = 0;
            Release(logic, 1f);
            Assert.Equal(0, count);
        }

        [Fact]
        public void Time_stops_while_paused_and_holding_is_dropped()
        {
            var logic = new ChapterFourLogic(Tuning(), new EventLog());
            Hold(logic, 1f);
            float before = logic.Position;

            logic.SetPaused(true);
            Run(logic, 30f);
            Assert.Equal(before, logic.Position);
            Assert.False(logic.Holding);

            logic.SetPaused(false);
            Release(logic, 1.6f);
            Assert.Equal(ChapterFourState.OxTurned, logic.State);
        }

        [Fact]
        public void Log_has_tug_segments_with_tap_rate()
        {
            var log = new EventLog();
            var logic = new ChapterFourLogic(Tuning(), log);
            Mash(logic, 2f, 5f);
            Release(logic, 1.6f);
            var names = log.Entries.Select(e => e.Name).ToList();
            Assert.True(names.IndexOf("tug_start") < names.IndexOf("tug_end"));
            Assert.Contains(log.Entries, e => e.Name == "tug_end" && e.Detail.Contains("taps_per_sec="));
        }

        [Theory]
        [InlineData(1.0f, 0f, 1.5f, 2f, 8f)]
        [InlineData(1.3f, -0.1f, 1.5f, 2f, 8f)]
        [InlineData(1.3f, 0f, 0f, 2f, 8f)]
        [InlineData(1.3f, 0f, 1.5f, 0f, 8f)]
        [InlineData(1.3f, 0f, 1.5f, 2f, 0f)]
        public void Invalid_tuning_is_rejected(float mult, float idle, float release, float approach, float drag)
        {
            var t = new ChapterFourTuning
            {
                oxForceMultiplier = mult,
                idleOxForce = idle,
                releaseAcceptSeconds = release,
                approachHoldSeconds = approach,
                dragToEdgeSeconds = drag
            };
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChapterFourLogic(t, new EventLog()));
        }
    }
}
