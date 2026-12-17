using UnityEngine;
using UnityEngine.Rendering;

public class TongueDirtCleaner : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer _skinnedMeshRenderer;
    [SerializeField] private JiggleBonesFromCamera _jiggleBones;
    [SerializeField] private ComputeShader _cleanCompute;
    [SerializeField] private CleanSectionsTracker _sectionsTracker;
    [SerializeField] private GameObject _targetObject;
    [SerializeField] private float _cleanRadius = 1.2f;
    [SerializeField] private float _cleanStrength = 0.35f;
    [SerializeField] private float _strokeSpacing = 0.1f;
    [SerializeField] private Vector3 _volumeMin = new Vector3(-20f, -10f, -20f);
    [SerializeField] private Vector3 _volumeSize = new Vector3(40f, 40f, 40f);
    [SerializeField] private int _volumeResolution = 256;

    private Transform _lastBone;
    private RenderTexture _cleanVolume;
    private Vector3 _lastStrokePosition;
    private int _kernelIndex;

    private static readonly int CleanVolumeId = Shader.PropertyToID("_CleanVolume");
    private static readonly int CleanVolumeMinId = Shader.PropertyToID("_CleanVolumeMin");
    private static readonly int CleanVolumeSizeId = Shader.PropertyToID("_CleanVolumeSize");

    private void Awake()
    {
        Renderer[] renderers = _targetObject.GetComponentsInChildren<Renderer>();
        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }
        _volumeMin = combinedBounds.min;
        _volumeSize = combinedBounds.size;

        _volumeResolution = Mathf.Clamp(_volumeResolution, 16, 256);
        Transform[] bones = _skinnedMeshRenderer.bones;
        _lastBone = bones[bones.Length - 1];
        _lastStrokePosition = _lastBone.position;

        _cleanVolume = new RenderTexture(_volumeResolution, _volumeResolution, 0, RenderTextureFormat.RHalf)
        {
            dimension = TextureDimension.Tex3D,
            volumeDepth = _volumeResolution,
            enableRandomWrite = true,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        _cleanVolume.Create();

        _kernelIndex = _cleanCompute.FindKernel("CSMain");
        Shader.SetGlobalTexture(CleanVolumeId, _cleanVolume);
        Shader.SetGlobalVector(CleanVolumeMinId, _volumeMin);
        Shader.SetGlobalVector(CleanVolumeSizeId, _volumeSize);
    }

    private void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            _cleanVolume.Release();
            _cleanVolume.Create();
            Shader.SetGlobalTexture(CleanVolumeId, _cleanVolume);
            _sectionsTracker.ResetSections();
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            _cleanCompute.SetTexture(_kernelIndex, CleanVolumeId, _cleanVolume);
            _cleanCompute.SetVector("_VolumeMin", _volumeMin);
            _cleanCompute.SetVector("_VolumeSize", _volumeSize);
            _cleanCompute.SetVector("_StrokePos", _volumeMin + _volumeSize * 0.5f);
            _cleanCompute.SetFloat("_StrokeRadius", 99999f);
            _cleanCompute.SetFloat("_CleanStrength", 1f);
            _cleanCompute.SetInts("_VolumeResolution", _volumeResolution, _volumeResolution, _volumeResolution);
            int allGroups = Mathf.CeilToInt(_volumeResolution / 8f);
            _cleanCompute.Dispatch(_kernelIndex, allGroups, allGroups, allGroups);
        }

        if (!_jiggleBones.IsTouchingObject)
        {
            return;
        }

        Vector3 currentPosition = _lastBone.position;
        if (Vector3.Distance(currentPosition, _lastStrokePosition) < _strokeSpacing)
        {
            return;
        }

        _lastStrokePosition = currentPosition;

        bool isLmb = Input.GetMouseButton(0);
        float activeRadius = isLmb ? _cleanRadius * 1.8f : _cleanRadius;
        float activeStrength = isLmb ? _cleanStrength * 0.5f : _cleanStrength;

        _cleanCompute.SetTexture(_kernelIndex, CleanVolumeId, _cleanVolume);
        _cleanCompute.SetVector("_VolumeMin", _volumeMin);
        _cleanCompute.SetVector("_VolumeSize", _volumeSize);
        _cleanCompute.SetVector("_StrokePos", currentPosition);
        _cleanCompute.SetFloat("_StrokeRadius", activeRadius);
        _cleanCompute.SetFloat("_CleanStrength", activeStrength);
        _cleanCompute.SetInts("_VolumeResolution", _volumeResolution, _volumeResolution, _volumeResolution);

        int groups = Mathf.CeilToInt(_volumeResolution / 8f);
        _cleanCompute.Dispatch(_kernelIndex, groups, groups, groups);
        _sectionsTracker.MarkCleaned(currentPosition);
    }

    private void OnDestroy()
    {
        _cleanVolume.Release();
    }
}
