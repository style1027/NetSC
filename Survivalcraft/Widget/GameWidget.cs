using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Game.NetWork;
namespace Game;

public class GameWidget : CanvasWidget
{
    public List<Camera> m_cameras = new List<Camera>();

    public Camera m_activeCamera;

    public ViewWidget ViewWidget
    {
        get;
        set;
    }

    public ContainerWidget GuiWidget
    {
        get;
        set;
    }

    public int GameWidgetIndex
    {
        get;
        set;
    }

    public SubsystemGameWidgets SubsystemGameWidgets
    {
        get;
        set;
    }

    public PlayerData PlayerData
    {
        get;
        set;
    }
    public ReadOnlyList<Camera> Cameras => new ReadOnlyList<Camera>(m_cameras);

    public Camera ActiveCamera
    {
        get
        {
            return m_activeCamera;
        }
        set
        {
            if (value == null || value.GameWidget != this)
            {
                throw new InvalidOperationException("Invalid camera.");
            }
            if (!IsCameraAllowed(value))
            {
                value = FindCamera<FppCamera>();
            }
            if (value != m_activeCamera)
            {
                Camera activeCamera = m_activeCamera;
                m_activeCamera = value;
                m_activeCamera.Activate(activeCamera);
            }
        }
    }

    public ComponentCreature Target
    {
        get;
        set;
    }
    public SubsystemTime subsystemTime;
    public NetMessageWidget messageWidget;
    public BitmapButtonWidget bitmapButtonWidget;
    public NetPanelWidget NetPanelWidget;
    public BitmapButtonWidget NetPlayerlistButton;
    public CanvasWidget ControlsWidget;

    public GameWidget(PlayerData playerData, int gameViewIndex)
    {
        PlayerData = playerData;
        GameWidgetIndex = gameViewIndex;
        SubsystemGameWidgets = playerData.SubsystemGameWidgets;
        subsystemTime = SubsystemGameWidgets.Project.FindSubsystem<SubsystemTime>();
        LoadContents(this, ContentManager.Get<XElement>("Widgets/GameWidget"));
        bitmapButtonWidget = Children.Find<BitmapButtonWidget>("MsgButton");
        NetPlayerlistButton = Children.Find<BitmapButtonWidget>("PlayerlistButton");
        bitmapButtonWidget.Text = "";
        ViewWidget = Children.Find<ViewWidget>("View");
        GuiWidget = Children.Find<ContainerWidget>("Gui");
        ControlsWidget = GuiWidget.Children.Find<CanvasWidget>("ControlsContainer");
        if (CommonLib.Net.IsConnected && playerData.IsMainPlayer)
        {
            NetPanelWidget = new NetPanelWidget(this);
            NetPlayerlistButton.IsChecked = true;
            NetPanelWidget.Margin = new Vector2(68, 5);
            messageWidget = new NetMessageWidget(playerData, NetPanelWidget) { IsVisible = false };
            ControlsWidget.Children.Insert(0, NetPanelWidget);
            ControlsWidget.Children.Add(messageWidget);
        }
        m_cameras.Add(new FppCamera(this));
        m_cameras.Add(new DeathCamera(this));
        m_cameras.Add(new IntroCamera(this));
        m_cameras.Add(new TppCamera(this));
        m_cameras.Add(new OrbitCamera(this));
        m_cameras.Add(new FixedCamera(this));
        m_cameras.Add(new LoadingCamera(this));
        m_cameras.Add(new DebugCamera(this));
        m_activeCamera = FindCamera<LoadingCamera>();
    }

    public T FindCamera<T>(bool throwOnError = true) where T : Camera
    {
        var val = (T)m_cameras.FirstOrDefault((Camera c) => c is T);
        if (val != null || !throwOnError)
        {
            return val;
        }
        throw new InvalidOperationException($"Camera with type \"{typeof(T).Name}\" not found.");
    }

    public bool IsEntityTarget(Entity entity)
    {
        if (Target != null)
        {
            return Target.Entity == entity;
        }
        return false;
    }

    public bool IsEntityFirstPersonTarget(Entity entity)
    {
        if (IsEntityTarget(entity))
        {
            return ActiveCamera is FppCamera;
        }
        return false;
    }
    public override void MeasureOverride(Vector2 parentAvailableSize)
    {
#if SERVER
        IsVisible = false;
#else
        if (CommonLib.WorkType != WorkType.Local)
        {
            IsVisible = PlayerData.IsMainPlayer;
        }
#endif
        base.MeasureOverride(parentAvailableSize);
    }
    public override void Update()
    {
        var player = PlayerData.ComponentPlayer;
        if (player != null)
        {
            if (player.ComponentSleep.IsSleeping && ControlsWidget.Children.Contains(NetPanelWidget))
            {
                ControlsWidget.Children.Remove(NetPanelWidget);
                ControlsWidget.Children.Remove(messageWidget);
                GuiWidget.Children.Add(NetPanelWidget);
                GuiWidget.Children.Add(messageWidget);
            }
            if (!player.ComponentSleep.IsSleeping && GuiWidget.Children.Contains(NetPanelWidget))
            {
                GuiWidget.Children.Remove(NetPanelWidget);
                GuiWidget.Children.Remove(messageWidget);
                ControlsWidget.Children.Insert(0, NetPanelWidget);
                ControlsWidget.Children.Add(messageWidget);
            }
        }
        if (NetPlayerlistButton.IsClicked)
        {
            if (NetPanelWidget == null) return;
            NetPanelWidget.IsVisible = !NetPanelWidget.IsVisible;
            NetPlayerlistButton.IsChecked = NetPanelWidget.IsVisible;
        }
        if (bitmapButtonWidget.IsClicked)
        {
            if (messageWidget == null) return;
            messageWidget.IsVisible = !messageWidget.IsVisible;
            if(PlayerData != null && PlayerData.ComponentPlayer.ComponentGui != null)
            {
#if DESKTOP
                PlayerData.ComponentPlayer.ComponentGui.ModalPanelWidget = messageWidget.IsVisible ? new CanvasWidget() : null;
#endif
            }
        }
        if (Input.IsKeyDownOnce(Engine.Input.Key.Tab))
        {
            if (messageWidget == null) return;
            if (PlayerData != null && PlayerData.ComponentPlayer != null && PlayerData.ComponentPlayer.ComponentGui != null)
            {
                messageWidget.IsVisible = !messageWidget.IsVisible;
                messageWidget.EditText.HasFocus = messageWidget.IsVisible;
                Input.IsMouseCursorVisible = messageWidget.IsVisible;
                PlayerData.ComponentPlayer.ComponentInput.AllowHandleInput = !messageWidget.EditText.HasFocus;
#if DESKTOP
                PlayerData.ComponentPlayer.ComponentGui.ModalPanelWidget = messageWidget.IsVisible ? new CanvasWidget() : null;
#endif
            }
        }
        if (Input.IsKeyDownOnce(Engine.Input.Key.Enter))
        {
            if (messageWidget == null) return;
            if (messageWidget.EditText.Text.Length == 0)
            {
                messageWidget.IsVisible = !messageWidget.IsVisible;
                messageWidget.EditText.HasFocus = messageWidget.IsVisible;
                Input.IsMouseCursorVisible = messageWidget.IsVisible;
                PlayerData.ComponentPlayer.ComponentInput.AllowHandleInput = !messageWidget.EditText.HasFocus;
#if DESKTOP
                PlayerData.ComponentPlayer.ComponentGui.ModalPanelWidget = messageWidget.IsVisible ? new CanvasWidget() : null;
#endif
            }
        }


        if (messageWidget!=null && !messageWidget.IsVisible)
        {
            messageWidget.EditText.HasFocus = false;
        }
        WidgetInputDevice widgetInputDevice = DetermineInputDevices();
        if (WidgetsHierarchyInput == null || WidgetsHierarchyInput.Devices != widgetInputDevice)
        {
            WidgetsHierarchyInput = new WidgetInput(widgetInputDevice);
        }
        if (GuiWidget.ParentWidget == null)
        {
            UpdateWidgetsHierarchy(GuiWidget);
        }
    }

    public WidgetInputDevice DetermineInputDevices()
    {
        if (PlayerData.SubsystemPlayers.PlayersData.Count > 0 && PlayerData.IsMainPlayer ||
            CommonLib.WorkType == WorkType.Local && PlayerData == PlayerData.SubsystemPlayers.PlayersData[0])
        {
            WidgetInputDevice widgetInputDevice = WidgetInputDevice.None;
            foreach (PlayerData playersDatum in PlayerData.SubsystemPlayers.PlayersData)
            {
                if (playersDatum != PlayerData)
                {
                    widgetInputDevice |= playersDatum.InputDevice;
                }
            }
            return (WidgetInputDevice.All & ~widgetInputDevice) | WidgetInputDevice.Touch | PlayerData.InputDevice;
        }
        WidgetInputDevice widgetInputDevice2 = WidgetInputDevice.None;
        foreach (PlayerData playersDatum2 in PlayerData.SubsystemPlayers.PlayersData)
        {
            if (playersDatum2 == PlayerData)
            {
                break;
            }
            widgetInputDevice2 |= playersDatum2.InputDevice;
        }
        return (PlayerData.InputDevice & ~widgetInputDevice2) | WidgetInputDevice.Touch;
    }

    public bool IsCameraAllowed(Camera camera)
    {
        if (PlayerData.ComponentPlayer?.ComponentInput.IsControlledByVr ?? false)
        {
            if (!(camera is FppCamera) && !(camera is LoadingCamera))
            {
                return camera is DeathCamera;
            }
            return true;
        }
        return true;
    }
}
