using System;
using Balls99.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class ShopItem : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image ball;
        [SerializeField] Image glow;
        [SerializeField] GameObject priceGroup;
        [SerializeField] TMP_Text price;
        [SerializeField] GameObject selected;
        [SerializeField] CanvasGroup group;

        public BallSkin Skin { get; private set; }

        public void Bind(BallSkin skin, Action<BallSkin> onClick)
        {
            Skin = skin;
            ball.color = skin.color;
            glow.color = new Color(skin.color.r, skin.color.g, skin.color.b, glow.color.a);
            price.SetText("{0}", skin.price);
            button.onClick.AddListener(() => onClick(skin));
        }

        public void Refresh(bool owned, bool isSelected, bool affordable)
        {
            priceGroup.SetActive(!owned);
            selected.SetActive(isSelected);
            group.alpha = owned || affordable ? 1f : 0.55f;
        }
    }
}
