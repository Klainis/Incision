using System.Collections.Generic;
using Incision.Arcana;
using Incision.Interfaces;
using Incision.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

public class DeckUI : MonoBehaviour
{
    [SerializeField] private CardHand _hand;

    [Header("Deck Panel")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _deckListRoot;
    [SerializeField] private Transform _handListRoot;
    [SerializeField] private DeckCardItem _itemPrefab;
    [SerializeField] private GameObject _arcanaPanel;
    [SerializeField] private Transform _arcanaListRoot;
    [SerializeField] private GameObject _arcanaItemPrefab;
    [SerializeField] private InputActionReference _toggleAction; // Button, ����� ����������� � ������� ui �����

    private readonly List<DeckCardItem> _deckItems = new List<DeckCardItem>();
    private readonly List<DeckCardItem> _handItems = new List<DeckCardItem>();
    private readonly List<GameObject> _arcanaItems = new List<GameObject>();

    [Inject] private CursorManager _cursorManager;
    [Inject] private PauseManager _pauseManager;

    [Inject] private ArcanaRewardController _arcanaReward;
    private ArcanaLoadout _arcanaLoadout;
    private IEventBus _eventBus;

    [Inject]
    private void InitializeArcana(ArcanaLoadout arcanaLoadout, IEventBus eventBus)
    {
        _arcanaLoadout = arcanaLoadout;
        _eventBus = eventBus;
        _eventBus.Subscribe<ArcanaLoadoutChanged>(OnArcanaLoadoutChanged);
    }

    private void OnDestroy()
    {
        _eventBus?.Unsubscribe<ArcanaLoadoutChanged>(OnArcanaLoadoutChanged);
    }
    
    private void Awake()
    {
        if (_hand == null)
        {
            _hand = FindAnyObjectByType<CardHand>();
        }
    }

    private void OnEnable()
    {
        _hand.HandChanged += Refresh;

        if (_toggleAction == null) return;
        
        _toggleAction.action.Enable();
        _toggleAction.action.performed += OnToggle;
    }

    private void OnDisable()
    {
        _hand.HandChanged -= Refresh;

        if (_toggleAction != null)
            _toggleAction.action.performed -= OnToggle;
    }

    private void Start()
    {
        if (_panel != null) _panel.SetActive(false);
        // if (_arcanaPanel != null) _arcanaPanel.SetActive(false);
        // if (_arcanaListRoot != null) _arcanaListRoot.gameObject.SetActive(false);
        Refresh();
    }

    private void OnToggle(InputAction.CallbackContext _)
    {
        if (_panel == null || _arcanaReward?.IsOpen == true) return;

        _panel.SetActive(!_panel.activeSelf);
        // if (_arcanaPanel != null) _arcanaPanel.SetActive(_panel.activeSelf);

        switch (_panel.activeSelf)
        {
            case true:
                RebuildList();
                RebuildArcanaList();
                _cursorManager.ShowCursor();
                _pauseManager.Pause();
                break;
            case false:
                _cursorManager.HideCursor();
                _pauseManager.Resume();
                break;
        }
    }

    public void BackFromMenu() // Legacy for button
    {
        if (_panel == null || _arcanaReward?.IsOpen == true) return;

        _panel.SetActive(!_panel.activeSelf);
        // if (_arcanaPanel != null) _arcanaPanel.SetActive(_panel.activeSelf);

        switch (_panel.activeSelf)
        {
            case true:
                RebuildList();
                RebuildArcanaList();
                _cursorManager.ShowCursor();
                _pauseManager.Pause();
                break;
            case false:
                _cursorManager.HideCursor();
                _pauseManager.Resume();
                break;
        }
    }

    private void Refresh()
    {
        if (_panel != null && _panel.activeSelf)
            RebuildList();
    }

    private void OnArcanaLoadoutChanged(ArcanaLoadoutChanged evt)
    {
        if (isActiveAndEnabled && _panel != null && _panel.activeSelf)
            RebuildArcanaList();
    }

    private void RebuildArcanaList()
    {
        if (_arcanaLoadout == null || _arcanaListRoot == null || _arcanaItemPrefab == null)
            return;

        int count = 0;
        foreach (var slot in _arcanaLoadout.Slots)
        {
            var definition = slot.Definition;
            if (definition == null)
                continue;

            if (count >= _arcanaItems.Count)
                _arcanaItems.Add(Instantiate(_arcanaItemPrefab, _arcanaListRoot));

            var item = _arcanaItems[count++];
            SetArcanaSprite(item.transform.Find("DeackArcanaIcon").GetComponent<Image>(), definition.Icon);
            SetArcanaSprite(item.transform.Find("DeckArcanaFront").GetComponent<Image>(), definition.DeckRarityFront);
            item.transform.Find("DeckArcanaName").GetComponent<TMP_Text>().text = definition.DisplayName;
            item.transform.Find("DeckArcanaRarity").GetComponent<TMP_Text>().text = definition.Rarity.ToString();
            item.SetActive(true);
        }

        for (int i = count; i < _arcanaItems.Count; i++)
            _arcanaItems[i].SetActive(false);
    }

    private static void SetArcanaSprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    private void RebuildList()
    {
        int order = 0;

        foreach (CardInstance card in _hand.Hand)
        {
            if (order >= _handItems.Count)
                _handItems.Add(Instantiate(_itemPrefab, _handListRoot));

            _handItems[order].gameObject.SetActive(true);
            _handItems[order].Set(card, order + 1);
            order++;
        }

        order = 0;

        foreach (CardInstance card in _hand.Deck)
        {
            if (order >= _deckItems.Count)
                _deckItems.Add(Instantiate(_itemPrefab, _deckListRoot));

            _deckItems[order].gameObject.SetActive(true);
            _deckItems[order].Set(card, order + 1);
            order++;
        }

        for (int i = order; i < _deckItems.Count; i++)
            _deckItems[i].gameObject.SetActive(false);
    }
}
