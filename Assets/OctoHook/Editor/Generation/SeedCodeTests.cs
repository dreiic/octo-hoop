using NUnit.Framework;
using OctoHook.Production;

namespace OctoHook.Tests
{
    public sealed class SeedCodeTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(35)]
        [TestCase(36)]
        [TestCase(790696)]
        [TestCase(int.MaxValue)]
        public void RoundTripsEverySeed(int seed)
        {
            string code = SeedCode.Encode(seed);
            Assert.AreEqual(SeedCode.Length, code.Length);
            Assert.IsTrue(SeedCode.TryDecode(code, out int decoded));
            Assert.AreEqual(seed, decoded);
        }

        [Test]
        public void DecodeIsCaseInsensitive()
        {
            string code = SeedCode.Encode(123456789);
            Assert.IsTrue(SeedCode.TryDecode(code.ToLowerInvariant(), out int decoded));
            Assert.AreEqual(123456789, decoded);
        }

        [TestCase("")]
        [TestCase("ABC")]
        [TestCase("ABCDEFG")]
        [TestCase("AB-DEF")]
        [TestCase("ZZZZZZ")]
        public void RejectsInvalidCodes(string code)
        {
            Assert.IsFalse(SeedCode.TryDecode(code, out _));
        }
    }
}
