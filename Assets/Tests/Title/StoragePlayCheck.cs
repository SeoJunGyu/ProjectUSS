#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using System.IO;
using AfterRiver.Saves;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private IEnumerator StartRecord(bool first)
        {
            yield return Click("Depart");
            if (!first) yield return Click("Accept");
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Press(UnityEngine.InputSystem.Key.Escape);
            yield return new WaitForSecondsRealtime(1);
        }

        private IEnumerator CheckSlotFocus(string id)
        {
            var button = GameObject.Find(id).GetComponent<RectTransform>();
            var size = button.rect.size;
            yield return Hover(id);
            var focus = (RectTransform)button.Find("Focus");
            Check(Selection == id && focus.gameObject.activeInHierarchy, "Record focus " + id);
            Check(button.rect.size == size && focus.rect.size == size, "Stable button " + id);
            // 강조 프레임 자체뿐 아니라 안쪽 장식까지 버튼 경계 안에 있어야 한다.
            var corners = new Vector3[4];
            foreach (RectTransform part in focus)
            {
                part.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var point = button.InverseTransformPoint(corner);
                    Check(point.x >= button.rect.xMin - .1f && point.x <= button.rect.xMax + .1f &&
                        point.y >= button.rect.yMin - .1f && point.y <= button.rect.yMax + .1f,
                        id + " highlight bounds " + part.name);
                }
            }
        }

        private IEnumerator CheckRecordList()
        {
            string path = ShiftFile();
            string folder = Path.GetDirectoryName(path);
            string second = Path.Combine(folder, "Slot2", "slot.json");
            string third = Path.Combine(folder, "Slot3", "slot.json");
            yield return Click("Storage");
            yield return Capture("EmptySlots");
            Check(GameObject.Find("Manage1") == null, "No management button");
            Check(GameObject.Find("Record3") != null && !File.Exists(path), "Empty slots are virtual");
            yield return Click("Back");
            yield return StartRecord(true);
            Check(File.Exists(path) && !File.Exists(second), "First empty slot");
            string firstRun = File.ReadAllText(path);
            yield return StartRecord(false);
            Check(File.Exists(second) && !File.Exists(third), "Second empty slot");
            yield return StartRecord(false);
            string lastRun = File.ReadAllText(third);
            string middleRun = File.ReadAllText(second);
            Check(File.ReadAllText(path) == firstRun, "Original file preserved");
            yield return Click("Depart");
            yield return Click("Accept");
            Check(GameObject.Find("Delete2") == null && GameObject.Find("Manage2") == null, "Replacement only");
            yield return CheckSlotFocus("Load2");
            yield return Capture("ChooseReplacement");
            yield return Click("Load2");
            Check(Read("Message").Contains("교체할까요"), "Replacement prompt");
            yield return Capture("ConfirmReplacement");
            yield return Click("Back");
            yield return Click("Back");
            yield return Click("Storage");
            yield return Capture("FilledSlots");
            yield return CheckSlotFocus("Load1");
            yield return CheckSlotFocus("Delete3");
            yield return Capture("CompactDelete");
            yield return Click("Delete2");
            Check(Read("Message").Contains("삭제할까요"), "Delete prompt");
            yield return Capture("DeleteRecord");
            yield return Click("Back");
            Check(File.ReadAllText(second) == middleRun, "Cancel preserves slot");
            yield return Click("Delete2");
            yield return Click("Accept");
            yield return Capture("MiddleEmpty");
            Check(!JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(second)).HasShift, "Deleted");
            yield return Click("Back");
            yield return StartRecord(false);
            Check(File.ReadAllText(second) != middleRun && File.ReadAllText(third) == lastRun &&
                File.ReadAllText(path) == firstRun, "Refill gap only");
            middleRun = File.ReadAllText(second);
            yield return Click("Depart");
            yield return Click("Accept");
            yield return Click("Load2");
            yield return Click("Accept");
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Press(UnityEngine.InputSystem.Key.Escape);
            yield return new WaitForSecondsRealtime(1);
            Check(File.ReadAllText(Path.ChangeExtension(second, "bak")) == middleRun &&
                File.ReadAllText(second) != middleRun &&
                JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(second)).HasShift &&
                File.ReadAllText(third) == lastRun && File.ReadAllText(path) == firstRun, "Only middle replaced");
            yield return Click("Storage");
            yield return Click("Load1");
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.3f);
            Check(!ReadShift().orderPending && File.ReadAllText(third) == lastRun, "Write to chosen slot");
        }

        private IEnumerator CheckStorage(string stage)
        {
            string path = ShiftFile();
            if (stage == "weekSaveMenu")
            {
                var menu = GameObject.Find("Depart").transform.parent;
                Check(menu.Find("Ledger") == null, "No title ledger");
                Check(menu.Find("Storage/Label").GetComponent<UnityEngine.UI.Text>().text == "출근 기록", "Records label");
                string[] order = { "Depart", "Storage", "Settings", "Continue", "Quit" };
                for (int i = 0; i < order.Length; i++)
                {
                    var item = (RectTransform)menu.Find(order[i]);
                    Check(item.anchoredPosition.y == -226 - 80 * i, "Title order " + order[i]);
                }
                yield return Press(UnityEngine.InputSystem.Key.DownArrow);
                Check(Selection == "Storage", "Keyboard selects storage");
                yield return Capture("StorageTitle");
                yield return Press(UnityEngine.InputSystem.Key.Enter);
                Check(Selection == "Back", "Records opened");
                yield return CheckSlotFocus("Load1");
                yield return Capture("CompactLoad");
                Check(GameObject.Find("Manage2") == null, "Only load and delete");
                yield return Click("Record2");
                Check(GameObject.Find("ExportSave") != null, "File actions from the record");
                yield return Click("Back");
                yield return CheckSlotFocus("Delete3");
                yield return Press(UnityEngine.InputSystem.Key.Escape);
                Check(Selection == "Storage", "Back to storage");
                yield break;
            }
            if (stage == "weekSaveList")
            {
                yield return CheckRecordList();
                yield break;
            }
            string original = File.ReadAllText(path);
            if (stage == "weekSaveStopBottle" || stage == "weekSaveStopPayment")
            {
                yield return Click("Continue");
                yield return new WaitForSecondsRealtime(2.2f);
                if (stage == "weekSaveStopBottle")
                {
                    yield return MoveBottle(164, true);
                    yield return MoveBottle(844, false);
                    Check(ReadShift().IsChoosing && Read("Payout1").Contains("36명"), "Sealed before interruption");
                }
                else
                {
                    yield return Click("ConfirmReport");
                    Check(ReadShift().report == ReportStage.Settled && ReadShift().wallet == 64, "Paid before animation");
                }
                if (failures != 0) yield break;
                Debug.Log("[Week] interruption-ready");
                yield return new WaitForSecondsRealtime(6);
                Check(false, "External interruption expected");
                yield break;
            }
            if (stage == "weekSaveRetry")
            {
                yield return Click("Continue");
                yield return new WaitForSecondsRealtime(2.3f);
                yield return Click("ShiftPause");
                string temp = Path.ChangeExtension(path, "tmp");
                File.WriteAllText(temp, "busy");
                yield return Click("ManualSave");
                Check(File.ReadAllText(path) == original && Read("ManualSaveText") == "다시 시도", "Write blocked");
                yield return Capture("ManualFailure");
                File.Delete(temp);
                yield return Click("ManualSave");
                Check(Read("RestInfo").Contains("저장 완료"), "Manual save succeeds");
                yield return Capture("ManualSave");
                yield return Click("ResumeRiver");
                File.WriteAllText(temp, "busy");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                Check(ReadShift().actionId == 3, "No failed charge");
                yield return Capture("RetryHaul");
                File.Delete(temp);
                yield return Click("RetryHaul");
                yield return new WaitForSecondsRealtime(.36f);
                Check(ReadShift().actionId == 4, "One successful charge");
                yield break;
            }

            yield return Click("Storage");
            yield return Capture(stage + "List");
            yield return Click("Record1");
            yield return Capture(stage);
            if (stage == "weekSaveLegacy" || stage == "weekSaveFuture")
            {
                Check(Read("Message").Contains(stage == "weekSaveLegacy" ? "옛 연습" : "최신"), "Compatibility notice");
                Check(original == File.ReadAllText(path), "Preserved incompatible file");
                yield break;
            }
            if (stage == "weekSaveTransfer")
            {
                yield return Click("ExportSave");
                yield return Click("ExportSave");
                yield return Click("ImportSave");
                yield return Click("NextFile");
                yield return Capture("TransferPreview");
                yield return Click("Back");
                Check(original == File.ReadAllText(path), "Cancel did not write");
                yield return Click("ImportSave");
            }
            else yield return Click(stage == "weekSaveTemp" ? "RestoreTemp" : "RestoreBackup");

            Check(original == File.ReadAllText(path), "Preview did not write");
            yield return Capture(stage + "Confirm");
            yield return Click("Accept");
            Check(Read("Message").Contains("적용했습니다"), "Restore confirmed");
            Check(ReadShift().actionId == (stage == "weekSaveTemp" ? 4 : 3), "Selected record");
            yield return Click("Back");
            yield return Click("Back");
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(.9f);
            Check(GameObject.Find("Continue") != null, "Back at title");
        }
    }
}
#endif