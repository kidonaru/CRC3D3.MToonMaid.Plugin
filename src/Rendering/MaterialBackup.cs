using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    public sealed class MaterialBackup
    {
        public Shader shader;
        public int renderQueue;
        public string[] keywords;
        public PartGroup group;
        public string slotCategory;
        public bool hadOutline;
        public bool outlineFromTex;
        public int alphaMode;
        public CullSide cullSide;
        public Color rimColor;
        public float rimPower;
        public float rimShift;
        public Color outlineColor;
        public string renderTypeOverride;
        public PropertyRestoreSet properties;

        internal void CopyFrom(MaterialBackup other)
        {
            shader = other.shader;
            renderQueue = other.renderQueue;
            keywords = (string[])other.keywords.Clone();
            group = other.group;
            slotCategory = other.slotCategory;
            hadOutline = other.hadOutline;
            outlineFromTex = other.outlineFromTex;
            alphaMode = other.alphaMode;
            cullSide = other.cullSide;
            rimColor = other.rimColor;
            rimPower = other.rimPower;
            rimShift = other.rimShift;
            outlineColor = other.outlineColor;
            renderTypeOverride = other.renderTypeOverride;
            properties = other.properties.Clone();
        }
    }
}
