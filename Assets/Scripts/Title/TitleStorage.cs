using System;
using System.IO;
using AfterRiver.Saves;
using UnityEngine;

namespace AfterRiver.Presentation
{
    public sealed partial class TitleController
    {
        private TitleButton exportSave, importSave, openFolder, restoreBackup, restoreTemp, reloadSave;
        private TitleButton keepMain, previousFile, nextFile;
        private TitleButton[] storageButtons;
        private Vector2 messageSize;
        private SavePreview candidate;
        private string[] transfers;
        private int fileIndex;
        private bool choosingSave, originalRichText;

        private void BuildStorage()
        {
            originalRichText = body.supportRichText;
            messageSize = body.rectTransform.sizeDelta;
            exportSave = accept.CreateSibling(TitleAction.ExportSave, "내보내기");
            importSave = accept.CreateSibling(TitleAction.ImportSave, "가져오기");
            openFolder = accept.CreateSibling(TitleAction.OpenTransfer, "이동 폴더 열기");
            restoreBackup = accept.CreateSibling(TitleAction.RestoreBackup, "백업 복원");
            restoreTemp = accept.CreateSibling(TitleAction.RestoreTemp, "중단 기록");
            reloadSave = accept.CreateSibling(TitleAction.ReloadSave, "다시 읽기");
            keepMain = accept.CreateSibling(TitleAction.KeepMain, "본문 유지");
            previousFile = accept.CreateSibling(TitleAction.PreviousFile, "이전 파일");
            nextFile = accept.CreateSibling(TitleAction.NextFile, "다음 파일");
            storageButtons = new[] { exportSave, importSave, openFolder, restoreBackup, restoreTemp,
                reloadSave, keepMain, previousFile, nextFile };
        }

        private void ResetStorage()
        {
            choosingSave = false;
            transfers = null;
            candidate = null;
            foreach (var button in storageButtons) button.gameObject.SetActive(false);
            body.rectTransform.sizeDelta = messageSize;
            body.supportRichText = originalRichText;
            accept.SetAvailable(true);
        }

        private static void Place(TitleButton button, int x, int y, bool enabled = true)
        {
            ((RectTransform)button.transform).anchoredPosition = new Vector2(x, -y);
            button.gameObject.SetActive(true);
            button.SetAvailable(enabled);
        }

        private void ShowStorage(string notice = null)
        {
            ResetStorage();
            heading.text = $"{slotIndex + 1}번 기록 관리";
            body.supportRichText = false;
            body.fontSize = 19;
            body.rectTransform.anchoredPosition = new Vector2(30, -88);
            body.rectTransform.sizeDelta = new Vector2(740, 184);
            string status = managed.Current.sequence > 0 ? $"최근 저장    {managed.LastSave}\n{DescribeShift(managed.Current)}" :
                "현재 근무 기록 없음";
            body.text = status + "\n\n" + (notice ?? managed.LoadIssue ??
                "다른 기기로 옮길 때는 내보낸 파일을 새 기기의 이동 폴더에 넣고 가져오세요.");
            Place(exportSave, 88, 290, managed.Current.sequence > 0);
            Place(importSave, 304, 290, !managed.IsFuture);
            Place(openFolder, 520, 290);
            Place(restoreBackup, 88, 366, managed.HasBackup && !managed.IsFuture);
            Place(restoreTemp, 304, 366, managed.HasPending && !managed.IsFuture);
            Place(reloadSave, 520, 366);
            bool canKeep = managed.HasPending && managed.Current.sequence > 0;
            if (canKeep) Place(keepMain, 196, 464);
            accept.gameObject.SetActive(false);
            Place(back, canKeep ? 412 : 304, 464);
            back.SetLabel("돌아가기");
            Focus(back);
        }

        private void ShowCandidate(SaveSource source)
        {
            body.supportRichText = false;
            choosingSave = true;
            bool transfer = source == SaveSource.Transfer;
            bool keep = source == SaveSource.Main;
            string file = transfer ? transfers[fileIndex] : null;
            candidate = managed.Preview(source, file);
            heading.text = source switch
            {
                SaveSource.Main => "현재 본문 유지",
                SaveSource.Backup => "백업 복원",
                SaveSource.Interrupted => "중단 기록 복원",
                _ => "기록 가져오기"
            };
            foreach (var button in storageButtons) button.gameObject.SetActive(false);
            if (transfer && transfers.Length > 1)
            {
                Place(previousFile, 196, 366);
                Place(nextFile, 412, 366);
            }
            string label = "";
            if (transfer)
            {
                if (file.Length > 42) file = file.Substring(0, 22) + "..." + file.Substring(file.Length - 14);
                label = $"{fileIndex + 1} / {transfers.Length}    {file}\n";
            }
            body.rectTransform.sizeDelta = new Vector2(740, 258);
            body.text = label + (candidate == null ? managed.Error :
                $"선택한 기록    {SaveService.SavedAt(candidate.Profile)}\n{DescribeShift(candidate.Profile)}\n\n" +
                (keep ? "중단 파일을 따로 보관하고 현재 기록을 계속 사용합니다." :
                    "현재 근무와 환경설정을 선택한 기록으로 바꿉니다.\n기존 파일은 별도로 보관합니다."));
            Place(accept, 196, 464, candidate != null);
            accept.SetLabel(keep ? "유지" : transfer ? "가져오기" : "복원");
            Place(back, 412, 464);
            back.SetLabel("취소");
            Focus(back);
        }

        private void RefreshProfile(bool success, string notice)
        {
            if (success && managed.Current.HasShift) save = managed;
            applied = save.Current.settings;
            ApplyPresentation(applied);
            RefreshTitle();
            ShowStorage(success ? notice : managed.Error);
        }

        private void HandleStorage(TitleAction action)
        {
            uiSound.PlayOneShot(selectSound, .22f);
            if (HandleSlots(action)) return;
            switch (action)
            {
                case TitleAction.Back:
                    if (choosingSave) ShowStorage();
                    else
                    {
                        ShowSlots();
                    }
                    break;
                case TitleAction.ExportSave:
                    ShowStorage(managed.Export(out string name) ? "이동 폴더에 저장했습니다.\n" + name : managed.Error);
                    break;
                case TitleAction.OpenTransfer:
                    if (!managed.PrepareTransferFolder()) ShowStorage(managed.Error);
                    else Application.OpenURL(new Uri(Path.GetFullPath(managed.TransferFolder)).AbsoluteUri);
                    break;
                case TitleAction.ReloadSave:
                    RefreshProfile(managed.LoadProfile(), "기록을 다시 읽었습니다.");
                    break;
                case TitleAction.ImportSave:
                    transfers = managed.ListTransfers();
                    fileIndex = 0;
                    if (transfers.Length == 0) ShowStorage(managed.Error ?? "이동 폴더를 열고 가져올 JSON 파일을 넣으세요.");
                    else ShowCandidate(SaveSource.Transfer);
                    break;
                case TitleAction.PreviousFile:
                case TitleAction.NextFile:
                    int direction = action == TitleAction.NextFile ? 1 : -1;
                    fileIndex = (fileIndex + transfers.Length + direction) % transfers.Length;
                    ShowCandidate(SaveSource.Transfer);
                    break;
                case TitleAction.KeepMain: ShowCandidate(SaveSource.Main); break;
                case TitleAction.RestoreBackup: ShowCandidate(SaveSource.Backup); break;
                case TitleAction.RestoreTemp: ShowCandidate(SaveSource.Interrupted); break;
                case TitleAction.Accept:
                    if (candidate != null) RefreshProfile(managed.Restore(candidate), "선택한 기록을 적용했습니다.");
                    break;
            }
        }
    }
}