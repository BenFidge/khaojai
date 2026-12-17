using System.Buffers.Binary;
using System.Text;
using KhaoJai.Contracts;
using KhaoJai.Core;

namespace KhaoJai.Infrastructure;

public enum ReviewSignal { Unclear, Matched, Review, Retry, Missing }
public sealed record WordReview(ReviewSignal Signal,int StartMs=0,int EndMs=0,string? PitchCue=null)
{
    public bool CanReplay => EndMs > StartMs;
    public string Label => Signal switch
    {
        ReviewSignal.Review => "Review",
        ReviewSignal.Retry => "Try again",
        ReviewSignal.Matched => "Matched",
        ReviewSignal.Missing => "Not heard",
        _ => "Unclear"
    };
}

public static class Pronunciation
{
    public static byte[] ConvertTake(float[] samples,double rate)
    {
        if (rate < 16000 || rate > 192000 || !double.IsFinite(rate)) throw new ArgumentException();
        int count = (int)Math.Min(480000, samples.Length*16000d/rate);
        var pcm = new byte[count*2];
        int start = 0;
        for (int i=0;i<count;i++)
        {
            int stop = Math.Min(samples.Length,(int)((i+1)*rate/16000));
            double sum = 0;
            for (int j=start;j<stop;j++) sum += samples[j];
            var sample = (short)Math.Clamp(Math.Round(sum*32767/(stop-start)),short.MinValue,short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i),sample);
            start = stop;
        }
        return pcm;
    }

    // An attention cue, never a categorical tone correction. Only use a continuous,
    // well-voiced single syllable with a strong movement opposite to the draft guide.
    public static WordReview CheckPitch(WordReview mark,Reading? reading,byte[] pcm)
    {
        if (!mark.CanReplay || reading?.Syllables.Count != 1 || reading.Variant != null ||
            mark.EndMs-mark.StartMs is < 160 or > 1200 || mark.Signal == ReviewSignal.Unclear) return mark;
        var tone = reading.Syllables[0].Rule.Result;
        if (tone is not (Tone.Rising or Tone.Falling)) return mark;
        var trace = PitchTrace.Measure(Samples(pcm,mark),16000);
        if (trace == null || trace.Steps.Length < 12 || trace.Steps.Any(x=>x == null || Math.Abs(x.Value)>9)) return mark;
        int mid = trace.Steps.Length/2;
        var middle = trace.Steps[(mid-2)..(mid+2)].Average();
        var end = trace.Steps[^4..].Average();
        string? cue = tone switch
        {
            Tone.Rising when end-middle < -2.5 => "The guide is rising. Your pitch fell near the end. Listen for the final lift.",
            Tone.Falling when end-middle > 2.5 => "The guide is falling. Your pitch rose near the end. Listen for the final drop.",
            _ => null
        };
        return cue == null ? mark : mark with { PitchCue = cue,
            Signal = mark.Signal == ReviewSignal.Matched ? ReviewSignal.Review : mark.Signal };
    }

    public static float[] Samples(byte[] pcm,WordReview review)
    {
        var samples = new float[(review.EndMs-review.StartMs)*16];
        for (int i=0;i<samples.Length;i++)
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(review.StartMs*32+i*2))/32768f;
        return samples;
    }

    public static byte[] Excerpt(byte[] pcm,WordReview review, IEnumerable<WordReview>? neighbours = null)
    {
        if (!review.CanReplay || review.StartMs < 0 || review.EndMs > pcm.Length/PracticeWave.BytesPerMs)
            throw new ArgumentOutOfRangeException(nameof(review));
        // The alignment can miss the onset. Borrow only unassigned time for playback.
        int start = review.StartMs, end = review.EndMs;
        if (neighbours != null)
        {
            start = Math.Max(0,start-110);
            end = Math.Min(pcm.Length/PracticeWave.BytesPerMs,end+60);
            foreach (var other in neighbours.Where(w => w.CanReplay))
            {
                if (other.EndMs <= review.StartMs) start = Math.Max(start,other.EndMs);
                if (other.StartMs >= review.EndMs) end = Math.Min(end,other.StartMs);
            }
        }
        return PracticeWave.Wrap(pcm.AsSpan(start*PracticeWave.BytesPerMs,(end-start)*PracticeWave.BytesPerMs));
    }

    private static string Clean(string value) => new(value.Where(c=>!char.IsWhiteSpace(c) && !char.IsPunctuation(c)).ToArray());

    // Match by position, never by a word lookup. Several Azure units can make up one
    // displayed word. A provider unit that straddles two words cannot locate either one.
    public static Dictionary<TextSpan,WordReview> Align(ThaiAnalysis analysis,Assessment response,int durationMs)
    {
        Dictionary<TextSpan,WordReview> result = [];
        var units = new List<(int From,int To,SpokenWord Word)>();
        var reference = new StringBuilder();
        int previousEnd = 0;
        foreach (var word in response.Words)
        {
            if (word.Error == "Insertion") continue;
            var text = Clean(word.Word);
            if (text.Length==0) continue;
            if (word.Error != "Omission" && word.EndMs > 0)
            {
                if (word.StartMs < previousEnd || word.EndMs <= word.StartMs || word.EndMs > durationMs+40) return [];
                previousEnd = word.EndMs;
            }
            int from = reference.Length;
            reference.Append(text);
            units.Add((from,reference.Length,word));
        }
        if (reference.Length == 0 || reference.ToString() != Clean(analysis.Source)) return [];
        int at = 0;
        foreach (var part in analysis.Parts)
        {
            int from = at;
            at += Clean(part.Text).Length;
            if (at == from) continue;
            var group = units.Where(u=>u.From>=from && u.To<=at).ToArray();
            if (group.Length==0 || group[0].From!=from || group[^1].To!=at) continue;
            if (group.Any(u=>u.Word.Error == "Omission"))
            {
                result[part.Span] = new(ReviewSignal.Missing);
                continue;
            }
            if (group.Any(u=>u.Word.EndMs-u.Word.StartMs<45)) continue;
            int start = group[0].Word.StartMs, end = Math.Min(group[^1].Word.EndMs,durationMs);
            if (end-start < 45) continue;
            var signal = group.Any(u=>u.Word.Accuracy is not (>= 0 and <= 100) ||
                u.Word.Error is not ("None" or "" or "Mispronunciation"))
                ? ReviewSignal.Unclear : group.Any(u=>u.Word.Error=="Mispronunciation" || u.Word.Accuracy is < 60)
                ? ReviewSignal.Retry : group.Any(u=>u.Word.Accuracy is < 80)
                ? ReviewSignal.Review : ReviewSignal.Matched;
            result[part.Span] = new(signal,start,end);
        }
        return result;
    }
}
