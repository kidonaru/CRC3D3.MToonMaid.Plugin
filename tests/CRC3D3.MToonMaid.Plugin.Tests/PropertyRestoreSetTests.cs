using System.Collections.Generic;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class PropertyRestoreSetTests
    {
        private sealed class FakeMaterial : IMaterialProperties
        {
            private readonly HashSet<string> _originalNames;
            public Dictionary<string, object> Values { get; } = new Dictionary<string, object>();
            public List<string> Writes { get; } = new List<string>();

            public FakeMaterial(params string[] originalNames) => _originalNames = new HashSet<string>(originalNames);
            public bool HasOriginal(string name) => _originalNames.Contains(name);
            public object Read(string name) => Values[name];
            public void Write(string name, object value)
            {
                Writes.Add(name);
                Values[name] = value;
            }
        }

        [Fact]
        public void Restore_WritesBackCapturedValueOfWrittenName()
        {
            var m = new FakeMaterial("_OutlineWidth");
            m.Values["_OutlineWidth"] = 0.002f;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.01f);
            Assert.Equal(0.01f, m.Values["_OutlineWidth"]);
            set.Restore(m);
            Assert.Equal(0.002f, m.Values["_OutlineWidth"]);
        }

        [Fact]
        public void TryGetCaptured_ReturnsOriginalEvenAfterRecaptureOfOurValue()
        {
            var m = new FakeMaterial("_ShadowTex");
            m.Values["_ShadowTex"] = null;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_ShadowTex" });
            var mainTex = new object();
            set.Write(m, "_ShadowTex", mainTex);
            set.Recapture(m, new[] { "_ShadowTex" });
            Assert.True(set.TryGetCaptured("_ShadowTex", out var captured));
            Assert.Null(captured);
        }

        [Fact]
        public void RestoreUnchanged_WritesBackOnlyNamesStillHoldingOurValue()
        {
            var m = new FakeMaterial("_OutlineWidth", "_RimColor");
            m.Values["_OutlineWidth"] = 0.002f;
            m.Values["_RimColor"] = "gameRim";
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth", "_RimColor" });
            set.Write(m, "_OutlineWidth", 0.01f);
            set.Write(m, "_RimColor", "ourRim");
            m.Values["_RimColor"] = "gameChangedRim";
            set.RestoreUnchanged(m);
            Assert.Equal(0.002f, m.Values["_OutlineWidth"]);
            Assert.Equal("gameChangedRim", m.Values["_RimColor"]);
        }

        [Fact]
        public void TryGetCaptured_FalseForNameTheOriginalLacked()
        {
            var m = new FakeMaterial();
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_ShadeColor" });
            Assert.False(set.TryGetCaptured("_ShadeColor", out _));
        }

        [Fact]
        public void Restore_SkipsNamesNotWritten()
        {
            var m = new FakeMaterial("_MainTex");
            m.Values["_MainTex"] = new object();
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_MainTex" });
            var gameTexture = new object();
            m.Values["_MainTex"] = gameTexture;
            set.Restore(m);
            Assert.Same(gameTexture, m.Values["_MainTex"]);
            Assert.Empty(m.Writes);
        }

        [Fact]
        public void Restore_SkipsWrittenNamesTheOriginalLacked()
        {
            var m = new FakeMaterial();
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_ShadeColor" });
            set.Write(m, "_ShadeColor", "shade");
            m.Writes.Clear();
            set.Restore(m);
            Assert.Empty(m.Writes);
        }

        [Fact]
        public void Recapture_KeepsOriginalForNamesStillHoldingOurValue()
        {
            var m = new FakeMaterial("_OutlineWidth");
            m.Values["_OutlineWidth"] = 0.002f;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.01f);
            m.Values["_OutlineWidth"] = 0.01f;
            set.Recapture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.02f);
            set.Restore(m);
            Assert.Equal(0.002f, m.Values["_OutlineWidth"]);
        }

        [Fact]
        public void Recapture_TakesGameChangedValue()
        {
            var m = new FakeMaterial("_OutlineWidth");
            m.Values["_OutlineWidth"] = 0.002f;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.01f);
            m.Values["_OutlineWidth"] = 0.005f;
            set.Recapture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.02f);
            set.Restore(m);
            Assert.Equal(0.005f, m.Values["_OutlineWidth"]);
        }

        [Fact]
        public void Recapture_TakesNotWrittenNamesFresh()
        {
            var m = new FakeMaterial("_MainTex");
            m.Values["_MainTex"] = new object();
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_MainTex" });
            var gameTexture = new object();
            m.Values["_MainTex"] = gameTexture;
            set.Recapture(m, new[] { "_MainTex" });
            set.Write(m, "_MainTex", new object());
            set.Restore(m);
            Assert.Same(gameTexture, m.Values["_MainTex"]);
        }

        [Fact]
        public void Clone_IsIndependent()
        {
            var m = new FakeMaterial("_OutlineWidth", "_MainTex");
            m.Values["_OutlineWidth"] = 0.002f;
            var originalTexture = new object();
            m.Values["_MainTex"] = originalTexture;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth", "_MainTex" });
            set.Write(m, "_OutlineWidth", 0.01f);
            var clone = set.Clone();
            set.Write(m, "_MainTex", new object());
            set.Capture(m, new[] { "_OutlineWidth", "_MainTex" });
            m.Writes.Clear();
            clone.Restore(m);
            Assert.Equal(0.002f, m.Values["_OutlineWidth"]);
            Assert.Equal(new[] { "_OutlineWidth" }, m.Writes);
        }

        [Fact]
        public void Restore_TwiceIsHarmless()
        {
            var m = new FakeMaterial("_OutlineWidth");
            m.Values["_OutlineWidth"] = 0.002f;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.01f);
            set.Restore(m);
            set.Restore(m);
            Assert.Equal(0.002f, m.Values["_OutlineWidth"]);
        }

        [Fact]
        public void Recapture_ClearsWrittenNames()
        {
            var m = new FakeMaterial("_OutlineWidth");
            m.Values["_OutlineWidth"] = 0.002f;
            var set = new PropertyRestoreSet();
            set.Capture(m, new[] { "_OutlineWidth" });
            set.Write(m, "_OutlineWidth", 0.01f);
            set.Recapture(m, new[] { "_OutlineWidth" });
            m.Writes.Clear();
            set.Restore(m);
            Assert.Empty(m.Writes);
        }
    }
}
