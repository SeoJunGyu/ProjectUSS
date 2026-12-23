using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace AfterRiver.Saves
{
    public sealed partial class SaveService
    {
        private readonly string directory;
        private readonly string slot;
        private readonly string temp;
        private readonly string backup;
        private string lastContent;
        private bool loaded;

        public PlayerProfile Current { get; private set; } = new PlayerProfile();
        public string Error { get; private set; }
        public bool IsReadOnly { get; private set; }

        public SaveService(string directory, string transferRoot = null)
        {
            this.directory = directory;
            TransferFolder = Path.Combine(transferRoot ?? directory, "Transfer");
            slot = Path.Combine(directory, "slot.json");
            temp = Path.Combine(directory, "slot.tmp");
            backup = Path.Combine(directory, "slot.bak");
        }

        // 일시정지를 열 때마다 로컬 시간대로 변환하지 않고 확정한 기록의 표시 시각을 보관한다.
        private void SetCurrent(PlayerProfile profile)
        {
            Current = profile;
            LastSave = profile.sequence == 0 ? "저장 기록 없음" : SavedAt(profile);
        }

        public bool LoadProfile()
        {
            loaded = true;
            legacyPractice = damaged = IsFuture = IsReadOnly = false;
            Error = LoadIssue = lastContent = null;
            SetCurrent(new PlayerProfile());
            try
            {
                if (!File.Exists(slot))
                {
                    if (HasBackup || HasPending) return BlockWrite("본문이 없습니다. 복원할 기록을 선택하세요.");
                    return true;
                }

                lastContent = ReadText(slot);
                if (!TryRead(lastContent, out var profile))
                {
                    IsFuture = profile != null && profile.version > PlayerProfile.CurrentVersion;
                    damaged = !IsFuture;
                    return BlockWrite(IsFuture ? "더 최신 게임에서 저장한 기록입니다. 게임을 업데이트하세요." :
                        "본문이 손상되었습니다. 백업이나 이동 파일을 확인하세요.");
                }

                SetCurrent(profile);
                legacyPractice = profile.HasVoyage && !lastContent.Contains("\"shifts\"");
                if (HasPending) return BlockWrite("중단된 저장이 있습니다. 중단 기록과 본문 중 하나를 선택하세요.");
                return true;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                return BlockWrite("저장 파일을 읽지 못했습니다. 폴더 권한을 확인하세요.");
            }
        }

        private bool BlockWrite(string reason)
        {
            Error = LoadIssue = reason;
            IsReadOnly = true;
            return false;
        }

        public bool ApplySettings(GamePreferences settings)
        {
            if ((!loaded && !LoadProfile()) || IsReadOnly)
            {
                return false;
            }

            if (!settings.IsValid)
            {
                Error = "설정값의 범위를 확인하세요.";
                return false;
            }

            return Commit(settings, Current.progress, Current.shifts);
        }

        public bool SaveVoyage(VoyageProgress progress)
        {
            if ((!loaded && !LoadProfile()) || IsReadOnly)
            {
                return false;
            }

            return Commit(Current.settings, new[] { progress }, Current.shifts);
        }

        public bool SaveShift(ShiftProgress shift)
        {
            if ((!loaded && !LoadProfile()) || IsReadOnly || shift == null || !shift.IsValid()) return false;
            return Commit(Current.settings, Current.progress, new[] { shift.Copy() });
        }

        public bool TryReport(ReportCommand command, long expectedSequence)
        {
            if (!loaded || IsReadOnly || !Current.HasShift || Current.sequence != expectedSequence) return false;
            var next = Current.shifts[0].NextReport(command);
            return next != null && SaveShift(next);
        }

        public bool RestartTutorial(ShiftProgress firstDay)
        {
            if ((!loaded && !LoadProfile()) || IsReadOnly || firstDay == null || !firstDay.IsValid() ||
                firstDay.day != 1 || firstDay.actionId != 0) return false;

            // 새 강가와 튜토리얼 초기화를 한 번에 저장해 실패하면 기존 근무를 유지한다.
            return Commit(Current.settings, Current.progress, new[] { firstDay.Copy() }, resetTutorial: true);
        }

        private bool Commit(GamePreferences settings, VoyageProgress[] progress, ShiftProgress[] shifts,
            bool resetTutorial = false, bool? tutorialDone = null)
        {
            var next = new PlayerProfile
            {
                sequence = Current.sequence + 1,
                savedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                settings = settings,
                record = Current.record,
                progress = progress,
                shifts = shifts,
                firstHaulComplete = tutorialDone ?? (!resetTutorial &&
                    (Current.firstHaulComplete || (shifts.Length == 1 && shifts[0].actionId > 0)))
            };

            string content = JsonUtility.ToJson(next, true);
            if (!TryWrite(content))
            {
                return false;
            }

            SetCurrent(next);
            lastContent = content;
            Error = null;
            return true;
        }

        private bool TryWrite(string content)
        {
            bool ownsTemp = false;
            try
            {
                Directory.CreateDirectory(directory);
                // 다른 실행에서 작성한 임시 파일과 기존 본문은 건드리지 않는다.
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsTemp = true;
                    byte[] bytes = Encoding.UTF8.GetBytes(content);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                string verified = ReadText(temp);
                if (verified != content || !TryRead(verified, out _))
                {
                    Error = "임시 파일을 검증하지 못했습니다. 다시 시도하세요.";
                    return false;
                }

                if (lastContent == null)
                {
                    File.Move(temp, slot);
                }
                else
                {
                    if (ReadText(slot) != lastContent)
                    {
                        return BlockWrite("기록이 변경됐습니다. 게임을 다시 시작해 주세요.");
                    }

                    // 손상된 본문을 정상 백업 위에 쓰지 않는다.
                    if (legacyPractice)
                    {
                        // 연습 시절의 원본은 이후 자동 저장으로 순환하는 백업과 별도로 보관한다.
                        File.Copy(slot, PreservePath("practice"));
                    }
                    if (damaged)
                    {
                        File.Replace(temp, slot, PreservePath("damaged"));
                    }
                    else
                    {
                        if (HasBackup && !TryRead(ReadText(backup), out _))
                            File.Move(backup, PreservePath("backup"));
                        File.Replace(temp, slot, backup);
                    }
                }

                legacyPractice = false;
                ownsTemp = false;
                return true;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                Error = "저장하지 못했습니다. 폴더 권한과 여유 공간을 확인하세요.";
                return false;
            }
            finally
            {
                if (ownsTemp)
                {
                    try
                    {
                        File.Delete(temp);
                    }
                    catch (Exception e) when (IsStorageError(e))
                    {
                        Error = "저장 폴더의 slot.tmp 파일을 확인하세요.";
                    }
                }
            }
        }

        private static bool TryRead(string content, out PlayerProfile profile)
        {
            profile = null;
            if (string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            try
            {
                profile = JsonUtility.FromJson<PlayerProfile>(content);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (profile == null || profile.version < 1 || profile.version > PlayerProfile.CurrentVersion)
            {
                return false;
            }

            // 구 버전의 네 번째 탭은 화면 탭으로 연결하되 파일 검증은 원본 값으로 한다.
            string expected = JsonUtility.ToJson(profile, true).Replace("\r\n", "\n");
            // 이전 저장 본문의 엄격한 검사를 유지하고, 새 필드만 기본값으로 읽는다.
            if (profile.version < 13 && !content.Contains("\"longRun\""))
                expected = expected.Replace(",\n            \"longRun\": false,\n            \"offered\": 0", "");
            if (profile.version < 12 && profile.HasShift && profile.shifts[0] != null && !content.Contains("\"runId\""))
            {
                expected = expected.Replace(",\n            \"runId\": 0", "");
                profile.shifts[0].runId = profile.shifts[0].randomState;
            }
            if (profile.version < 11 && !content.Contains("\"repeatBottleChoice\""))
                expected = expected.Replace(",\n            \"repeatBottleChoice\": false,\n            \"lastBottleOpen\": false,\n            \"dailyStoryRead\": false", "");
            if (profile.version < 10 && profile.HasShift && profile.shifts[0] != null)
            {
                int start = expected.IndexOf(",\n            \"gearLevels\":", StringComparison.Ordinal);
                int end = expected.IndexOf(",\n            \"souls\":", StringComparison.Ordinal);
                if (start < 0 || end <= start) return false;
                if (!content.Contains("\"gearLevels\"")) expected = expected.Remove(start, end - start);
                var old = profile.shifts[0];
                old.gearLevels = new int[GearRules.Count];
                old.bottle = Array.Empty<int>();
                old.uncorkRoll = old.previousDelivered = 0;
                old.promotionPending = false;
            }
            if (profile.version < 9 && !content.Contains("\"tutorialRun\"") &&
                !content.Contains("\"orderPending\"") && !content.Contains("\"merchantPending\""))
                expected = expected.Replace(",\n            \"tutorialRun\": false,\n            \"orderPending\": false,\n            \"merchantPending\": false", "");
            if (profile.version < 8 && !content.Contains("\"briefingPending\""))
                expected = expected.Replace(",\n            \"briefingPending\": false", "");
            if (profile.version < 7 && !content.Contains("\"equipped\"") && !content.Contains("\"stock\"") &&
                !content.Contains("\"restocked\""))
            {
                if (profile.HasShift && profile.shifts[0] != null)
                {
                    profile.shifts[0].equipped = Array.Empty<int>();
                    profile.shifts[0].stock = Array.Empty<int>();
                }
                expected = expected.Replace(",\n            \"equipped\": [],\n            \"stock\": [],\n            \"restocked\": false", "");
            }
            if (profile.version < 6 && !content.Contains("\"wallet\"") && !content.Contains("\"report\""))
                expected = expected.Replace(",\n            \"wallet\": 0,\n            \"report\": 0", "");
            if (profile.version < 5 && !content.Contains("\"firstHaulComplete\""))
            {
                expected = expected.Replace(",\n    \"firstHaulComplete\": false", "");
            }

            // v1~3 원본의 필드 검사를 유지하고, 기존 연습 진행과 새 강가를 별도로 보존한다.
            if (profile.version < 4 && !content.Contains("\"shifts\""))
            {
                profile.shifts = Array.Empty<ShiftProgress>();
                int end = expected.LastIndexOf(",\n    \"shifts\":", StringComparison.Ordinal);
                if (end < 0) return false;
                expected = expected.Substring(0, end) + "\n}";
            }
            if (profile.shifts == null || profile.shifts.Length > 1 ||
                (profile.HasShift && (profile.version < 4 || profile.shifts[0] == null || !profile.shifts[0].IsValid())))
                return false;

            if (profile.version == 2 && profile.settings.lastTab == 3)
            {
                profile.settings.lastTab = 0;
            }

            if (profile.sequence < 1 || profile.sequence == long.MaxValue || !profile.settings.IsValid ||
                profile.record.clears < 0 || profile.record.memoryMask < 0 || profile.record.memoryMask > 7 ||
                profile.progress == null || profile.progress.Length > 1 ||
                !DateTime.TryParseExact(profile.savedUtc, "O", CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out DateTime saved) || saved.Kind != DateTimeKind.Utc)
            {
                return false;
            }

            if (profile.HasVoyage)
            {
                VoyageProgress voyage = profile.progress[0];
                if (voyage.voyageId <= 0 || voyage.actionId < 0 || voyage.step < 1 ||
                    voyage.night < 1 || voyage.night > 5 || voyage.step > 8 ||
                    voyage.selectedColumn < -1 || voyage.selectedColumn > 2 ||
                    voyage.mass < 0 || voyage.basePrice < 0 || voyage.bonusHalfSteps < 0)
                {
                    return false;
                }
            }

            // 필드가 누락된 JSON이 기본값으로 조용히 복구되지 않게 한다.
            if (profile.version == 1)
            {
                // v1은 탭이 세 개이며 색각 필드가 없다. 원본은 다음 적용 시 백업한다.
                if (profile.settings.colorVision != ColorVisionMode.Standard)
                {
                    return false;
                }

                expected = expected.Replace(",\n        \"colorVision\": 0", "");
            }

            if (profile.version < 3 && profile.HasVoyage && !content.Contains("\"selectedColumn\""))
            {
                // 이전 저장 형식은 night 뒤에 연습 짐과 선택 칸이 없었다.
                int start = expected.IndexOf(",\n            \"selectedColumn\"", StringComparison.Ordinal);
                if (start < 0)
                {
                    return false;
                }
                int end = expected.IndexOf("\n        }", start, StringComparison.Ordinal);
                expected = expected.Remove(start, end - start);
                profile.progress[0].selectedColumn = -1;
            }

            // 이전 버전에서 이미 인계까지 해 본 플레이어에게는 안내를 반복하지 않는다.
            if (profile.version < 5)
                profile.firstHaulComplete = profile.HasShift && profile.shifts[0].actionId > 0;
            if (profile.version < 9 && profile.HasShift && !profile.firstHaulComplete)
            {
                var shift = profile.shifts[0];
                if (shift.day == 1 && shift.actionId == 0 && shift.report == ReportStage.River)
                    shift.orderPending = shift.tutorialRun = true;
            }
            profile.version = PlayerProfile.CurrentVersion;

            return content.Trim().Replace("\r\n", "\n") == expected;
        }

        private static bool IsStorageError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is NotSupportedException ||
            error is System.Security.SecurityException;
    }
}
