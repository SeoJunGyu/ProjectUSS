using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private AudioSource effects;
        private AudioClip arrival, seal, gather;
        private readonly AudioSource[] voices = new AudioSource[ShiftProgress.MaxSlots];
        private readonly AudioClip[] drops = new AudioClip[4];
        private readonly double[] beats = new double[ShiftProgress.MaxSlots];
        private int slotIndex, displayedPercent;
        private double started, finish;
        private bool stamped;
        // 끝 음도 앞 음과 구별되도록 최소 0.12초를 남긴다.
        private static readonly double[] intervals = { .19, .17, .15, .14, .13, .12 };
        private readonly StringBuilder summary = new StringBuilder(90);

        private AudioSource Channel(AudioSource source)
        {
            var channel = gameObject.AddComponent<AudioSource>();
            channel.outputAudioMixerGroup = source.outputAudioMixerGroup;
            channel.playOnAwake = false;
            return channel;
        }

        private void LoadSound(AudioSource source)
        {
            effects = Channel(source);
            arrival = Resources.Load<AudioClip>("FirstShift/Arrive");
            seal = Resources.Load<AudioClip>("FirstShift/Seal");
            gather = Resources.Load<AudioClip>("FirstShift/Gather");
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = Channel(source);
                voices[i].clip = Resources.Load<AudioClip>("FirstShift/String" + i);
                voices[i].volume = .34f - .016f * i;
                if (i < drops.Length) drops[i] = Resources.Load<AudioClip>("FirstShift/Drop" + i);
            }
        }

        private void SetSound()
        {
            bool mute = Pref.master == 0 || Pref.effects == 0;
            effects.mute = mute;
            foreach (var voice in voices) voice.mute = mute;
        }

        private void StopSound()
        {
            if (writing != null) writing.Stop();
            effects.Stop();
            foreach (var voice in voices) voice.Stop();
        }

        private void Play(AudioClip clip, float volume)
        {
            if (!effects.mute) effects.PlayOneShot(clip, volume);
        }

        private void StartPayment()
        {
            ClearEstimate();
            step = Step.Paying;
            inputFrame = Time.frameCount;
            started = AudioSettings.dspTime;
            fallbackStart = Time.unscaledTimeAsDouble;
            stamped = false;
            displayedPercent = slotIndex = 0;
            trialHint.transform.parent.gameObject.SetActive(false);
            StartSuction();
            foreach (var seg in trail) seg.enabled = false;
            foreach (var r in ring) r.enabled = false;
            guide.text = "호리병에 넋을 담는 중     ·     Space로 넘기기";
            subtotal.text = Formula(0);
            count.text = "기본 " + result.principal + "닢  +  수당 " + result.allowance + "닢";
            details.text = $"직접 {rules.Count}명    ·    최종 {result.collected}명";
            if (result.Escaped)
                guide.text = $"마개가 열려 {result.gathered - result.collected}명이 달아났습니다.   ·   이전 품삯 {state.earnings - result.Pay}닢 유지";
            else if (result.Doubled)
                guide.text = $"마개 개방 성공   ◆   {result.gathered}명 → {result.initial}명";
            if (result.Continues)
            {
                guide.text = "조건을 만족하면 연쇄가 계속됩니다";
                details.text = "Space 넘기기   ·   우클릭 / Esc 정산";
                count.text = $"{result.chains}연쇄까지   ·   {result.collected}명   ·   {result.Pay}닢 확보";
                subtotal.text = Formula(result.percent);
            }
            summary.Clear();
            int noteIndex = 0;
            double cursor = arrivalTime + .10;
            for (int i = 0; i < charms.Length; i++)
            {
                slotEdges[i].color = Color.clear;
                ShowCharmResult(i);
                knots[i].enabled = false;
                beats[i] = -1;
                if ((result.lit & 1 << i) == 0) continue;
                beats[i] = cursor;
                var c = data.charms[charms[i] - 1];
                if (c.pull > 0)
                {
                    beats[i] = -1;
                    knots[i].enabled = !Motion;
                    continue;
                }
                // 겹치는 긴 물품명 대신 총 배율을 남기고 개별 조건은 장착 칸에서 다시 확인한다.
                if (!result.Continues && !voices[noteIndex].mute) voices[noteIndex].PlayScheduled(started + cursor);
                cursor += intervals[noteIndex];
                noteIndex++;
            }

            if (noteIndex > 0) summary.Append("물품 ").Append(noteIndex).Append("개 발동   ·   품삯 +").Append(result.percent).Append('%');
            if (result.chains > 0) summary.Append("   ").Append(result.chains).Append("연쇄 +").Append(result.collected - result.initial).Append("명");
            else if (noteIndex == 0) summary.Append("기본 인계");
            if (result.collected == 0)
            {
                lastResult = $"이번 병 0닢   ·   이전 품삯 {state.earnings}닢 유지";
                finish = arrivalTime + .32;
                stamped = true;
                vessel.SetActive(true);
                mouth.anchoredPosition = At(640, 320);
                return;
            }
            finish = cursor + (noteIndex == 0 ? .28 : .40);
            if (result.Loss > 0) summary.Append("   ·   감액 -").Append(result.Loss).Append('%');
            lastResult = summary.Append("    ·    ").Append(result.Pay).Append("닢 인계").ToString();
            vessel.SetActive(true);
            mouth.anchoredPosition = At(640, 320);
            stamp.text = "+" + result.Pay + "닢";
        }

        private void ContinuePayment()
        {
            // 이전 칸 번호로 연출을 정리한 다음에만 다음 구간이 같은 버퍼를 덮어쓴다.
            ResetPaymentVisuals();
            for (int i = 0; i < state.souls.Length; i++) SetSoul(i, state.souls[i]);
            var next = rules.ContinueChain(state, result, out var continued);
            if (next == null || (!preview && !SaveProgress(next)))
            {
                FinishPayment(true);
                guide.text = "연쇄 저장 실패   ·   직전 구간까지 인계했습니다.";
                return;
            }
            ShowPayment(next, continued);
        }

        private double fallbackStart;
        private void UpdatePayment()
        {
            // 오디오 장치가 없거나 재설정된 경우에도 인계가 끝나야 한다.
            double elapsed = AudioSettings.dspTime - started;
            double wall = Time.unscaledTimeAsDouble - fallbackStart;
            if (elapsed < 0 || wall - elapsed > .1) elapsed = wall;
            AnimateSuction(elapsed);
            if (result.Continues)
            {
                if (elapsed >= arrivalTime) ContinuePayment();
                return;
            }
            while (slotIndex < charms.Length && beats[slotIndex] <= elapsed)
            {
                int i = slotIndex++;
                if (beats[i] < 0) continue;
                var c = data.charms[charms[i] - 1];
                displayedPercent += c.percent;
                slotEdges[i].color = Gold;
                knots[i].enabled = true;
                guide.text = c.name + "   ·   " + Condition(charms[i]) + "    품삯 +" + c.percent + "%";
                details.text = "누적 배율   +" + displayedPercent + "%";
                subtotal.text = Formula(displayedPercent);
            }
            if (Motion)
            {
                for (int i = 0; i < slotIndex; i++)
                {
                    if (beats[i] < 0) continue;
                    float t = Mathf.Clamp01((float)(elapsed - beats[i]) / .21f);
                    float arc = Mathf.Sin(t * Mathf.PI);
                    echoes[i].enabled = t < 1;
                    echoes[i].color = new Color(Gold.r, Gold.g, Gold.b, .7f * (1 - t));
                    echoes[i].rectTransform.sizeDelta = new Vector2(60 + (140 + i * 54) * t, 12 + (51 + i * 10) * t);
                    charmImages[i].rectTransform.anchoredPosition = At(62, 26 - arc * 15);
                    charmImages[i].transform.localScale = Vector3.one * (1 + .45f * arc);
                    if (i == slotIndex - 1) subtotal.transform.localScale = Vector3.one * (1 + .1f * arc);
                }
            }

            if (result.collected > 0 && elapsed >= finish - .23 && Motion)
            {
                float progress = Mathf.Clamp01((float)((elapsed - finish + .23) / .23));
                stamp.enabled = true;
                stamp.rectTransform.anchoredPosition = Vector2.Lerp(At(640, 292), At(408, 84), progress * progress);
                stamp.transform.localScale = Vector3.one * (1.12f - progress * .23f);
            }
            if (!stamped && elapsed >= finish - .10)
            {
                stamped = true;
                Play(seal, .42f);
                guide.text = lastResult;
                details.text = "+" + result.Pay + "닢 인계";
                if (state.earnings >= state.Quota && state.earnings - result.Pay < state.Quota)
                    details.text = "오늘 할당 달성   ·   +" + result.Pay + "닢";
            }
            if (elapsed >= finish) FinishPayment(false);
        }

        private void FinishPayment(bool skipEffect)
        {
            if (skipEffect) StopSound();
            ResetPaymentVisuals();
            // 직전 인양 결과는 영수증과 마지막 할당 달성 판정에 필요하다.
            ReturnToBoard();
            if (closing) return;
            if (!preview && state.report == AfterRiver.Saves.ReportStage.Review)
            {
                DisplayReport(true, true);
                return;
            }
            IssueReceipt(skipEffect);
        }

        private void ResetPaymentVisuals()
        {
            StopSuction();
            foreach (var echo in echoes) echo.enabled = false;
            stamp.enabled = false;
            subtotal.transform.localScale = Vector3.one;
            vessel.transform.localScale = Vector3.one;
            foreach (var item in charmImages)
            {
                item.rectTransform.anchoredPosition = At(62, 26);
                item.transform.localScale = Vector3.one;
            }
        }

        private void OnDisable()
        {
            if (rules != null) rules.Committed -= ShowPayment;
            if (effects == null) return;
            StopSound();
            if (step == Step.Paying) ResetPaymentVisuals();
            HideReceipt();
        }

        private void OnDestroy()
        {
            foreach (var mark in marks) if (mark != null) Destroy(mark);
            if (merchant != null) Destroy(merchant);
            if (dustCloud != null) Destroy(dustCloud);
            if (circle != null) Destroy(circle);
            if (halo != null) Destroy(halo);
            if (bottle != null) Destroy(bottle);
            if (silk != null) Destroy(silk);
            if (echoAtlas != null) Destroy(echoAtlas);
            if (bladeTrail != null) Destroy(bladeTrail);
        }
    }
}
