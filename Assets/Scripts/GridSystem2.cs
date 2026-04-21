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
    private bool canClick = false;

    void Start()
    {
        // 🚫 Nada seleccionado al iniciar
        BuildManager.CurrentMode = BuildMode.None;

        currentPrefab = prefab1x1;
        currentSize = 1;

        CreateGhostObject();

        // Ocultar ghost
        if (ghostObject != null)
            ghostObject.SetActive(false);

        // Quitar selección visual
        ClearButtonSelection();
    }

    void Update()
    {
        // 🔥 SOLO FUNCIONA EN MODO BLOCK
        if (BuildManager.CurrentMode != BuildMode.Block)
        {
            if (ghostObject != null)
                ghostObject.SetActive(false);
            return;
        }
        else
        {
            if (ghostObject != null)
                ghostObject.SetActive(true);
        }

        UpdateGhostPosition();

        if (Mouse.current == null)
            return;

        if (!canClick)
        {
            if (!Mouse.current.leftButton.isPressed)
                canClick = true;

            return;
        }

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
    
    
    void ClearButtonSelection()
    {
        if (button1x1 != null) button1x1.image.color = Color.white;
        if (button2x2 != null) button2x2.image.color = Color.white;
        if (button3x3 != null) button3x3.image.color = Color.white;
    }

    // =========================
    // SELECTORES
    // =========================

    public void Select1x1()
    {
        BuildManager.CurrentMode = BuildMode.Block;

        currentPrefab = prefab1x1;
        currentSize = 1;
        UpdateGhost();
        UpdateButtonSelection(button1x1);
        ignoreNextClick = true;
    }

    public void Select2x2()
    {
        BuildManager.CurrentMode = BuildMode.Block;

        currentPrefab = prefab2x2;
        currentSize = 2;
        UpdateGhost();
        UpdateButtonSelection(button2x2);
        ignoreNextClick = true;
    }

    public void Select3x3()
    {
        BuildManager.CurrentMode = BuildMode.Block;

        currentPrefab = prefab3x3;
        currentSize = 3;
        UpdateGhost();
        UpdateButtonSelection(button3x3);
        ignoreNextClick = true;
    }

    void UpdateButtonSelection(Button selected)
    {
        Color normal = Color.white;
        Color selectedColor = Color.green;

        button1x1.image.color = normal;
        button2x2.image.color = normal;
        button3x3.image.color = normal;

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

        foreach (Renderer r in renderers)
        {
            Color c = r.material.color;
            c.a = 0.5f;
            r.material.color = c;
        }
    }

    void SetGhostColor(Color color)
    {
        if (ghostObject == null) return;

        foreach (var r in ghostObject.GetComponentsInChildren<Renderer>())
        {
            r.material.color = color;
        }
    }

    // =========================
    // GRID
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
        return new Vector3(gridPos.x * gridSize, 0, gridPos.y * gridSize);
    }

    bool CanPlace(Vector2Int origin, int size)
    {
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                if (occupiedCells.Contains(new Vector2Int(origin.x + x, origin.y + z)))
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

    void UpdateGhostPosition()
    {
        if (ghostObject == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Vector2Int gridPos = WorldToGrid(hit.point);
            Vector3 pos = GridToWorld(gridPos);

            ghostObject.transform.position = pos;

            if (CanPlace(gridPos, currentSize))
                SetGhostColor(new Color(1, 1, 1, 0.5f));
            else
                SetGhostColor(Color.red);
        }
    }

    void PlaceObject()
    {
        Vector3 pos = ghostObject.transform.position;
        Vector2Int gridPos = WorldToGrid(pos);

        if (CanPlace(gridPos, currentSize))
        {
            Instantiate(currentPrefab, pos, Quaternion.identity);
            OccupyCells(gridPos, currentSize);
        }
    }
}