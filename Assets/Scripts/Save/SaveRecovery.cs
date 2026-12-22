using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace AfterRiver.Saves
{
    public enum SaveSource { Main, Backup, Interrupted, Transfer }

    public sealed class SavePreview
    {
        internal readonly string path, contents, pending, original;
        internal readonly SaveService owner;
        public PlayerProfile Profile { get; }
        public SaveSource Source { get; }

        internal SavePreview(SaveService service, SaveSource source, string file, string text,
            PlayerProfile profile, string current, string unfinished)
        {
            owner = service;
            Source = source;
            path = file;
            contents = text;
            original = current;
            pending = unfinished;
            Profile = profile;
        }
    }

    public sealed partial class SaveService
    {
        public string TransferFolder { get; }
        public bool HasBackup => File.Exists(backup);
        public bool HasPending => File.Exists(temp);
        public bool IsFuture { get; private set; }
        public string LastSave => Current.sequence == 0 ? "저장 기록 없음" : SavedAt(Current);
        public string LoadIssue { get; private set; }
        private bool damaged, legacyPractice;

        public static string SavedAt(PlayerProfile profile)
        {
            var saved = DateTime.Parse(profile.savedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            return saved.ToLocalTime().ToString("yyyy.MM.dd  HH:mm:ss", CultureInfo.InvariantCulture);
        }

        private static string ReadText(string path)
        {
            // 한 슬롯은 수 KB다. 가져올 파일이 지나치게 크면 역직렬화 전에 거절한다.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > 256 * 1024) throw new IOException("저장 파일이 너무 큽니다.");
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            return reader.ReadToEnd();
        }

        private bool Fail(string message)
        {
            Error = message;
            return false;
        }

        public bool SaveNow(long expectedSequence)
        {
            if (!loaded || IsReadOnly || Current.sequence != expectedSequence)
                return Fail("기록을 다시 불러온 후 저장하세요.");
            return Commit(Current.settings, Current.progress, Current.shifts);
        }

        public bool PrepareTransferFolder()
        {
            try
            {
                Directory.CreateDirectory(TransferFolder);
                return true;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                return Fail("이동 폴더를 만들 수 없습니다. 폴더 권한을 확인하세요.");
            }
        }

        public string[] ListTransfers()
        {
            Error = null;
            try
            {
                if (!Directory.Exists(TransferFolder)) return Array.Empty<string>();
                var files = Directory.GetFiles(TransferFolder, "*.json");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                Array.Reverse(files);
                for (int i = 0; i < files.Length; i++) files[i] = Path.GetFileName(files[i]);
                return files;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                Error = "이동 폴더를 읽지 못했습니다.";
                return Array.Empty<string>();
            }
        }

        public bool Export(out string name)
        {
            name = null;
            if (!loaded || lastContent == null || damaged || IsFuture || Current.sequence == 0)
                return Fail("내보낼 수 있는 정상 기록이 없습니다.");
            if (!PrepareTransferFolder()) return false;
            try
            {
                if (ReadText(slot) != lastContent) return BlockWrite("기록이 바뀌었습니다. 다시 불러오세요.");
                string file = $"AfterRiver_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 6)}.json";
                string target = Path.Combine(TransferFolder, file);
                string draft = target + ".part";
                using (var stream = new FileStream(draft, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var bytes = Encoding.UTF8.GetBytes(lastContent);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                var copy = ReadText(draft);
                if (copy != lastContent || !TryRead(copy, out _)) return Fail("내보낸 기록을 검증하지 못했습니다.");
                File.Move(draft, target);
                name = file;
                Error = null;
                return true;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                return Fail("내보내지 못했습니다. 폴더 권한과 여유 공간을 확인하세요.");
            }
        }

        public SavePreview Preview(SaveSource source, string name = null)
        {
            try
            {
                if (!loaded || IsFuture)
                {
                    Error = "더 최신 버전의 저장은 이 버전으로 바꿀 수 없습니다.";
                    return null;
                }
                string path;
                switch (source)
                {
                    case SaveSource.Main: path = slot; break;
                    case SaveSource.Backup: path = backup; break;
                    case SaveSource.Interrupted: path = temp; break;
                    case SaveSource.Transfer:
                        if (string.IsNullOrEmpty(name) || name != Path.GetFileName(name) ||
                            !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
                            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                        {
                            Error = "이동 폴더의 JSON 파일을 선택하세요.";
                            return null;
                        }
                        path = Path.Combine(TransferFolder, name);
                        break;
                    default: return null;
                }
                var text = ReadText(path);
                if (!TryRead(text, out var profile))
                {
                    Error = profile != null && profile.version > PlayerProfile.CurrentVersion ?
                        "더 최신 게임에서 저장한 파일입니다." : "파일이 손상되었거나 형식이 맞지 않습니다.";
                    return null;
                }
                string pending = HasPending ? ReadText(temp) : null;
                Error = null;
                return new SavePreview(this, source, path, text, profile, lastContent, pending);
            }
            catch (Exception e) when (IsStorageError(e))
            {
                Error = "파일이 없거나 읽을 수 없습니다. 파일 크기와 권한을 확인하세요.";
                return null;
            }
        }

        private string PreservePath(string kind) =>
            Path.Combine(directory, $"preserved-{kind}-{Guid.NewGuid():N}.json");

        // 미리보기 이후 바뀐 원본이나 후보는 재확인이 필요하다. 취소 시 파일 작업은 없다.
        public bool Restore(SavePreview preview)
        {
            if (preview == null || preview.owner != this || IsFuture || !loaded)
                return Fail("복원할 기록을 다시 선택하세요.");
            try
            {
                if (lastContent != preview.original || (File.Exists(slot) ? ReadText(slot) : null) != preview.original ||
                    (HasPending ? ReadText(temp) : null) != preview.pending ||
                    ReadText(preview.path) != preview.contents || !TryRead(preview.contents, out var next))
                    return Fail("확인 중 파일이 바뀌었습니다. 다시 불러오세요.");

                if (preview.Source != SaveSource.Main)
                {
                    long sequence = Math.Max(Current.sequence, next.sequence);
                    if (sequence >= long.MaxValue - 1) return Fail("저장 순번의 범위를 벗어났습니다.");
                    next.sequence = sequence + 1;
                    next.savedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                }
                // 중단 파일을 분리한 뒤 같은 폴더의 검증된 임시 파일만 본문으로 승격한다.
                string kept = null;
                if (preview.pending != null)
                {
                    kept = PreservePath("pending");
                    File.Move(temp, kept);
                }
                if (preview.Source == SaveSource.Main) return LoadProfile();
                string content = JsonUtility.ToJson(next, true);
                if (!TryWrite(content))
                {
                    if (kept != null && !File.Exists(temp)) File.Move(kept, temp);
                    return false;
                }
                Current = next;
                lastContent = content;
                IsReadOnly = damaged = legacyPractice = false;
                Error = LoadIssue = null;
                return true;
            }
            catch (Exception e) when (IsStorageError(e))
            {
                return Fail("복원에 실패했습니다. 파일 사용 여부와 폴더 권한을 확인하세요.");
            }
        }
    }
}
