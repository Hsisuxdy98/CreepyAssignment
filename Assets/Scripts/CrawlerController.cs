using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class CrawlerController : MonoBehaviour
{
    [SerializeField] private InputActionAsset _inputAsset;
    [SerializeField] private Tilemap _level;

    [SerializeField] private float _moveDuration = 0.2f;
    [SerializeField] private float _turnDuration = 0.2f;

    [SerializeField] private Transform _cameraBobPivot;
    [SerializeField] private float _cameraBobHeight = 0.04f;
    [SerializeField] private float _wallBumpDuration = 0.18f;

    [SerializeField] private Pillar[] _pillarReferences = new Pillar[4];
    [SerializeField] private TMP_Text _pillarText;
    [SerializeField] private TMP_Text _winText;

    private readonly Dictionary<Vector3Int, Pillar> _pillars = new();
    private int _litCount;

    private CrawlerInput _input;
    private Action _nextAction;

    public CellMovement Movement { get; private set; }
    public bool HasWon { get; private set; }
    public bool IsRestarting { get; private set; }

    private void Awake()
    {
        _input = new CrawlerInput(_inputAsset);

        if (_winText != null) _winText.gameObject.SetActive(false);

        CellGrid grid = new(_level);
        foreach (Pillar pillar in _pillarReferences)
        {
            if (pillar == null) continue;

            Vector3Int cell = _level.WorldToCell(pillar.transform.position);
            _pillars.TryAdd(cell, pillar);
            grid.Block(cell);
        }

        Movement = new CellMovement(this, grid, _moveDuration, _turnDuration);
        Movement.SetCameraBob(_cameraBobPivot, _cameraBobHeight, _wallBumpDuration);
        Movement.Finished += FinishAction;
    }

    private void OnEnable()
    {
        Movement.Enable();
        if (enabled && !IsRestarting) _input.Enable();
    }

    private void OnDisable()
    {
        _nextAction = null;
        _input.Disable();
        Movement.Disable();
    }

    private void Update()
    {
        _pillarText.text = $"Pillars Lit: {_litCount}/{_pillars.Count}";

        if (IsRestarting) return;

        if (_input.ReadRestartInput())
        {
            Restart();
            return;
        }

        if (HasWon) return;

        if (_input.ReadMoveInput(Movement.IsActing, out int x, out int y))
            RequestAction(() => Movement.TryMove(x, y));

        int turnInput = _input.ReadTurnInput(Movement.IsActing);

        if (turnInput != 0) RequestAction(() => Movement.Turn(turnInput));

        if (!Movement.IsActing && _input.ReadInteractionInput()) TryLightPillar();
    }

    private void TryLightPillar()
    {
        if (!_pillars.TryGetValue(Movement.FrontCell, out Pillar pillar)) return;
        if (pillar == null || !pillar.TryLight()) return;

        _litCount++;

        if (_litCount >= _pillars.Count && _litCount == _pillars.Count) Win();
    }

    private void Win()
    {
        HasWon = true;
        _nextAction = null;
        Movement.Stop();

        EnemyController enemy = Movement.Grid.Pursuer;
        if (enemy != null) enemy.gameObject.SetActive(false);

        if (_winText == null) return;

        _winText.text = "You Won";
        _winText.gameObject.SetActive(true);
    }

    private void RequestAction(Action action)
    {
        if (Movement.IsActing) _nextAction = action;
        else action?.Invoke();
    }

    private void FinishAction()
    {
        Action action = _nextAction;
        _nextAction = null;

        if (!HasWon && !IsRestarting) action?.Invoke();
    }

    public void Restart()
    {
        if (IsRestarting) return;

        IsRestarting = true;
        _nextAction = null;
        _input.Disable();
        Movement.Stop();

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex, LoadSceneMode.Single);
    }
}
