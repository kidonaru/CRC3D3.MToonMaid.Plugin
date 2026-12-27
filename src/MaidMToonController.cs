using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    public sealed class MaidMToonController
    {
        private const int HairShadowRetryFrames = 300;
        private static readonly int FaceHalfCenterId = Shader.PropertyToID(MToonProps.FaceHalfCenter);
        private static readonly int FaceHalfForwardId = Shader.PropertyToID(MToonProps.FaceHalfForward);
        private static readonly int FaceHalfUpId = Shader.PropertyToID(MToonProps.FaceHalfUp);
        private static readonly int FaceFrontShadowStrengthId = Shader.PropertyToID(MToonProps.FaceFrontShadowStrength);
        private static readonly int SockLegsId = Shader.PropertyToID("_SockLegs");
        private sealed class Entry
        {
            public Material material;
            public TBodySkin skin;
            public int materialIndex;
            public MaterialBackup backup;
            public bool IsSheerSock => backup.slotCategory == "stkg" && backup.alphaMode == MToonProps.AlphaModeBlend;
        }

        private readonly Maid _maid;
        private readonly string _guid;
        private readonly MaterialConverter _converter;
        private readonly Action<string> _warn;
        private readonly Shader _hairShadowCaster;
        private readonly MaidEyeGloss _eyeGloss;
        private readonly MaidScleraShadow _sclera;
        private readonly LidClosureReader _lidClosure = new LidClosureReader();
        private readonly List<Material> _faceMaterials = new List<Material>();
        private readonly FaceShadowApplier _faceShadow = new FaceShadowApplier();
        private readonly HairFillTextures _hairFills = new HairFillTextures();
        private readonly List<Renderer> _headRenderers = new List<Renderer>();
        internal readonly List<(Renderer renderer, bool headAccessory)> SilhouetteRenderers = new List<(Renderer, bool)>();
        internal bool NeedsHairSilhouette { get; private set; }
        private readonly List<Material> _faceShadowMaterials = new List<Material>();
        private HairShadowRenderer _hairShadow;
        private int _hairShadowRetryFrame;
        private bool _hairShadowWarned;
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly HashSet<Material> _failed = new HashSet<Material>();
        private readonly HashSet<Material> _unknownReported = new HashSet<Material>();
        private readonly Dictionary<int, HashSet<string>> _unsupportedReported = new Dictionary<int, HashSet<string>>();
        private readonly MaterialSlotHistory _slotHistory = new MaterialSlotHistory();
        private readonly List<TBodySkin> _skins = new List<TBodySkin>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<int> _removeBuffer = new List<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly Dictionary<(int mesh, int index), float> _hairMarkSpacings = new Dictionary<(int mesh, int index), float>();
        private bool _scanRequested = true;
        private bool _wasBusy;
        private int _framesSinceScan;

        public int ScanInterval { get; set; } = 10;
        public int ConvertedCount => _entries.Count;
        public bool IsScleraFound => _sclera.IsFound;

        public MaidMToonController(Maid maid, string guid, MaterialConverter converter, Action<string> warn,
            Shader hairShadowCaster = null, EyeConverter eyeConverter = null)
        {
            _maid = maid;
            _guid = guid;
            _converter = converter;
            _warn = warn;
            _hairShadowCaster = hairShadowCaster;
            _eyeGloss = eyeConverter != null ? new MaidEyeGloss(maid, eyeConverter, warn) : null;
            _sclera = new MaidScleraShadow(maid, converter.MToonShader, warn);
        }

        public void Tick(MaidSettings settings)
        {
            if (_maid.IsBusy || !_maid.Visible || _maid.body0 == null)
            {
                _wasBusy = true;
                return;
            }
            if (!_wasBusy && !_scanRequested && ++_framesSinceScan < ScanInterval)
                return;
            _wasBusy = false;
            _scanRequested = false;
            _framesSinceScan = 0;
            Scan(settings);
        }

        public void RequestScan() => _scanRequested = true;

        /// <summary>瞳の設定を適用し、次の更新で差し替えの有無を走査する。</summary>
        public void ApplyEye(EyeSettings settings)
        {
            _eyeGloss?.Apply(settings);
            _sclera.Apply(settings);
            _scanRequested = true;
        }

        /// <summary>描画直前に瞳の視線とまぶたの閉じ具合を更新する。</summary>
        public void UpdateEyeGaze()
        {
            var closure = _lidClosure.Read(_maid != null ? _maid.body0 : null);
            _eyeGloss?.UpdateGaze(closure);
            _sclera.UpdateLid(closure);
        }

        public void ApplyGroup(PartGroup group, GroupSettings settings)
        {
            if (PartGroupRules.UsesFaceHalfShadow(group) && !settings.faceHalfShadow)
            {
                CollectFaceMaterials();
                foreach (var material in _faceMaterials)
                    ClearHeadFrame(material);
            }
            if (PartGroupRules.UsesRendererShadow(group))
                _faceShadow.ApplySettings(settings);
            if (PartGroupRules.UsesHairShadow(group))
            {
                _hairShadowRetryFrame = 0;
                if (!(settings.hairShadow > 0f))
                    ReleaseHairShadow();
            }
            RemoveDestroyed();
            foreach (var entry in _entries.Values)
            {
                if (entry.backup.group == group && entry.material.shader == _converter.MToonShader)
                    _converter.ApplyGroup(entry.material, entry.backup, settings);
            }
        }

        public void RestoreAll()
        {
            ClearHeadFrame();
            ReleaseHairShadow();
            _faceShadow.RestoreAll();
            _eyeGloss?.RestoreAll();
            _sclera.Clear();
            AdoptUntrackedCopies();
            Exception failure = null;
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
            ClearState();
        }

        /// <summary>
        /// キャラが消えたときに呼ぶ。生きているマテリアルを元へ戻して控えを捨てる。
        /// 戻せないマテリアルは警告するだけで投げない（RestoreAll と違い、失敗しても控えは残さない）
        /// </summary>
        public void ReleaseForRemovedMaid()
        {
            _sclera.Clear();
            ClearHeadFrame();
            ReleaseHairShadow();
            _faceShadow.RestoreAll();
            try
            {
                _eyeGloss?.RestoreAll();
            }
            catch (Exception exception)
            {
                _warn("破棄されたキャラの瞳を元へ戻せませんでした: " + exception.Message);
            }
            // 控えを捨てるだけにするのは採らない。CRC はキャラを作り直してもマテリアルを破棄せず残すので、MToon のまま戻せないマテリアルが残る
            try
            {
                AdoptUntrackedCopies();
            }
            catch (Exception exception)
            {
                _warn("破棄されたキャラのマテリアルを調べられませんでした: " + exception.Message);
            }
            foreach (var entry in _entries.Values)
            {
                if (entry.material == null)
                    continue;
                try
                {
                    RestoreEntry(entry);
                }
                catch (Exception exception)
                {
                    _warn("破棄されたキャラのマテリアルを元へ戻せませんでした: " + entry.material.name + " " + exception.Message);
                }
            }
            ClearState();
        }

        private void ClearState()
        {
            _eyeGloss?.Forget();
            _sclera.Forget();
            _hairFills.ReleaseAll();
            _headRenderers.Clear();
            SilhouetteRenderers.Clear();
            NeedsHairSilhouette = false;
            _faceShadowMaterials.Clear();
            _faceMaterials.Clear();
            _entries.Clear();
            _failed.Clear();
            _unknownReported.Clear();
            _unsupportedReported.Clear();
            _slotHistory.Clear();
            _skins.Clear();
            _renderers.Clear();
            _materials.Clear();
            _removeBuffer.Clear();
        }

        private void RestoreEntry(Entry entry)
        {
            // 白目の走査で見つけた対象だけを消す案は採らない。走査後にゲームが複製した白目にも範囲が引き継がれ、OFF で値が残る。
            if (entry.material != null && entry.material.shader == _converter.MToonShader
                && EyeMaterialRules.IsScleraMaterialName(entry.material.name))
                entry.material.SetVector(MToonProps.ScleraRect, Vector4.zero);
            if (UsesHeadFrame(entry.backup.group))
                ClearHeadFrame(entry.material);
            if (PartGroupRules.UsesRendererShadow(entry.backup.group))
                FaceShadowApplier.ClearMaterial(entry.material);
            if (PartGroupRules.UsesHairShadow(entry.backup.group))
            {
                ReleaseHairShadow();
                HairShadowRenderer.Clear(entry.material);
            }
            if (entry.material != null)
                _converter.Restore(entry.material, entry.backup);
            GameShaderBackup.Replace(entry.skin, entry.materialIndex, _converter.MToonShader, entry.backup.shader);
        }

        private static bool UsesHeadFrame(PartGroup group)
            => group == PartGroup.Hair || PartGroupRules.UsesFaceHalfShadow(group);

        private static Matrix4x4 SockLegs(TBody body)
        {
            var left = body.GetBone("Bip01 L Foot");
            var right = body.GetBone("Bip01 R Foot");
            if (body.Calf_L == null || body.Calf_R == null || left == null || right == null)
                return Matrix4x4.zero;

            return new Matrix4x4(body.Calf_L.position, left.position, body.Calf_R.position, right.position);
        }

        public void UpdateHeadFrame(GroupSettings face)
        {
            var body = _maid != null ? _maid.body0 : null;
            var head = body != null ? body.trsHead : null;
            var renderer = HeadFrame.FindHeadRenderer(body);
            var bounds = renderer != null ? HeadFrame.MeshBounds(renderer) : null;
            if (head == null || !bounds.HasValue || !_maid.Visible || _maid.IsBusy)
            {
                ClearHeadFrame();
                return;
            }
            Vector4 center = HeadFrame.Center(renderer, bounds.Value);
            // w は髪の光の幅と長さの基準になる頭の半幅（ワールド座標）。
            center.w = bounds.Value.extents.x * Mathf.Abs(HeadFrame.BoundsSpace(renderer).lossyScale.x);
            var forward = HeadFrame.FaceForward(head);
            var up = HeadFrame.HeadTop(head);
            NeedsHairSilhouette = false;
            float? strength = null;
            Matrix4x4? legs = null;
            foreach (var entry in _entries.Values)
            {
                var material = entry.material;
                if (material == null || material.shader != _converter.MToonShader)
                    continue;
                if (!UsesHeadFrame(entry.backup.group))
                {
                    if (entry.IsSheerSock)
                    {
                        legs ??= SockLegs(body);
                        material.SetMatrix(SockLegsId, legs.Value);
                    }
                    if (!NeedsHairSilhouette && !entry.backup.hadOutline && material.GetFloat(MToonProps.CelCloth) > 0
                        && material.GetFloat(MToonProps.OutlineAccent) > 0)
                        NeedsHairSilhouette = true;
                    continue;
                }
                if (PartGroupRules.UsesFaceHalfShadow(entry.backup.group))
                {
                    if (!NeedsHairSilhouette && material.GetFloat(MToonProps.CelFaceDetails) > 0)
                        NeedsHairSilhouette = true;
                    if (face == null || (!face.faceHalfShadow && face.hairShadow <= 0f))
                    {
                        ClearHeadFrame(material);
                        continue;
                    }
                    if (face.faceHalfShadow)
                    {
                        strength ??= FaceHalfShadowParams.LinkedFrontShadowStrength(face.faceFrontShadowStrength,
                            HairShadowLightSource.ReadShadowStrength(material));
                        material.SetFloat(FaceFrontShadowStrengthId, strength.Value);
                    }
                }
                else if (!NeedsHairSilhouette && material.GetFloat(MToonProps.CelTone) > 0
                    && material.GetFloat(MToonProps.HairFlatness) > 0)
                {
                    NeedsHairSilhouette = true;
                }
                material.SetVector(FaceHalfCenterId, center);
                material.SetVector(FaceHalfForwardId, forward);
                material.SetVector(FaceHalfUpId, up);
            }
        }

        public void ClearHeadFrame()
        {
            NeedsHairSilhouette = false;
            foreach (var entry in _entries.Values)
            {
                if (entry.material == null || entry.material.shader != _converter.MToonShader)
                    continue;
                if (UsesHeadFrame(entry.backup.group))
                    ClearHeadFrame(entry.material);
                else if (entry.IsSheerSock)
                    entry.material.SetMatrix(SockLegsId, Matrix4x4.zero);
            }
        }

        private static void ClearHeadFrame(Material material)
        {
            if (material == null)
                return;
            material.SetVector(FaceHalfCenterId, Vector4.zero);
            material.SetVector(FaceHalfForwardId, Vector4.zero);
            material.SetVector(FaceHalfUpId, Vector4.zero);
        }

        /// <summary>前髪の影を描く。描けないときは顔の影を消し、不要な描画資源を解放する。</summary>
        public void RenderHairShadow(GroupSettings face)
        {
            var waiting = Time.frameCount < _hairShadowRetryFrame;
            if (!HairShadowProjection.ShouldDraw(face.hairShadow, _hairShadowCaster != null, waiting))
            {
                ReleaseHairShadow();
                return;
            }
            CollectFaceMaterials();
            if (_faceMaterials.Count == 0 || _maid == null || !_maid.Visible)
            {
                ReleaseHairShadow();
                return;
            }
            try
            {
                var hasHair = HairShadowRenderer.HasVisibleHairFront(_maid.body0, _skins, _renderers);
                if (!HairShadowProjection.ShouldAllocate(face.hairShadow, _hairShadowCaster != null, hasHair))
                {
                    ReleaseHairShadow();
                    return;
                }
                if (_maid.IsBusy)
                {
                    HairShadowRenderer.Clear(_faceMaterials);
                    return;
                }
                if (_hairShadow == null)
                    _hairShadow = new HairShadowRenderer(_hairShadowCaster);
                var light = HairShadowLightSource.Read(_faceMaterials[0]);
                if (!_hairShadow.Render(_maid, face, _faceMaterials, light))
                    HairShadowRenderer.Clear(_faceMaterials);
            }
            catch (Exception exception)
            {
                _hairShadowRetryFrame = Time.frameCount + HairShadowRetryFrames;
                ReleaseHairShadow();
                if (!_hairShadowWarned)
                {
                    _hairShadowWarned = true;
                    _warn("前髪の影を描けないため一時的に止めます（しばらくして、または設定を変えると再試行します）: " + exception.Message);
                }
            }
        }

        /// <summary>影マップを解放し、顔のマテリアルから影を外す。</summary>
        public void ReleaseHairShadow()
        {
            if (_hairShadow == null && _faceMaterials.Count == 0)
                return;
            HairShadowRenderer.Clear(_faceMaterials);
            CollectFaceMaterials();
            HairShadowRenderer.Clear(_faceMaterials);
            _hairShadow?.Dispose();
            _hairShadow = null;
            _faceMaterials.Clear();
        }

        private void CollectFaceMaterials()
        {
            _faceMaterials.Clear();
            foreach (var entry in _entries.Values)
            {
                if (entry.material != null && entry.material.shader == _converter.MToonShader
                    && PartGroupRules.UsesHairShadow(entry.backup.group))
                    _faceMaterials.Add(entry.material);
            }
        }

        /// <summary>
        /// 前回の走査の後にゲームが MToon のマテリアルを複製して差し替えたスロットを探し、前の控えを引き継ぐ。
        /// 戻す前に呼ぶ。新しい変換はしない
        /// </summary>
        private void AdoptUntrackedCopies()
        {
            // 定期の走査に任せるのは採らない。走査の間に複製が差し替わってから OFF・破棄されると、複製が MToon のまま残る
            RemoveDestroyed();
            if (_maid.body0 == null)
                return;
            CharacterSlots.CollectSkins(_maid.body0, _skins);
            foreach (var skin in _skins)
            {
                skin.obj.GetComponentsInChildren(true, _renderers);
                foreach (var renderer in _renderers)
                {
                    if (renderer == null)
                        continue;
                    renderer.GetSharedMaterials(_materials);
                    for (var index = 0; index < _materials.Count; index++)
                    {
                        var material = _materials[index];
                        if (material != null && !_entries.ContainsKey(material.GetInstanceID()))
                            TryAdoptCopy(material, skin, renderer.GetInstanceID(), index);
                    }
                }
            }
        }

        /// <summary>控えの無い MToon のマテリアルが、同じスロットの前の控え付きマテリアルの複製なら、その控えを写した Entry を足して返す。そうでなければ null</summary>
        private Entry TryAdoptCopy(Material material, TBodySkin skin, int rendererId, int index)
        {
            var id = material.GetInstanceID();
            if (material.shader != _converter.MToonShader
                || !_slotHistory.TryGetPredecessor(rendererId, index, id, _entries.ContainsKey, out var previous))
                return null;
            var inherited = new MaterialBackup();
            inherited.CopyFrom(_entries[previous].backup);
            var entry = new Entry { material = material, skin = skin, materialIndex = index, backup = inherited };
            if (UsesHeadFrame(inherited.group))
                ClearHeadFrame(material);
            if (PartGroupRules.UsesHairShadow(inherited.group))
                HairShadowRenderer.Clear(material);
            if (PartGroupRules.UsesRendererShadow(inherited.group))
                FaceShadowApplier.ClearMaterial(material);
            _entries.Add(id, entry);
            return entry;
        }

        private void Scan(MaidSettings settings)
        {
            RemoveDestroyed();
            _seen.Clear();
            _headRenderers.Clear();
            SilhouetteRenderers.Clear();
            _faceShadowMaterials.Clear();
            GroupSettings headSettings = null;
            CharacterSlots.CollectSkins(_maid.body0, _skins);
            foreach (var skin in _skins)
            {
                if (!(PartGroupRules.GetGroup(skin.Category) is PartGroup group))
                    continue;
                var active = settings.IsSlotActive(skin.Category);
                var resolved = settings.Resolve(group);
                skin.obj.GetComponentsInChildren(true, _renderers);
                if (active && PartGroupRules.UsesRendererShadow(group))
                {
                    headSettings = resolved;
                    _headRenderers.AddRange(_renderers);
                }
                foreach (var renderer in _renderers)
                {
                    if (renderer == null)
                        continue;
                    SilhouetteRenderers.Add((renderer, skin.Category == "accHead"));
                    renderer.GetSharedMaterials(_materials);
                    for (var index = 0; index < _materials.Count; index++)
                    {
                        var material = _materials[index];
                        if (material == null)
                            continue;
                        _seen.Add(material.GetInstanceID());
                        ScanMaterial(material, skin, renderer.GetInstanceID(), index, active, group, resolved);
                        if (group == PartGroup.Hair && material.shader == _converter.MToonShader && _entries.ContainsKey(material.GetInstanceID()))
                            material.SetFloat(MToonProps.CelHairMarkSpacing, GetHairMarkSpacing(renderer, index));
                        if (active && PartGroupRules.UsesRendererShadow(group)
                            && material.shader == _converter.MToonShader && _entries.ContainsKey(material.GetInstanceID()))
                            _faceShadowMaterials.Add(material);
                        if (_entries.ContainsKey(material.GetInstanceID()))
                            _slotHistory.Record(renderer.GetInstanceID(), index, material.GetInstanceID());
                    }
                }
            }
            ReleaseDetached();
            _hairFills.ReleaseUnused();
            _faceShadow.Apply(_headRenderers, headSettings);
            _faceShadow.ApplyMaterials(_faceShadowMaterials, headSettings);
            _slotHistory.CompleteScan();
            if (settings.IsSlotActive(PartGroupRules.HeadSlot))
            {
                _eyeGloss?.Scan(settings.eye);
                _sclera.Scan(settings.eye);
            }
            else
            {
                _eyeGloss?.RestoreAll();
                _sclera.Clear();
            }
        }

        /// <summary>着替えなどでキャラから外れたマテリアルを元へ戻し、控えから外す</summary>
        private void ReleaseDetached()
        {
            // 破棄されるまで控えに残すのは採らない。CRC は着替えで外したマテリアルを破棄せず残すので、控えが着替えのたびに増え、参照が残って解放もされない
            _removeBuffer.Clear();
            foreach (var pair in _entries)
            {
                if (!_seen.Contains(pair.Key))
                    _removeBuffer.Add(pair.Key);
            }
            foreach (var id in _removeBuffer)
            {
                RestoreEntry(_entries[id]);
                _entries.Remove(id);
                _unsupportedReported.Remove(id);
            }
            _failed.RemoveWhere(m => m == null || !_seen.Contains(m.GetInstanceID()));
            _unknownReported.RemoveWhere(m => m == null || !_seen.Contains(m.GetInstanceID()));
        }

        private void ScanMaterial(Material material, TBodySkin skin, int rendererId, int index, bool active, PartGroup group, GroupSettings settings)
        {
            if (_failed.Contains(material))
                return;
            try
            {
                ScanMaterialCore(material, skin, rendererId, index, active, group, settings);
                if (material.shader == _converter.MToonShader && _entries.ContainsKey(material.GetInstanceID()))
                {
                    if (group == PartGroup.Hair)
                    {
                        material.SetColor(MToonProps.CelHairBase, HairBaseColor(skin));
                        var outline = material.GetTexture(MToonProps.OutlineTex);
                        if (outline != null)
                            material.SetTexture(MToonProps.CelHairFillTex, _hairFills.Get(outline));
                    }
                    ReportUnsupported(material);
                }
            }
            catch (Exception exception)
            {
                // 控えを外すだけにするのは採らない。再変換の失敗ではゲームの戻し先が MToon のまま残り、ゲームの RestoreShader で戻せない MToon になる
                if (_entries.TryGetValue(material.GetInstanceID(), out var entry))
                {
                    if (UsesHeadFrame(entry.backup.group))
                        ClearHeadFrame(material);
                    if (PartGroupRules.UsesRendererShadow(entry.backup.group))
                        FaceShadowApplier.ClearMaterial(material);
                    if (PartGroupRules.UsesHairShadow(entry.backup.group))
                    {
                        ReleaseHairShadow();
                        HairShadowRenderer.Clear(material);
                    }
                    GameShaderBackup.Replace(entry.skin, entry.materialIndex, _converter.MToonShader, material.shader);
                }
                _entries.Remove(material.GetInstanceID());
                _unsupportedReported.Remove(material.GetInstanceID());
                ReportFailure(material, exception);
            }
        }

        private float GetHairMarkSpacing(Renderer renderer, int index)
        {
            var mesh = (renderer as SkinnedMeshRenderer)?.sharedMesh;
            if (mesh == null || !mesh.isReadable || index >= mesh.subMeshCount)
                return HairMarkSpacing.DefaultV;
            var key = (mesh.GetInstanceID(), index);
            if (!_hairMarkSpacings.TryGetValue(key, out var spacing))
            {
                spacing = HairMarkSpacing.Compute(mesh.vertices, mesh.uv, mesh.GetTriangles(index));
                _hairMarkSpacings.Add(key, spacing);
            }
            return spacing;
        }

        private static Color HairBaseColor(TBodySkin skin)
        {
            var textures = skin.m_mp?.savedTexDatas;
            if (textures == null || !textures.TryGetValue("基本", out var texture))
                return Color.clear;
            var data = texture?.savedInfColData;
            if (data == null || data.infColType != InfinityColorTexMgr2.InfColData.COLOR_TYPE.GRADA_COLOR)
                return Color.clear;
            var colors = data.gradaColDef?.multi_col.m_grada;
            if (colors == null || colors.Length == 0)
                return Color.clear;

            // 低彩度の髪は輪郭色を残し、鮮やかな髪ほど基本色で面を塗る。
            var main = colors[0];
            var rgb = EyeColorHsl.ToColor(main.m_nMainHue, main.m_nMainChroma, main.m_nMainBrightness);
            var color = Color.Lerp(new Color(rgb.r, rgb.g, rgb.b), Color.white, 0.15f);
            var chroma = color.maxColorComponent - Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            color.a = Mathf.InverseLerp(0.15f, 0.55f, chroma);
            return color;
        }

        private void ScanMaterialCore(Material material, TBodySkin skin, int rendererId, int index, bool active, PartGroup group, GroupSettings settings)
        {
            var id = material.GetInstanceID();
            if (!_entries.TryGetValue(id, out var entry))
                entry = TryAdoptCopy(material, skin, rendererId, index);
            if (!active || (entry?.backup.alphaMode == MToonProps.AlphaModeBlend && settings.celTone <= 0f))
            {
                if (entry != null)
                {
                    RestoreEntry(entry);
                    _entries.Remove(id);
                    _unsupportedReported.Remove(id);
                }
                return;
            }
            if (entry != null)
            {
                entry.skin = skin;
                entry.materialIndex = index;
                if (material.shader != _converter.MToonShader && MaterialConverter.IsTarget(material, skin.Category, settings.celTone))
                {
                    _converter.Reconvert(material, entry.backup, settings);
                }
                return;
            }
            if (material.shader == _converter.MToonShader)
            {
                if (_unknownReported.Add(material))
                    _warn("控えに無い MToon のマテリアルがあります（OFF で戻せません）: " + material.name);
                return;
            }
            if (!MaterialConverter.IsTarget(material, skin.Category, settings.celTone))
                return;
            var backup = _converter.Convert(material, group, settings, skin.Category);
            _entries.Add(id, new Entry { material = material, skin = skin, materialIndex = index, backup = backup });
        }

        private void ReportUnsupported(Material material)
        {
            var id = material.GetInstanceID();
            foreach (var keyword in GameKeywordSupport.FindUnsupported(material.shaderKeywords))
            {
                if (!_unsupportedReported.TryGetValue(id, out var reported))
                {
                    reported = new HashSet<string>(StringComparer.Ordinal);
                    _unsupportedReported.Add(id, reported);
                }
                if (reported.Add(keyword))
                    _warn("MToon が受け取れないゲームの表現があります: " + material.name + " " + keyword);
            }
        }

        private void ReportFailure(Material material, Exception exception)
        {
            if (_failed.Add(material))
                _warn("マテリアルを MToon に変換できませんでした（キャラ " + _guid + "）: " + material.name + ": " + exception);
        }

        private void RemoveDestroyed()
        {
            _removeBuffer.Clear();
            foreach (var pair in _entries)
            {
                if (pair.Value.material == null)
                    _removeBuffer.Add(pair.Key);
            }
            foreach (var id in _removeBuffer)
            {
                _entries.Remove(id);
                _unsupportedReported.Remove(id);
            }
            _failed.RemoveWhere(material => material == null);
            _unknownReported.RemoveWhere(material => material == null);
        }
    }
}
