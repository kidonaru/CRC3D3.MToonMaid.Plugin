using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>キャラ 1 人の瞳・ハイライトの差し替えと復元を管理する。</summary>
    public sealed class MaidEyeGloss
    {
        private sealed class Entry
        {
            public Material material;
            public EyeMaterialBackup backup;
            public TBodySkin skin;
            public int materialIndex;
            public bool isEye;
            public Shader shader;
            public int irisTextureId = -1;
            public string irisEyeFile;
            public int irisFirstMissFrame = -1;
            public bool irisResolved;
        }

        private sealed class SlotBackup
        {
            public EyeMaterialBackup backup;
            public bool isEye;
        }

        private const int MaxIrisMissFrames = 120;
        private readonly Maid _maid;
        private readonly EyeConverter _converter;
        private readonly Action<string> _warn;
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly Dictionary<(int renderer, int index), SlotBackup> _slots = new Dictionary<(int, int), SlotBackup>();
        private readonly HashSet<(int renderer, int index)> _seenSlots = new HashSet<(int, int)>();
        private readonly List<(int renderer, int index)> _removeSlots = new List<(int, int)>();
        private readonly HashSet<int> _failed = new HashSet<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _removeBuffer = new List<int>();
        private readonly List<Renderer> _rendererBuffer = new List<Renderer>();
        private readonly List<Material> _materialBuffer = new List<Material>();
        private bool _irisWarned;

        public MaidEyeGloss(Maid maid, EyeConverter converter, Action<string> warn)
        {
            _maid = maid;
            _converter = converter;
            _warn = warn;
        }

        public void Scan(EyeSettings settings)
        {
            if (!settings.enabled)
            {
                RestoreAll();
                return;
            }
            RemoveDestroyed();
            _seen.Clear();
            _seenSlots.Clear();
            var body = _maid != null ? _maid.body0 : null;
            var skin = body != null ? body.GetSlot(PartGroupRules.HeadSlot) : null;
            if (skin != null && skin.obj != null)
            {
                var eyeFile = _maid.GetProp(MPN.eye)?.strFileName;
                var rightEyeFile = _maid.GetProp(MPN.eye_r)?.strFileName;
                var hasRightHighlight = !string.IsNullOrEmpty(_maid.GetProp(MPN.eye_hi_r)?.strFileName);
                skin.obj.GetComponentsInChildren(true, _rendererBuffer);
                foreach (var renderer in _rendererBuffer)
                {
                    if (renderer == null)
                        continue;
                    renderer.GetSharedMaterials(_materialBuffer);
                    for (var index = 0; index < _materialBuffer.Count; index++)
                    {
                        var material = _materialBuffer[index];
                        if (material == null)
                            continue;
                        var id = material.GetInstanceID();
                        _seen.Add(id);
                        var key = (renderer.GetInstanceID(), index);
                        _seenSlots.Add(key);
                        if (_failed.Contains(id))
                            continue;
                        try
                        {
                            ScanMaterial(material, skin, key, settings,
                                index == EyeMaterialRules.RightEyeIndex ? rightEyeFile : eyeFile, hasRightHighlight);
                        }
                        catch (Exception exception)
                        {
                            _failed.Add(id);
                            _warn("瞳のマテリアルの差し替えに失敗したため以後は飛ばします: " + material.name + " " + exception.Message);
                        }
                    }
                }
            }
            _removeBuffer.Clear();
            foreach (var pair in _entries)
                if (!_seen.Contains(pair.Key))
                    _removeBuffer.Add(pair.Key);
            foreach (var id in _removeBuffer)
                Release(id, _entries[id]);
            _failed.RemoveWhere(id => !_seen.Contains(id));
            _removeSlots.Clear();
            foreach (var key in _slots.Keys)
                if (!_seenSlots.Contains(key))
                    _removeSlots.Add(key);
            foreach (var key in _removeSlots)
                _slots.Remove(key);
        }

        private void ScanMaterial(Material material, TBodySkin skin, (int renderer, int index) key,
            EyeSettings settings, string eyeFile, bool hasRightHighlight)
        {
            var id = material.GetInstanceID();
            var adopted = false;
            if (!_entries.TryGetValue(id, out var entry))
            {
                entry = TryAdoptCopy(material, skin, key);
                adopted = entry != null;
            }
            var current = material.shader;
            var own = current != null && EyeMaterialRules.IsOwnShaderName(current.name);
            var originalName = EyeMaterialRules.ResolveBackupShaderName(current != null ? current.name : null,
                entry?.backup.shader != null ? entry.backup.shader.name : null, own);
            var isEye = EyeMaterialRules.IsEye(key.index, originalName);
            var isLash = settings.lashInk && EyeMaterialRules.IsEyelash(material.name, originalName);
            if (!isEye && !isLash && !EyeMaterialRules.IsHighlight(key.index, originalName, hasRightHighlight))
            {
                if (entry != null)
                    Release(id, entry);
                _slots.Remove(key);
                return;
            }
            var target = isEye ? _converter.EyeShader
                : settings.hideEyeHighlight && !isLash ? _converter.HiddenShader : _converter.EyeHiShader;
            // シェーダーが同じなら設定を書かない案は採らない。走査の前に変えた設定が、複製には届いていない。
            var changed = entry == null || adopted || current != target;
            if (entry == null)
            {
                entry = new Entry
                {
                    material = material, skin = skin, materialIndex = key.index,
                    backup = EyeConverter.Replace(material, target), isEye = isEye, shader = target
                };
                _entries.Add(id, entry);
            }
            else
            {
                if (!own)
                {
                    entry.backup = new EyeMaterialBackup { shader = current, renderQueue = material.renderQueue };
                    entry.irisResolved = false;
                    entry.irisFirstMissFrame = -1;
                }
                entry.skin = skin;
                entry.materialIndex = key.index;
                entry.isEye = isEye;
                if (current != target)
                {
                    EyeConverter.SetShader(material, target, entry.backup.renderQueue);
                    ReplaceGameBackups(skin, key.index, target);
                }
                entry.shader = target;
            }
            _slots[key] = new SlotBackup { backup = entry.backup, isEye = isEye };
            if (changed)
            {
                if (isEye)
                    EyeConverter.Apply(material, settings);
                else if (target == _converter.EyeHiShader)
                {
                    material.SetFloat(MToonProps.LashInk, isLash ? 1f : 0f);
                    EyeConverter.ApplyEyeHi(material, settings);
                }
            }
            if (isEye)
                UpdateIris(entry, eyeFile);
        }

        private Entry TryAdoptCopy(Material material, TBodySkin skin, (int renderer, int index) key)
        {
            if (material.shader == null || !EyeMaterialRules.IsOwnShaderName(material.shader.name)
                || !_slots.TryGetValue(key, out var previous))
                return null;
            // マテリアル ID だけで控える案は採らない。ゲームの複製は ID が変わり、元が破棄されると復元先を失う。
            var entry = new Entry
            {
                material = material, skin = skin, materialIndex = key.index, isEye = previous.isEye,
                shader = material.shader,
                backup = new EyeMaterialBackup { shader = previous.backup.shader, renderQueue = previous.backup.renderQueue }
            };
            _entries.Add(material.GetInstanceID(), entry);
            return entry;
        }

        private void UpdateIris(Entry entry, string eyeFile)
        {
            var texture = entry.material.GetTexture(MToonProps.MainTex);
            var textureId = texture != null ? texture.GetInstanceID() : 0;
            if (textureId != entry.irisTextureId || eyeFile != entry.irisEyeFile)
            {
                entry.irisTextureId = textureId;
                entry.irisEyeFile = eyeFile;
                entry.irisFirstMissFrame = -1;
                entry.irisResolved = false;
            }
            if (entry.irisResolved)
                return;
            var found = TryReadIrisRect(texture, out var rect);
            EyeConverter.SetIrisRect(entry.material, rect);
            if (!found && entry.irisFirstMissFrame < 0)
                entry.irisFirstMissFrame = Time.frameCount;
            entry.irisResolved = found || Time.frameCount - entry.irisFirstMissFrame >= MaxIrisMissFrames;
        }

        private bool TryReadIrisRect(Texture texture, out IrisRect rect)
        {
            try
            {
                return _converter.TryReadIrisRect(texture, out rect);
            }
            catch (Exception exception)
            {
                if (!_irisWarned)
                {
                    _irisWarned = true;
                    _warn("瞳の範囲を読み戻せないため、テクスチャ全体を瞳とみなします: " + exception.Message);
                }
                rect = IrisRect.Full;
                return false;
            }
        }

        public void Apply(EyeSettings settings)
        {
            foreach (var entry in _entries.Values)
            {
                if (entry.material == null || entry.material.shader != entry.shader)
                    continue;
                if (entry.isEye)
                    EyeConverter.Apply(entry.material, settings);
                else if (entry.shader == _converter.EyeHiShader)
                    EyeConverter.ApplyEyeHi(entry.material, settings);
            }
        }

        /// <summary>描画前にフレームごとに呼ぶ。closure はまぶたを閉じた割合（0〜1）。</summary>
        public void UpdateGaze(float closure)
        {
            var body = _maid != null ? _maid.body0 : null;
            if (_entries.Count == 0 || body == null || !_maid.Visible || _maid.IsBusy)
                return;
            var head = body.trsHead;
            // head.up を上方向にする案は採らない。頭のボーンの up は顔の正面なのでハイライトが前後へ動く。
            var headRight = head != null ? head.forward : Vector3.zero;
            var headUp = head != null ? -head.right : Vector3.zero;
            foreach (var entry in _entries.Values)
            {
                if (!entry.isEye || entry.material == null || entry.material.shader != _converter.EyeShader)
                    continue;
                EyeConverter.SetGaze(entry.material, ComputeGaze(body, entry.materialIndex));
                EyeConverter.SetHeadAxes(entry.material, headRight, headUp);
                EyeConverter.SetLidClosure(entry.material, closure);
            }
        }

        private static Vector3 ComputeGaze(TBody body, int materialIndex)
        {
            var left = materialIndex == EyeMaterialRules.LeftEyeIndex;
            var eye = left ? body.trsEyeL : body.trsEyeR;
            if (eye == null || eye.parent == null || body.trsHead == null)
                return Vector3.zero;
            var rest = left ? body.quaDefEyeL : body.quaDefEyeR;
            // 目のボーンの軸を直接使う案は採らない。既定の外向きの傾きが視線に混じる。
            var delta = eye.rotation * Quaternion.Inverse(eye.parent.rotation * rest);
            return delta * body.trsHead.up;
        }

        public void RestoreAll()
        {
            Exception failure = null;
            try
            {
                AdoptUntrackedCopies();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            foreach (var entry in _entries.Values)
            {
                try
                {
                    RestoreEntry(entry);
                }
                catch (Exception exception)
                {
                    failure = failure ?? exception;
                }
            }
            if (failure != null)
                throw failure;
            Forget();
        }

        private void AdoptUntrackedCopies()
        {
            // Unity の null 判定だけで諦める案は採らない。キャラの削除後も body と複製マテリアルが残ることがある。
            var body = !ReferenceEquals(_maid, null) ? _maid.body0 : null;
            var skin = body != null ? body.GetSlot(PartGroupRules.HeadSlot) : null;
            if (skin == null || skin.obj == null)
                return;
            // 定期の走査に任せる案は採らない。複製直後の OFF・キャラ削除・破棄では次の走査が来ない。
            skin.obj.GetComponentsInChildren(true, _rendererBuffer);
            foreach (var renderer in _rendererBuffer)
            {
                if (renderer == null)
                    continue;
                renderer.GetSharedMaterials(_materialBuffer);
                for (var index = 0; index < _materialBuffer.Count; index++)
                {
                    var material = _materialBuffer[index];
                    if (material != null && !_entries.ContainsKey(material.GetInstanceID()))
                        TryAdoptCopy(material, skin, (renderer.GetInstanceID(), index));
                }
            }
        }

        /// <summary>復元が済んだか、対象が破棄済みのときに控えを捨てる。</summary>
        public void Forget()
        {
            _entries.Clear();
            _slots.Clear();
            _failed.Clear();
            _seen.Clear();
            _seenSlots.Clear();
            _removeBuffer.Clear();
            _removeSlots.Clear();
            _rendererBuffer.Clear();
            _materialBuffer.Clear();
        }

        private void RestoreEntry(Entry entry)
        {
            // 他者のシェーダーを戻す案は採らない。ゲームや別プラグインの直近の変更を古い控えで上書きする。
            if (entry.material != null && entry.material.shader != null
                && EyeMaterialRules.IsOwnShaderName(entry.material.shader.name))
                _converter.Restore(entry.material, entry.backup);
            ReplaceGameBackups(entry.skin, entry.materialIndex, entry.backup.shader);
        }

        private void ReplaceGameBackups(TBodySkin skin, int index, Shader shader)
        {
            GameShaderBackup.Replace(skin, index, _converter.EyeShader, shader);
            GameShaderBackup.Replace(skin, index, _converter.HiddenShader, shader);
            GameShaderBackup.Replace(skin, index, _converter.EyeHiShader, shader);
        }

        private void Release(int id, Entry entry)
        {
            RestoreEntry(entry);
            _entries.Remove(id);
        }

        private void RemoveDestroyed()
        {
            _removeBuffer.Clear();
            foreach (var pair in _entries)
                if (pair.Value.material == null)
                    _removeBuffer.Add(pair.Key);
            foreach (var id in _removeBuffer)
            {
                RestoreEntry(_entries[id]);
                _entries.Remove(id);
            }
        }
    }
}
