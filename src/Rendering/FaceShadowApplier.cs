using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>キャラ 1 人分の顔の影設定を適用し、最初に書く前の Renderer の値へ戻す。</summary>
    public sealed class FaceShadowApplier
    {
        private sealed class State
        {
            public Renderer renderer;
            public bool originalReceive;
            public ShadowCastingMode originalCast;
            public bool writtenReceive;
            public ShadowCastingMode writtenCast;
        }

        private readonly Dictionary<int, State> _states = new Dictionary<int, State>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _removeBuffer = new List<int>();
        private readonly HashSet<Material> _materials = new HashSet<Material>();
        private readonly HashSet<Material> _seenMaterials = new HashSet<Material>();
        private readonly List<Material> _removeMaterials = new List<Material>();

        /// <summary>顔の Renderer へ設定を適用する。対象から外れた Renderer は戻し、face が null なら全て戻す。</summary>
        public void Apply(List<Renderer> renderers, GroupSettings face)
        {
            if (face == null)
            {
                RestoreAll();
                return;
            }
            _seen.Clear();
            foreach (var renderer in renderers)
            {
                if (renderer == null)
                    continue;
                var id = renderer.GetInstanceID();
                _seen.Add(id);
                if (!_states.TryGetValue(id, out var state))
                {
                    state = new State
                    {
                        renderer = renderer,
                        originalReceive = renderer.receiveShadows,
                        originalCast = renderer.shadowCastingMode,
                    };
                    _states.Add(id, state);
                }
                WriteTo(state, face);
            }
            _removeBuffer.Clear();
            foreach (var pair in _states)
            {
                if (!_seen.Contains(pair.Key))
                    _removeBuffer.Add(pair.Key);
            }
            foreach (var id in _removeBuffer)
            {
                Restore(_states[id]);
                _states.Remove(id);
            }
        }

        /// <summary>変換済みの顔の MToon マテリアルへ受ける設定を書く。対象から外れたものは 1 に戻す。</summary>
        public void ApplyMaterials(List<Material> materials, GroupSettings face)
        {
            _seenMaterials.Clear();
            if (face != null)
            {
                foreach (var material in materials)
                {
                    if (material == null)
                        continue;
                    _seenMaterials.Add(material);
                    _materials.Add(material);
                    SetMaterialReceive(material, face.receiveShadows);
                }
            }
            _removeMaterials.Clear();
            foreach (var material in _materials)
            {
                if (material == null || !_seenMaterials.Contains(material))
                    _removeMaterials.Add(material);
            }
            foreach (var material in _removeMaterials)
            {
                ClearMaterial(material);
                _materials.Remove(material);
            }
            _seenMaterials.Clear();
            _removeMaterials.Clear();
        }

        /// <summary>控えのある Renderer とマテリアルへ、走査を待たずに設定を書く。</summary>
        public void ApplySettings(GroupSettings face)
        {
            if (face == null)
            {
                RestoreAll();
                return;
            }
            foreach (var state in _states.Values)
            {
                if (state.renderer != null)
                    WriteTo(state, face);
            }
            foreach (var material in _materials)
                SetMaterialReceive(material, face.receiveShadows);
        }

        public void RestoreAll()
        {
            foreach (var state in _states.Values)
                Restore(state);
            foreach (var material in _materials)
                ClearMaterial(material);
            Forget();
        }

        /// <summary>戻す先が全て破棄済みのとき、控えだけを捨てる。</summary>
        public void Forget()
        {
            _states.Clear();
            _seen.Clear();
            _removeBuffer.Clear();
            _materials.Clear();
            _seenMaterials.Clear();
            _removeMaterials.Clear();
        }

        /// <summary>顔の MToon をやめる前に、受ける値を既定の 1 に戻す。</summary>
        public static void ClearMaterial(Material material)
        {
            SetMaterialReceive(material, true);
        }

        private static void SetMaterialReceive(Material material, bool receive)
        {
            if (material != null && material.HasProperty(MToonProps.CrcReceiveShadows))
                material.SetFloat(MToonProps.CrcReceiveShadows, receive ? 1f : 0f);
        }

        private static void WriteTo(State state, GroupSettings face)
        {
            state.writtenReceive = face.receiveShadows;
            state.writtenCast = RendererShadowRules.ResolveCastMode(face.castShadows, state.originalCast,
                state.originalCast != ShadowCastingMode.Off, ShadowCastingMode.On, ShadowCastingMode.Off);
            SetReceive(state.renderer, state.writtenReceive);
            SetCast(state.renderer, state.writtenCast);
        }

        private static void Restore(State state)
        {
            var renderer = state.renderer;
            if (renderer == null)
                return;
            SetReceive(renderer, RendererShadowRules.ResolveRestore(renderer.receiveShadows, state.writtenReceive, state.originalReceive));
            SetCast(renderer, RendererShadowRules.ResolveRestore(renderer.shadowCastingMode, state.writtenCast, state.originalCast));
        }

        private static void SetReceive(Renderer renderer, bool value)
        {
            if (RendererShadowRules.ShouldWrite(value, renderer.receiveShadows))
                renderer.receiveShadows = value;
        }

        private static void SetCast(Renderer renderer, ShadowCastingMode value)
        {
            if (RendererShadowRules.ShouldWrite(value, renderer.shadowCastingMode))
                renderer.shadowCastingMode = value;
        }
    }
}
