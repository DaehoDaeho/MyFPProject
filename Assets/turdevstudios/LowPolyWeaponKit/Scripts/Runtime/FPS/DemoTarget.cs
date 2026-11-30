using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>Demo steel plate that falls back when hit (see <see cref="WeaponManager"/>) and resets after a delay.</summary>
    public class DemoTarget : MonoBehaviour
    {
        [Tooltip("Rotating part; defaults to this transform.")]
        public Transform plate;
        [Tooltip("Seconds before the plate stands up again.")]
        public float resetDelay = 2.5f;
        public Color hitColor = new Color(1f, 0.55f, 0.2f);

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Quaternion upRotation;
        float angle, targetAngle, resetTime, flash;
        Renderer plateRenderer;
        MaterialPropertyBlock block;
        Color baseColor;

        void Awake()
        {
            if (plate == null) plate = transform;
            upRotation = plate.localRotation;
            plateRenderer = plate.GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            if (plateRenderer != null)
            {
                var m = plateRenderer.sharedMaterial;
                baseColor = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : m.HasProperty(ColorId) ? m.color : Color.white;
            }
        }

        /// <summary>Knocks the plate down and flashes it.</summary>
        public void Hit()
        {
            targetAngle = 80f;
            resetTime = Time.time + resetDelay;
            flash = 1f;
        }

        void Update()
        {
            if (targetAngle > 0f && Time.time > resetTime) targetAngle = 0f;
            angle = Mathf.MoveTowards(angle, targetAngle, (targetAngle > angle ? 600f : 120f) * Time.deltaTime);
            plate.localRotation = upRotation * Quaternion.Euler(-angle, 0f, 0f);

            if (plateRenderer == null) return;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            var c = Color.Lerp(baseColor, hitColor, flash);
            plateRenderer.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            block.SetColor(BaseColorId, c);
            plateRenderer.SetPropertyBlock(block);
        }
    }
}
