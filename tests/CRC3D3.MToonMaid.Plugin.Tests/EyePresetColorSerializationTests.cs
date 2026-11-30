using System.IO;
using System.Xml.Serialization;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class EyePresetColorSerializationTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void 色を含めない指定では色の要素を書かない(bool colorEnabled)
        {
            var preset = new EyePreset { eye = EyeSettings.CreateDefault(), IncludeColor = false };
            preset.eye.colorEnabled = colorEnabled;
            using var writer = new StringWriter();
            new XmlSerializer(typeof(EyePreset)).Serialize(writer, preset);
            Assert.DoesNotContain("<color>", writer.ToString());
        }

        [Fact]
        public void 既定では互換性のため色を保存する()
        {
            var preset = new EyePreset { eye = EyeSettings.CreateDefault() };
            using var writer = new StringWriter();
            new XmlSerializer(typeof(EyePreset)).Serialize(writer, preset);
            Assert.Contains("<color>", writer.ToString());
        }
    }
}
