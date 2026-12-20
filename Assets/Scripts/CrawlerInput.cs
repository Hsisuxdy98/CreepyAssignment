using UnityEngine;
using UnityEngine.InputSystem;

public class CrawlerInput
{
    private readonly InputActionMap _actionMap;
    private readonly InputAction _moveAction;
    private readonly InputAction _turnAction;
    private readonly InputAction _interactAction;
    private readonly InputAction _restartAction;

    public CrawlerInput(InputActionAsset inputAsset)
    {
        _actionMap = inputAsset.FindActionMap("Crawler", true);

        _moveAction = _actionMap.FindAction("Move", true);
        _turnAction = _actionMap.FindAction("Turn", true);
        _interactAction = _actionMap.FindAction("Interact", true);
        _restartAction = _actionMap.FindAction("Restart");
    }

    public void Enable() => _actionMap.Enable();

    public void Disable() => _actionMap.Disable();

    public bool ReadMoveInput(bool isActing, out int x, out int y)
    {
        Vector2 rawInput = _moveAction.ReadValue<Vector2>();

        x = Mathf.RoundToInt(rawInput.x);
        y = Mathf.RoundToInt(rawInput.y);

        if (isActing && !_moveAction.WasPerformedThisFrame()) return false;

        return Mathf.Abs(x) + Mathf.Abs(y) == 1;
    }

    public int ReadTurnInput(bool isActing)
    {
        if (isActing && !_turnAction.WasPerformedThisFrame()) return 0;

        return Mathf.RoundToInt(_turnAction.ReadValue<float>());
    }

    public bool ReadRestartInput() => _restartAction != null && _restartAction.WasPressedThisFrame();

    public bool ReadInteractionInput() => _interactAction.WasPressedThisFrame();
}
