using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3.MToonMaid.Plugin
{
    public sealed class MaterialProperties : IMaterialProperties
    {
        private readonly Material _material;
        private readonly Shader _originalShader;
        private Dictionary<string, ShaderPropertyType> _originalTypes;

        public IEnumerable<string> OriginalNames => OriginalTypes.Keys;

        /// <summary>originalShader のプロパティの一覧は、読むときに初めて作る（書くだけなら作らない）</summary>
        public MaterialProperties(Material material, Shader originalShader)
        {
            _material = material;
            _originalShader = originalShader;
        }

        private Dictionary<string, ShaderPropertyType> OriginalTypes
        {
            get
            {
                // コンストラクターで作るのは採らない。設定のスライダーを動かすたびに全マテリアルでシェーダーの全プロパティを引き直す
                if (_originalTypes == null)
                {
                    _originalTypes = new Dictionary<string, ShaderPropertyType>();
                    for (var i = 0; i < _originalShader.GetPropertyCount(); i++)
                    {
                        // Add は採らない。ゲームの MyURPOutlineShader は同じ名前（_SetManualRenderQueue）を 2 回宣言していて、重複で例外になる
                        _originalTypes[_originalShader.GetPropertyName(i)] = _originalShader.GetPropertyType(i);
                    }
                }
                return _originalTypes;
            }
        }

        public bool HasOriginal(string name) => OriginalTypes.ContainsKey(name);

        public object Read(string name)
        {
            switch (OriginalTypes[name])
            {
                case ShaderPropertyType.Color: return _material.GetColor(name);
                case ShaderPropertyType.Vector: return _material.GetVector(name);
                case ShaderPropertyType.Texture: return _material.GetTexture(name);
                default: return _material.GetFloat(name);
            }
        }

        public void Write(string name, object value)
        {
            switch (value)
            {
                case float number: _material.SetFloat(name, number); break;
                case int integer: _material.SetInt(name, integer); break;
                case Color color: _material.SetColor(name, color); break;
                case Vector4 vector: _material.SetVector(name, vector); break;
                case Texture texture: _material.SetTexture(name, texture); break;
                case null: _material.SetTexture(name, null); break;
                default: throw new ArgumentException("対応していないマテリアルのプロパティ型です", nameof(value));
            }
        }
    }
}
