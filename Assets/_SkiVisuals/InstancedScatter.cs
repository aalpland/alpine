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

        readonly Dictionary<Material, Material> _instancedCache = new Dictionary<Material, Material>();

        void OnDisable()
        {
            foreach (var kvp in _instancedCache)
            {
                if (kvp.Value == null) continue;
                if (Application.isPlaying) Destroy(kvp.Value);
                else DestroyImmediate(kvp.Value);
            }
            _instancedCache.Clear();
        }

        Material GetInstancedMaterial(Material source)
        {
            if (source.enableInstancing) return source;
            if (_instancedCache.TryGetValue(source, out var cached) && cached != null)
            {
                cached.enableInstancing = true;
                return cached;
            }
            var clone = new Material(source)
            {
                name = source.name + " (Instanced)",
                enableInstancing = true,
                hideFlags = HideFlags.HideAndDontSave
            };
            _instancedCache[source] = clone;
            return clone;
        }

        void Update()
        {
            foreach (var b in batches)
            {
                if (b.mesh == null || b.material == null || b.matrices == null || b.matrices.Length == 0) continue;
                var mat = GetInstancedMaterial(b.material);
                var rp = new RenderParams(mat)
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
