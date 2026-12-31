using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineSki
{
    /// <summary>Ağaç ve kayaları GPU instancing ile çizer (parça başına en fazla 1023).</summary>
    [ExecuteAlways]
    public class InstancedScatter : MonoBehaviour
    {
        [Serializable]
        public class Batch
        {
            public Mesh mesh;
            public Material material;
            public Matrix4x4[] matrices;
            public Bounds bounds;
        }

        public List<Batch> batches = new List<Batch>();

        void Update()
        {
            foreach (var b in batches)
            {
                if (b.mesh == null || b.material == null || b.matrices == null || b.matrices.Length == 0) continue;
                var rp = new RenderParams(b.material)
                {
                    worldBounds = b.bounds, // parça bazlı frustum culling
                    shadowCastingMode = ShadowCastingMode.On,
                    receiveShadows = true
                };
                Graphics.RenderMeshInstanced(rp, b.mesh, 0, b.matrices);
            }
        }
    }
}
