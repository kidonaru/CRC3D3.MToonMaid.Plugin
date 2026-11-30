using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    public interface IMaterialProperties
    {
        bool HasOriginal(string name);
        object Read(string name);
        void Write(string name, object value);
    }

    public sealed class PropertyRestoreSet
    {
        private readonly Dictionary<string, object> _original = new Dictionary<string, object>();
        private readonly Dictionary<string, object> _written = new Dictionary<string, object>();

        public void Capture(IMaterialProperties m, IEnumerable<string> originalNames)
        {
            _original.Clear();
            _written.Clear();
            foreach (var name in originalNames)
            {
                if (m.HasOriginal(name))
                {
                    _original[name] = m.Read(name);
                }
            }
        }

        public void Write(IMaterialProperties m, string name, object value)
        {
            m.Write(name, value);
            _written[name] = value;
        }

        public void Recapture(IMaterialProperties m, IEnumerable<string> originalNames)
        {
            var captured = new Dictionary<string, object>();
            foreach (var name in originalNames)
            {
                if (!m.HasOriginal(name))
                {
                    continue;
                }
                var current = m.Read(name);
                if (_written.TryGetValue(name, out var lastWritten) && object.Equals(current, lastWritten))
                {
                    if (_original.TryGetValue(name, out var original))
                    {
                        captured[name] = original;
                    }
                }
                else
                {
                    captured[name] = current;
                }
            }
            _original.Clear();
            foreach (var entry in captured)
            {
                _original.Add(entry.Key, entry.Value);
            }
            _written.Clear();
        }

        /// <summary>変換前の値を返す。元のシェーダーに無い名前なら false</summary>
        public bool TryGetCaptured(string name, out object value) => _original.TryGetValue(name, out value);

        public void Restore(IMaterialProperties m)
        {
            foreach (var entry in _written)
            {
                if (_original.TryGetValue(entry.Key, out var original))
                {
                    m.Write(entry.Key, original);
                }
            }
        }

        /// <summary>書いた名前のうち、今も最後に書いた値のままのものだけを変換前の値へ戻す。ゲームが書き換えた値は残す</summary>
        public void RestoreUnchanged(IMaterialProperties m)
        {
            foreach (var entry in _written)
            {
                if (_original.TryGetValue(entry.Key, out var original) && object.Equals(m.Read(entry.Key), entry.Value))
                {
                    m.Write(entry.Key, original);
                }
            }
        }

        public PropertyRestoreSet Clone()
        {
            var clone = new PropertyRestoreSet();
            foreach (var entry in _original)
            {
                clone._original.Add(entry.Key, entry.Value);
            }
            foreach (var entry in _written)
            {
                clone._written.Add(entry.Key, entry.Value);
            }
            return clone;
        }
    }
}
