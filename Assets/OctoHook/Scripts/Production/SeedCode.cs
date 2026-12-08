using System;

namespace OctoHook.Production
{
    /// <summary>
    /// Turns a non-negative run seed into a 6-character code (0-9, A-Z) and back.
    /// 36^6 covers every int seed, so the round trip is exact.
    /// </summary>
    public static class SeedCode
    {
        const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        public const int Length = 6;

        public static string Encode(int seed)
        {
            long value = seed & 0x7fffffff;
            var chars = new char[Length];
            for (int i = Length - 1; i >= 0; i--)
            {
                chars[i] = Alphabet[(int)(value % 36)];
                value /= 36;
            }
            return new string(chars);
        }

        public static bool TryDecode(string code, out int seed)
        {
            seed = 0;
            if (string.IsNullOrEmpty(code) || code.Length != Length) return false;
            long value = 0;
            foreach (char raw in code.ToUpperInvariant())
            {
                int digit = Alphabet.IndexOf(raw);
                if (digit < 0) return false;
                value = value * 36 + digit;
            }
            if (value > int.MaxValue) return false;
            seed = (int)value;
            return true;
        }
    }
}
