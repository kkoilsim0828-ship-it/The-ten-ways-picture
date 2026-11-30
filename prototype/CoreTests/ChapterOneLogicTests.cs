using System;
using System.Linq;
using OxSearch.Core;
using Xunit;

namespace OxSearch.Core.Tests
{
    public class ChapterOneLogicTests
    {
        private static ChapterOneTuning SmallTuning(HintVariant variant = HintVariant.A_None)
        {
            return new ChapterOneTuning
            {
                staminaSwipes = 3,
                waitSeconds = 2f,
                hintVariant = variant,
                hintAfterBreaks = 3,
                presencePulseInterval = 1f,
                presencePulseIntensity = 0.2f
            };
        }

        private static void Run(ChapterOneLogic logic, float seconds, float step = 0.1f)
        {
            int frames = (int)Math.Round(seconds / step);
            for (int i = 0; i < frames; i++) logic.Tick(step);
        }

        private static void Exhaust(ChapterOneLogic logic)
        {
            while (logic.State == ChapterOneState.Searching) logic.Swipe(1);
        }

        [Fact]
        public void Default_values_match_prototype_spec()
        {
            var t = new ChapterOneTuning();
            Assert.Equal(40, t.staminaSwipes);
            Assert.Equal(20f, t.waitSeconds);
            Assert.Equal(HintVariant.A_None, t.hintVariant);
            Assert.Equal(3, t.hintAfterBreaks);
            Assert.Equal("앉은 김에 쉬어라", t.hintLine);
        }

        [Fact]
        public void Each_swipe_costs_one_stamina_and_zero_means_exhausted()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            bool exhaustedFired = false;
            logic.BecameExhausted += () => exhaustedFired = true;

            Assert.True(logic.Swipe(1));
            Assert.Equal(2, logic.StaminaLeft);
            Assert.True(logic.Swipe(-1));
            Assert.Equal(ChapterOneState.Searching, logic.State);
            Assert.True(logic.Swipe(1));

            Assert.Equal(0, logic.StaminaLeft);
            Assert.Equal(ChapterOneState.Exhausted, logic.State);
            Assert.True(exhaustedFired);
        }

        [Fact]
        public void Idling_from_the_start_never_solves()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            Run(logic, 60f);
            Assert.Equal(ChapterOneState.Searching, logic.State);
        }

        [Fact]
        public void Waiting_untouched_after_exhaustion_solves_once()
        {
            var log = new EventLog();
            var logic = new ChapterOneLogic(SmallTuning(), log);
            int solved = 0;
            logic.Solved += () => solved++;
            Exhaust(logic);

            Run(logic, 1.9f);
            Assert.Equal(ChapterOneState.Exhausted, logic.State);
            Run(logic, 0.2f);

            Assert.Equal(ChapterOneState.Solved, logic.State);
            Assert.Equal(1, solved);
            Assert.Contains(log.Entries, e => e.Name == "cicada");
            Run(logic, 5f);
            Assert.Equal(1, solved);
        }

        [Fact]
        public void Touch_while_waiting_restarts_the_wait()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            Exhaust(logic);
            Run(logic, 1.5f);

            logic.TouchBegan();

            Assert.Equal(0f, logic.WaitElapsed);
            Assert.Equal(1, logic.WaitBreaks);
            Run(logic, 1.5f);
            Assert.Equal(ChapterOneState.Exhausted, logic.State);
            Run(logic, 0.6f);
            Assert.Equal(ChapterOneState.Solved, logic.State);
        }

        [Fact]
        public void Touch_while_searching_does_nothing()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            logic.TouchBegan();
            Assert.Equal(0, logic.WaitBreaks);
            Assert.Equal(3, logic.StaminaLeft);
        }

        [Fact]
        public void Swipe_while_exhausted_does_not_move_or_break_again()
        {
            var log = new EventLog();
            var logic = new ChapterOneLogic(SmallTuning(), log);
            Exhaust(logic);

            logic.TouchBegan();
            bool moved = logic.Swipe(1);

            Assert.False(moved);
            Assert.Equal(1, logic.WaitBreaks);
            Assert.Contains(log.Entries, e => e.Name == "swipe_while_exhausted");
        }

        [Fact]
        public void Variant_B_shows_hint_once_after_three_breaks()
        {
            var logic = new ChapterOneLogic(SmallTuning(HintVariant.B_Elder), new EventLog());
            string shown = null;
            int count = 0;
            logic.HintShown += line => { shown = line; count++; };
            Exhaust(logic);

            logic.TouchBegan();
            logic.TouchBegan();
            Assert.Equal(0, count);
            logic.TouchBegan();
            Assert.Equal(1, count);
            Assert.Equal("앉은 김에 쉬어라", shown);

            logic.TouchBegan();
            logic.TouchBegan();
            Assert.Equal(1, count);
        }

        [Fact]
        public void Variant_A_never_shows_hint()
        {
            var logic = new ChapterOneLogic(SmallTuning(HintVariant.A_None), new EventLog());
            int count = 0;
            logic.HintShown += _ => count++;
            Exhaust(logic);
            for (int i = 0; i < 10; i++) logic.TouchBegan();
            Assert.Equal(0, count);
        }

        [Fact]
        public void Time_stops_while_app_is_paused()
        {
            var log = new EventLog();
            var logic = new ChapterOneLogic(SmallTuning(), log);
            Exhaust(logic);
            Run(logic, 1.5f);

            logic.SetPaused(true);
            Run(logic, 100f);
            logic.TouchBegan();
            Assert.Equal(ChapterOneState.Exhausted, logic.State);
            Assert.Equal(0, logic.WaitBreaks);

            logic.SetPaused(false);
            Run(logic, 0.6f);
            Assert.Equal(ChapterOneState.Solved, logic.State);
            Assert.Contains(log.Entries, e => e.Name == "app_paused");
            Assert.Contains(log.Entries, e => e.Name == "app_resumed");
        }

        [Fact]
        public void Large_frame_gap_is_clamped()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            Exhaust(logic);
            logic.Tick(30f);
            Assert.Equal(ChapterOneLogic.MaxStep, logic.WaitElapsed, 3);
            Assert.Equal(ChapterOneState.Exhausted, logic.State);
        }

        [Fact]
        public void Presence_pulses_only_while_searching()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            int pulses = 0;
            logic.HapticRequested += _ => pulses++;

            Run(logic, 3.05f);
            Assert.Equal(3, pulses);

            Exhaust(logic);
            pulses = 0;
            Run(logic, 1.5f);
            Assert.Equal(0, pulses);
        }

        [Fact]
        public void Solve_requests_one_weak_haptic()
        {
            var logic = new ChapterOneLogic(SmallTuning(), new EventLog());
            Exhaust(logic);
            float? last = null;
            int count = 0;
            logic.HapticRequested += i => { last = i; count++; };
            Run(logic, 2.1f);
            Assert.Equal(1, count);
            Assert.Equal(ChapterOneLogic.SolveHapticIntensity, last);
        }

        [Fact]
        public void Log_records_the_key_events_in_order()
        {
            var log = new EventLog();
            var logic = new ChapterOneLogic(SmallTuning(), log);
            Exhaust(logic);
            logic.TouchBegan();
            Run(logic, 2.1f);

            var names = log.Entries.Select(e => e.Name).ToList();
            Assert.Equal("chapter_start", names.First());
            Assert.True(names.IndexOf("stamina_zero") < names.IndexOf("wait_broken"));
            Assert.True(names.IndexOf("wait_broken") < names.IndexOf("chapter_solved"));
            Assert.Equal("chapter_solved", names.Last());
        }

        [Fact]
        public void Tuning_is_copied_so_later_edits_do_not_leak_in()
        {
            var t = SmallTuning();
            var logic = new ChapterOneLogic(t, new EventLog());
            t.staminaSwipes = 99;
            Assert.Equal(3, logic.Tuning.staminaSwipes);
        }

        [Theory]
        [InlineData(0, 20f, 3, 12f, 0.2f)]
        [InlineData(40, 0f, 3, 12f, 0.2f)]
        [InlineData(40, 20f, 0, 12f, 0.2f)]
        [InlineData(40, 20f, 3, -1f, 0.2f)]
        [InlineData(40, 20f, 3, 12f, 1.5f)]
        public void Invalid_tuning_is_rejected(int stamina, float wait, int breaks, float interval, float intensity)
        {
            var t = new ChapterOneTuning
            {
                staminaSwipes = stamina,
                waitSeconds = wait,
                hintAfterBreaks = breaks,
                presencePulseInterval = interval,
                presencePulseIntensity = intensity
            };
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChapterOneLogic(t, new EventLog()));
        }
    }

    public class EventLogTests
    {
        [Fact]
        public void Csv_has_header_and_escapes_commas_and_quotes()
        {
            var log = new EventLog();
            log.Add(1.5, "ch1", "swipe", "a,b");
            log.Add(2, "ch1", "note", "say \"hi\"");

            var lines = log.ToCsv().TrimEnd('\n').Split('\n');

            Assert.Equal("time,chapter,event,detail", lines[0]);
            Assert.Equal("1.500,ch1,swipe,\"a,b\"", lines[1]);
            Assert.Equal("2.000,ch1,note,\"say \"\"hi\"\"\"", lines[2]);
        }
    }
}
