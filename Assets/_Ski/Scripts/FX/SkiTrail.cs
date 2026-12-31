using System.Collections.Generic;
using UnityEngine;

namespace AlpineSki
{
    /// <summary>Koşu boyunca kalıcı iki kayak izi (parçalı mesh şeridi).</summary>
    public class SkiTrail : MonoBehaviour
    {
        public SkiController skier;
        public Material trailMaterial;
        public float skiSpacing = 0.32f, skiWidth = 0.11f, pointSpacing = 0.25f;
        const int MaxPoints = 200;

        class Ribbon
        {
            public Mesh mesh;
            public readonly List<Vector3> verts = new List<Vector3>();
            public readonly List<int> tris = new List<int>();
        }

        readonly Ribbon[] ribbons = new Ribbon[2];
        readonly List<Mesh> createdMeshes = new List<Mesh>();
        Vector3 lastPoint;

        void LateUpdate()
        {
            if (skier == null || trailMaterial == null || !skier.Grounded || skier.Speed < 0.5f) { ribbons[0] = ribbons[1] = null; return; }

            Vector3 p = skier.transform.position;
            if (ribbons[0] != null && (p - lastPoint).sqrMagnitude < pointSpacing * pointSpacing) return;

            Vector3 n = skier.GroundNormal;
            Vector3 travel = Vector3.ProjectOnPlane(skier.Velocity, n).normalized;
            Vector3 side = Vector3.Cross(n, travel);
            // Yan kaymada iz genişler.
            float width = skiWidth * Mathf.Lerp(1f, 4f, skier.Skid);

            for (int i = 0; i < 2; i++)
            {
                Vector3 center = p + side * (i == 0 ? -0.5f : 0.5f) * skiSpacing;
                if (Physics.Raycast(center + n, -n, out RaycastHit hit, 2f, skier.groundMask, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponent<SnowSurface>() != null)
                    center = hit.point;

                Ribbon r = ribbons[i];
                if (r == null || r.verts.Count >= MaxPoints * 2)
                {
                    Ribbon old = r;
                    r = ribbons[i] = NewRibbon();
                    if (old != null) // parçalar arasında boşluk kalmasın
                    {
                        r.verts.Add(old.verts[old.verts.Count - 2]);
                        r.verts.Add(old.verts[old.verts.Count - 1]);
                    }
                }

                r.verts.Add(center + n * 0.025f - side * width * 0.5f);
                r.verts.Add(center + n * 0.025f + side * width * 0.5f);
                int c = r.verts.Count;
                if (c < 4) continue;
                r.tris.AddRange(new[] { c - 4, c - 2, c - 3, c - 3, c - 2, c - 1 });
                r.mesh.SetVertices(r.verts);
                r.mesh.SetTriangles(r.tris, 0);
                r.mesh.RecalculateNormals();
                r.mesh.RecalculateBounds();
            }
            lastPoint = p;
        }

        Ribbon NewRibbon()
        {
            var go = new GameObject("SkiTrackChunk", typeof(MeshFilter), typeof(MeshRenderer));
            var r = new Ribbon { mesh = new Mesh() };
            r.mesh.MarkDynamic();
            createdMeshes.Add(r.mesh);
            go.GetComponent<MeshFilter>().sharedMesh = r.mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = trailMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        void OnDestroy()
        {
            foreach (var m in createdMeshes)
                if (m != null) Destroy(m);
            createdMeshes.Clear();
        }
    }
}
