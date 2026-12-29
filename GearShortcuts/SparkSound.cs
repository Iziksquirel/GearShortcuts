using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace GearShortcuts;

/// <summary>A weapon forming out of light: a soft breath that swells and ends in a faint glassy ring. It is made here, so no sound of the game is used or included.
/// A player's own spark.wav in the addon's settings folder is played instead.</summary>
internal sealed unsafe partial class SparkSound(string folder) : IDisposable
{
    private const uint Async = 1, NoDefault = 2, FromMemory = 4;
    private readonly object _one = new();
    private byte* _wave;
    private bool _off;

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW")]
    private static partial int PlaySound(void* sound, nint module, uint flags);

    /// <summary>Plays it as loud as the game's settings want its effects. Returns at once.</summary>
    public void Play() => Task.Run(() =>
    {
        try
        {
            var loud = Loud();
            lock (_one)
            {
                if (_off) return;
                Stop();
                if (loud <= 0) return;
                var wave = Own(loud) ?? Tone.Wave(loud);
                _wave = (byte*)NativeMemory.Alloc((nuint)wave.Length);
                wave.CopyTo(new Span<byte>(_wave, wave.Length));
                PlaySound(_wave, 0, Async | NoDefault | FromMemory);
            }
        }
        catch (Exception) { }                    // a sound is not worth an error
    });

    private byte[]? Own(float loud)
    {
        try
        {
            var file = new FileInfo(Path.Combine(folder, "spark.wav"));
            return file.Exists && file.Length <= Tone.Largest ? Tone.Own(File.ReadAllBytes(file.FullName), loud) : null;
        }
        catch (Exception) { return null; }
    }

    private void Stop()
    {
        if (_wave == null) return;
        PlaySound(null, 0, 0);                   // the sound is read while it plays, so it has to end first
        NativeMemory.Free(_wave);
        _wave = null;
    }

    public void Dispose()
    {
        lock (_one)
        {
            _off = true;
            Stop();
        }
    }

    // The game keeps its sound settings in a file next to its program
    private static float Loud()
    {
        try
        {
            var exe = Environment.ProcessPath;
            var root = Path.GetDirectoryName(Path.GetDirectoryName(exe));
            if (root == null) return 1;
            var file = Path.Combine(root, "Settings", exe!.Contains("PTR", StringComparison.OrdinalIgnoreCase) ? "PTR" : "Public", "settings.xml");
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return Tone.Loud(XDocument.Load(stream).Root);
        }
        catch (Exception) { return 1; }
    }
}

/// <summary>The sound itself, and how loud it should be.</summary>
public static class Tone
{
    public const int Rate = 44100;
    private const float Seconds = 0.9f, Peak = 0.2f;

    public static float Loud(XElement? settings)
    {
        if (settings?.Element("mute")?.Value.Trim() == "true") return 0;
        float Part(string name) => float.TryParse(settings?.Element(name)?.Value, System.Globalization.CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, 0, 1) : 1;
        return Part("se_volume") * Part("interactions_se_volume");
    }

    public const int Largest = 4 << 20;

    /// <summary>A player's own wave file at the right loudness, or null if it isn't a plain one of 16 bits.</summary>
    public static byte[]? Own(byte[] file, float loud)
    {
        if (file.Length < 12 || !file.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !file.AsSpan(8, 4).SequenceEqual("WAVE"u8)) return null;
        var plain = false;
        for (long at = 12; at + 8 <= file.Length;)
        {
            var name = file.AsSpan((int)at, 4);
            var size = BitConverter.ToUInt32(file, (int)at + 4);
            at += 8;
            if (at + size > file.Length) return null;
            if (name.SequenceEqual("fmt "u8)) plain = size >= 16 && BitConverter.ToInt16(file, (int)at) == 1 && BitConverter.ToInt16(file, (int)at + 14) == 16;
            else if (name.SequenceEqual("data"u8))
            {
                if (!plain || size < 2) return null;
                for (var i = (int)at; i + 1 < at + size; i += 2) BitConverter.TryWriteBytes(file.AsSpan(i, 2), (short)(BitConverter.ToInt16(file, i) * loud));
                return file;
            }
            at += size + (size & 1);
        }
        return null;
    }

    /// <summary>A wave file with one channel of 16 bits.</summary>
    public static byte[] Wave(float loud)
    {
        var sound = new float[(int)(Rate * Seconds)];
        var random = new Random(7);
        // While the light gathers: a soft breath that swells and gets brighter
        float low = 0, lower = 0;
        for (var i = 0; i < sound.Length; i++)
        {
            var t = (float)i / Rate;
            var swell = t < Spark.Burst ? MathF.Pow(t / Spark.Burst, 2) : MathF.Exp(-(t - Spark.Burst) * 11);
            low += (0.12f + 0.3f * MathF.Min(1, t / Spark.Burst)) * ((float)random.NextDouble() * 2 - 1 - low);
            lower += 0.07f * (low - lower);
            sound[i] = 0.55f * swell * (low - lower);
        }
        // The burst: a glassy chord that rings out
        foreach (var (tone, start, part, fade) in new[] { (1318.5f, 0f, 0.2f, 7f), (1975.5f, 0.012f, 0.17f, 8f), (2637f, 0.024f, 0.13f, 9f), (3951f, 0.04f, 0.07f, 11f), (5920f, 0.05f, 0.03f, 14f) })
            for (var i = (int)((Spark.Burst + start) * Rate); i < sound.Length; i++)
            {
                var t = (float)i / Rate - Spark.Burst - start;
                sound[i] += part * MathF.Min(1, t / 0.008f) * MathF.Exp(-t * fade) * MathF.Sin(MathF.Tau * tone * t) * (1 + 0.25f * MathF.Sin(MathF.Tau * 9 * t));
            }
        var most = sound.Max(MathF.Abs);
        for (var i = 0; i < sound.Length; i++) sound[i] *= loud * Peak / most * MathF.Min(1, (sound.Length - i) / (Rate * 0.05f));

        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write("RIFF"u8); w.Write(36 + 2 * sound.Length); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(2 * Rate); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(2 * sound.Length);
        foreach (var s in sound) w.Write((short)(s * 32767));
        w.Flush();
        return stream.ToArray();
    }
}
