using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;

namespace Game
{
    /// <summary>
    /// 联机玩家列表组件
    /// </summary>
    public class NetPlayerListWidget : CanvasWidget
    {

        /// <summary>
        /// 玩家列表
        /// </summary>
        public readonly ListPanelWidget players = new ListPanelWidget() { Direction = LayoutDirection.Vertical };

        /// <summary>
        /// 主玩家
        /// </summary>
        private readonly PlayerData _mainPlayer;

        /// <summary>
        /// 展示类型
        /// </summary>
        private readonly NetPanelWidget.ShowType _showType;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="main">主玩家</param>
        /// <param name="showType">展示类型</param>
        public NetPlayerListWidget(PlayerData main, NetPanelWidget.ShowType showType)
        {
            Size = new Vector2(220, 120);

            _showType = showType;

            VerticalAlignment = WidgetAlignment.Near;
            HorizontalAlignment = WidgetAlignment.Near;

            Children.Add(players);

            _mainPlayer = main;
            players.ItemSize = 30f;
            players.ItemWidgetFactory = (obj) => new PlayerItemWidget(obj as PlayerData, _mainPlayer, this, _showType);

            _mainPlayer.SubsystemPlayers.PlayerAdded += PlayerDataChange;
            _mainPlayer.SubsystemPlayers.PlayerRemoved += PlayerDataChange;
            _mainPlayer.EntityRemoved += () =>
            {
                _mainPlayer.SubsystemPlayers.PlayerAdded -= PlayerDataChange;
                _mainPlayer.SubsystemPlayers.PlayerRemoved -= PlayerDataChange;
            };
            RefreshList();
        }

        public void PlayerDataChange(PlayerData player)
        {
            RefreshList();
        }

        public void RefreshList()
        {
            switch (_showType)
            {
                case NetPanelWidget.ShowType.OnlinePlayers:
                    SortOnlinePlayerList();
                    break;
                case NetPanelWidget.ShowType.Team:
                    SortGroupPlayerList();
                    break;
                case NetPanelWidget.ShowType.BlackList:
                    SortBlackPlayerList();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        public void SortGroupPlayerList()
        {
            if (_mainPlayer.GroupKey == string.Empty) return;
            _mainPlayer.SubsystemPlayers.ServerGroups.TryGetValue(_mainPlayer.GroupKey, out var group);
            if (group == null)
            {
                _mainPlayer.GroupKey = string.Empty;
                return;
            }

            players.ClearItems();
            players.AddItem(_mainPlayer);
            foreach (var playerData in _mainPlayer.SubsystemPlayers.PlayersData)
            {
                if (!playerData.IsMainPlayer && group.members.Contains(playerData.PlayerGUID))
                {
                    players.AddItem(playerData);
                }
            }
        }

        public void SortBlackPlayerList()
        {
            players.ClearItems();
            var l = new List<string>();
            foreach (var xc in _mainPlayer.SubsystemPlayers.BlackPlayerGuidList)
            {
                try
                {
                    PlayerData playerData = new PlayerData(new Guid(xc.Key), xc.Value);
                    players.AddItem(playerData);
                }
                catch
                {
                    l.Add(xc.Key);
                }
            }

            foreach (var c in l) _mainPlayer.SubsystemPlayers.BlackPlayerGuidList.Remove(c);
        }

        public void SortOnlinePlayerList()
        {
            players.ClearItems();
            foreach (PlayerData playerData in _mainPlayer.SubsystemPlayers.PlayersData)
            {
                if (!playerData.IsMainPlayer)
                {
                    players.AddItem(playerData);
                }
            }
        }
    }
}
