using Xunit;

namespace Tl.Core.Tests;

public sealed class TlCurveTests
{
    [Theory]
    [InlineData(float.MaxValue, -float.MaxValue)]
    [InlineData(-float.MaxValue, float.MaxValue)]
    [InlineData(3e38f, -2e38f)]
    [InlineData(-2e38f, 3e38f)]
    public void FiniteSamplesStayFiniteAcrossTheirWholeCurve(float a, float b)
    {
        var curve = default(TlCurve);
        for (var i = 0; i < TlCurve.Samples; i++) curve[i] = (i & 1) == 0 ? a : b;
        for (var segment = 0; segment < TlCurve.Samples - 1; segment++)
            foreach (var fraction in new[] { 0f, 0.25f, 0.5f, 0.75f })
            {
                var progress = (segment + fraction) / (TlCurve.Samples - 1);
                var x = progress * (TlCurve.Samples - 1);
                var i = (int)x;
                var t = x - i;
                var expected = (float)((double)curve[i] + ((double)curve[i + 1] - curve[i]) * t);
                var actual = curve.Evaluate(progress);
                Assert.True(float.IsFinite(actual), $"segment {segment}, fraction {fraction}: expected {expected:R}, actual {actual:R}");
                Assert.Equal(expected, actual);
            }
        Assert.Equal(curve[0], curve.Evaluate(-1f));
        Assert.Equal(curve[TlCurve.Samples - 1], curve.Evaluate(1f));
        Assert.Equal(curve[TlCurve.Samples - 1], curve.Evaluate(2f));
    }

    [Fact]
    public void OrdinarySamplesKeepTheirFloatOperationOrder()
    {
        for (var seed = 0; seed < 8; seed++)
        {
            var random = new Random(seed);
            var curve = default(TlCurve);
            for (var i = 0; i < TlCurve.Samples; i++) curve[i] = (float)(random.NextDouble() * 2000 - 1000);
            for (var step = 0; step <= 1024; step++)
            {
                var progress = step / 1024f;
                var x = progress * (TlCurve.Samples - 1);
                var i = (int)x;
                var j = i < TlCurve.Samples - 1 ? i + 1 : i;
                var expected = curve[i] + (curve[j] - curve[i]) * (x - i);
                Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(curve.Evaluate(progress)));
            }
        }
    }
}
