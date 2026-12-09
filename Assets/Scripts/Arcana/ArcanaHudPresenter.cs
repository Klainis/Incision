using System;
using System.Collections.Generic;
using Incision.Interfaces;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Incision.Arcana
{
    public sealed class ArcanaHudPresenter : IStartable, ITickable, IDisposable
    {
        private readonly Player _player;
        private readonly ArcanaLoadout _loadout;
        private readonly ArcanaCombatModifiers _combat;
        private readonly IEventBus _eventBus;
        private readonly List<IconView> _icons = new();
        private readonly List<AbilityView> _abilities = new();

        public ArcanaHudPresenter(Player player, ArcanaLoadout loadout, ArcanaCombatModifiers combat, IEventBus eventBus)
        {
            _player = player;
            _loadout = loadout;
            _combat = combat;
            _eventBus = eventBus;
        }

        public void Start()
        {
            if (_player.ArcanaSlotsRoot != null)
                foreach (Transform existing in _player.ArcanaSlotsRoot)
                    _icons.Add(new IconView(existing.gameObject));
            if (_player.ArcanaAbilitiesRoot != null)
                foreach (Transform existing in _player.ArcanaAbilitiesRoot)
                    _abilities.Add(new AbilityView(existing.gameObject));

            _eventBus.Subscribe<ArcanaLoadoutChanged>(OnLoadoutChanged);
            RefreshIcons();
            Tick();
        }

        public void Tick()
        {
            if (_player == null || _player.ArcanaAbilitiesRoot == null)
                return;

            int shown = 0;
            foreach (var slot in _loadout.Slots)
            {
                var definition = slot.Definition;
                var effect = definition != null ? definition.Effect : null;
                if (effect == null || effect.Duration <= 0f)
                    continue;

                float remaining = _combat.GetRemainingDuration(effect.Kind, Time.time);
                if (remaining <= 0f)
                    continue;

                if (shown >= _abilities.Count)
                {
                    if (_player.ArcanaAbilityPrefab == null)
                        break;
                    _abilities.Add(new AbilityView(Object.Instantiate(_player.ArcanaAbilityPrefab, _player.ArcanaAbilitiesRoot)));
                }

                _abilities[shown++].Show(definition, remaining, Mathf.Clamp01(1f - remaining / effect.Duration));
            }

            for (int i = shown; i < _abilities.Count; i++)
                _abilities[i].Hide();
        }

        public void Dispose() => _eventBus.Unsubscribe<ArcanaLoadoutChanged>(OnLoadoutChanged);

        private void OnLoadoutChanged(ArcanaLoadoutChanged evt)
        {
            RefreshIcons();
            Tick();
        }

        private void RefreshIcons()
        {
            if (_player == null || _player.ArcanaSlotsRoot == null)
                return;

            int shown = 0;
            foreach (var slot in _loadout.Slots)
            {
                if (slot.Definition == null)
                    continue;

                if (shown >= _icons.Count)
                {
                    if (_player.ArcanaSlotPrefab == null)
                        break;
                    _icons.Add(new IconView(Object.Instantiate(_player.ArcanaSlotPrefab, _player.ArcanaSlotsRoot).gameObject));
                }

                _icons[shown++].Show(slot.Definition);
            }

            for (int i = shown; i < _icons.Count; i++)
                _icons[i].Hide();
        }

        private class IconView
        {
            private readonly GameObject _root;
            private readonly Image _icon;
            private readonly Image _front;
            private ArcanaDefinition _displayed;

            public IconView(GameObject root)
            {
                _root = root;
                _icon = FindChild<Image>(root, "ArcanaIcon");
                _front = FindChild<Image>(root, "ArcanaIconFront");
            }

            public void Show(ArcanaDefinition definition)
            {
                if (_displayed != definition)
                {
                    SetSprite(_icon, definition.Icon);
                    SetSprite(_front, definition.RarityFront);
                    _displayed = definition;
                }

                if (!_root.activeSelf)
                    _root.SetActive(true);
            }

            public virtual void Hide()
            {
                if (_root.activeSelf)
                    _root.SetActive(false);
            }

            private static void SetSprite(Image image, Sprite sprite)
            {
                if (image == null)
                    return;

                image.sprite = sprite;
                image.enabled = sprite != null;
            }
        }

        private sealed class AbilityView : IconView
        {
            private readonly TMP_Text _timer;
            private readonly Image _fill;
            private int _displayedTenths = -1;

            public AbilityView(GameObject root) : base(root)
            {
                _timer = FindChild<TMP_Text>(root, "TimerText");
                _fill = FindChild<Image>(root, "ArcanaFill");
            }

            public void Show(ArcanaDefinition definition, float remaining, float elapsed)
            {
                if (_fill != null)
                    _fill.fillAmount = elapsed;

                int tenths = Mathf.CeilToInt(remaining * 10f);
                if (_timer != null && _displayedTenths != tenths)
                {
                    _timer.text = $"{tenths / 10f:0.0}s";
                    _displayedTenths = tenths;
                }

                base.Show(definition);
            }

            public override void Hide()
            {
                if (_fill != null)
                    _fill.fillAmount = 1f;
                base.Hide();
            }
        }

        private static T FindChild<T>(GameObject root, string name) where T : Component =>
            root.transform.Find(name)?.GetComponent<T>();
    }
}
