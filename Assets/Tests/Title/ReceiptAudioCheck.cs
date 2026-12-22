#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System;
using System.IO;
using UnityEngine;

namespace AfterRiver.Tests
{
    // 검증용 플레이어 안에서만 리스너의 최종 출력을 복사한다. 장치나 시스템 음량은 변경하지 않는다.
    public sealed class ReceiptAudioCheck : MonoBehaviour
    {
        private float[] buffer;
        private volatile int written;
        private volatile bool recording;
        private int channels, sampleRate;

        public void StartClip()
        {
            sampleRate = AudioSettings.outputSampleRate;
            buffer = new float[sampleRate * 2 * 8];
            written = 0;
            recording = true;
        }

        private void OnAudioFilterRead(float[] data, int channelCount)
        {
            if (!recording) return;
            int offset = written;
            int count = Math.Min(buffer.Length - offset, data.Length);
            if (count <= 0) return;
            channels = channelCount;
            Array.Copy(data, 0, buffer, offset, count);
            written = offset + count;
        }

        public int FinishClip(string path)
        {
            recording = false;
            int length = written;
            if (length == 0) return 0;
            using var output = new BinaryWriter(File.Create(path));
            output.Write(0x46464952); // RIFF
            output.Write(36 + length * 2);
            output.Write(0x45564157); // WAVE
            output.Write(0x20746D66);
            output.Write(16);
            output.Write((short)1);
            output.Write((short)channels);
            output.Write(sampleRate);
            output.Write(sampleRate * channels * 2);
            output.Write((short)(channels * 2));
            output.Write((short)16);
            output.Write(0x61746164);
            output.Write(length * 2);
            for (int i = 0; i < length; i++)
                output.Write((short)Mathf.RoundToInt(Mathf.Clamp(buffer[i], -1, 1) * 32767));
            return length / channels;
        }
    }
}
#endif