using System.Runtime.InteropServices;
using AVFoundation;
using Foundation;
using KhaoJai.Core;

namespace KhaoJai.App;

internal sealed record PitchAudio(float[] Samples,double Rate)
{
    internal PitchTrace? Analyse(CancellationToken token) => PitchTrace.Measure(Samples,Rate,token);

    internal static PitchAudio Read(string path)
    {
        using var url = NSUrl.FromFilename(path);
        using var file = new AVAudioFile(url,AVAudioCommonFormat.PCMFloat32,false,out var error);
        if (error != null || file.Length <= 0 || file.Length > file.ProcessingFormat.SampleRate*31)
            throw new InvalidDataException();
        using var buffer = new AVAudioPcmBuffer(file.ProcessingFormat,(uint)file.Length);
        if (!file.ReadIntoBuffer(buffer,out _)) throw new InvalidDataException();
        return new(Copy(buffer),buffer.Format.SampleRate);
    }

    private static float[] Copy(AVAudioPcmBuffer buffer)
    {
        int stride = checked((int)buffer.Stride);
        int count = checked((int)buffer.FrameLength*stride);
        var samples = new float[count];
        if (buffer.Format.CommonFormat == AVAudioCommonFormat.PCMFloat32)
            Marshal.Copy(Marshal.ReadIntPtr(buffer.FloatChannelData),samples,0,count);
        else if (buffer.Format.CommonFormat == AVAudioCommonFormat.PCMInt16)
        {
            var data = new short[count];
            Marshal.Copy(Marshal.ReadIntPtr(buffer.Int16ChannelData),data,0,count);
            for(int i=0;i<count;i++) samples[i] = data[i]/32768f;
        }
        else throw new InvalidDataException();
        if (stride == 1) return samples;
        return Enumerable.Range(0,(int)buffer.FrameLength).Select(i=>samples[i*stride]).ToArray();
    }

    internal static PitchAudio FromLesson(byte[] wave)
    {
        var pcm = MemoryMarshal.Cast<byte,short>(wave.AsSpan(44));
        var samples = new float[pcm.Length];
        for (int i=0;i<pcm.Length;i++) samples[i] = pcm[i]/32768f;
        return new(samples,16000);
    }

    // Render the same local voice used by Listen, without playing it or calling Azure.
    internal static async Task<PitchAudio> Model(string text,CancellationToken token)
    {
        using var renderer = new AVSpeechSynthesizer();
        using var phrase = new AVSpeechUtterance(text)
        {
            Voice = AVSpeechSynthesisVoice.FromLanguage("th-TH") ?? throw new InvalidOperationException()
        };
        var result = new TaskCompletionSource<PitchAudio>(TaskCreationOptions.RunContinuationsAsynchronously);
        var samples = new List<float>();
        double rate = 0;
        renderer.WriteUtterance(phrase,buffer =>
        {
            if (token.IsCancellationRequested || result.Task.IsCompleted) return;
            try
            {
                if (buffer is not AVAudioPcmBuffer pcm) throw new InvalidDataException();
                if (pcm.FrameLength <= 1)
                {
                    result.TrySetResult(new(samples.ToArray(),rate));
                    return;
                }
                rate = pcm.Format.SampleRate;
                if (samples.Count+pcm.FrameLength > rate*32) throw new InvalidDataException();
                samples.AddRange(Copy(pcm));
            }
            catch (Exception ex) { result.TrySetException(ex); }
        });
        try { return await result.Task.WaitAsync(TimeSpan.FromSeconds(12),token); }
        finally
        {
            result.TrySetCanceled();
            renderer.StopSpeaking(AVSpeechBoundary.Immediate);
        }
    }
}
