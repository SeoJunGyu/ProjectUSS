#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System;
using System.Collections;
using System.IO;
using AfterRiver.Harvest;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using Clock = System.Diagnostics.Stopwatch;

namespace AfterRiver.Presentation
{
    // -checkTitle 전용 격리 기록에서만 실행한다. 측정 중에는 문자열과 파일을 만들지 않는다.
    public sealed partial class ShiftController
    {
        private sealed class Cost
        {
            private long time;
            public long Microseconds;

            public void Begin()
            {
                time = Clock.GetTimestamp();
            }

            public void End()
            {
                Microseconds = (Clock.GetTimestamp() - time) * 1000000 / Clock.Frequency;
            }
        }

        private Cost timing;

        private struct Sample
        {
            public int phase, index, dirty, audio;
            public float frame;
            public long cpu, gc, tick, batch, work;
            public int part;
        }

        private sealed class Run : IDisposable
        {
            private readonly ProfilerRecorder main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            private readonly ProfilerRecorder gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            private readonly ProfilerRecorder batch = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Canvas.PrepareBatches");
            private readonly AudioSource[] audio = FindObjectsByType<AudioSource>();
            private readonly Graphic[] graphics;
            private readonly Sample[] frames = new Sample[24000];
            private readonly Cost cost = new Cost();
            private int vertices, length;
            public readonly Cost tick = new Cost();
            public int Phase, Index;
            public ref Sample Current => ref frames[length];

            public Run(ShiftController view)
            {
                graphics = view.GetComponentsInChildren<Graphic>(true);
                foreach (var g in graphics) g.RegisterDirtyVerticesCallback(Dirty);
            }

            private void Dirty() => vertices++;

            public void Begin() => cost.Begin();

            public void End(int part)
            {
                cost.End();
                Current.part = part;
                Current.work = cost.Microseconds;
            }

            public void ResetCounters() => vertices = 0;

            public void SampleFrame()
            {
                ref var s = ref Current;
                s.phase = Phase;
                s.index = Index;
                s.frame = Time.unscaledDeltaTime * 1000;
                s.cpu = main.Valid && main.Count > 0 ? main.LastValue : -1;
                s.gc = gc.Valid && gc.Count > 0 ? gc.LastValue : -1;
                s.batch = batch.Valid && batch.Count > 0 ? batch.LastValue : -1;
                s.tick = tick.Microseconds;
                s.dirty = vertices;
                vertices = 0;
                foreach (var source in audio)
                    if (source != null && source.isPlaying && !source.mute) s.audio++;
                length++;
            }

            public void Write(string file)
            {
                using var output = new StreamWriter(file);
                output.WriteLine("phase,index,frameMs,mainNs,frameGC,tickUs,vertices,batchNs,sources,part,workUs");
                for (int i = 0; i < length; i++)
                {
                    var s = frames[i];
                    output.WriteLine(FormattableString.Invariant($"{s.phase},{s.index},{s.frame:F4},{s.cpu},{s.gc},{s.tick},{s.dirty},{s.batch},{s.audio},{s.part},{s.work}"));
                }
            }

            public void Dispose()
            {
                foreach (var g in graphics) if (g != null) g.UnregisterDirtyVerticesCallback(Dirty);
                batch.Dispose();
                gc.Dispose();
                main.Dispose();
            }
        }

        private bool ClearAfterSkip()
        {
            if (dim.gameObject.activeSelf || stamp.enabled || reward.gameObject.activeSelf ||
                vessel.activeSelf || effects.isPlaying || step != Step.Ready || waveTitle.text.Length > 0) return false;
            foreach (var voice in voices) if (voice.isPlaying) return false;
            foreach (var item in motes) if (item.enabled) return false;
            foreach (var item in traces) if (item.enabled) return false;
            foreach (var item in wisps) if (item.enabled) return false;
            foreach (var item in echoes) if (item.enabled) return false;
            return true;
        }

        private Haul PrepareHaul(AfterRiver.Saves.ShiftProgress baseline, out AfterRiver.Saves.ShiftProgress next)
        {
            state = baseline;
            rules.Prepare(state);
            rules.Sweep(164, 152, 844, 152);
            var pending = rules.SealBottle(state);
            var haul = rules.Choose(pending, true);
            next = rules.Resolve(pending, haul);
            return haul;
        }

        internal IEnumerator CompareTwenty(Action<bool, string> check)
        {
            var baseline = service.Current.shifts[0];
            long original = service.Current.sequence;
            for (int i = 1; i <= 20; i++)
            {
                state = baseline;
                ShowBoard();
                rank.text = $"인양 비교    {i} / 20";
                yield return null;
                result = PrepareHaul(baseline, out var next);
                ShowHand();
                ShowEstimate();
                ShowPayment(next, result);
                while (step == Step.Paying) yield return null;
                check(result.collected == 36 && result.Pay == 159 && service.Current.sequence == original,
                    "Repeated presentation uses the same payout and does not save");
                rank.text = $"인양 비교    {i} / 20";
                yield return new WaitForSecondsRealtime(1.65f);
            }
        }

        internal IEnumerator MeasureRiver(string file, Action<bool, string> check)
        {
            var baseline = service.Current.shifts[0];
            long revision = service.Current.sequence;
            check(Screen.width == 1920 && Screen.height == 1080, "Resolution");
            Debug.Log($"[Perf] {Application.unityVersion} {SystemInfo.processorType} RAM={SystemInfo.systemMemorySize} GPU={SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height} cap={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} seed={baseline.randomState}");
            using var run = new Run(this);
            timing = run.tick;
            try
            {
                // 예열. 같은 입력과 같은 초기 판을 사용하고 파일 기록은 별도로 잰다.
                var warm = PrepareHaul(baseline, out var warmBoard);
                ShowPayment(warmBoard, warm);
                while (step == Step.Paying) yield return null;
                check(result.collected == 36 && result.lit == 63 && crossedGoal, "36 souls, six triggers and goal");
                HideReceipt();
                state = baseline;
                ShowBoard();
                yield return new WaitForSecondsRealtime(2);
                run.ResetCounters();
                run.Phase = 1;
                double end = Time.realtimeSinceStartupAsDouble + 60;
                while (Time.realtimeSinceStartupAsDouble < end)
                {
                    yield return null;
                    run.SampleFrame();
                }
                run.Phase = 2;
                int beatsSeen = 0;
                double late = 0;
                for (int i = 1; i <= 100; i++)
                {
                    run.Index = i;
                    // Unity의 프레임 단위 할당 카운터에 맞춰 계산, HUD, 연출 시작을 한 프레임씩 분리한다.
                    run.Begin();
                    result = PrepareHaul(baseline, out var next);
                    run.End(1);
                    yield return null;
                    run.SampleFrame();
                    run.Begin();
                    ShowHand();
                    ShowEstimate();
                    run.End(2);
                    yield return null;
                    run.SampleFrame();
                    run.Begin();
                    ShowPayment(next, result);
                    run.End(3);
                    bool watch = i == 1 || i == 20 || i == 100;
                    int shown = 0;
                    int age = 0;
                    while (step == Step.Paying)
                    {
                        yield return null;
                        if (watch)
                        {
                            while (shown < slotIndex)
                            {
                                if (beats[shown] >= 0)
                                {
                                    late = Math.Max(late, AudioSettings.dspTime - started - beats[shown]);
                                    beatsSeen++;
                                }
                                shown++;
                            }
                        }
                        if (!watch && ++age == 6) FinishPayment(true);
                        run.SampleFrame();
                    }
                    if (watch) HideReceipt();
                    check(ClearAfterSkip() || watch, "Residual effects");
                    check(displayedPercent == result.percent || !watch, "Final multiplier");
                    state = baseline;
                    ShowBoard();
                    yield return null;
                    run.SampleFrame();
                }
                run.Phase = 3;
                for (int i = 1; i <= 20; i++)
                {
                    run.Index = i;
                    run.Begin();
                    PauseRiver();
                    run.End(5);
                    yield return null;
                    run.SampleFrame();
                    check(step == Step.Paused, "Pause");
                    run.Begin();
                    ResumeRiver();
                    run.End(6);
                    yield return null;
                    run.SampleFrame();
                    check(step == Step.Ready, "Return");
                }
                PauseRiver();
                yield return null;
                run.Phase = 4;
                for (int i = 1; i <= 30; i++)
                {
                    run.Index = i;
                    run.Begin();
                    SaveManually();
                    run.End(4);
                    yield return null;
                    run.SampleFrame();
                    check(service.Current.sequence == revision + i, "One manual save");
                }
                ResumeRiver();
                check(beatsSeen == 18, "Six scheduled beats per complete payment");
                Debug.Log($"[Perf] 100 hauls / 20 menus / 30 saves; seen={beatsSeen} maxLateMs={late * 1000:F2}");
                run.Write(file);
            }
            finally
            {
                timing = null;
            }
        }
    }
}

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private IEnumerator CheckPerformance(string stage)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(2);
            var view = FindAnyObjectByType<AfterRiver.Presentation.ShiftController>();
            if (stage == "weekPerfListen") yield return view.CompareTwenty(Check);
            else yield return view.MeasureRiver(Path.Combine(output, stage + ".csv"), Check);
        }
    }
}
#endif