using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class EyeMaterialRulesTests
    {
        private const string GameEyeShader = "MyURP/MyURPShader";
        private const string GameHighlightShader = "MyURP/MyURPShader";

        [Theory]
        [InlineData("crc2_face001_eyelashestopl", GameEyeShader, true)]
        [InlineData("crc2_face001_EyelashesUnderR (Instance)", GameEyeShader, true)]
        [InlineData("crc2_face001_eyelidl", GameEyeShader, false)]
        [InlineData("crc2_face001_eyelashestopl", "Custom/Eye", false)]
        [InlineData(null, GameEyeShader, false)]
        public void ゲームの上下まつ毛だけを墨色の対象にする(string name, string shader, bool expected)
            => Assert.Equal(expected, EyeMaterialRules.IsEyelash(name, shader));

        [Theory]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(2, false)]
        [InlineData(8, false)]
        [InlineData(-1, false)]
        public void IsEye_ByIndexWithGameEyeShader(int index, bool expected)
            => Assert.Equal(expected, EyeMaterialRules.IsEye(index, GameEyeShader));

        [Theory]
        [InlineData("CRC3D3/MToon10")]
        [InlineData(null)]
        public void IsEye_OtherShader_False(string shaderName)
            => Assert.False(EyeMaterialRules.IsEye(0, shaderName));

        [Fact]
        public void IsHighlight_Index7_OnlyWithRightSlot()
        {
            Assert.True(EyeMaterialRules.IsHighlight(7, GameHighlightShader, true));
            Assert.False(EyeMaterialRules.IsHighlight(7, GameHighlightShader, false));
        }

        [Theory]
        [InlineData(2, false, true)]
        [InlineData(2, true, true)]
        [InlineData(0, true, false)]
        [InlineData(1, true, false)]
        [InlineData(8, true, false)]
        public void IsHighlight_ByIndexWithGameHighlightShader(int index, bool hasRightSlot, bool expected)
            => Assert.Equal(expected, EyeMaterialRules.IsHighlight(index, GameHighlightShader, hasRightSlot));

        [Theory]
        [InlineData(2, "CRC3D3/MToon10")]
        [InlineData(7, "COM3D2/MToonMaidEyeHi")]
        [InlineData(2, null)]
        public void IsHighlight_OtherShader_False(int index, string shaderName)
            => Assert.False(EyeMaterialRules.IsHighlight(index, shaderName, true));

        [Theory]
        [InlineData("crc2_face001_eyewhitel", true)]
        [InlineData("crc2_face001_EyeWhiteR", true)]
        [InlineData("crc2_face001_skin", false)]
        [InlineData("crc2_face001_Mouth", false)]
        [InlineData(null, false)]
        public void IsScleraMaterialName_Cases(string name, bool expected)
            => Assert.Equal(expected, EyeMaterialRules.IsScleraMaterialName(name));

        [Theory]
        [InlineData("Hidden/COM3D2/MToonMaidHidden")]
        [InlineData("COM3D2/MToonMaidEyeHi")]
        public void EyeMaterialRules_SwitchHiddenAndEyeHi_KeepsOriginalBackup(string current)
            => Assert.Equal("Game/Hi", EyeMaterialRules.ResolveBackupShaderName(current, "Game/Hi", isOwn: true));

        [Fact]
        public void ResolveBackup_ReplacedByOther_KeepsCurrent()
            => Assert.Equal("Game/New", EyeMaterialRules.ResolveBackupShaderName("Game/New", "Game/Old", isOwn: false));

        [Fact]
        public void FindScleraIndices_BothSides()
        {
            var names = new[] { "f_eyel", "f_eyer", "f_skinhil", "f_mayul", "f_skinalpha", "f_skin", "f_mouth", "f_skinhir", "f_eyewhitel", "f_eyelidl", "f_a", "f_b", "f_mayur", "f_eyewhiter" };
            Assert.Equal(new[] { 8, 13 }, EyeMaterialRules.FindScleraIndices(names));
        }

        [Fact]
        public void FindScleraIndices_SkipsEyeSlotsAndNullNames()
        {
            var names = new[] { "eyewhitel", "eyewhiter", null, "EyeWhiteR", "mouth", "eyewhitel" };
            Assert.Equal(new[] { 3, 5 }, EyeMaterialRules.FindScleraIndices(names));
            Assert.Empty(EyeMaterialRules.FindScleraIndices(new string[0]));
        }

        [Fact]
        public void IsOwnShaderName_ThreeShaders_True()
        {
            Assert.True(EyeMaterialRules.IsOwnShaderName("COM3D2/MToonMaidEye"));
            Assert.True(EyeMaterialRules.IsOwnShaderName("COM3D2/MToonMaidEyeHi"));
            Assert.True(EyeMaterialRules.IsOwnShaderName("Hidden/COM3D2/MToonMaidHidden"));
            Assert.False(EyeMaterialRules.IsOwnShaderName("CRC3D3/MToon10"));
            Assert.False(EyeMaterialRules.IsOwnShaderName(null));
        }
    }
}
