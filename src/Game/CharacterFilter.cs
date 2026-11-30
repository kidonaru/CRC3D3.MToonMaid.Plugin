namespace CRC3D3.MToonMaid.Plugin
{
    public static class CharacterFilter
    {
        public static bool IsTarget(bool isMan, bool isNamed, bool hasBody, bool isVisible)
        {
            return !isMan && isNamed && hasBody && isVisible;
        }
    }
}
