using System;
using System.Collections;
using UnityEngine;

public enum Direction
{
    North = 0,
    East = 1,
    South = 2,
    West = 3
}

public class CellMovement
{
    private static readonly Vector3Int[] ForwardDirections =
    {
        new(0, 1, 0),
        new(1, 0, 0),
        new(0, -1, 0),
        new(-1, 0, 0)
    };

    private readonly MonoBehaviour _owner;
    private readonly Transform _transform;
    private readonly float _moveDuration;
    private readonly float _turnDuration;

    private Transform _cameraBobPivot;
    private Vector3 _cameraRestLocalPosition;
    private float _cameraBobHeight;
    private float _wallBumpDuration;

    private Vector3Int? _reservedCell;
    private bool _isPlaced;
    private bool _isStopped;
    private Coroutine _routine;

    public CellGrid Grid { get; }
    public Vector3Int CurrentCell { get; private set; }
    public Direction CurrentDirection { get; private set; }
    public Vector3Int FrontCell => CurrentCell + GetForward(CurrentDirection);
    public bool IsActing { get; private set; }

    public event Action Finished;

    public CellMovement(MonoBehaviour owner, CellGrid grid, float moveDuration,
        float turnDuration, Direction direction = Direction.North)
    {
        _owner = owner;
        _transform = owner.transform;
        _moveDuration = moveDuration;
        _turnDuration = turnDuration;

        Grid = grid;
        CurrentDirection = direction;
    }

    public void SetCameraBob(Transform pivot, float height, float wallBumpDuration)
    {
        _cameraBobPivot = pivot;
        _cameraBobHeight = height;
        _wallBumpDuration = wallBumpDuration;

        if (pivot != null) _cameraRestLocalPosition = pivot.localPosition;
    }

    public static Vector3Int GetForward(Direction direction) => ForwardDirections[(int)direction];

    public void Enable()
    {
        if (_isPlaced) return;

        CurrentCell = Grid.Level.WorldToCell(_transform.position);
        _isPlaced = Grid.TryOccupy(CurrentCell);

        if (!_isPlaced)
        {
            _owner.enabled = false;
            return;
        }

        ResetPosition();
    }

    public void Disable()
    {
        if (!_isPlaced) return;

        _isPlaced = false;
        CancelAction();

        if (Grid != null) Grid.Vacate(CurrentCell);
    }

    public void Stop()
    {
        _isStopped = true;
        CancelAction();
    }

    private void CancelAction()
    {
        if (_routine != null) _owner.StopCoroutine(_routine);

        _routine = null;
        IsActing = false;

        if (Grid == null || Grid.Level == null) return;

        if (_reservedCell.HasValue) Grid.Vacate(_reservedCell.Value);
        _reservedCell = null;

        ResetPosition();
    }

    private void ResetPosition()
    {
        _transform.position = Grid.Level.GetCellCenterWorld(CurrentCell);
        _transform.rotation = Quaternion.Euler(0, (int)CurrentDirection * 90f, 0);

        if (_cameraBobPivot != null) _cameraBobPivot.localPosition = _cameraRestLocalPosition;
    }

    public void TryMove(int x, int y)
    {
        if (!_isPlaced || _isStopped || IsActing || Mathf.Abs(x) + Mathf.Abs(y) != 1) return;

        Vector3Int forward = GetForward(CurrentDirection);
        Vector3Int right = new Vector3Int(forward.y, -forward.x, 0);
        Vector3Int targetCell = CurrentCell + right * x + forward * y;

        if (!Grid.CanEnter(targetCell) || !Grid.TryOccupy(targetCell))
        {
            if (_wallBumpDuration > 0f) _routine = _owner.StartCoroutine(WallBumpRoutine(targetCell));
            return;
        }

        _reservedCell = targetCell;
        _routine = _owner.StartCoroutine(MoveRoutine(targetCell));
    }

    public void Turn(int direction)
    {
        if (!_isPlaced || _isStopped || IsActing || direction == 0) return;

        _routine = _owner.StartCoroutine(TurnRoutine(Mathf.Clamp(direction, -1, 1)));
    }

    private void FinishAction()
    {
        _routine = null;
        IsActing = false;
        Finished?.Invoke();
    }

    private IEnumerator MoveRoutine(Vector3Int targetCell)
    {
        IsActing = true;

        Vector3 previousPosition = _transform.position;
        Vector3 targetPosition = Grid.Level.GetCellCenterWorld(targetCell);

        float elapsedTime = 0f;

        while (elapsedTime < _moveDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / _moveDuration);

            _transform.position = Vector3.Lerp(previousPosition, targetPosition, t);

            if (_cameraBobPivot != null)
            {
                float dip = Mathf.Sin(Mathf.PI * t) * _cameraBobHeight;
                _cameraBobPivot.localPosition = _cameraRestLocalPosition - Vector3.up * dip;
            }

            yield return null;
        }

        Grid.Vacate(CurrentCell);
        _reservedCell = null;
        CurrentCell = targetCell;

        _transform.position = targetPosition;
        if (_cameraBobPivot != null) _cameraBobPivot.localPosition = _cameraRestLocalPosition;

        FinishAction();
    }

    private IEnumerator WallBumpRoutine(Vector3Int blockedCell)
    {
        IsActing = true;

        Vector3 start = _transform.position;
        Vector3 blockedCenter = Grid.Level.GetCellCenterWorld(blockedCell);
        Vector3 bumpEnd = Vector3.Lerp(start, blockedCenter, 1f / 3f);

        const float impactTime = 0.4f;
        float elapsed = 0f;

        while (elapsed < _wallBumpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _wallBumpDuration);

            float reach = t < impactTime
                ? Mathf.SmoothStep(0f, 1f, t / impactTime)
                : Mathf.SmoothStep(1f, 0f, (t - impactTime) / (1f - impactTime));

            _transform.position = Vector3.Lerp(start, bumpEnd, reach);
            yield return null;
        }

        _transform.position = start;
        FinishAction();
    }

    private IEnumerator TurnRoutine(int direction)
    {
        IsActing = true;

        float previousRotationY = _transform.rotation.eulerAngles.y;
        float targetRotationY = previousRotationY + direction * 90f;

        float elapsedTime = 0f;

        while (elapsedTime < _turnDuration)
        {
            elapsedTime += Time.deltaTime;
            float linearT = Mathf.Clamp01(elapsedTime / _turnDuration);

            float smoothT = Mathf.SmoothStep(0f, 1f, linearT);

            _transform.rotation = Quaternion.Euler(
                0, Mathf.Lerp(previousRotationY, targetRotationY, smoothT), 0);

            yield return null;
        }

        _transform.rotation = Quaternion.Euler(0, targetRotationY, 0);

        int targetDirection = ((int)CurrentDirection + direction + 4) % 4;
        CurrentDirection = (Direction)targetDirection;

        FinishAction();
    }
}
