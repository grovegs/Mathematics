using System;
using GroveGames.Globalization;
using NUnit.Framework;

namespace GroveGames.Mathematics.Unity.Globalization.Editor.Tests
{
    public sealed class BigNumberCompactFormatterTests
    {
        [TestCase(0d, 0L, "0")]
        [TestCase(2.5d, 2L, "250")]
        [TestCase(1.2345d, 4L, "12.3K")]
        [TestCase(1.25d, 6L, "1.25M")]
        [TestCase(4.2d, 12L, "4.2T")]
        [TestCase(1.5d, 15L, "1.5aa")]
        [TestCase(7d, 18L, "7ab")]
        [TestCase(1.5d, 400L, "15ey")]
        [TestCase(-1.5d, 6L, "-1.5M")]
        [TestCase(9050000d, 0L, "9.05M")]
        [TestCase(10050d, 0L, "10.1K")]
        public void TryFormat_Value_MatchesTheNumberFormatter(double mantissa, long exponent, string expected)
        {
            var value = new BigNumber(mantissa, exponent);
            Span<char> destination = stackalloc char[BigNumberCompactFormatter.MaxLength];

            var formatted = BigNumberCompactFormatter.TryFormat(value, NumberRounding.Nearest, destination, out var charsWritten);

            Assert.That(formatted, Is.True);
            Assert.That(destination.Slice(0, charsWritten).ToString(), Is.EqualTo(expected));
        }

        [TestCase(1.2496d, 6L, NumberRounding.Floor, "1.24M")]
        [TestCase(1.2496d, 6L, NumberRounding.Ceiling, "1.25M")]
        [TestCase(-1.2496d, 6L, NumberRounding.Floor, "-1.25M")]
        [TestCase(9.991d, 14L, NumberRounding.Ceiling, "1aa")]
        public void TryFormat_Rounding_RoundsTheValue(double mantissa, long exponent, NumberRounding rounding, string expected)
        {
            var value = new BigNumber(mantissa, exponent);
            Span<char> destination = stackalloc char[BigNumberCompactFormatter.MaxLength];

            var formatted = BigNumberCompactFormatter.TryFormat(value, rounding, destination, out var charsWritten);

            Assert.That(formatted, Is.True);
            Assert.That(destination.Slice(0, charsWritten).ToString(), Is.EqualTo(expected));
        }

        [TestCase(NumberRounding.Floor)]
        [TestCase(NumberRounding.Ceiling)]
        public void TryFormat_RoundingAfterArithmeticNoise_ShowsTheIntendedValue(NumberRounding rounding)
        {
            var value = (new BigNumber(1d, 0L) - new BigNumber(0.9d, 0L)) * new BigNumber(1d, 7L);
            Span<char> destination = stackalloc char[BigNumberCompactFormatter.MaxLength];

            var formatted = BigNumberCompactFormatter.TryFormat(value, rounding, destination, out var charsWritten);

            Assert.That(formatted, Is.True);
            Assert.That(destination.Slice(0, charsWritten).ToString(), Is.EqualTo("1M"));
        }

        [Test]
        public void TryFormat_WholeValueAfterArithmetic_StaysExact()
        {
            var value = new BigNumber(1d, 3L) - new BigNumber(1d, 0L);
            Span<char> destination = stackalloc char[BigNumberCompactFormatter.MaxLength];

            var formatted = BigNumberCompactFormatter.TryFormat(value, NumberRounding.Nearest, destination, out var charsWritten);

            Assert.That(formatted, Is.True);
            Assert.That(destination.Slice(0, charsWritten).ToString(), Is.EqualTo("999"));
        }

        [TestCase(0d, 0L)]
        [TestCase(2.5d, 2L)]
        [TestCase(1.25d, 6L)]
        [TestCase(1.5d, 15L)]
        [TestCase(1.5d, 400L)]
        [TestCase(-1.5d, 6L)]
        public void TryParse_FormattedValue_RoundTrips(double mantissa, long exponent)
        {
            var value = new BigNumber(mantissa, exponent);
            Span<char> destination = stackalloc char[BigNumberCompactFormatter.MaxLength];
            BigNumberCompactFormatter.TryFormat(value, NumberRounding.Nearest, destination, out var charsWritten);
            var text = destination.Slice(0, charsWritten).ToString();

            var parsed = BigNumberCompactFormatter.TryParse(text, out var result);
            BigNumberCompactFormatter.TryFormat(result, NumberRounding.Nearest, destination, out var rewritten);

            Assert.That(parsed, Is.True);
            Assert.That(destination.Slice(0, rewritten).ToString(), Is.EqualTo(text));
        }

        [Test]
        public void TryParse_LetterUnit_ReturnsTheValue()
        {
            var parsed = BigNumberCompactFormatter.TryParse("10aa", out var value);

            Assert.That(parsed, Is.True);
            Assert.That(value, Is.EqualTo(new BigNumber(1d, 16L)));
        }

        [Test]
        public void TryParse_InvalidText_ReturnsFalse()
        {
            var parsed = BigNumberCompactFormatter.TryParse("1e3", out _);

            Assert.That(parsed, Is.False);
        }

        [TestCase(1.231d, 6L, NumberRounding.Ceiling, 1.24d, 6L)]
        [TestCase(1.239d, 6L, NumberRounding.Floor, 1.23d, 6L)]
        [TestCase(9.9996d, 5L, NumberRounding.Ceiling, 1d, 6L)]
        [TestCase(1.239d, 400L, NumberRounding.Floor, 1.23d, 400L)]
        [TestCase(-1.231d, 6L, NumberRounding.Floor, -1.24d, 6L)]
        [TestCase(1.24d, 1L, NumberRounding.Ceiling, 13d, 0L)]
        public void Round_Value_ReturnsTheDisplayedValue(double mantissa, long exponent, NumberRounding rounding, double expectedMantissa, long expectedExponent)
        {
            var rounded = BigNumberCompactFormatter.Round(new BigNumber(mantissa, exponent), rounding);

            Assert.That(rounded, Is.EqualTo(new BigNumber(expectedMantissa, expectedExponent)));
        }

        [Test]
        public void Round_RandomValues_FormatsLikeTheValueAndKeepsTheDirection()
        {
            var random = new Random(1234);
            Span<char> expected = stackalloc char[BigNumberCompactFormatter.MaxLength];
            Span<char> actual = stackalloc char[BigNumberCompactFormatter.MaxLength];

            for (var i = 0; i < 20_000; i++)
            {
                var value = new BigNumber(1d + random.NextDouble() * 9d, random.Next(0, 60));
                var rounding = (NumberRounding)random.Next(3);

                var rounded = BigNumberCompactFormatter.Round(value, rounding);

                BigNumberCompactFormatter.TryFormat(value, rounding, expected, out var expectedLength);
                BigNumberCompactFormatter.TryFormat(rounded, rounding, actual, out var actualLength);
                Assert.That(actual.Slice(0, actualLength).ToString(), Is.EqualTo(expected.Slice(0, expectedLength).ToString()));

                if (rounding == NumberRounding.Ceiling)
                {
                    Assert.That(rounded >= value, Is.True);
                }
                else if (rounding == NumberRounding.Floor)
                {
                    Assert.That(rounded <= value, Is.True);
                }
            }
        }

        [Test]
        public void Round_BalanceAndCost_ShownBalanceReachesShownCostExactlyWhenAffordable()
        {
            var random = new Random(4321);

            for (var i = 0; i < 20_000; i++)
            {
                var exponent = random.Next(4, 30);
                var balance = new BigNumber(1d + random.NextDouble() * 9d, exponent);
                var cost = BigNumberCompactFormatter.Round(new BigNumber(1d + random.NextDouble() * 9d, exponent + random.Next(-1, 2)), NumberRounding.Ceiling);

                var shownBalance = BigNumberCompactFormatter.Round(balance, NumberRounding.Floor);
                var shownCost = BigNumberCompactFormatter.Round(cost, NumberRounding.Ceiling);

                Assert.That(shownBalance >= shownCost, Is.EqualTo(balance >= cost));
            }
        }
    }
}
