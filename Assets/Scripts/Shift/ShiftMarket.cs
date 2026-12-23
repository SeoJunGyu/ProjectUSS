using System;
using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private MarketRules marketRules;
        private int selectedWare, bookPage, deliveredSlot;
        private int returnSlot = -1;
        private Text exchangeWarning, exchangeButton;
        private float stallTime, flightTime;
        private bool sliding;
        private bool CanShop => step == Step.Market && !sliding && !parcel.enabled &&
            !promotion.activeSelf && !smithy.activeSelf && !marketGuide.activeSelf && !catalogue.activeSelf && !restockPanel.activeSelf && inputFrame != Time.frameCount;

        private void ResetStall()
        {
            stall.SetActive(false);
            corkPanel.SetActive(false);
            promotion.SetActive(false);
            smithy.SetActive(false);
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
                string message = RetryHint;
                if (closing) deficit.text = message;
                else if (smithy.activeSelf) forgeNote.text = message;
                else if (corkPanel.activeSelf) corkNote.text = message;
                else if (promotion.activeSelf) promotionDetail.text = message;
                else if (step == Step.Order) storyLine.text = message;
                else if (marketGuide.activeSelf) marketGuideNote.text = message;
                else if (step == Step.Report) reportNote.text = message;
                else if (replacement.activeSelf) choosePrompt.text = message;
                else if (restockPanel.activeSelf) restockBalance.text = message;
                else if (briefing.activeSelf) briefingNote.text = message;
                else if (step == Step.Ready) guide.text = message;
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
            if (!animate && state.promotionPending) ShowPromotion();
            shopHint.text = day == 1 ? $"내일 할당 {state.Due(day + 1)}닢   ·   빈칸이 있으면 바로 장착합니다. 칸이 가득 차면 반납할 물품을 고르세요." :
                state.longRun && day >= 4 ? $"내일 할당 {state.Due(day + 1)}닢   ·   {Trial.Name(day + 1)}   /   직접 {Trial.Goal(day + 1)}   ·   실패 시 그 병 -{Trial.Loss(day + 1)}%" :
                day == 3 && state.longRun ? "내일부터 무늬와 빛이 달라집니다. 오른쪽의 청·홍·금 글자로 빛을 구별하세요." :
                $"내일 할당 {state.Due(day + 1)}닢   ·   대장간에서 장비를 강화하거나 물품을 구매하세요.";
        }

        private string Condition(int id) => data.charms[id - 1].condition.Replace('\n', ' ');

        private void RefreshStall()
        {
            shopMoney.text = "보유 명전    " + state.wallet + "닢";
            shopRank.text = $"{state.day}일차    /    {state.Rank} 차사    ·    {charms.Length} / {state.Slots}";
            refreshText.text = state.restocked ? "진열 교체 사용 완료" : $"진열 {ShiftProgress.StockSize}개 바꾸기  {MarketRules.RefreshCost}닢";
            refreshText.color = state.restocked ? quiet : paper;
            leaveText.text = day == 1 ? "이튿날 출근" : $"{day + 1}일차 출근";
            for (int i = 0; i < wares.Length; i++)
            {
                int id = state.stock[i];
                var item = data.charms[id - 1];
                bool owned = Array.IndexOf(charms, id) >= 0;
                ShowCharm(wares[i], item);
                wares[i].color = owned ? quiet : Color.white;
                wareNames[i].text = $"{item.name}   {item.Effect}";
                requirements[i].text = item.condition;
                string buyLabel = charms.Length >= state.Slots ? "교체" : "구매";
                prices[i].text = owned ? "장착 중" : state.wallet < item.cost ?
                    $"{item.cost}닢   ·   {item.cost - state.wallet}닢 부족" :
                    buyLabel + "  " + item.cost + "닢";
                prices[i].color = owned ? Mint : state.wallet < item.cost ? Danger : paper;
            }
            for (int i = 0; i < worn.Length; i++)
            {
                bool has = i < charms.Length;
                worn[i].enabled = has;
                if (has)
                {
                    var gear = data.charms[charms[i] - 1];
                    ShowCharm(worn[i], gear);
                    belongings[i].text = gear.name + "  " + gear.Effect;
                }
                else
                {
                    bool free = i < state.Slots;
                    belongings[i].text = free ? $"빈 칸   {i + 1}" : i == ShiftProgress.StartingSlots ? "정식 승진 시" : "선임 승진 시";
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
            if (charms.Length < state.Slots)
            {
                CompletePurchase(-1);
                return;
            }
            inputFrame = Time.frameCount;
            replacement.SetActive(true);
            choosePrompt.text = $"{item.name}  {item.Effect}    /    {Condition(id)}\n가격 {item.cost}닢    ·    교체 후 잔액 {state.wallet - item.cost}닢";
            PreviewExchange(-1);
        }

        private void SelectReturn(int index)
        {
            if (!CanShop || !replacement.activeSelf || index >= charms.Length) return;
            PreviewExchange(index);
            inputFrame = Time.frameCount;
        }

        private void PreviewExchange(int index)
        {
            returnSlot = index;
            var item = data.charms[state.stock[selectedWare] - 1];
            exchangeButton.transform.parent.GetComponent<Button>().interactable = index >= 0;
            exchangeButton.color = index < 0 ? quiet : Gold;
            exchangeButton.text = $"교체   {item.cost}닢";
            exchangeWarning.text = index < 0 ? "반납할 물품을 고른 뒤 교체를 누르면 비용이 차감됩니다." :
                $"{data.charms[charms[index] - 1].name} 반납   →   {item.name} 장착     ·     교체 후에는 되돌릴 수 없습니다.";
            for (int i = 0; i < swapLabels.Length; i++)
            {
                swapLabels[i].transform.parent.gameObject.SetActive(i < charms.Length);
                if (i >= charms.Length) continue;
                var old = data.charms[charms[i] - 1];
                string mark = index == i ? "선택   " : "";
                swapLabels[i].color = index == i ? Mint : paper;
                swapLabels[i].text = $"{mark}{i + 1}번   {old.name}  {old.Effect}";
            }
        }

        private void ConfirmExchange()
        {
            if (!replacement.activeSelf || returnSlot < 0 || returnSlot >= charms.Length) return;
            CompletePurchase(returnSlot);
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
            shopHint.text = $"{item.name} 장착   ·   {Condition(id)}   {item.Effect}    /    잔액 {state.wallet}닢";
            Play(purse, .25f);
            if (!Motion) return;
            flightTime = 0;
            parcel.texture = wares[selectedWare].texture;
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
            returnSlot = -1;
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
                shopHint.text = state.restocked ? "오늘 진열을 이미 한 번 바꿨습니다. 내일 다시 바꿀 수 있습니다." : $"진열된 물품 {ShiftProgress.StockSize}개를 바꾸려면 {MarketRules.RefreshCost}닢이 필요합니다.";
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
            shopHint.text = $"{MarketRules.RefreshCost}닢을 내고 진열된 물품 {ShiftProgress.StockSize}개를 바꿨습니다. 장착한 물품은 그대로입니다.";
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
                    PrepareDailyStory();
                }
                if (t < 1) return;
                step = isDailyStory ? Step.Order : Step.Ready;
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
                if (state.promotionPending) ShowPromotion();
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
            if (step == Step.Market) shopHint.text = $"{item.name}   {item.Effect}   ·   {reason}";
            else
            {
                string status = lastResult.Length == 0 ? "발동 조건" :
                    (lastLit & (1 << slot)) != 0 ? "직전 인양에서 발동" : "직전 인양에서 조건 미달";
                if (charms[slot] == 15 && state.CanHaul)
                {
                    string effect = HaulRules.IsSundialTurn(state.actionId) ? $"{item.Effect}" : "보너스 없음";
                    guide.text = $"{item.name}   ·   {reason}   /   다음은 {state.actionId + 1}번째 인양   ·   {effect}";
                    return;
                }
                guide.text = $"{item.name}  {item.Effect}    /    {status}   ·   {reason}";
            }
        }

        private void OpenCatalogue()
        {
            if (step != Step.Popup && !CanShop) return;
            catalogue.SetActive(true);
            bookPage = 0;
            FlipPage(0);
        }

        private void FlipPage(int direction)
        {
            int available = 0;
            for (int id = 1; id <= data.charms.Length; id++)
                if (MarketRules.CanSell(id, state)) available++;
            int pages = Math.Max(1, (available + entries.Length - 1) / entries.Length);
            bookPage = (bookPage + direction + pages) % pages;
            pageLabel.text = $"물품 도감   ·   {bookPage + 1} / {pages}";
            int position = 0;
            for (int i = 0; i < entries.Length; i++) entries[i].transform.parent.gameObject.SetActive(false);
            for (int id = 1; id <= data.charms.Length; id++)
            {
                if (!MarketRules.CanSell(id, state)) continue;
                int i = position++ - bookPage * entries.Length;
                if (i < 0 || i >= entries.Length) continue;
                entries[i].transform.parent.gameObject.SetActive(true);
                var item = data.charms[id - 1];
                ShowCharm(entries[i], item);
                entriesTitle[i].text = $"{item.name}  {item.Effect} / {item.cost}닢";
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
