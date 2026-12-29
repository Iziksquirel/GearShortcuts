using System.Numerics;

namespace GearShortcuts;

/// <summary>
/// What the spark looks like: a weapon that forms out of light. A blue-white flare gathers in the hand, bursts into rays with a
/// pale ring around them, and leaves drifting motes. Only shapes, no game.
/// </summary>
public static class Spark
{
    public const float Length = 0.9f;
    /// <summary>When the flare bursts, in seconds.</summary>
    public const float Burst = 0.16f;
    private const int Round = 28, Rays = 24, Flares = 7, Motes = 26;
    private static readonly Vector3 White = new(0.97f, 0.99f, 1), Pale = new(0.66f, 0.86f, 1), Blue = new(0.25f, 0.45f, 1), Deep = new(0.12f, 0.2f, 0.95f), Rose = new(1, 0.55f, 0.5f);

    public delegate void Shape(ReadOnlySpan<Vector2> points, Vector4 colour);

    /// <summary>Draws it as convex shapes. age in seconds, size = pixels for one unit of the world.</summary>
    public static void Draw(Vector2 at, float size, float age, int seed, Shape shape)
    {
        if (age is < 0 or >= Length) return;
        Span<Vector2> p = stackalloc Vector2[Round];
        var random = new Random(seed);
        float Any() => (float)random.NextDouble();
        var before = Math.Clamp(age / Burst, 0, 1);
        var after = MathF.Max(0, age - Burst);
        var light = age < Burst ? before * before : MathF.Exp(-after * 7.5f) * Math.Clamp((0.5f - after) / 0.15f, 0, 1);

        // The light around it: rings on top of each other, so it is softer towards its edge
        if (light > 0.01f)
            for (var ring = 14; ring >= 1; ring--)
            {
                var part = ring / 14f;
                Circle(p, at, size * (18 + 28 * before) * part, new(Vector3.Lerp(Pale, Deep, part), 0.055f * light), shape);
            }

        // The flare: a few long, thin, uneven rays while it gathers
        for (var i = 0; i < Flares; i++)
        {
            var (way, reach, from) = (Way((i + 0.8f * Any()) * MathF.Tau / Flares), 14 + 34 * Any() * Any(), 0.5f * Any());
            var a = Math.Clamp((before - from) * 3, 0, 1) * MathF.Exp(-after * 14);
            if (a < 0.02f) continue;
            Ray(p, at, way, size * reach * (0.4f + 0.6f * before), size * 1.1f, new(Pale, 0.55f * a), shape);
        }

        // The burst: broad rays in all directions, blue outside and white inside
        for (var i = 0; i < Rays; i++)
        {
            var (way, reach, fade) = (Way((i + 0.7f * Any()) * MathF.Tau / Rays), 20 + 26 * Any(), 9 + 5 * Any());
            if (after <= 0) continue;
            var a = MathF.Min(1, after / 0.03f) * MathF.Exp(-after * fade);
            if (a < 0.02f) continue;
            var grown = size * reach * (0.55f + 0.6f * (1 - MathF.Exp(-after * 16)));
            Ray(p, at, way, grown, size * 9.5f, new(Blue, 0.28f * a), shape);
            Ray(p, at, way, grown * 0.8f, size * 7, new(Pale, 0.36f * a), shape);
            Ray(p, at, way, grown * 0.55f, size * 5.5f, new(White, 0.7f * a), shape);
        }

        // Its middle, and a thin line of light across it
        var core = age < Burst ? 0.25f + 0.75f * before : MathF.Exp(-after * 9);
        if (core > 0.03f)
        {
            for (var ring = 12; ring >= 1; ring--)
                Circle(p, at, size * (4 + 14 * core) * ring / 12, new(Vector3.Lerp(White, Pale, ring * ring / 144f), 0.24f * MathF.Min(1, core * 1.4f)), shape);
            var streak = age < Burst ? before : MathF.Exp(-after * 8);
            foreach (var side in new[] { 1, -1 })
            {
                var way = Way(0.06f) * side;
                Ray(p, at, way, size * 74 * streak, size * 1.5f, new(Blue, 0.4f * streak), shape);
                Ray(p, at, way, size * 56 * streak, size * 0.7f, new(White, 0.75f * streak), shape);
            }
        }

        // The ring: a pale bubble that grows and is gone
        var ringed = after / 0.3f;
        if (ringed is > 0 and < 1)
        {
            var radius = size * (24 + 26 * MathF.Sqrt(ringed));
            var a = MathF.Min(1, ringed * 6) * (1 - ringed);
            Circle(p, at, radius, new(Pale, 0.1f * a), shape);
            for (var band = 0; band < 4; band++)                         // soft on its inside
            for (var i = 0; i < Round * 2; i++)
            {
                Vector2 one = Way(i * MathF.PI / Round), two = Way((i + 1) * MathF.PI / Round);
                (p[0], p[1], p[2], p[3]) = (at + one * radius, at + two * radius, at + two * radius * Inside(band), at + one * radius * Inside(band));
                shape(p[..4], new(Pale, 0.07f * a));
            }
        }

        // The motes: small soft lights that drift off, most of them blue
        for (var i = 0; i < Motes; i++)
        {
            var early = i < Motes / 3;
            var way = Way(Any() * MathF.Tau);
            var (start, life, far, big) = (early ? 0.1f * Any() : Burst + 0.03f * Any(), 0.35f + 0.35f * Any(), 18 + 44 * Any(), 0.55f + 0.6f * Any());
            var t = (age - start) / life;
            if (t is <= 0 or >= 1) continue;
            var place = at + size * (way * far * (1 - MathF.Exp(-3.2f * t)) + new Vector2(0, 9 * t * t - 4 * t));
            var a = MathF.Min(1, t * 8) * (1 - t);
            var colour = i % 6 == 5 ? Rose : Blue;
            Circle(p, place, size * big * 3.2f, new(colour, 0.22f * a), shape);
            Circle(p, place, size * big * 1.9f, new(colour, 0.4f * a), shape);
            Circle(p, place, size * big, new(White, 0.95f * a), shape);
        }
    }

    private static float Inside(int band) => 0.97f - 0.05f * band;

    private static void Circle(Span<Vector2> p, Vector2 at, float radius, Vector4 colour, Shape shape)
    {
        var n = radius < 8 ? 10 : p.Length;
        for (var i = 0; i < n; i++) p[i] = at + radius * Way(i * MathF.Tau / n);
        shape(p[..n], colour);
    }

    // Broadest a little off the middle, and pointed at both ends
    private static void Ray(Span<Vector2> p, Vector2 at, Vector2 way, float reach, float broad, Vector4 colour, Shape shape)
    {
        var side = new Vector2(-way.Y, way.X) * MathF.Max(broad / 2, 0.6f);
        (p[0], p[1], p[2], p[3]) = (at, at + way * reach * 0.3f + side, at + way * reach, at + way * reach * 0.3f - side);
        shape(p[..4], colour);
    }

    private static Vector2 Way(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));
}
