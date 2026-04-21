using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GridSystem2 : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject prefab1x1;
    public GameObject prefab2x2;
    public GameObject prefab3x3;

    [Header("UI Buttons")]
    public Button button1x1;
    public Button button2x2;
    public Button button3x3;

    [Header("Grid")]
    public float gridSize = 1f;

    private GameObject currentPrefab;
    private int currentSize = 1;

    private GameObject ghostObject;

    private HashSet<Vector2Int> occupiedCells = new HashSet<Vector2Int>();

    private bool ignoreNextClick = false;

    void Start()
    {
        // Inicialización SIN usar Select (evita bugs de UI/input)
        currentPrefab = prefab1x1;
        currentSize = 1;

        CreateGhostObject();
        UpdateButtonSelection(button1x1);
    }

    void Update()
    {
        UpdateGhostPosition();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (ignoreNextClick)
            {
                ignoreNextClick = false;
                return;
            }

            if (EventSystem.current.IsPointerOverGameObject())
                return;

            PlaceObject();
        }
    }

    // =========================
    // SELECTORES (UI)
    // =========================

    public void Select1x1()
    {
        currentPrefab = prefab1x1;
        currentSize = 1;
        UpdateGhost();
        UpdateButtonSelection(button1x1);
        ignoreNextClick = true;
    }

    public void Select2x2()
    {
        currentPrefab = prefab2x2;
        currentSize = 2;
        UpdateGhost();
        UpdateButtonSelection(button2x2);
        ignoreNextClick = true;
    }

    public void Select3x3()
    {
        currentPrefab = prefab3x3;
        currentSize = 3;
        UpdateGhost();
        UpdateButtonSelection(button3x3);
        ignoreNextClick = true;
    }

    void UpdateButtonSelection(Button selected)
    {
        Color normalColor = Color.white;
        Color selectedColor = Color.green;

        button1x1.image.color = normalColor;
        button2x2.image.color = normalColor;
        button3x3.image.color = normalColor;

        if (selected != null)
            selected.image.color = selectedColor;
    }

    // =========================
    // GHOST
    // =========================

    void UpdateGhost()
    {
        if (ghostObject != null)
            Destroy(ghostObject);

        CreateGhostObject();
    }

    void CreateGhostObject()
    {
        if (currentPrefab == null)
            return;

        ghostObject = Instantiate(currentPrefab);

        Collider col = ghostObject.GetComponent<Collider>();
        if (col != null)
            col.enabled = false;

        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            Material mat = renderer.material;
            Color color = mat.color;
            color.a = 0.5f;
            mat.color = color;

            mat.SetFloat("_Mode", 2);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);

            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            mat.renderQueue = 3000;
        }
    }

    void SetGhostColor(Color color)
    {
        if (ghostObject == null) return;

        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            renderer.material.color = color;
        }
    }

    // =========================
    // GRID LOGIC
    // =========================

    Vector2Int WorldToGrid(Vector3 pos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(pos.x / gridSize),
            Mathf.RoundToInt(pos.z / gridSize)
        );
    }

    Vector3 GridToWorld(Vector2Int gridPos)
    {
        return new Vector3(
            gridPos.x * gridSize,
            0f,
            gridPos.y * gridSize
        );
    }

    bool CanPlace(Vector2Int origin, int size)
    {
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                Vector2Int cell = new Vector2Int(origin.x + x, origin.y + z);

                if (occupiedCells.Contains(cell))
                    return false;
            }
        }

        return true;
    }

    void OccupyCells(Vector2Int origin, int size)
    {
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                occupiedCells.Add(new Vector2Int(origin.x + x, origin.y + z));
            }
        }
    }

    // =========================
    // UPDATE GHOST POSITION
    // =========================

    void UpdateGhostPosition()
    {
        if (ghostObject == null)
            return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Vector3 point = hit.point;

            Vector2Int gridPos = WorldToGrid(point);
            Vector3 snappedPosition = GridToWorld(gridPos);

            ghostObject.transform.position = snappedPosition;

            if (CanPlace(gridPos, currentSize))
                SetGhostColor(new Color(1f, 1f, 1f, 0.5f));
            else
                SetGhostColor(Color.red);
        }
    }

    // =========================
    // PLACE OBJECT
    // =========================

    void PlaceObject()
    {
        if (ghostObject == null) return;

        Vector3 pos = ghostObject.transform.position;
        Vector2Int gridPos = WorldToGrid(pos);

        if (CanPlace(gridPos, currentSize))
        {
            Instantiate(currentPrefab, pos, Quaternion.identity);
            OccupyCells(gridPos, currentSize);
        }
    }
}