using System;
using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    public static class ScleraTargets
    {
        public static List<int> Select(IList<string> materialNames, Func<int, bool> boundsFound)
        {
            var selected = new List<int>();
            foreach (var index in EyeMaterialRules.FindScleraIndices(materialNames))
            {
                if (boundsFound(index))
                    selected.Add(index);
            }
            return selected;
        }
    }
}
