using System;
using UnityEngine;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private MarketRules marketRules;
        private int selectedWare, bookPage, deliveredSlot;
        private float stallTime, flightTime;
        private bool sliding;
        private bool CanShop => step == Step.Market && !sliding && !parcel.enabled &&
            !marketGuide.activeSelf && !catalogue.activeSelf && !restockPanel.activeSelf && inputFrame != Time.frameCount;

        private void ResetStall()
        {
            stall.SetActive(false);
            restockPanel.SetActive(false);
            marketGuide.SetActive(false);
            briefing.SetActive(false);
            replacement.SetActive(false);
            catalogue.SetActive(false);
            parcel.enabled = false;
            ((RectTransform)ledger.transform).anchoredPosition = At(640, 360);
            sliding = false;
            selectedWare = -1;
        }

        private bool SaveProgress(ShiftProgress next)
        {
            if (next == null || service.Current.sequence != reportRevision || !service.SaveShift(next))
            {
                string message = service.Error ?? "장부가 변경되었습니다. 기록을 다시 불러오세요.";
                if (step == Step.Order) storyLine.text = message;
                else if (marketGuide.activeSelf) marketGuideNote.text = message;
                else if (step == Step.Report) reportNote.text = message;
                else if (replacement.activeSelf) choosePrompt.text = message;
                else if (restockPanel.activeSelf) restockBalance.text = message;
                else if (briefing.activeSelf) briefingNote.text = message;
                else shopHint.text = message;
                return false;
            }
            state = next;
            charms = state.equipped;
            reportRevision = service.Current.sequence;
            inputFrame = Time.frameCount;
            return true;
        }

        private void EnterMarket()
        {
            if (step != Step.Report || stamping || state.merchantPending || inputFrame == Time.frameCount) return;
            if (!SaveProgress(marketRules.Enter(state))) return;
            harbor.PlayScore(HarborOpening.Score.Market);
            ShowMarket(Fade);
        }

        private void ShowMarket(bool animate)
        {
            step = Step.Market;
            stall.SetActive(true);
            sliding = animate;
            stallTime = 0;
            ledger.gameObject.SetActive(animate);
            ledger.interactable = false;
            ((RectTransform)stall.transform).anchoredPosition = At(animate ? 1920 : 640, 360);
            RefreshStall();
            if (!animate && state.tutorialRun) ShowMarketGuide();
            shopHint.text = day == 1 ? $"내일 할당 {data.quotas[day]}닢   ·   구매 즉시 장착됩니다. 조건을 맞추면 그 인양의 품삯이 오릅니다." :
                "이날의 정산까지 마쳤습니다. 장착한 물품을 눌러 발동 조건을 확인하세요.";
        }

        private string Condition(int id) => data.charms[id - 1].condition.Replace('\n', ' ');

        private void RefreshStall()
        {
            shopMoney.text = "보유 명전    " + state.wallet + "닢";
            shopRank.text = $"{state.day}일차    /    {state.Rank} 차사    ·    {charms.Length} / {ShiftProgress.SlotsForDay(day)}";
            refreshText.text = state.restocked ? "진열 교체 사용 완료" : $"진열 6개 바꾸기  {MarketRules.RefreshCost}닢";
            refreshText.color = state.restocked ? quiet : paper;
            leaveText.transform.parent.gameObject.SetActive(state.day == 1);
            for (int i = 0; i < 6; i++)
            {
                int id = state.stock[i];
                var item = data.charms[id - 1];
                bool owned = Array.IndexOf(charms, id) >= 0;
                wares[i].uvRect = Cell(item.col, item.row);
                wares[i].color = owned ? quiet : Color.white;
                wareNames[i].text = $"{item.name}   품삯 +{item.percent}%";
                requirements[i].text = item.condition;
                string buyLabel = charms.Length >= ShiftProgress.SlotsForDay(day) ? "교체" : "구매";
                prices[i].text = owned ? "장착 중" : state.wallet < item.cost ?
                    $"{item.cost}닢   ·   {item.cost - state.wallet}닢 부족" :
                    buyLabel + "  " + item.cost + "닢";
                prices[i].color = owned ? Mint : state.wallet < item.cost ? Danger : paper;
                bool has = i < charms.Length;
                worn[i].enabled = has;
                if (has)
                {
                    var gear = data.charms[charms[i] - 1];
                    worn[i].uvRect = Cell(gear.col, gear.row);
                    belongings[i].text = gear.name + "  품삯 +" + gear.percent + "%";
                }
                else
                {
                    bool free = i < ShiftProgress.SlotsForDay(day);
                    belongings[i].text = free ? $"빈 칸   {i + 1}" : i == 4 ? "정식 승진 시" : "선임 승진 시";
                }
                belongings[i].color = has ? Mint : quiet;
            }
        }

        private void BuyWare(int index)
        {
            if (!CanShop || replacement.activeSelf) return;
            int id = state.stock[index];
            var item = data.charms[id - 1];
            if (Array.IndexOf(charms, id) >= 0)
            {
                shopHint.text = item.name + "   ·   이미 장착했습니다. 같은 물품은 하나만 가질 수 있습니다.";
                return;
            }
            if (state.wallet < item.cost)
            {
                shopHint.text = $"보유 {state.wallet}닢   ·   {item.name} 구매에 {item.cost - state.wallet}닢이 부족합니다.";
                return;
            }
            selectedWare = index;
            if (charms.Length < ShiftProgress.SlotsForDay(day))
            {
                CompletePurchase(-1);
                return;
            }
            inputFrame = Time.frameCount;
            replacement.SetActive(true);
            choosePrompt.text = $"{item.name}  품삯 +{item.percent}%    /    {Condition(id)}\n가격 {item.cost}닢    ·    구매 후 잔액 {state.wallet - item.cost}닢";
            for (int i = 0; i < 6; i++)
            {
                swapLabels[i].transform.parent.gameObject.SetActive(i < charms.Length);
                if (i >= charms.Length) continue;
                var old = data.charms[charms[i] - 1];
                swapLabels[i].text = $"{i + 1}번   {old.name}  품삯 +{old.percent}%   반납";
            }
        }

        private void CompletePurchase(int replace)
        {
            if (!CanShop || selectedWare < 0) return;
            int id = state.stock[selectedWare];
            if (!SaveProgress(marketRules.Purchase(state, id, replace))) return;
            replacement.SetActive(false);
            deliveredSlot = replace < 0 ? charms.Length - 1 : replace;
            var item = data.charms[id - 1];
            RefreshStall();
            shopHint.text = $"{item.name} 장착   ·   {Condition(id)}   품삯 +{item.percent}%    /    잔액 {state.wallet}닢";
            Play(purse, .25f);
            if (!Motion) return;
            flightTime = 0;
            parcel.uvRect = wares[selectedWare].uvRect;
            parcel.enabled = true;
            worn[deliveredSlot].enabled = false;
            FlyItem(0);
        }

        private void FlyItem(float dt)
        {
            flightTime += dt;
            float t = Mathf.SmoothStep(0, 1, flightTime / .53f);
            Vector2 from = At(ShelfX(selectedWare) - 127, ShelfY(selectedWare));
            Vector2 to = At(BagX(deliveredSlot), 495);
            parcel.rectTransform.anchoredPosition = Vector2.Lerp(from, to, t) + Vector2.up * (86 * Mathf.Sin(t * Mathf.PI));
            parcel.transform.localScale = Vector3.one * (1 + .33f * Mathf.Sin(t * Mathf.PI) - .36f * t);
            if (t < 1) return;
            parcel.enabled = false;
            worn[deliveredSlot].enabled = true;
            Play(voices[deliveredSlot].clip, .22f);
        }

        private void CancelExchange()
        {
            selectedWare = -1;
            replacement.SetActive(false);
            shopHint.text = "교체를 취소했습니다. 물품과 보유액은 그대로입니다.";
            inputFrame = Time.frameCount;
        }

        private void ChangeStock()
        {
            if (!CanShop || replacement.activeSelf) return;
            if (state.restocked || state.wallet < MarketRules.RefreshCost)
            {
                shopHint.text = state.restocked ? "오늘 진열을 이미 한 번 바꿨습니다. 내일 다시 바꿀 수 있습니다." : "진열된 물품 6개를 바꾸려면 4닢이 필요합니다.";
                return;
            }
            restockBalance.text = $"교체 비용 {MarketRules.RefreshCost}닢     /     보유액 {state.wallet}닢 → {state.wallet - MarketRules.RefreshCost}닢";
            restockPanel.SetActive(true);
            inputFrame = Time.frameCount;
        }

        private void CancelRestock()
        {
            restockPanel.SetActive(false);
            inputFrame = Time.frameCount;
        }

        private void ConfirmRestock()
        {
            if (step != Step.Market || !restockPanel.activeSelf || inputFrame == Time.frameCount) return;
            if (!SaveProgress(marketRules.Refresh(state))) return;
            restockPanel.SetActive(false);
            RefreshStall();
            Play(purse, .23f);
            shopHint.text = "4닢을 내고 진열된 물품 6개를 바꿨습니다. 장착한 물품은 그대로입니다.";
        }

        private void StartTomorrow()
        {
            if (!CanShop || replacement.activeSelf || !SaveProgress(marketRules.StartTomorrow(state))) return;
            harbor.PlayScore(HarborOpening.Score.River);
            step = Step.Sailing;
            stallTime = 0;
            layer.interactable = false;
            if (Fade) Play(arrival, .28f);
            day = state.day;
            lastResult = lastFormula = "";
            rules.Clear();
            ShowBoard();
        }

        private void UpdateMarket(float dt, bool back)
        {
            stallTime += dt;
            if (step == Step.Sailing)
            {
                float t = Fade ? Mathf.Clamp01(stallTime / 1.2f) : 1;
                Shade(t);
                if (t >= .5f && stall.activeSelf)
                {
                    stall.SetActive(false);
                    if (state.briefingPending) ShowBriefing();
                }
                if (t < 1) return;
                step = Step.Ready;
                inputFrame = Time.frameCount;
                layer.interactable = true;
                return;
            }
            if (marketGuide.activeSelf)
            {
                if (back) CloseMarketGuide();
                return;
            }
            if (restockPanel.activeSelf)
            {
                if (back) CancelRestock();
                return;
            }
            if (sliding)
            {
                float t = Mathf.SmoothStep(0, 1, stallTime / .62f);
                ((RectTransform)ledger.transform).anchoredPosition = At(640 - 1280 * t, 360);
                ((RectTransform)stall.transform).anchoredPosition = At(1920 - 1280 * t, 360);
                if (t < 1) return;
                sliding = false;
                if (state.tutorialRun) ShowMarketGuide();
                ledger.gameObject.SetActive(false);
                ((RectTransform)ledger.transform).anchoredPosition = At(640, 360);
            }
            if (Motion)
            {
                for (int i = 0; i < lanterns.Length; i++)
                    lanterns[i].localRotation = Quaternion.Euler(0, 0, 4 * Mathf.Sin(stallTime * 1.9f + i));
            }
            if (parcel.enabled) FlyItem(dt);
            if (back && replacement.activeSelf) CancelExchange();
            else if (back) Exit();
        }

        private void InspectEquipped(int slot)
        {
            if (slot >= charms.Length || (step != Step.Ready && step != Step.Market)) return;
            var item = data.charms[charms[slot] - 1];
            string reason = Condition(charms[slot]);
            if (step == Step.Market) shopHint.text = $"{item.name}   품삯 +{item.percent}%   ·   {reason}";
            else
            {
                string status = lastResult.Length == 0 ? "발동 조건" :
                    (lastLit & (1 << slot)) != 0 ? "직전 인양에서 발동" : "직전 인양에서 조건 미달";
                if (charms[slot] == 15 && state.CanHaul)
                {
                    string effect = HaulRules.IsSundialTurn(state.actionId) ? $"품삯 +{item.percent}%" : "보너스 없음";
                    guide.text = $"{item.name}   ·   {reason}   /   다음은 {state.actionId + 1}번째 인양   ·   {effect}";
                    return;
                }
                guide.text = $"{item.name}  품삯 +{item.percent}%    /    {status}   ·   {reason}";
            }
        }

        private void OpenCatalogue()
        {
            if (step != Step.Popup && !CanShop) return;
            catalogue.SetActive(true);
            bookPage = 1;
            FlipPage();
        }

        private void FlipPage()
        {
            bookPage = 1 - bookPage;
            pageLabel.text = $"물품 도감   ·   {bookPage + 1} / 2";
            int position = 0;
            for (int i = 0; i < entries.Length; i++) entries[i].transform.parent.gameObject.SetActive(false);
            for (int id = 1; id <= data.charms.Length; id++)
            {
                if (!MarketRules.CanSell(id, day)) continue;
                int i = position++ - bookPage * entries.Length;
                if (i < 0 || i >= entries.Length) continue;
                entries[i].transform.parent.gameObject.SetActive(true);
                var item = data.charms[id - 1];
                entries[i].uvRect = Cell(item.col, item.row);
                entriesTitle[i].text = $"{item.name}  품삯 +{item.percent}% / {item.cost}닢";
                entriesTitle[i].color = Array.IndexOf(charms, id) >= 0 ? Mint : Gold;
                entriesRule[i].text = item.condition;
            }
        }

        private void CloseCatalogue()
        {
            catalogue.SetActive(false);
            inputFrame = Time.frameCount;
        }
    }
}
