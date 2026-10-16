
using UnityEngine;
using UnityEngine.Tilemaps;

public class GroundPainter : MonoBehaviour
{
    [Header("What to paint")]
    [Tooltip("The tilemap that receives the tiles.")]
    [SerializeField] Tilemap targetTilemap;

    [Tooltip("Use the GrottoRuleTile.")]
    [SerializeField] TileBase groundTile;

    [Header("Where to paint (cell coordinates)")]
    [SerializeField] int firstColumn = -15;
    [SerializeField, Min(1)] int columns = 30;
    [SerializeField] int bottomRow = -6;

    [Header("Shape of the surface")]
    [SerializeField] int startHeight = -3;
    [SerializeField] int lowestSurface = -4;
    [SerializeField] int highestSurface = 0;

    [SerializeField, Min(1)] int minFlatRun = 2;
    [SerializeField, Min(1)] int maxFlatRun = 5;

    [Header("Pits")]
    [Range(0f, 1f)]
    [SerializeField] float pitChance = 0.25f;

    [SerializeField, Min(1)] int pitWidth = 2;

    [Header("Randomness")]
    [Tooltip("Same seed gives the same ground.")]
    [SerializeField] int seed = 462;

    void Reset()
    {
        targetTilemap = GetComponent<Tilemap>();
    }

    [ContextMenu("Paint Ground")]
    void PaintGround()
    {
        if (!IsReady()) return;

        RecordUndo("Paint Ground");
        ClearArea();

        Random.InitState(seed);

        int surface = Mathf.Clamp(
            startHeight, lowestSurface, highestSurface);

        int x = firstColumn;
        int lastColumn = firstColumn + columns - 1;

        while (x <= lastColumn)
        {
            int run = Random.Range(
                minFlatRun, maxFlatRun + 1);

            for (int i = 0; i < run && x <= lastColumn; i++)
            {
                FillColumn(x, surface);
                x++;
            }

            if (Random.value < pitChance &&
                x + pitWidth < lastColumn)
            {
                x += pitWidth;
            }

            surface += Random.Range(-1, 2);

            surface = Mathf.Clamp(
                surface, lowestSurface, highestSurface);
        }
    }

    [ContextMenu("Clear Ground")]
    void ClearGround()
    {
        if (!IsReady()) return;

        RecordUndo("Clear Ground");
        ClearArea();
    }

    void FillColumn(int x, int surfaceRow)
    {
        for (int y = bottomRow; y <= surfaceRow; y++)
        {
            targetTilemap.SetTile(
                new Vector3Int(x, y, 0),
                groundTile);
        }
    }

    void ClearArea()
    {
        for (int x = firstColumn;
             x < firstColumn + columns; x++)
        {
            for (int y = bottomRow;
                 y <= highestSurface; y++)
            {
                targetTilemap.SetTile(
                    new Vector3Int(x, y, 0),
                    null);
            }
        }
    }

    bool IsReady()
    {
        if (targetTilemap != null && groundTile != null)
            return true;

        Debug.LogWarning(
            "GroundPainter: fill in Target Tilemap and Ground Tile.",
            this);

        return false;
    }

    void RecordUndo(string actionName)
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCompleteObjectUndo(
            targetTilemap, actionName);
#endif
    }
}
