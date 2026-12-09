using System.Collections.Generic;
using Incision.Interfaces;
using Incision.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Incision.Arcana
{
    public sealed class ArcanaRewardView : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private GridLayoutGroup _cards;
        [SerializeField] private ArcanaChoiceItem _itemPrefab;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private Button _decline;

        private readonly List<ArcanaChoiceItem> _items = new();
        private ArcanaRewardController _reward;
        private ArcanaLoadout _loadout;
        private PauseManager _pause;
        private IEventBus _events;
        private Vector2 _cellSize;
        private bool _visible;
        private bool _pausedByView;
        private bool _previousCursorVisibility;
        private CursorLockMode _previousCursorLock;

        [Inject]
        private void Initialize(
            ArcanaRewardController reward, ArcanaLoadout loadout, PauseManager pause, IEventBus events)
        {
            _reward = reward;
            _loadout = loadout;
            _pause = pause;
            _events = events;
            _cellSize = _cards.cellSize;
            _decline.onClick.AddListener(_reward.Decline);
            _events.Subscribe<ArcanaRewardChanged>(OnRewardChanged);
            Refresh();
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<ArcanaRewardChanged>(OnRewardChanged);
            if (_decline != null && _reward != null)
                _decline.onClick.RemoveListener(_reward.Decline);
            SetModalVisibility(false);
        }

        private void OnRewardChanged(ArcanaRewardChanged evt) => Refresh();

        private void Refresh()
        {
            SetModalVisibility(_reward.IsOpen);
            if (!_visible)
                return;

            var incoming = _reward.Selected;
            int count = 0;
            if (incoming == null)
            {
                _heading.text = "Choose an Arcana";
                for (int i = 0; i < _reward.Offers.Count; i++)
                {
                    var offer = _reward.Offers[i];
                    GetItem(count++).ShowOffer(_reward, i, offer, GetOwnedLevel(offer));
                }
            }
            else
            {
                _heading.text = $"Replace an Arcana with {incoming.DisplayName}\nGain: {incoming.GetBonusDescription(1)}";
                for (int i = 0; i < _loadout.Slots.Count; i++)
                {
                    var slot = _loadout.Slots[i];
                    if (slot.Definition != null)
                        GetItem(count++).ShowReplacement(_reward, i, slot);
                }
            }

            int rows = Mathf.Max(1, Mathf.CeilToInt(count / 3f));
            float scale = 1f / rows;
            _cards.cellSize = new Vector2(_cellSize.x, rows == 1 ? _cellSize.y : 600f / rows);
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i].gameObject;
                item.transform.localScale = Vector3.one * scale;
                item.SetActive(i < count);
            }
        }

        private ArcanaChoiceItem GetItem(int index)
        {
            if (index >= _items.Count)
                _items.Add(Instantiate(_itemPrefab, _cards.transform));

            return _items[index];
        }

        private void SetModalVisibility(bool visible)
        {
            if (_canvas != null)
                _canvas.gameObject.SetActive(visible);
            if (_visible == visible)
                return;

            _visible = visible;
            if (visible)
            {
                _previousCursorVisibility = Cursor.visible;
                _previousCursorLock = Cursor.lockState;
                _pausedByView = !_pause.IsPaused;
                _pause.Pause();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            Cursor.lockState = _previousCursorLock;
            Cursor.visible = _previousCursorVisibility;
            if (_pausedByView)
                _pause.Resume();
            _pausedByView = false;
        }

        private int GetOwnedLevel(ArcanaDefinition offer)
        {
            foreach (var slot in _loadout.Slots)
            {
                if (slot.Definition?.Id == offer.Id)
                    return slot.Level;
            }

            return 0;
        }
    }
}
