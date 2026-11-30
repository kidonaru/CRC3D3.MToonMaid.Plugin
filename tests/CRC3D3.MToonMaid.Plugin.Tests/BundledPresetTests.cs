using System;
using System.Collections.Generic;
using System.IO;
using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class BundledPresetTests
    {
        private static string AssetsDir => Path.Combine(AppContext.BaseDirectory, "Config", "MToonMaid");

        [Fact]
        public void 移植元のプリセットを読める()
        {
            var warnings = new List<string>();
            var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", warnings.Add);
            store.Refresh();
            Assert.Contains("デフォルト", store.Names);
            Assert.NotNull(store.Load("デフォルト"));
            Assert.Empty(warnings);
        }

        [Fact]
        public void 移植元の瞳のプリセットを読める()
        {
            var warnings = new List<string>();
            var store = new PresetStore<EyePreset>(Path.Combine(AssetsDir, "EyePresets"), "瞳のプリセット", warnings.Add);
            store.Refresh();
            foreach (var name in new[] { "デフォルト", "サンプル" })
            {
                Assert.Contains(name, store.Names);
                Assert.NotNull(store.Load(name));
            }
            Assert.Empty(warnings);
        }
    }
}
