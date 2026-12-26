using Incision.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DeckCardItem : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _orderText;
    [SerializeField] private TMP_Text _rarityText;
    [SerializeField] private TMP_Text _levelText;

    public void Set(CardInstance card, int order)
    {
        _icon.sprite = card.Data.CardIcon;
        _nameText.text = card.Data.CardName;
        _orderText.text = order.ToString();
        _rarityText.text = GetRarityName(card.Data.Rarity);
    }

    private string GetRarityName(CardRarity rarity)
    {
        return rarity switch
        {
            CardRarity.Basic => "Обычная",
            CardRarity.Unusual => "Необычная",
            CardRarity.Legendary => "Легендарная",
            CardRarity.Prismatic => "Призматическая",
            _ => rarity.ToString()
        };
    }
}
