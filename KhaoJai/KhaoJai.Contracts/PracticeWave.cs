namespace KhaoJai.Contracts;

public static class PracticeWave
{
    public const int BytesPerMs = 32;
    public const int MaximumLessonBytes = 32000 * 360;

    // The service inserts a one-second break between clips. Reject the entire
    // mapping if speech is missing or there are unexpected long pauses.
    public static byte[][] SplitLesson(byte[] pcm,int expected)
    {
        if (pcm.Length > MaximumLessonBytes || pcm.Length%2 != 0 || expected is < 2 or > 161)
            throw new InvalidDataException();
        var clips = new List<byte[]>();
        int start = -1, last = 0;
        for (int i=0;i<pcm.Length;i+=2)
        {
            int sample = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i));
            if (sample is >= -16 and <= 16) continue;
            if (start >= 0 && i-last > 800 * BytesPerMs) Finish();
            if (start < 0) start = Math.Max(0,i-60*BytesPerMs);
            last = i+2;
        }
        if (start >= 0) Finish();
        if (clips.Count != expected) throw new InvalidDataException();
        return clips.ToArray();

        void Finish()
        {
            if (last-start < 80*BytesPerMs || clips.Count >= expected) throw new InvalidDataException();
            int end = Math.Min(pcm.Length,last+100*BytesPerMs);
            clips.Add(Wrap(pcm.AsSpan(start,end-start)));
            start = -1;
        }
    }

    // A fixed mono 16-bit 16 kHz stream. Never forward a caller-supplied media container.
    public static byte[] Wrap(ReadOnlySpan<byte> pcm)
    {
        using var stream = new MemoryStream(44+pcm.Length);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36+pcm.Length);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(16000);
        writer.Write(32000);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(pcm.Length);
        writer.Write(pcm);
        return stream.ToArray();
    }
}
