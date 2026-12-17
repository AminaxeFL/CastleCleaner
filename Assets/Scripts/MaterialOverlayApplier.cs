using UnityEngine;

public class MaterialOverlayApplier : MonoBehaviour
{
    [SerializeField] private Material _overlayMaterial;

    private void Awake()
    {
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            Material[] currentMaterials = targetRenderer.materials;
            Material[] updatedMaterials = new Material[currentMaterials.Length + 1];
            for (int j = 0; j < currentMaterials.Length; j++)
            {
                updatedMaterials[j] = currentMaterials[j];
            }
            updatedMaterials[currentMaterials.Length] = _overlayMaterial;
            targetRenderer.materials = updatedMaterials;
        }
    }
}
