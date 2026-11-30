using System;
using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>レンダラーのスロットごとに、直前の走査で控えを持っていたマテリアルを記録する。</summary>
    public sealed class MaterialSlotHistory
    {
        private Dictionary<(int renderer, int slot), int> _previous = new Dictionary<(int, int), int>();
        private Dictionary<(int renderer, int slot), int> _current = new Dictionary<(int, int), int>();

        public void Record(int renderer, int slot, int material) => _current[(renderer, slot)] = material;

        public bool TryGetPredecessor(int renderer, int slot, int material, Func<int, bool> hasBackup, out int previous)
        {
            return _previous.TryGetValue((renderer, slot), out previous)
                && previous != material && hasBackup(previous);
        }

        public void CompleteScan()
        {
            var old = _previous;
            _previous = _current;
            _current = old;
            _current.Clear();
        }

        public void Clear()
        {
            _previous.Clear();
            _current.Clear();
        }
    }
}
