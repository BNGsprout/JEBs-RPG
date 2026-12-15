using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PlayerLightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light2D heldItemLight;

    [Header("Torch Flicker (Optional)")]
    [SerializeField] private bool enableFlicker = true;
    [SerializeField] private float flickerAmount = 0.08f;
    [SerializeField] private float flickerSpeed = 6f;

    private float baseBrightness;

    private void Awake()
    {
        if (heldItemLight != null)
        {
            heldItemLight.intensity = 0f;
            heldItemLight.enabled = false;
        }
    }

    private void Update()
    {
        if (heldItemLight == null || !heldItemLight.enabled) return;

        if (enableFlicker && baseBrightness > 0f)
        {
            // Smooth Perlin noise creates a natural torch flame flicker
            float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f) - 0.5f;
            heldItemLight.intensity = Mathf.Max(0f, baseBrightness + (noise * 2f * flickerAmount));
        }
    }

    /// <summary>
    /// Call this whenever the player equips, selects, or unequips an item.
    /// </summary>
    public void UpdateEquippedItem(ItemData equippedItem)
    {
        if (heldItemLight == null) return;

        if (equippedItem != null && equippedItem.brightness > 0f)
        {
            baseBrightness = equippedItem.brightness;
            heldItemLight.intensity = baseBrightness;
            heldItemLight.enabled = true;
        }
        else
        {
            baseBrightness = 0f;
            heldItemLight.intensity = 0f;
            heldItemLight.enabled = false;
        }
    }
}
