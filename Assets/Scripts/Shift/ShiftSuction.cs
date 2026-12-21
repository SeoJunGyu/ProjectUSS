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
        private readonly RawImage[] wisps = new RawImage[HaulRules.HandLimit];
        private readonly RawImage[] traces = new RawImage[HaulRules.HandLimit * TraceCount];
        private readonly RawImage[] swirls = new RawImage[3];
        private readonly Vector2[] origins = new Vector2[HaulRules.HandLimit];
        private RawImage lightPool;
        private CanvasGroup dim;
        private int absorbed;
        private double arrivalTime;
        private bool closing;
        private GameObject verdict;
        private Text deficit;

        private void BuildSuction()
        {
            dim = Box(transform, "Dusk", 640, 312, 1280, 450, new Color32(1, 6, 18, 170))
                .gameObject.AddComponent<CanvasGroup>();
            dim.alpha = 0;
            lightPool = Art(dim.transform, halo, 640, 233, 274, 264);
            for (int i = 0; i < swirls.Length; i++)
                swirls[i] = Art(dim.transform, circle, 640, 233, 157, 51);
            for (int i = 0; i < traces.Length; i++)
                traces[i] = Art(dim.transform, halo, 0, 0, 46, 46);
            for (int i = 0; i < wisps.Length; i++)
                wisps[i] = Art(dim.transform, atlas, 0, 0, 48, 48);
        }

        private void StartSuction()
        {
            absorbed = 0;
            arrivalTime = Motion ? FlyTime + (rules.Count - 1) * Gap : .36;
            if (!Motion)
            {
                Play(gather, .4f);
                return;
            }

            dim.alpha = 1;
            for (int i = 0; i < wisps.Length; i++)
            {
                wisps[i].enabled = i < rules.Count;
                if (i >= rules.Count) continue;
                int id = rules[i];
                origins[i] = face[id].rectTransform.anchoredPosition + Vector2.up * 87;
                wisps[i].uvRect = face[id].uvRect;
                face[id].enabled = false;
                shine[id].enabled = false;
                amounts[id].enabled = false;
            }
            AnimateSuction(0);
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

        private void AnimateSuction(double elapsed)
        {
            if (!Motion) return;
            float time = (float)elapsed;
            float pulse = 0;
            for (int i = 0; i < wisps.Length; i++)
            {
                float t = Mathf.Clamp01((time - i * Gap) / FlyTime);
                if (i < rules.Count)
                {
                    wisps[i].rectTransform.anchoredPosition = Flight(i, t);
                    float scale = 1 + .36f * Mathf.Sin(t * Mathf.PI) - Mathf.Pow(t, 5);
                    wisps[i].rectTransform.localScale = Vector3.one * scale;
                    if (t >= 1 && absorbed == i)
                    {
                        if (i == 0) Play(gather, .42f);
                        Play(drops[i], .25f);
                        absorbed++;
                    }
                    pulse = Mathf.Max(pulse, Mathf.Clamp01(1 - Mathf.Abs(time - i * Gap - FlyTime) * 8));
                }
                for (int j = 0; j < TraceCount; j++)
                {
                    var trace = traces[i * TraceCount + j];
                    float u = t - (j + 1) * .022f;
                    trace.enabled = i < rules.Count && u > 0 && t < 1;
                    if (!trace.enabled) continue;
                    trace.rectTransform.anchoredPosition = Flight(i, u);
                    trace.rectTransform.localScale = Vector3.one * (1 - j * .112f);
                    trace.color = shine[rules[i]].color;
                }
            }
            vessel.transform.localScale = Vector3.one * (1 + .19f * pulse);
            lightPool.color = Color.Lerp(Mint, Gold, pulse);
            dim.alpha = Mathf.Clamp01((float)(arrivalTime + .17 - elapsed) * 6);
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
            dim.alpha = 0;
            for (int i = 0; i < rules.Count; i++)
            {
                int id = rules[i];
                face[id].enabled = true;
                shine[id].enabled = true;
                amounts[id].enabled = true;
            }
        }

        private void BuildVerdict()
        {
            verdict = Box(transform, "Sentence", 640, 360, 1280, 720, new Color32(9, 5, 18, 236)).gameObject;
            verdict.GetComponent<Image>().raycastTarget = true;
            Label(verdict.transform, "SentenceHeading", "참수", 640, 230, 500, 48, UiTheme.Get(UiRole.Danger, Gold));
            deficit = Label(verdict.transform, "Shortfall", "", 640, 335, 950, 24, paper, 105);
            ButtonAt(verdict.transform, "LeaveVerdict", "타이틀로", 640, 475, 210, Exit);
            verdict.SetActive(false);
        }

        private void CheckVerdict()
        {
            closing = !preview && state.actionId == ShiftProgress.DailyAttempts && state.earnings < data.quotas[day - 1];
            verdict.SetActive(closing);
            if (!closing) return;
            int shortfall = data.quotas[day - 1] - state.earnings;
            deficit.text = $"바쳐야 할 몫에서 {shortfall}닢이 모자랐다.\n강림이 칼을 거뒀다. 명부에서 네 이름이 지워졌다.";
        }
    }
}
