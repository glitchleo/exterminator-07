using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MaintenanceTerminal : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float _interactBufferTime = 0.12f;

    [Header("Graybox Visual Feedback")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _idleColor = new Color(0.25f, 0.55f, 0.7f);
    [SerializeField] private Color _inRangeColor = new Color(0.35f, 0.85f, 1f);
    [SerializeField] private Color _activatedColor = Color.green;
    [SerializeField] private float _activationFlashDuration = 0.45f;

    // Guide 04 enemies can subscribe to respawn when #7 docks at any terminal
    public static event Action OnAnyTerminalRestored;
    public event Action OnTerminalActivated;

    private bool _playerInRange;
    private PlayerInputHandler _playerInput;
    private PlayerResources _playerResources;
    private PlayerCombatController _playerCombat;
    private PlayerCombatActions _playerActions;
    private Coroutine _flashRoutine;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        SetVisualColor(_idleColor);
    }

    private void OnValidate()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        if (!_playerInRange || _playerInput == null || _playerResources == null)
            return;

        if (!_playerInput.HasBufferedInteract(_interactBufferTime))
            return;

        // Avoid interrupting an active combat swing, dash, parry, or heal
        if ((_playerCombat != null && _playerCombat.IsAttacking) ||
            (_playerActions != null && _playerActions.IsBusy))
            return;

        _playerInput.ConsumeInteract();
        ActivateTerminal();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerResources resources))
            return;

        _playerInRange = true;
        _playerResources = resources;
        _playerInput = other.GetComponent<PlayerInputHandler>();
        _playerCombat = other.GetComponent<PlayerCombatController>();
        _playerActions = other.GetComponent<PlayerCombatActions>();

        SetVisualColor(_inRangeColor);
        Debug.Log("[MaintenanceTerminal] Press Interact (F / D-Pad Down) to restore Hull, Cores & Weapon Energy.");
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerResources resources) || resources != _playerResources)
            return;

        _playerInRange = false;
        _playerInput = null;
        _playerResources = null;
        _playerCombat = null;
        _playerActions = null;

        SetVisualColor(_idleColor);
    }

    private void ActivateTerminal()
    {
        _playerResources.RestoreAllAtCheckpoint();
        Debug.Log("[MaintenanceTerminal] Systems restored — Hull HP, Repair Cores, and Weapon Energy at 100%.");

        OnTerminalActivated?.Invoke();
        OnAnyTerminalRestored?.Invoke();

        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
        }

        _flashRoutine = StartCoroutine(ActivationFlashRoutine());
    }

    private IEnumerator ActivationFlashRoutine()
    {
        SetVisualColor(_activatedColor);
        yield return new WaitForSeconds(_activationFlashDuration);
        SetVisualColor(_playerInRange ? _inRangeColor : _idleColor);
        _flashRoutine = null;
    }

    private void SetVisualColor(Color color)
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = color;
        }
    }
}