using UnityEngine;

public class Pillar : MonoBehaviour
{
    [SerializeField] private Light _light;

    public bool IsLit { get; private set; }

    private void Awake()
    {
        if (_light != null) _light.enabled = false;
    }

    public bool TryLight()
    {
        if (IsLit || !isActiveAndEnabled || _light == null) return false;

        IsLit = true;
        _light.gameObject.SetActive(true);
        _light.enabled = true;

        return true;
    }
}
