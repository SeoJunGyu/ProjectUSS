using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private const float FlyTime = .84f;
        private const float Gap = .115f;
        private const int TraceCount = 8;
        private readonly RawImage[] wisps = new RawImage[HaulRules.MaxCollected];
        private readonly RawImage[] traces = new RawImage[HaulRules.MaxDirect * TraceCount];
        private readonly RawImage[] motes = new RawImage[24];
        private readonly RawImage[] swirls = new RawImage[3];
        private readonly Vector2[] origins = new Vector2[HaulRules.MaxCollected];
        private RawImage lightPool;
        private CanvasGroup dim;
        private int absorbed, moving;
        private double arrivalTime;
        private bool closing;
        private GameObject verdict;
        private Text deficit;

        private void BuildSuction()
        {
            dim = Box(transform, "Dusk", 640, 312, 1280, 450, new Color32(1, 6, 18, 170))
                .gameObject.AddComponent<CanvasGroup>();
            dim.alpha = 0;
            dim.gameObject.SetActive(false);
            refillSound = Resources.Load<AudioClip>("FirstShift/RiverRise");
            gearSound = Resources.Load<AudioClip>("FirstShift/Call0");
            for (int i = 0; i < 3; i++) echoesSound[i] = Resources.Load<AudioClip>("FirstShift/Call" + (i + 1));
            lightPool = Art(dim.transform, halo, 640, 233, 274, 264);
            for (int i = 0; i < swirls.Length; i++)
                swirls[i] = Art(dim.transform, circle, 640, 233, 157, 51);
            for (int i = 0; i < traces.Length; i++)
                traces[i] = Art(dim.transform, halo, 0, 0, 46, 46);
            for (int i = 0; i < wisps.Length; i++)
                wisps[i] = Art(dim.transform, atlas, 0, 0, 48, 48);
            for (int i = 0; i < motes.Length; i++)
            {
                motes[i] = Art(dim.transform, marks[i % 3], 0, 0, 13, 13);
                motes[i].enabled = false;
            }
            waveTitle = Label(transform, "ChainTitle", "", 640, 106, 660, 26, Gold, 44);
            waveTitle.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2,-3);
        }

        private const float RiseTime = .58f;
        private readonly float[] ends = new float[HaulRules.ChainLimit + 1];
        private readonly Image[] priceBacks = new Image[40];
        private readonly AudioClip[] echoesSound = new AudioClip[3];
        private AudioClip refillSound, gearSound;
        private RectTransform riverField;
        private Text waveTitle;
        private int activeWave, kept;
        private bool rising, gearFlash;
        private float flightEnd;
        private float Duration => activeWave == 0 ? FlyTime : .59f;
        private float Delay(int i)
        {
            if (activeWave > 0) return i * .039f;
            if (i < rules.Count) return i * Gap;
            return (rules.Count - 1) * Gap + .55f + (i - rules.Count) / 4 * .082f;
        }

        private void StartSuction()
        {
            moving = 0;
            activeWave = 0;
            arrivalTime = .36;
            if (result.Escaped) Play(escapeWind, .66f);
            if (!Motion)
            {
                // 움직임을 줄여도 연쇄별 인원과 발동 물품은 순서대로 읽을 수 있게 한다.
                arrivalTime += result.chains * .68;
                if (result.initial > 0) Play(gather, .4f);
                return;
            }

            for (activeWave = 0; activeWave <= result.chains; activeWave++)
            {
                int size = activeWave == 0 ? Mathf.Max(result.initial, result.gathered) : rules.WaveSize(activeWave);
                float start = activeWave == 0 ? 0 : ends[activeWave - 1];
                ends[activeWave] = start + Duration + Delay(size - 1);
                if (rules.WaveSize(activeWave) > 0) ends[activeWave] += RiseTime;
            }
            arrivalTime = ends[result.chains];
            dim.gameObject.SetActive(true);
            BeginWave(0);
        }

        private void BeginWave(int wave)
        {
            activeWave = wave;
            rising = gearFlash = false;
            absorbed = 0;
            kept = rules.WaveSize(wave);
            moving = wave == 0 ? Mathf.Max(result.gathered, kept) : kept;
            flightEnd = Duration + Delay(moving - 1);
            dim.alpha = 1;
            foreach (var trace in traces) trace.enabled = false;
            for (int i = 0; i < wisps.Length; i++)
            {
                wisps[i].enabled = i < moving;
                if (i >= moving) continue;
                int id = Slot(i);
                origins[i] = face[id].rectTransform.anchoredPosition + Vector2.up * 87;
                wisps[i].uvRect = face[id].uvRect;
                wisps[i].color = Color.white;
                face[id].enabled = shine[id].enabled = false;
                SetSoulLabel(id, false);
            }
            if (wave == 0) return;
            AnnounceChain(wave);
        }

        private void AnnounceChain(int wave)
        {
            Play(echoesSound[wave - 1], .48f);
            summary.Clear();
            for (int i = 0; i < charms.Length; i++)
            {
                if (data.charms[charms[i] - 1].pull > 0) slots[i].color = quiet;
                if ((rules.Triggered(wave) & 1 << i) == 0) continue;
                slots[i].color = Gold;
                knots[i].enabled = true;
                if (summary.Length > 0) summary.Append("  +  ");
                summary.Append(data.charms[charms[i] - 1].name);
            }
            waveTitle.text = $"{wave}연쇄    ◆    주변 넋 +{rules.WaveSize(wave)}명";
            guide.text = summary.ToString();
        }

        private int Slot(int i) => activeWave == 0 ? rules[i] : rules.Pick(activeWave, i);

        private void SetSoulLabel(int id, bool show)
        {
            amounts[id].enabled = priceBacks[id].enabled = show;
            markBacks[id].enabled = symbols[id].enabled = show;
        }

        private void FillVacancies(float phase)
        {
            if (kept == 0) return;
            if (!rising)
            {
                rising = true;
                Play(refillSound, activeWave == 0 ? .38f : .29f);
                for (int i = 0; i < kept; i++)
                {
                    int id = Slot(i);
                    SetSoul(id, rules.Replacement(activeWave, i));
                    face[id].enabled = shine[id].enabled = true;
                }
            }
            for (int i = 0; i < kept; i++)
            {
                int id = Slot(i);
                float t = Mathf.SmoothStep(0, 1, (phase - (i % 5) * .045f) / .82f);
                float swell = Mathf.Sin(t * Mathf.PI);
                var pos = At(HaulRules.X(id), HaulRules.Y(id));
                var icon = face[id];
                icon.rectTransform.anchoredPosition = pos + Vector2.down * (27 * (1 - t) - 5 * swell);
                icon.rectTransform.localScale = Vector3.one * (t + .4f * swell);
                icon.color = new Color(1, 1, 1, t);
                shine[id].rectTransform.localScale = Vector3.one * (t + .55f * swell);
                var ripple = ring[id];
                ripple.enabled = t > 0 && t < 1;
                ripple.rectTransform.anchoredPosition = pos + Vector2.down * 17;
                ripple.rectTransform.localScale = new Vector3(.22f + t, .12f + t * .23f, 1);
                ripple.color = Color.Lerp(shine[id].color, Color.clear, t);
                SetSoulLabel(id, t > .88f);
            }
        }

        private void ResetWave()
        {
            for (int i = 0; i < moving; i++)
            {
                int id = Slot(i);
                SetSoulLabel(id, true);
                face[id].enabled = shine[id].enabled = true;
                face[id].color = Color.white;
                face[id].rectTransform.localScale = shine[id].rectTransform.localScale = Vector3.one;
                ring[id].enabled = false;
                ring[id].rectTransform.localScale = Vector3.one;
                ring[id].rectTransform.anchoredPosition = At(HaulRules.X(id), HaulRules.Y(id));
            }
            riverField.anchoredPosition = At(640, 360);
            ((RectTransform)dim.transform).anchoredPosition = At(640, 312);
            foreach (var mote in motes) mote.enabled = false;
            waveTitle.text = "";
        }

        private Vector2 Flight(int i, float t)
        {
            // 살짝 떠오르고, 병목을 감으며 마지막에 가속한다.
            Vector2 start = origins[i];
            Vector2 target = new Vector2(640, -233);
            float bend = Mathf.Sin(t * Mathf.PI);
            float side = i % 2 == 0 ? -1 : 1;
            var pos = Vector2.Lerp(start, target, t * t * (2 - t));
            float lift = Mathf.Clamp(80 + start.y * .24f, 15, 85);
            return pos + new Vector2(side * 58 * Mathf.Sin(2 * Mathf.PI * t), lift) * bend;
        }

        private void AnimateChain(float time)
        {
            // 도깨비불은 병 입구를 따라 돌다 한 번 퍼지고, 현재 차수의 물품만 튀어 오른다.
            for (int i = 0; i < charms.Length; i++)
            {
                if ((rules.Triggered(activeWave) & 1 << i) == 0) continue;
                float up = Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / .41f));
                charmImages[i].rectTransform.anchoredPosition = At(62, 26 - up * 11);
                charmImages[i].rectTransform.localScale = Vector3.one * (1 + .29f * up);
            }
            for (int i = 0; i < motes.Length; i++)
            {
                var mote = motes[i];
                float t = Mathf.Clamp01((time - .08f * (i % 3)) / .74f);
                mote.enabled = i < 6 + activeWave * 6 && t > 0 && t < 1;
                if (!mote.enabled) continue;
                float angle = i * 2.4f + t * 3.5f;
                float arc = Mathf.Sin(t * Mathf.PI);
                float r = 26 + (activeWave * 31 + 52 + i % 5 * 15) * arc;
                mote.rectTransform.anchoredPosition = new Vector2(640 + Mathf.Cos(angle) * r, -232 + Mathf.Sin(angle) * r * .57f + arc * 54);
                Color color = i % 3 == 0 ? Mint : Gold;
                color.a = arc;
                mote.color = color;
                mote.rectTransform.localScale = Vector3.one * (.4f + arc * .83f);
            }
        }

        private void AnimateSuction(double elapsed)
        {
            if (!Motion)
            {
                while (activeWave < result.chains && elapsed >= .36 + activeWave * .68)
                    AnnounceChain(++activeWave);
                if (elapsed >= arrivalTime) waveTitle.text = "";
                return;
            }
            while (activeWave < result.chains && elapsed >= ends[activeWave])
            {
                FillVacancies(1);
                ResetWave();
                BeginWave(activeWave + 1);
            }
            float time = (float)elapsed - (activeWave == 0 ? 0 : ends[activeWave - 1]);
            float impact = activeWave > 0 ? time : time - Delay(rules.Count);
            bool gear = activeWave == 0 && kept > rules.Count;
            if (gear && !gearFlash && impact >= 0)
            {
                gearFlash = true;
                waveTitle.text = $"주변 인양    ◆    +{kept - rules.Count}명";
                Play(gearSound, .45f);
            }
            if (activeWave > 0 || gear)
            {
                float t = Mathf.Clamp01(impact / .32f);
                float kick = Mathf.Sin(t * Mathf.PI) * (1 - t);
                var shake = new Vector2(Mathf.Sin(39 * t), Mathf.Sin(26 * t)) * (4 + activeWave * 2) * kick;
                riverField.anchoredPosition = At(640, 360) + shake;
                ((RectTransform)dim.transform).anchoredPosition = At(640, 312) + shake;
                waveTitle.transform.localScale = Vector3.one * (1 + .23f * kick);
            }
            if (activeWave > 0) AnimateChain(time);
            if (time >= flightEnd) FillVacancies(Mathf.Clamp01((time - flightEnd) / RiseTime));
            if (elapsed >= arrivalTime) waveTitle.text = "";
            float pulse = 0;
            for (int i = 0; i < moving; i++)
            {
                float t = Mathf.Clamp01((time - Delay(i)) / Duration);
                if (i >= kept)
                {
                    // 놓친 넋은 병목에서 각자의 자리로 되돌아간다.
                    wisps[i].rectTransform.anchoredPosition = Flight(i, 1 - Mathf.Sqrt(t));
                    wisps[i].rectTransform.localScale = Vector3.one * (.38f + .62f * Mathf.Sqrt(t));
                    continue;
                }
                if (i < kept)
                {
                    wisps[i].rectTransform.anchoredPosition = Flight(i, t);
                    float scale = 1 + .36f * Mathf.Sin(t * Mathf.PI) - Mathf.Pow(t, 5);
                    wisps[i].rectTransform.localScale = Vector3.one * scale;
                    if (t >= 1 && absorbed == i)
                    {
                        if (i == 0) Play(gather, .42f);
                        if (i < rules.Count || (i - rules.Count) % 4 == 0) Play(drops[i % drops.Length], .25f);
                        absorbed++;
                    }
                    pulse = Mathf.Max(pulse, Mathf.Clamp01(1 - Mathf.Abs(time - Delay(i) - Duration) * 8));
                }
                if (i >= HaulRules.MaxDirect) continue;
                for (int j = 0; j < TraceCount; j++)
                {
                    var trace = traces[i * TraceCount + j];
                    float u = t - (j + 1) * .022f;
                    trace.enabled = (activeWave > 0 || i < rules.Count) && u > 0 && t < 1;
                    if (!trace.enabled) continue;
                    trace.rectTransform.anchoredPosition = Flight(i, u);
                    trace.rectTransform.localScale = Vector3.one * (1 - j * .112f);
                    trace.color = shine[Slot(i)].color;
                }
            }
            vessel.transform.localScale = Vector3.one * (1 + .19f * pulse);
            lightPool.color = Color.Lerp(Mint, Gold, pulse);
            dim.alpha = 1 - Mathf.SmoothStep(0, 1, (time - flightEnd + .07f) / .41f);
            for (int i = 0; i < swirls.Length; i++)
            {
                float phase = Mathf.Repeat(time * 1.65f + i / 3f, 1);
                var arc = swirls[i];
                arc.rectTransform.anchoredPosition = new Vector2(640, -233 + 76 * (1 - phase));
                arc.rectTransform.localScale = Vector3.one * (1.24f - phase);
                arc.rectTransform.localRotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(phase * 6));
                arc.color = new Color(.68f, .98f, 1, Mathf.Sin(phase * Mathf.PI) * .82f);
            }
        }

        private void StopSuction()
        {
            ResetWave();
            moving = 0;
            dim.alpha = 0;
            dim.gameObject.SetActive(false);
            foreach (var wisp in wisps) wisp.enabled = false;
            foreach (var trace in traces) trace.enabled = false;
        }
    }
}
