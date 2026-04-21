using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WallBuilder : MonoBehaviour
{
    public GameObject wallSegmentPrefab;
    public GameObject doorSegmentPrefab;

    public Button wallButton;
    public Button doorButton;

    public float gridSize = 1f;

    private enum BuildState { Idle, Drawing }
    private enum LocalMode { Wall, Door }

    private BuildState currentState = BuildState.Idle;
    private LocalMode currentMode = LocalMode.Wall;

    private Vector2Int startGridPos;
    private Vector2Int currentGridPos;

    private List<GameObject> ghostSegments = new List<GameObject>();

    void Start()
    {
        currentState = BuildState.Idle;
        ClearGhost();
        ClearButtonSelection();
    }

    void Update()
    {
        if (BuildManager.CurrentMode != BuildMode.Wall &&
            BuildManager.CurrentMode != BuildMode.Door)
        {
            ClearGhost();
            return;
        }

        if (Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current.IsPointerOverGameObject())
                return;

            HandleClick();
        }

        if (currentState == BuildState.Drawing && currentMode == LocalMode.Wall)
        {
            UpdateCurrentPosition();
            UpdateGhost();
        }
    }

    // =========================
    // UI
    // =========================

    public void SelectWall()
    {
        BuildManager.CurrentMode = BuildMode.Wall;

        currentMode = LocalMode.Wall;
        currentState = BuildState.Idle;
        ClearGhost();
        UpdateButtonSelection(wallButton);
    }

    public void SelectDoor()
    {
        BuildManager.CurrentMode = BuildMode.Door;

        currentMode = LocalMode.Door;
        currentState = BuildState.Idle;
        ClearGhost();
        UpdateButtonSelection(doorButton);
    }

    void UpdateButtonSelection(Button selected)
    {
        Color normal = Color.white;
        Color selectedColor = Color.green;

        if (wallButton != null) wallButton.image.color = normal;
        if (doorButton != null) doorButton.image.color = normal;

        if (selected != null)
            selected.image.color = selectedColor;
    }

    void ClearButtonSelection()
    {
        if (wallButton != null) wallButton.image.color = Color.white;
        if (doorButton != null) doorButton.image.color = Color.white;
    }

    // =========================
    // INPUT
    // =========================

    void HandleClick()
    {
        if (currentMode == LocalMode.Door)
        {
            Debug.Log("Modo Door (pendiente)");
            return;
        }

        if (currentState == BuildState.Idle)
        {
            startGridPos = GetMouseGridPosition();
            currentState = BuildState.Drawing;
        }
        else
        {
            PlaceWall();
            ClearGhost();
            currentState = BuildState.Idle;
        }
    }

    // =========================
    // GRID
    // =========================

    Vector2Int GetMouseGridPosition()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            return new Vector2Int(
                Mathf.RoundToInt(hit.point.x / gridSize),
                Mathf.RoundToInt(hit.point.z / gridSize)
            );
        }

        return Vector2Int.zero;
    }

    Vector3 GridToWorld(Vector2Int pos)
    {
        return new Vector3(pos.x * gridSize, 0, pos.y * gridSize);
    }

    // =========================
    // ROTATION LOGIC
    // =========================

    Quaternion GetRotation(Vector2Int start, Vector2Int end)
    {
        int dx = end.x - start.x;
        int dz = end.y - start.y;

        // Horizontal
        if (Mathf.Abs(dx) > Mathf.Abs(dz))
            return Quaternion.Euler(0, 0, 0);

        // Vertical
        return Quaternion.Euler(0, 90, 0);
    }

    // =========================
    // GHOST
    // =========================

    void UpdateGhost()
    {
        ClearGhost();

        var positions = GetLine(startGridPos, currentGridPos);
        Quaternion rot = GetRotation(startGridPos, currentGridPos);

        foreach (var pos in positions)
        {
            var g = Instantiate(wallSegmentPrefab, GridToWorld(pos), rot);

            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                Color c = r.material.color;
                c.a = 0.5f;
                r.material.color = c;
            }

            ghostSegments.Add(g);
        }
    }

    void ClearGhost()
    {
        foreach (var g in ghostSegments)
            Destroy(g);

        ghostSegments.Clear();
    }

    void UpdateCurrentPosition()
    {
        currentGridPos = GetMouseGridPosition();
    }

    // =========================
    // BUILD
    // =========================

    void PlaceWall()
    {
        var positions = GetLine(startGridPos, currentGridPos);
        Quaternion rot = GetRotation(startGridPos, currentGridPos);

        foreach (var pos in positions)
        {
            Instantiate(wallSegmentPrefab, GridToWorld(pos), rot);
        }
    }

    // =========================
    // LINE
    // =========================

    List<Vector2Int> GetLine(Vector2Int start, Vector2Int end)
    {
        List<Vector2Int> result = new List<Vector2Int>();

        int dx = end.x - start.x;
        int dz = end.y - start.y;

        if (Mathf.Abs(dx) > Mathf.Abs(dz))
        {
            int step = dx > 0 ? 1 : -1;
            for (int x = start.x; x != end.x + step; x += step)
                result.Add(new Vector2Int(x, start.y));
        }
        else
        {
            int step = dz > 0 ? 1 : -1;
            for (int z = start.y; z != end.y + step; z += step)
                result.Add(new Vector2Int(start.x, z));
        }

        return result;
    }
}