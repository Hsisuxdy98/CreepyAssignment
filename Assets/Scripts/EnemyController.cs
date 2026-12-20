using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class EnemyController : MonoBehaviour
{
    [SerializeField] private CrawlerController _target;
    [SerializeField] private Direction _startDirection;

    [SerializeField] private float _moveDuration = 0.45f;
    [SerializeField] private float _turnDuration = 0.2f;

    [SerializeField] private Animator _animator;
    [SerializeField] private AnimationClip _walkClip;
    [SerializeField] private float _walkSpeed = 1f;

    [SerializeField] private AudioSource _ambientSource;

    private readonly Queue<(Vector3Int cell, Direction firstDirection)> _cells = new();
    private readonly HashSet<Vector3Int> _visited = new();

    private CellMovement _movement;
    private float _nextSearchTime;

    private PlayableGraph _walkGraph;
    private AnimationClipPlayable _walkPlayable;
    private double _walkTime;
    private bool _applyRootMotion;
    private bool _fireEvents;

    private void Start()
    {
        if (_target == null)
        {
            enabled = false;
            return;
        }

        _movement = new CellMovement(this, _target.Movement.Grid,
            _moveDuration, _turnDuration, _startDirection);

        RegisterEnemy();
    }

    private void OnEnable()
    {
        if (_movement != null) RegisterEnemy();
    }

    private void RegisterEnemy()
    {
        if (_target.HasWon)
        {
            gameObject.SetActive(false);
            return;
        }

        CellGrid grid = _movement.Grid;

        if (grid.Pursuer != null && grid.Pursuer != this)
        {
            enabled = false;
            return;
        }

        _movement.Enable();
        if (!enabled) return;

        grid.Pursuer = this;
        _nextSearchTime = 0f;

        PlayAmbience();
        InitializeWalk();
    }

    private void OnDisable()
    {
        if (_ambientSource != null) _ambientSource.Stop();
        ReleaseWalk();

        if (_movement == null) return;

        CellGrid grid = _movement.Grid;
        if (grid.Pursuer == this) grid.Pursuer = null;

        _movement.Disable();
    }

    private void PlayAmbience()
    {
        if (_ambientSource == null) return;

        _ambientSource.loop = true;
        _ambientSource.spatialBlend = 1f;
        _ambientSource.spread = 0f;
        _ambientSource.panStereo = 0f;
        _ambientSource.dopplerLevel = 0f;
        _ambientSource.rolloffMode = AudioRolloffMode.Logarithmic;

        if (_ambientSource.clip != null && !_ambientSource.isPlaying) _ambientSource.Play();
    }

    private void Update()
    {
        if (_movement == null || _movement.IsActing) return;
        if (_target == null || !_target.isActiveAndEnabled || _target.HasWon || _target.IsRestarting) return;

        Vector3Int targetCell = _target.Movement.CurrentCell;

        if (_movement.FrontCell == targetCell)
        {
            _target.Restart();
            return;
        }

        if (Time.time < _nextSearchTime) return;

        if (!TryFindDirection(targetCell, out Direction direction))
        {
            _nextSearchTime = Time.time + 0.25f;
            return;
        }

        int turn = ((int)direction - (int)_movement.CurrentDirection + 4) % 4;

        if (turn == 0) _movement.TryMove(0, 1);
        else _movement.Turn(turn == 3 ? -1 : 1);
    }

    private bool TryFindDirection(Vector3Int targetCell, out Direction direction)
    {
        Vector3Int start = _movement.CurrentCell;

        _cells.Clear();
        _visited.Clear();

        _cells.Enqueue((start, _movement.CurrentDirection));
        _visited.Add(start);

        while (_cells.Count > 0)
        {
            (Vector3Int cell, Direction firstDirection) = _cells.Dequeue();

            for (int i = 0; i < 4; i++)
            {
                Direction step = (Direction)i;
                Vector3Int nextCell = cell + CellMovement.GetForward(step);

                if (!_visited.Add(nextCell)) continue;

                direction = cell == start ? step : firstDirection;

                if (nextCell == targetCell) return true;
                if (!_movement.Grid.CanEnter(nextCell)) continue;

                _cells.Enqueue((nextCell, direction));
            }
        }

        direction = _movement.CurrentDirection;
        return false;
    }

    private void InitializeWalk()
    {
        if (_animator == null || _walkClip == null || _walkClip.length <= 0f) return;

        _applyRootMotion = _animator.applyRootMotion;
        _fireEvents = _animator.fireEvents;
        _animator.applyRootMotion = false;
        _animator.fireEvents = false;

        _walkGraph = PlayableGraph.Create("Enemy Walk");
        _walkGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        _walkPlayable = AnimationClipPlayable.Create(_walkGraph, _walkClip);

        AnimationPlayableOutput output = AnimationPlayableOutput.Create(_walkGraph, "Walk", _animator);
        output.SetSourcePlayable(_walkPlayable);

        _walkTime = 0d;
        _walkGraph.Play();
        _walkGraph.Evaluate(0f);
    }

    private void LateUpdate()
    {
        if (!_walkGraph.IsValid() || !_movement.IsActing) return;
        if (_animator == null || !_animator.isActiveAndEnabled) return;
        if (_walkSpeed <= 0f || Time.deltaTime <= 0f) return;

        _walkTime = (_walkTime + Time.deltaTime * _walkSpeed) % _walkClip.length;
        _walkPlayable.SetTime(_walkTime);
        _walkGraph.Evaluate(0f);
    }

    private void ReleaseWalk()
    {
        if (!_walkGraph.IsValid()) return;

        _walkGraph.Destroy();

        if (_animator == null) return;

        _animator.applyRootMotion = _applyRootMotion;
        _animator.fireEvents = _fireEvents;
    }
}
