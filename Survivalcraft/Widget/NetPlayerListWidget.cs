using Game.NetWork;
using Engine;
using Engine.Graphics;

namespace Game
{
    public class NetPlayerListWidget:CanvasWidget
    {
        
        public ListPanelWidget players = new ListPanelWidget() { Direction=LayoutDirection.Vertical};
        private PlayerData MainPlayer;
        public NetPlayerListWidget(PlayerData Main) {
            MainPlayer = Main;
            Size = new Vector2(220, 120);
            Children.Add(players);
            VerticalAlignment = WidgetAlignment.Near;
            HorizontalAlignment = WidgetAlignment.Near;
            players.ItemSize = 30f;
            players.ItemWidgetFactory = (obj) => {
                return new PlayerItemWidget(obj as PlayerData,MainPlayer);
            };
            foreach (PlayerData playerData in ProjectNet.subsystemPlayers.PlayersData)
            {
                if (playerData.IsMainPlayer)
                {
                    continue;
                }
                players.AddItem(playerData);
            }
            ProjectNet.subsystemPlayers.PlayerAdded += PlayerAdded;
            ProjectNet.subsystemPlayers.PlayerRemoved += PlayerRemoved;
        }
        public override void Dispose()
        {
            ProjectNet.subsystemPlayers.PlayerAdded -= PlayerAdded;
            ProjectNet.subsystemPlayers.PlayerRemoved -= PlayerRemoved;
        }
        public void PlayerAdded(PlayerData playerData)
        {
            players.AddItem(playerData);
        }
        public void PlayerRemoved(PlayerData playerData)
        {
            players.RemoveItem(playerData);

        }
    }
}
