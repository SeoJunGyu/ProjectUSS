using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private readonly Text[] orderBadges = new Text[HaulRules.MaxDirect];
        private readonly RawImage[] sparks = new RawImage[20];
        private RectTransform estimated;
        private CanvasGroup reward;
        private Text posted;
        private float rewardTime;
        private int awarded;
        private bool crossedGoal;

        private void BuildFeedback()
        {
            for (int i = 0; i < orderBadges.Length; i++)
            {
                var tag = Box(transform, "Pickup", 0, 0, 52, 21, ink);
                orderBadges[i] = Label(tag.transform, "OrderNumber", "", 26, 10, 52, 15, Gold);
            }
            estimated = Box(transform, "Estimated", 276, 61, 0, 5, Gold).rectTransform;
            estimated.pivot = new Vector2(0, .5f);

            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Art(transform, marks[i % 3], 0, 0, 10, 10);
                sparks[i].enabled = false;
            }
            var notice = Frame(transform, "Reward", 640, 100, 448, 40);
            reward = notice.gameObject.AddComponent<CanvasGroup>();
            reward.blocksRaycasts = false;
            posted = Label(notice.transform, "Receipt", "", 224, 20, 438, 20, Gold);
            reward.gameObject.SetActive(false);
        }

        private void ShowEstimate()
        {
            for (int i = 0; i < rules.Count; i++)
            {
                int slot = rules[i];
                var tag = (RectTransform)orderBadges[i].transform.parent;
                tag.gameObject.SetActive(true);
                tag.anchoredPosition = At(HaulRules.X(slot) + 41, HaulRules.Y(slot) - 28);
                int bonus = rules.GetAllowance(i);
                orderBadges[i].text = bonus > 0 ? (i + 1) + "  +" + bonus : (i + 1).ToString();
                orderBadges[i].color = bonus > 0 ? Gold : paper;
            }

            if (state.HasLights && day >= 5)
            {
                bool passed = result.trialLoss == 0;
                trialHint.color = passed ? Mint : Danger;
                string status = passed ? "시련 통과" : $"시련 -{result.trialLoss}%";
                string risk = result.itemLoss > 0 ? $"   ·   물품 -{result.itemLoss}%" : "";
                trialHint.text = $"{Trial.Goal(day)}   /   {status}{risk}";
            }
            float current = fill.sizeDelta.x;
            float expected = Mathf.Clamp01((state.earnings + result.Pay) / (float)state.Quota);
            estimated.anchoredPosition = At(276 + current, 61);
            estimated.sizeDelta = new Vector2(Mathf.Max(0, expected * 262 - current), 5);
            if (!result.Continues && state.gearLevels[4] == 0 && state.earnings < state.Quota && expected >= 1)
                guide.text = "놓으면 오늘 할당 달성   ·   +" + result.Pay + "닢";
        }

        private void ClearEstimate()
        {
            foreach (var badge in orderBadges) badge.transform.parent.gameObject.SetActive(false);
            estimated.sizeDelta = Vector2.zero;
        }

        private void HideReceipt()
        {
            trialHint.transform.parent.gameObject.SetActive(state != null && state.HasLights && day >= 5);
            reward.gameObject.SetActive(false);
            money.transform.localScale = Vector3.one;
            foreach (var spark in sparks) spark.enabled = false;
        }

        private void IssueReceipt(bool skip)
        {
            awarded = result.Pay;
            crossedGoal = state.earnings >= state.Quota &&
                state.earnings - awarded < state.Quota;
            if (result.collected == 0)
            {
                guide.text = $"이번 병 0닢   ·   이전 품삯 {state.earnings}닢 유지";
                return;
            }
            count.text = $"기본 {result.principal}닢 + 수당 {result.allowance}닢   ·   인계 {result.collected}명";
            string tip = result.Loss > 0 ? $"시련 -{result.trialLoss}%   ·   물품 -{result.itemLoss}%" : result.lit != 0 ? "빛난 물품을 눌러 발동 조건 확인" : "물품 보너스 없음";
            guide.text = $"{tip}   ·   남은 인양 {state.Remaining}회   ·   드래그로 다음 인양";
            if (skip) return;
            rewardTime = 0;
            trialHint.transform.parent.gameObject.SetActive(false);
            reward.gameObject.SetActive(true);
            reward.alpha = 1;
            posted.text = crossedGoal ? "◆   오늘 할당 달성    ·    +" + awarded + "닢   ◆" :
                "인계 완료    +" + awarded + "닢    ·    남은 인양 " + (5 - state.actionId) + "회";
            if (crossedGoal)
            {
                Play(voices[2].clip, .20f);
                Play(voices[4].clip, .15f);
            }
        }

        private void AnimateReceipt(float delta)
        {
            if (!reward.gameObject.activeSelf) return;
            rewardTime += delta;
            float life = crossedGoal ? 2.55f : 1.70f;
            if (rewardTime >= life)
            {
                HideReceipt();
                return;
            }
            if (!Motion) return;
            reward.alpha = Mathf.Clamp01((life - rewardTime) / .26f);
            float t = Mathf.Clamp01(rewardTime / .68f);
            float progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 1.8f));
            int goal = state.Quota;
            fill.sizeDelta = new Vector2(262 * Mathf.Clamp01((state.earnings - awarded * (1 - progress)) / goal), 5);
            money.transform.localScale = Vector3.one * (1 + .095f * Mathf.Sin(progress * Mathf.PI));
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = sparks[i];
                spark.enabled = t < 1 && (crossedGoal || i < 8);
                if (!spark.enabled) continue;
                float side = i % 2 == 0 ? -1 : 1;
                float speed = 52 + (i * 31 % 165);
                float arc = Mathf.Sin(t * Mathf.PI) * (34 + i * 17 % 46);
                spark.rectTransform.anchoredPosition = At(640 + side * (210 + t * speed), 100 - arc + t * t * speed);
                spark.rectTransform.localScale = Vector3.one * (1.15f - t);
                spark.color = i % 3 == 1 ? Mint : Gold;
            }
        }
    }
}
