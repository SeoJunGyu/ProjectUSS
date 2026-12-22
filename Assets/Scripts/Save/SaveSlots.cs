using System;
using System.IO;

namespace AfterRiver.Saves
{
    public sealed class SaveSlots
    {
        public const int Count = 3;
        private readonly SaveService[] records = new SaveService[Count];
        public SaveService this[int index] => records[index];

        public SaveSlots(string folder)
        {
            // 기존 단일 저장은 옮기지 않고 첫 칸으로 읽는다. 이동 폴더는 세 칸이 공유한다.
            for (int i = 0; i < Count; i++)
            {
                string path = i == 0 ? folder : Path.Combine(folder, "Slot" + (i + 1));
                records[i] = new SaveService(path, folder);
                records[i].LoadProfile();
            }
        }

        public SaveService FirstEmpty()
        {
            foreach (var record in records)
                if (!record.IsReadOnly && !record.Current.HasShift) return record;
            return null;
        }

        public SaveService Latest()
        {
            var latest = records[0];
            foreach (var record in records)
            {
                if (record.IsReadOnly || !record.Current.HasShift) continue;
                if (latest.IsReadOnly || !latest.Current.HasShift ||
                    string.CompareOrdinal(record.Current.savedUtc, latest.Current.savedUtc) > 0)
                    latest = record;
            }
            return latest;
        }
    }

    public sealed partial class SaveService
    {
        public bool BeginShift(ShiftProgress firstDay, GamePreferences settings, bool tutorialDone)
        {
            if (!loaded || IsReadOnly || !settings.IsValid || firstDay == null || !firstDay.IsValid() ||
                firstDay.day != 1 || firstDay.actionId != 0) return false;
            return Commit(settings, Current.progress, new[] { firstDay.Copy() }, tutorialDone: tutorialDone);
        }

        public bool DeleteShift(long expectedSequence)
        {
            if (!loaded || IsReadOnly || !Current.HasShift || Current.sequence != expectedSequence)
                return Fail("기록이 바뀌었습니다. 다시 확인하세요.");

            // 환경설정과 연습 기록은 남기고 이 칸의 근무와 직전 근무 백업만 지운다.
            if (!Commit(Current.settings, Current.progress, Array.Empty<ShiftProgress>())) return false;
            try
            {
                File.Delete(backup);
                return true;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                return Fail("출근 기록을 지웠지만 백업이 남았습니다. 폴더 권한을 확인하세요.");
            }
        }
    }
}