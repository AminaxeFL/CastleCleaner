using UnityEngine;

public class MaterialOverlayApplier : MonoBehaviour
{
    [SerializeField] private Material _overlayMaterial;

    private void Awake()
    {
        MeshFilter[] meshFilters = FindObjectsByType<MeshFilter>();
        for (int i = 0; i < meshFilters.Length; i++)
        {
            MeshFilter sourceFilter = meshFilters[i];
            Mesh mesh = sourceFilter.sharedMesh;
            int subMeshCount = mesh.subMeshCount;

            if (sourceFilter.GetComponent<MeshCollider>() == null)
            {
                MeshCollider meshCollider = sourceFilter.gameObject.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
            }

            GameObject overlayObject = new GameObject("DirtOverlay");
            overlayObject.transform.SetParent(sourceFilter.transform, false);

            MeshFilter overlayFilter = overlayObject.AddComponent<MeshFilter>();
            overlayFilter.sharedMesh = mesh;

            MeshRenderer overlayRenderer = overlayObject.AddComponent<MeshRenderer>();
            Material[] overlayMaterials = new Material[subMeshCount];
            for (int j = 0; j < subMeshCount; j++)
            {
                overlayMaterials[j] = _overlayMaterial;
            }
            overlayRenderer.sharedMaterials = overlayMaterials;
        }

        SkinnedMeshRenderer[] skinnedRenderers = FindObjectsByType<SkinnedMeshRenderer>();
        for (int i = 0; i < skinnedRenderers.Length; i++)
        {
            SkinnedMeshRenderer sourceSkinned = skinnedRenderers[i];
            Mesh mesh = sourceSkinned.sharedMesh;
            int subMeshCount = mesh.subMeshCount;

            GameObject overlayObject = new GameObject("DirtOverlay");
            overlayObject.transform.SetParent(sourceSkinned.transform, false);

            SkinnedMeshRenderer overlaySkinned = overlayObject.AddComponent<SkinnedMeshRenderer>();
            overlaySkinned.sharedMesh = mesh;
            overlaySkinned.bones = sourceSkinned.bones;
            overlaySkinned.rootBone = sourceSkinned.rootBone;
            overlaySkinned.localBounds = sourceSkinned.localBounds;

            Material[] overlayMaterials = new Material[subMeshCount];
            for (int j = 0; j < subMeshCount; j++)
            {
                Material matInstance = new Material(_overlayMaterial);
                matInstance.SetFloat("_UseCleanVolume", 0f);
                overlayMaterials[j] = matInstance;
            }
            overlaySkinned.sharedMaterials = overlayMaterials;
        }
    }
}
