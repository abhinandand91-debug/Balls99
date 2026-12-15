using System.Collections.Generic;
using Balls99.Data;
using Balls99.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    /// <summary>Ball skins bought with stars. Items are generated once from the config's skin list.</summary>
    public sealed class ShopPanel : UIPanel
    {
        [SerializeField] RectTransform grid;
        [SerializeField] ShopItem itemPrefab;
        [SerializeField] TMP_Text stars;
        [SerializeField] Button closeButton;

        UIManager _ui;
        readonly List<ShopItem> _items = new List<ShopItem>();

        public void Init(UIManager ui)
        {
            _ui = ui;
            closeButton.onClick.AddListener(Hide);
            foreach (var skin in ui.Game.Config.skins)
            {
                var item = Instantiate(itemPrefab, grid);
                item.Bind(skin, OnItemClicked);
                _items.Add(item);
            }
        }

        protected override void OnShow() => Refresh();

        void OnItemClicked(BallSkin skin)
        {
            var game = _ui.Game;
            var save = game.Save;
            if (!save.Owns(skin.id))
            {
                if (!save.TrySpendStars(skin.price))
                {
                    game.Haptics.Medium();
                    return;
                }
                save.Data.ownedSkins.Add(skin.id);
                game.Audio.Play(Sfx.Buy);
            }
            save.Data.selectedSkin = skin.id;
            save.Save();
            game.ApplySkin();
            Refresh();
        }

        void Refresh()
        {
            var save = _ui.Game.Save;
            stars.SetText("{0}", save.Data.stars);
            foreach (var item in _items)
            {
                item.Refresh(save.Owns(item.Skin.id), save.Data.selectedSkin == item.Skin.id, save.Data.stars >= item.Skin.price);
            }
        }
    }
}
