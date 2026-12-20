using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class CellGrid
{
    private readonly HashSet<Vector3Int> _occupiedCells = new();
    private readonly HashSet<Vector3Int> _blockedCells = new();

    public Tilemap Level { get; }
    public EnemyController Pursuer { get; internal set; }

    public CellGrid(Tilemap level)
    {
        Level = level;
    }

    public bool CanEnter(Vector3Int cell) =>
        Level.HasTile(cell) && !_occupiedCells.Contains(cell) && !_blockedCells.Contains(cell);

    public bool TryOccupy(Vector3Int cell) => _occupiedCells.Add(cell);

    public void Vacate(Vector3Int cell) => _occupiedCells.Remove(cell);

    public void Block(Vector3Int cell) => _blockedCells.Add(cell);
}
