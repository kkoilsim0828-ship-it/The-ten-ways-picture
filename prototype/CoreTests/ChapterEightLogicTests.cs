using System;
using System.Linq;
using OxSearch.Core;
using Xunit;

namespace OxSearch.Core.Tests
{
    public class ChapterEightLogicTests
    {
        private const float Step = 0.1f;

        private static ChapterEightTuning Tuning()
        {
            return new ChapterEightTuning
            {
                waitSeconds = 60f,
                birdIntervalSeconds = 15f,
                birdVisibleSeconds = 6f,
                bloomSeconds = 10f,
                putDownMessageEnabled = true,
                putDownMessageAfterSeconds = 20f
            };
        }

        private static void Run(ChapterEightLogic logic, float seconds)
        {
            int frames = (int)Math.Round(seconds / Step);
            for (int i = 0; i < frames; i++) logic.Tick(Step);
        }

        private static void RunUntilBird(ChapterEightLogic logic)
        {
            for (int i = 0; i < 10000 && !logic.BirdVisible; i++) logic.Tick(Step);
            Assert.True(logic.BirdVisible);
        }

        [Fact]
        public void Default_values_match_prototype_spec()
        {
            var t = new ChapterEightTuning();
            Assert.Equal(60f, t.waitSeconds);
            Assert.Equal(15f, t.birdIntervalSeconds);
            Assert.Equal(10f, t.bloomSeconds);
            Assert.Equal(20f, t.putDownMessageAfterSeconds);
        }

        [Fact]
        public void Untouched_for_wait_seconds_reveals()
        {
            var logic = new ChapterEightLogic(Tuning(), new EventLog());
            int revealed = 0;
            logic.Revealed += () => revealed++;

            Run(logic, 59.8f);
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Run(logic, 0.3f);
            Assert.Equal(ChapterEightState.Revealed, logic.State);
            Assert.Equal(1, revealed);
            Run(logic, 10f);
            Assert.Equal(1, revealed);
        }

        [Fact]
        public void Birds_come_and_go_without_affecting_the_wait()
        {
            var logic = new ChapterEightLogic(Tuning(), new EventLog());
            int arrived = 0, left = 0;
            logic.BirdArrived += () => arrived++;
            logic.BirdLeft += () => left++;

            Run(logic, 15.2f);
            Assert.True(logic.BirdVisible);
            Run(logic, 6.2f); // 도착한 프레임 다음부터 6초를 세므로 경계에 여유를 둠
            Assert.False(logic.BirdVisible);
            Assert.Equal(1, arrived);
            Assert.Equal(1, left);
            Assert.True(logic.WaitElapsed > 21f); // 새가 오가도 대기는 그대로 이어짐
            Assert.Equal(0, logic.WaitBreaks);
        }

        [Fact]
        public void Any_touch_restarts_the_wait()
        {
            var logic = new ChapterEightLogic(Tuning(), new EventLog());
            Run(logic, 50f);
            logic.Touch();
            Assert.Equal(0f, logic.WaitElapsed);
            Assert.Equal(1, logic.WaitBreaks);
            Run(logic, 59f);
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Run(logic, 1.2f);
            Assert.Equal(ChapterEightState.Revealed, logic.State);
        }

        [Fact]
        public void Tapping_the_flower_blooms_then_restarts_the_wait_after_bloom()
        {
            var log = new EventLog();
            var logic = new ChapterEightLogic(Tuning(), log);
            RunUntilBird(logic);

            logic.TapFlower();
            Assert.Equal(ChapterEightState.Blooming, logic.State);
            Assert.Equal(1, logic.FlowerTaps);

            logic.Touch(); // 꽃이 퍼져 있는 동안의 탭은 무시
            Run(logic, 9.9f);
            Assert.Equal(ChapterEightState.Blooming, logic.State);
            Run(logic, 0.2f);
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Assert.True(logic.WaitElapsed < 0.2f);

            Assert.Contains(log.Entries, e => e.Name == "flower_tapped");
            Assert.Contains(log.Entries, e => e.Name == "bloom_end");
        }

        [Fact]
        public void Tapping_where_no_bird_is_counts_as_a_plain_touch()
        {
            var log = new EventLog();
            var logic = new ChapterEightLogic(Tuning(), log);
            Run(logic, 5f);
            logic.TapFlower();
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Assert.Equal(0, logic.FlowerTaps);
            Assert.Contains(log.Entries, e => e.Name == "wait_broken" && e.Detail.StartsWith("cause=touch"));
        }

        [Fact]
        public void Put_down_message_shows_once()
        {
            var logic = new ChapterEightLogic(Tuning(), new EventLog());
            int shown = 0;
            logic.PutDownMessage += () => shown++;

            Run(logic, 19.8f);
            Assert.Equal(0, shown);
            Run(logic, 0.3f);
            Assert.Equal(1, shown);

            logic.Touch();
            Run(logic, 25f);
            Assert.Equal(1, shown);
        }

        [Fact]
        public void Put_down_message_can_be_disabled()
        {
            var t = Tuning();
            t.putDownMessageEnabled = false;
            var logic = new ChapterEightLogic(t, new EventLog());
            int shown = 0;
            logic.PutDownMessage += () => shown++;
            Run(logic, 59f);
            Assert.Equal(0, shown);
        }

        [Fact]
        public void Opening_menu_restarts_wait_and_freezes_time()
        {
            var log = new EventLog();
            var logic = new ChapterEightLogic(Tuning(), log);
            Run(logic, 40f);

            logic.OpenMenu();
            Assert.Equal(ChapterEightState.MenuOpen, logic.State);
            Assert.Equal(0f, logic.WaitElapsed);
            Run(logic, 120f);
            Assert.Equal(ChapterEightState.MenuOpen, logic.State);
            Assert.Equal(0f, logic.WaitElapsed);
            Assert.Contains(log.Entries, e => e.Name == "wait_broken" && e.Detail.StartsWith("cause=pause_menu"));
        }

        [Fact]
        public void Return_from_menu_continues_waiting_from_zero()
        {
            var logic = new ChapterEightLogic(Tuning(), new EventLog());
            Run(logic, 40f);
            logic.OpenMenu();
            logic.ChooseReturn();
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Run(logic, 59.8f);
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Run(logic, 0.3f);
            Assert.Equal(ChapterEightState.Revealed, logic.State);
        }

        [Fact]
        public void Stop_here_records_the_empty_circle_ending()
        {
            var log = new EventLog();
            var logic = new ChapterEightLogic(Tuning(), log);
            int stopped = 0;
            logic.Stopped += () => stopped++;

            logic.ChooseStop(); // 메뉴가 닫혀 있으면 무시
            Assert.Equal(0, stopped);

            logic.OpenMenu();
            logic.ChooseStop();
            Assert.Equal(ChapterEightState.Stopped, logic.State);
            Assert.True(logic.IsFinished);
            Assert.Equal(1, stopped);
            Assert.Contains(log.Entries, e => e.Name == "stop_here" && e.Detail.Contains("ending=empty_circle"));

            Run(logic, 100f);
            Assert.Equal(ChapterEightState.Stopped, logic.State);
        }

        [Fact]
        public void Opening_menu_during_bloom_ends_bloom()
        {
            var logic = new ChapterEightLogic(Tuning(), new EventLog());
            RunUntilBird(logic);
            logic.TapFlower();
            logic.OpenMenu();
            Assert.Equal(ChapterEightState.MenuOpen, logic.State);
            logic.ChooseReturn();
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Assert.Equal(0f, logic.WaitElapsed);
        }

        [Fact]
        public void App_backgrounding_is_not_an_ending_and_freezes_time()
        {
            var log = new EventLog();
            var logic = new ChapterEightLogic(Tuning(), log);
            Run(logic, 30f);

            logic.SetPaused(true);
            Run(logic, 100f);
            logic.Touch();
            logic.OpenMenu();
            Assert.Equal(ChapterEightState.Waiting, logic.State);
            Assert.Equal(30f, logic.WaitElapsed, 1);
            Assert.DoesNotContain(log.Entries, e => e.Name == "stop_here");

            logic.SetPaused(false);
            Run(logic, 30.2f);
            Assert.Equal(ChapterEightState.Revealed, logic.State);
        }

        [Fact]
        public void Log_order_for_a_typical_run()
        {
            var log = new EventLog();
            var logic = new ChapterEightLogic(Tuning(), log);
            RunUntilBird(logic);
            logic.TapFlower();
            Run(logic, 10.1f);
            Run(logic, 60.1f);

            var names = log.Entries.Select(e => e.Name).ToList();
            Assert.Equal("chapter_start", names.First());
            Assert.True(names.IndexOf("bird_arrived") < names.IndexOf("flower_tapped"));
            Assert.True(names.IndexOf("flower_tapped") < names.IndexOf("bloom_end"));
            Assert.Equal("chapter_solved", names.Last());
        }

        [Theory]
        [InlineData(0f, 15f, 6f, 10f, 20f)]
        [InlineData(60f, 0f, 6f, 10f, 20f)]
        [InlineData(60f, 15f, 0f, 10f, 20f)]
        [InlineData(60f, 15f, 6f, 0f, 20f)]
        [InlineData(60f, 15f, 6f, 10f, -1f)]
        public void Invalid_tuning_is_rejected(float wait, float interval, float visible, float bloom, float putDown)
        {
            var t = new ChapterEightTuning
            {
                waitSeconds = wait,
                birdIntervalSeconds = interval,
                birdVisibleSeconds = visible,
                bloomSeconds = bloom,
                putDownMessageAfterSeconds = putDown
            };
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChapterEightLogic(t, new EventLog()));
        }
    }
}
