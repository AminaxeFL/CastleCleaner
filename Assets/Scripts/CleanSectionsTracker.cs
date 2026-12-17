using UnityEngine;

public class CleanSectionsTracker : MonoBehaviour
{
    [SerializeField] private GameObject _targetObject;
    [SerializeField] private int _gridX = 10;
    [SerializeField] private int _gridY = 2;
    [SerializeField] private int _gridZ = 10;

    private Vector3 _volumeMin;
    private Vector3 _volumeSize;
    private bool[] _cleanedSections;
    private bool[] _validSections;
    public int CleanedCount { get; private set; }
    public int TotalSections { get; private set; }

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

        int totalCells = _gridX * _gridY * _gridZ;
        _cleanedSections = new bool[totalCells];
        _validSections = new bool[totalCells];

        Vector3 cellSize = new Vector3(_volumeSize.x / _gridX, _volumeSize.y / _gridY, _volumeSize.z / _gridZ);
        for (int z = 0; z < _gridZ; z++)
        {
            for (int y = 0; y < _gridY; y++)
            {
                for (int x = 0; x < _gridX; x++)
                {
                    int index = x + y * _gridX + z * _gridX * _gridY;
                    Vector3 center = _volumeMin + new Vector3((x + 0.5f) * cellSize.x, (y + 0.5f) * cellSize.y, (z + 0.5f) * cellSize.z);
                    if (Physics.CheckBox(center, cellSize * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    {
                        _validSections[index] = true;
                        TotalSections++;
                    }
                }
            }
        }
    }

    public void MarkCleaned(Vector3 worldPos)
    {
        Vector3 normalized = new Vector3(
            (worldPos.x - _volumeMin.x) / _volumeSize.x,
            (worldPos.y - _volumeMin.y) / _volumeSize.y,
            (worldPos.z - _volumeMin.z) / _volumeSize.z
        );

        int x = Mathf.Clamp(Mathf.FloorToInt(normalized.x * _gridX), 0, _gridX - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(normalized.y * _gridY), 0, _gridY - 1);
        int z = Mathf.Clamp(Mathf.FloorToInt(normalized.z * _gridZ), 0, _gridZ - 1);

        int index = x + y * _gridX + z * _gridX * _gridY;
        if (_validSections[index] && !_cleanedSections[index])
        {
            _cleanedSections[index] = true;
            CleanedCount++;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            MarkAllCleaned();
        }
    }

    public void MarkAllCleaned()
    {
        for (int i = 0; i < _cleanedSections.Length; i++)
        {
            if (_validSections[i])
            {
                _cleanedSections[i] = true;
            }
        }
        CleanedCount = TotalSections;
    }

    public void ResetSections()
    {
        for (int i = 0; i < _cleanedSections.Length; i++)
        {
            _cleanedSections[i] = false;
        }
        CleanedCount = 0;
    }

    private float _displayProgress;

    private void OnGUI()
    {
        float width = 420f;
        float height = 28f;
        float x = (Screen.width - width) * 0.5f;
        float y = 24f;
        float targetProgress = TotalSections > 0 ? (float)CleanedCount / TotalSections : 0f;
        _displayProgress = Mathf.Lerp(_displayProgress, targetProgress, Time.deltaTime * 10f);

        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(x - 3f, y - 3f, width + 6f, height + 6f), Texture2D.whiteTexture);

        GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);

        GUI.color = Color.Lerp(new Color(0.2f, 0.85f, 0.35f), new Color(0.1f, 1f, 0.65f), _displayProgress);
        GUI.DrawTexture(new Rect(x + 2f, y + 2f, (width - 4f) * _displayProgress, height - 4f), Texture2D.whiteTexture);

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            fontStyle = FontStyle.Bold
        };

        int percent = Mathf.RoundToInt(targetProgress * 100f);
        string text = $"CLEANED: {percent}% ({CleanedCount} / {TotalSections})";

        GUI.color = Color.black;
        GUI.Label(new Rect(x + 1f, y + 1f, width, height), text, labelStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, width, height), text, labelStyle);
    }

    private void OnDrawGizmos()
    {
        if (_cleanedSections == null || _validSections == null || _cleanedSections.Length != _gridX * _gridY * _gridZ)
        {
            return;
        }

        Vector3 cellSize = new Vector3(
            _volumeSize.x / _gridX,
            _volumeSize.y / _gridY,
            _volumeSize.z / _gridZ
        );

        for (int z = 0; z < _gridZ; z++)
        {
            for (int y = 0; y < _gridY; y++)
            {
                for (int x = 0; x < _gridX; x++)
                {
                    int index = x + y * _gridX + z * _gridX * _gridY;
                    if (!_validSections[index])
                    {
                        continue;
                    }
                    Gizmos.color = _cleanedSections[index] ? Color.green : Color.red;
                    Vector3 center = _volumeMin + new Vector3((x + 0.5f) * cellSize.x, (y + 0.5f) * cellSize.y, (z + 0.5f) * cellSize.z);
                    Gizmos.DrawWireCube(center, cellSize * 0.95f);
                }
            }
        }
    }
}
