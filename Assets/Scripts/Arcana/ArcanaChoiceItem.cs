using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Incision.Arcana
{
    public sealed class ArcanaChoiceItem : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _front;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _rarity;
        [SerializeField] private TMP_Text _description;

        private ArcanaRewardController _reward;
        private int _choiceIndex;
        private bool _replace;

        private void Awake() => _button.onClick.AddListener(OnClick);

        private void OnDestroy() => _button.onClick.RemoveListener(OnClick);

        public void ShowOffer(ArcanaRewardController reward, int index, ArcanaDefinition definition, int level)
        {
            string effect = level == 0 ? definition.GetBonusDescription(1) : definition.GetBonusDescription(level, level + 1);
            string prompt = level == 0 ? "Take Arcana" : $"Upgrade to Lv. {level + 1}";
            Bind(reward, index, definition, definition.Description + "\n" + effect + "\n" + prompt);
            _replace = false;
        }

        public void ShowReplacement(ArcanaRewardController reward, int index, ArcanaSlot slot)
        {
            Bind(reward, index, slot.Definition,
                $"Replace Lv. {slot.Level}\nLose: {slot.Definition.GetBonusDescription(slot.Level)}");
            _replace = true;
        }

        private void Bind(ArcanaRewardController reward, int index, ArcanaDefinition definition, string description)
        {
            _reward = reward;
            _choiceIndex = index;
            SetSprite(_icon, definition.Icon);
            SetSprite(_front, definition.DeckRarityFront);
            _name.text = definition.DisplayName;
            _rarity.text = definition.Rarity.ToString();
            _description.text = description;
        }

        private void OnClick()
        {
            if (_replace)
                _reward?.Replace(_choiceIndex);
            else
                _reward?.Select(_choiceIndex);
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }
    }
}
