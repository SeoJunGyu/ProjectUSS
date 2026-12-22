using AfterRiver.Saves;
using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class TitleController
    {
        private enum RecordPage { List, Manage, Delete, Replace }

        private sealed class RecordRow
        {
            public Image band;
            public Text number, summary, time;
            public TitleButton load, details, delete;

            public void Hide()
            {
                band.gameObject.SetActive(false);
                load.gameObject.SetActive(false);
                delete.gameObject.SetActive(false);
            }
        }

        private readonly RecordRow[] rows = new RecordRow[SaveSlots.Count];
        private SaveSlots slots;
        private SaveService managed;
        private int slotIndex;
        private long selectedSequence;
        private RecordPage page;
        private TitleAction? replacement;

        private Text RowText(Transform parent, string id, float x, float y, float width, int size)
        {
            var text = Instantiate(body, parent);
            text.name = id;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            text.rectTransform.anchoredPosition = new Vector2(x, -y);
            text.rectTransform.sizeDelta = new Vector2(width, 32);
            text.gameObject.SetActive(true);
            return text;
        }

        private TitleButton RowButton(TitleAction action, int index, string caption, float width)
        {
            var button = accept.CreateSibling(action + index, caption);
            button.SetCompactWidth(width);
            return button;
        }

        private void BuildSlots()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var band = new GameObject("Record" + (i + 1), typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                band.transform.SetParent(body.transform.parent, false);
                var details = band.gameObject.AddComponent<TitleButton>();
                details.BindRecord(TitleAction.Details1 + i, band);
                var rect = band.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.sizeDelta = new Vector2(740, 96);
                rect.anchoredPosition = new Vector2(30, -112 - i * 110);
                var row = rows[i] = new RecordRow
                {
                    band = band,
                    number = RowText(rect, "Number", 18, 32, 48, 24),
                    summary = RowText(rect, "Summary", 76, 15, 332, 20),
                    time = RowText(rect, "SavedAt", 76, 50, 336, 16),
                    load = RowButton(TitleAction.Load1, i, "불러오기", 114),
                    details = details,
                    delete = RowButton(TitleAction.Delete1, i, "삭제", 82)
                };
                row.Hide();
            }
        }

        private static string RecordTitle(SaveService record)
        {
            if (record.IsReadOnly) return "복구 확인 필요";
            if (!record.Current.HasShift) return "출근 기록 없음";
            var run = record.Current.shifts[0];
            string scene = run.IsExecuted ? "참수" : run.IsCleared ? "완주" : run.IsChoosing ? "마개 선택" :
                run.report == ReportStage.Market ? "장터" : run.report == ReportStage.Settled ? "정산 완료" :
                run.report == ReportStage.Review ? "업무 보고" : "강가";
            return $"{run.day}일차  ·  {run.Rank} 차사  ·  {scene}";
        }

        private void ShowSlots(TitleAction? start = null, string notice = null)
        {
            HideRows();
            ResetStorage();
            page = RecordPage.List;
            replacement = start;
            bool replacing = start.HasValue;
            heading.text = replacing ? "교체할 출근 기록 선택" : "출근 기록";
            body.fontSize = 17;
            body.rectTransform.anchoredPosition = new Vector2(30, -63);
            body.rectTransform.sizeDelta = new Vector2(740, 40);
            body.text = notice ?? (replacing ? "세 칸이 가득 찼습니다. 교체할 기록을 선택하세요." :
                "새 출근은 위쪽 빈칸부터 저장됩니다. 파일 이동과 복원은 기록의 왼쪽을 누르세요.");
            for (int i = 0; i < rows.Length; i++) ShowRow(i, replacing);
            accept.gameObject.SetActive(false);
            Place(back, 304, 464);
            back.SetLabel(replacing ? "취소" : "돌아가기");
            Focus(back);
        }

        private void ShowRow(int index, bool replacing)
        {
            var record = slots[index];
            var row = rows[index];
            bool occupied = record.Current.HasShift;
            bool valid = occupied && !record.IsReadOnly;
            bool ended = valid && record.Current.shifts[0].IsExecuted;
            bool active = record == save && valid;
            row.details.interactable = !replacing;
            row.band.raycastTarget = !replacing;
            row.band.gameObject.SetActive(true);
            row.band.color = applied.highContrast ? Color.black : active ?
                new Color32(35, 53, 76, 255) : new Color32(20, 32, 56, 255);
            row.number.text = (index + 1).ToString("00");
            row.number.color = new Color32(251, 202, 125, 255);
            row.summary.text = RecordTitle(record);
            row.summary.color = valid || applied.highContrast ? Color.white : new Color32(183, 198, 213, 255);
            row.time.color = applied.highContrast ? Color.white : new Color32(170, 202, 209, 255);
            row.time.text = record.IsReadOnly ? "기록을 눌러 복구 방법을 확인하세요." : occupied ?
                record.LastSave + (active ? "    ·    현재 기록" : "") :
                record.Current.HasVoyage ? "이전 연습 기록 보존" : "";
            row.summary.rectTransform.anchoredPosition = new Vector2(76, row.time.text.Length == 0 ? -32 : -15);
            int y = 136 + index * 110;
            row.load.SetLabel(replacing ? "교체" : ended ? "근무 종료" :
                valid && record.Current.shifts[0].IsCleared ? "엔딩 보기" : "불러오기");
            Place(row.load, replacing ? 638 : 538, y, valid && (replacing || !ended));
            if (replacing) return;
            Place(row.delete, 670, y, valid);
        }

        private void HideRows()
        {
            foreach (var row in rows) row.Hide();
        }

        private void ConfirmSlot(bool deleting)
        {
            selectedSequence = managed.Current.sequence;
            page = deleting ? RecordPage.Delete : RecordPage.Replace;
            heading.text = $"{slotIndex + 1}번 기록 " + (deleting ? "삭제" : "교체");
            body.rectTransform.anchoredPosition = new Vector2(30, -127);
            body.rectTransform.sizeDelta = new Vector2(740, 252);
            body.fontSize = 21;
            body.text = RecordTitle(managed) + "\n" + managed.LastSave + "\n\n" +
                (deleting ? "이 칸의 출근 기록과 백업을 삭제할까요?\n삭제한 기록은 되돌릴 수 없습니다." :
                    "이 칸의 기록을 새 출근으로 교체할까요?\n다른 칸의 기록은 유지됩니다.");
            Place(accept, 196, 464);
            accept.SetLabel(deleting ? "삭제" : "교체");
            Place(back, 412, 464);
            back.SetLabel("취소");
            Focus(back);
        }

        private bool HandleSlots(TitleAction action)
        {
            if (page == RecordPage.Manage) return false;
            if (action == TitleAction.Back)
            {
                if (page != RecordPage.List) ShowSlots(replacement);
                else
                {
                    HideRows();
                    ResetStorage();
                    ReturnToTitle();
                }
                return true;
            }

            if (page == RecordPage.Delete && action == TitleAction.Accept)
            {
                bool removed = managed.DeleteShift(selectedSequence);
                if (managed == save && !managed.Current.HasShift)
                {
                    save = slots.Latest();
                    applied = save.Current.settings;
                    ApplyPresentation(applied);
                }
                RefreshTitle();
                ShowSlots(null, removed ? $"{slotIndex + 1}번 출근 기록을 삭제했습니다." : managed.Error);
                return true;
            }
            if (page == RecordPage.Replace && action == TitleAction.Accept)
            {
                ResetStorage();
                StartVoyage(replacement.Value, managed);
                return true;
            }
            if (page != RecordPage.List || action < TitleAction.Load1 || action > TitleAction.Delete3) return true;
            slotIndex = (action - TitleAction.Load1) % SaveSlots.Count;
            managed = slots[slotIndex];
            HideRows();
            if (replacement.HasValue) ConfirmSlot(false);
            else if (action >= TitleAction.Delete1) ConfirmSlot(true);
            else if (action >= TitleAction.Details1)
            {
                page = RecordPage.Manage;
                ShowStorage();
            }
            else
            {
                ResetStorage();
                save = managed;
                applied = save.Current.settings;
                ApplyPresentation(applied);
                RefreshTitle();
                StartVoyage(TitleAction.Continue);
            }
            return true;
        }
    }
}