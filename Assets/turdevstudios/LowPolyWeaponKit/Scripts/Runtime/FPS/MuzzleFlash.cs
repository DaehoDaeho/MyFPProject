using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Procedural low-poly muzzle flash (star + crossed petals + light). No textures or particle assets needed.
    /// Used by <see cref="FPSWeaponController"/> when no muzzle flash prefab is assigned.
    /// </summary>
    public class MuzzleFlash : MonoBehaviour
    {
        [Tooltip("Seconds the flash stays visible.")]
        public float duration = 0.045f;
        public Color color = new Color(1f, 0.72f, 0.3f, 1f);

        Renderer meshRenderer;
        Light flashLight;
        float hideTime;

        /// <summary>Creates a hidden flash under <paramref name="muzzle"/>; call <see cref="Play"/> per shot.</summary>
        public static MuzzleFlash Create(Transform muzzle)
        {
            var go = new GameObject("Muzzle Flash");
            go.transform.SetParent(muzzle, false);
            var flash = go.AddComponent<MuzzleFlash>();
            flash.Build();
            return flash;
        }

        void Build()
        {
            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildMesh();
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = new Material(FindShader()) { name = "LPWK_MuzzleFlash", color = color };
            if (mr.sharedMaterial.HasProperty("_BaseColor")) mr.sharedMaterial.SetColor("_BaseColor", color);
            meshRenderer = mr;

            flashLight = gameObject.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.range = 4f;
            flashLight.intensity = 2.5f;
            flashLight.color = color;
            flashLight.shadows = LightShadows.None;
            meshRenderer.enabled = flashLight.enabled = false;
        }

        static Shader FindShader()
        {
            // Sprites/Default is always included in builds, blends vertex alpha and renders in Built-in and URP.
            foreach (var n in new[] { "Sprites/Default", "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Unlit/Color" })
            {
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            return Shader.Find("Hidden/InternalErrorShader");
        }

        // Star facing +Z and three petals stretched along +Z; vertex colors fade to the tips.
        static Mesh BuildMesh()
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var cols = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();
            var core = new Color(1f, 0.95f, 0.8f, 1f);
            var tip = new Color(1f, 0.55f, 0.15f, 0f);

            int c = verts.Count; verts.Add(Vector3.zero); cols.Add(core);
            const int spikes = 8;
            for (int i = 0; i < spikes * 2; i++)
            {
                float a = i * Mathf.PI / spikes;
                float r = i % 2 == 0 ? 0.045f : 0.016f;
                verts.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.005f));
                cols.Add(i % 2 == 0 ? tip : core);
            }
            for (int i = 0; i < spikes * 2; i++)
            {
                int a = c + 1 + i, b = c + 1 + (i + 1) % (spikes * 2);
                tris.AddRange(new[] { c, a, b, c, b, a });
            }
            for (int k = 0; k < 3; k++)
            {
                float ang = k * Mathf.PI / 3f;
                var side = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * 0.018f;
                int s = verts.Count;
                verts.Add(-side); verts.Add(side); verts.Add(side * 0.3f + Vector3.forward * 0.11f); verts.Add(-side * 0.3f + Vector3.forward * 0.11f);
                cols.Add(core); cols.Add(core); cols.Add(tip); cols.Add(tip);
                tris.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3, s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            var mesh = new Mesh { name = "LPWK_MuzzleFlash" };
            mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Shows the flash with a random roll and size for <see cref="duration"/> seconds.</summary>
        public void Play()
        {
            // Point along the view so the flash reads correctly no matter how the socket is oriented.
            var cam = Camera.main;
            var forward = cam != null ? cam.transform.forward : transform.parent.forward;
            transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            transform.localScale = Vector3.one * Random.Range(0.8f, 1.2f);
            meshRenderer.enabled = flashLight.enabled = true;
            hideTime = Time.time + duration;
        }

        void Update()
        {
            if (meshRenderer.enabled && Time.time >= hideTime) meshRenderer.enabled = flashLight.enabled = false;
        }
    }
}
