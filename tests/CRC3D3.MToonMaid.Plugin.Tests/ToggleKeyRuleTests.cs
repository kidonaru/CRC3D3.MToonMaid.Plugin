using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class ToggleKeyRuleTests
    {
        [Theory]
        [InlineData(KeyCode.M, true)]
        [InlineData(KeyCode.F5, true)]
        [InlineData(KeyCode.None, false)]
        [InlineData(KeyCode.LeftAlt, false)]
        [InlineData(KeyCode.RightControl, false)]
        [InlineData(KeyCode.LeftShift, false)]
        [InlineData((KeyCode)999999, false)]
        public void 開閉キーに使えるキー(KeyCode keyCode, bool expected)
        {
            Assert.Equal(expected, ToggleKeyRule.IsUsable(keyCode));
        }

        [Theory]
        [InlineData("Alt+M", KeyCode.M, false)]
        [InlineData("Ctrl+Shift+F5", KeyCode.F5, false)]
        [InlineData("", KeyCode.M, true)]
        [InlineData(null, KeyCode.M, true)]
        [InlineData("Alt+", KeyCode.M, true)]
        [InlineData("Alt+LeftShift", KeyCode.M, true)]
        [InlineData("Alt+NoSuchKey", KeyCode.M, true)]
        [InlineData("M+F5", KeyCode.M, true)]        // 押すキーが 2 つ
        [InlineData("Alt+M+F5", KeyCode.M, true)]
        public void 読めない開閉キーは警告して既定に戻す(string text, KeyCode expectedKey, bool expectWarning)
        {
            var warnings = new List<string>();
            var bind = ToggleKeyRule.Resolve(text, warnings.Add);
            Assert.Equal(expectedKey, bind.keyCode);
            Assert.Equal(expectWarning ? 1 : 0, warnings.Count);
            if (expectWarning) Assert.True(bind.alt && !bind.ctrl && !bind.shift);
        }
    }
}
