namespace WorldGen;

/// Deterministic splitmix64-based RNG. Never use System.Random: worlds must be
/// reproducible from a seed across runs.
public sealed class Rng
{
    private ulong _s;
    public Rng(ulong seed) { _s = seed == 0 ? 0x9E3779B97F4A7C15UL : seed; }

    public ulong NextU64()
    {
        ulong z = _s += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public int Next(int maxExclusive) => (int)(NextU64() % (ulong)Math.Max(1, maxExclusive));
    public int Range(int minInclusive, int maxExclusive) => minInclusive + Next(maxExclusive - minInclusive);
    public float Float() => (NextU64() >> 40) / 16777216f;
    public double Double() => (NextU64() >> 11) / 9007199254740992.0;
    public bool Chance(float p) => Float() < p;
    public T Pick<T>(IReadOnlyList<T> list) => list[Next(list.Count)];
    public Rng Fork() => new(NextU64());

    /// Stateless hash — for per-tile jitter that must not depend on visit order.
    public static ulong Hash(ulong a, ulong b)
    {
        ulong z = a * 0x9E3779B97F4A7C15UL + b + 0x2545F4914F6CDD1DUL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}

/// Classic 2D gradient noise with quintic fade, plus fBm / ridged / warped
/// combinators. Output of At() is roughly [-1, 1].
public sealed class Noise
{
    private readonly byte[] _p = new byte[512];

    public Noise(ulong seed)
    {
        var r = new Rng(seed);
        var src = new byte[256];
        for (int i = 0; i < 256; i++) src[i] = (byte)i;
        for (int i = 255; i > 0; i--)
        {
            int j = r.Next(i + 1);
            (src[i], src[j]) = (src[j], src[i]);
        }
        for (int i = 0; i < 512; i++) _p[i] = src[i & 255];
    }

    private static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float Grad(int h, float x, float y) => (h & 7) switch
    {
        0 => x + y, 1 => x - y, 2 => -x + y, 3 => -x - y,
        4 => 1.41421f * x, 5 => -1.41421f * x, 6 => 1.41421f * y, _ => -1.41421f * y,
    };

    public float At(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float xf = x - xi, yf = y - yi;
        int X = xi & 255, Y = yi & 255;
        float u = Fade(xf), v = Fade(yf);
        int a = _p[X] + Y, b = _p[X + 1] + Y;
        return Lerp(
            Lerp(Grad(_p[a], xf, yf), Grad(_p[b], xf - 1, yf), u),
            Lerp(Grad(_p[a + 1], xf, yf - 1), Grad(_p[b + 1], xf - 1, yf - 1), u),
            v) * 0.7071f;
    }

    public float Fbm(float x, float y, int octaves, float lacunarity = 2f, float gain = 0.5f)
    {
        float sum = 0, amp = 1, freq = 1, norm = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * At(x * freq, y * freq);
            norm += amp;
            amp *= gain;
            freq *= lacunarity;
        }
        return sum / norm;
    }

    /// Sharp mountain ridges: 1 - |noise|, squared, summed.
    public float Ridged(float x, float y, int octaves)
    {
        float sum = 0, amp = 0.5f, freq = 1, norm = 0;
        for (int i = 0; i < octaves; i++)
        {
            float n = 1f - MathF.Abs(At(x * freq, y * freq));
            sum += amp * n * n;
            norm += amp;
            amp *= 0.5f;
            freq *= 2.1f;
        }
        return sum / norm;
    }
}
