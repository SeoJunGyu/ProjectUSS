#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using System.IO;
using AfterRiver.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private IEnumerator CheckPresentation(string mode)
        {
            bool chain = mode == "Chain" || mode == "QuietChain";
            bool silent = mode == "Silent" || mode == "QuietChain";
            float[] samples = new float[1024];
            float peak = 0;
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(1.65f);
            var game = FindAnyObjectByType<ShiftController>();
            Check(game != null && game.ReadyToHaul, "Landing reached");
            var sources = FindObjectsByType<AudioSource>();
            foreach (var source in sources)
            {
                var group = source.outputAudioMixerGroup;
                if (group == null) continue;
                if (silent || (mode == "Effects" && group.name == "BGM"))
                    Check(source.mute || !source.isPlaying, "Mute " + source.name);
            }
            ReceiptAudioCheck recording = null;
            if (mode == "Mix" || mode == "Effects" || mode == "Silent" || mode == "Chain")
            {
                var listener = FindAnyObjectByType<AudioListener>();
                recording = listener.gameObject.AddComponent<ReceiptAudioCheck>();
                yield return new WaitForSecondsRealtime(.2f);
                recording.StartClip();
            }
            yield return MoveBottle(164, true);
            yield return MoveBottle(chain ? 572 : 844, false);
            var committed = ReadShift();
            string contents = File.ReadAllText(ShiftFile());
            int seen = 0;
            double limit = Time.realtimeSinceStartupAsDouble + 11;
            while (!game.ReadyToHaul && Time.realtimeSinceStartupAsDouble < limit)
            {
                AudioListener.GetOutputData(samples, 0);
                for (int i = 0; i < samples.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
                if (game.WaveVisible) seen |= 1 << game.VisibleWave;
                yield return null;
            }
            Check(game.ReadyToHaul && game.PaidExactly(committed.earnings), "Final formula and receipt");
            Check(committed.delivered == (chain ? 20 : 40), "Fixed draw");
            if (chain) Check((seen & 14) == 14, "Three chain labels");
            if (silent) Check(peak < .00001f, "Silent listener");
            Check(Read("SoulCount").Contains("기본") && Read("Amount").Contains("×"), "Principal and multiplier");
            Check(Read("Guidance").Contains("다음 인양"), "Next action visible at rest");
            yield return Capture(mode + "Receipt");
            if (recording != null)
            {
                yield return new WaitForSecondsRealtime(.55f);
                int samplesWritten = recording.FinishClip(Path.Combine(output, mode + ".wav"));
                Check(samplesWritten > 0 || silent, "Recorded game mix");
                Destroy(recording);
            }
            if (mode != "Zero")
            {
                yield return Click("Charm0");
                Check(Read("Guidance").Contains("발동"), "Review trigger");
                yield return Capture(mode + "Reason");
            }
            Check(File.ReadAllText(ShiftFile()) == contents, "No duplicate payment");
            Debug.Log($"[Perf] {mode} peak={peak:F5} earnings={committed.earnings} waveMask={seen}");
            yield return MoveBottle(164, true);
            yield return MoveBottle(chain ? 572 : 844, false);
            yield return Press(Key.Space);
            Check(game.SkippedCleanly(), "Skip cleanup");
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(.95f);
            Check(!game.gameObject.activeSelf && game.NoRemainingSound(), "Detached at title");
        }
    }
}

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        internal bool ReadyToHaul => step == Step.Ready;
        internal bool WaveVisible => waveTitle.text.Length > 0;
        internal int VisibleWave => ChainNumber;
        internal bool ChargingChain => Motion && activeWave > 0 && ChargeTime > 0 && !chainAnnounced;
        internal bool ChainArtAtRest => !dim.gameObject.activeSelf && riverField.anchoredPosition == At(640, 360) &&
            waveTitle.transform.localScale == Vector3.one && vessel.transform.localScale == Vector3.one &&
            System.Array.TrueForAll(shockRings, item => !item.enabled) &&
            System.Array.TrueForAll(motes, item => !item.enabled);
        internal bool HasChainCall(int number) => ChainCall(number) != null &&
            ChainCall(number).name == "Call" + Mathf.Min(3, number);
        internal bool PaidExactly(int earnings) => state.earnings == earnings && displayedPercent == result.percent &&
            subtotal.text == Formula(result.percent) && reward.gameObject.activeSelf && posted.text.Contains("+" + result.Pay + "닢");
        internal bool SkippedCleanly() => ClearAfterSkip();
        internal bool NoRemainingSound()
        {
            foreach (var source in GetComponents<AudioSource>()) if (source.isPlaying) return false;
            return true;
        }
    }
}
#endif