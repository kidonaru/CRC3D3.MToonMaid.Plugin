using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class ScleraTargetsTests
    {
        private static readonly string[] MaterialNames =
        {
            "crc2_face001_eyel", "crc2_face001_eyer", "crc2_face001_skinhil",
            "crc2_face001_mayul", "crc2_face001_skinalpha", "crc2_face001_skin",
            "crc2_face001_mouth", "crc2_face001_skinhir", "crc2_face001_eyewhitel",
            "crc2_face001_eyelidl", "crc2_face001_eyelashestopl", "crc2_face001_eyelashesunderl",
            "crc2_face001_mayur", "crc2_face001_eyewhiter", "crc2_face001_eyelidr",
            "crc2_face001_eyelashestopr", "crc2_face001_eyelashesunderr"
        };

        [Fact]
        public void Select_OnlyLeftHasBounds_ReturnsLeftOnly()
            => Assert.Equal(new[] { 8 }, ScleraTargets.Select(MaterialNames, index => index == 8));

        [Fact]
        public void Select_BothHaveBounds_ReturnsBoth()
            => Assert.Equal(new[] { 8, 13 }, ScleraTargets.Select(MaterialNames, index => index == 8 || index == 13));
    }
}
