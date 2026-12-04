using UnityEngine;
using MoonpetalValley.Chapter2;

namespace MoonpetalValley.Lighting
{
    /// <summary>
    /// Syncs a MoonpetalPointLight2D with BridgeLanternPost's CurrentLight so dimming or extinguished
    /// bridge lanterns realistically dim and flicker their world light pools.
    /// </summary>
    [DisallowMultipleComponent]
    public class BridgeLanternLightSync : MonoBehaviour
    {
        [SerializeField] private BridgeLanternPost lanternPost;
        [SerializeField] private MoonpetalPointLight2D pointLight;

        private void Awake()
        {
            if (lanternPost == null) lanternPost = GetComponent<BridgeLanternPost>();
            if (pointLight == null) pointLight = GetComponent<MoonpetalPointLight2D>();
        }

        private void LateUpdate()
        {
            if (lanternPost == null || pointLight == null) return;
            float normalized = lanternPost.IsLit ? Mathf.Clamp01(lanternPost.CurrentLight / 100f) : 0f;
            pointLight.SetExternalIntensity(normalized);
        }
    }
}
