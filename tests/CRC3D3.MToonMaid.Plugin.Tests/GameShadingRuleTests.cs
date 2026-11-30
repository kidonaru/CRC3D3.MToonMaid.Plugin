using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class GameShadingRuleTests
    {
        [Fact] public void UseShadowRateToonValue_On() => Assert.Equal(1f, GameShadingRule.UseShadowRateToonValue(true));
        [Fact] public void UseShadowRateToonValue_Off() => Assert.Equal(0f, GameShadingRule.UseShadowRateToonValue(false));
    }
}
