using Engine;
using GameEntitySystem;

namespace Game.NetWork.Packages
{
    public class ComponentSleepPackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentSleep;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public ushort m_entityId;
        public string reason = "";

        public enum EventType
        {
            SleepRequest,
            Sleep,
            WakeupRequest,
            WakeUp
        }

        public EventType m_type;
        public bool m_result;
        public bool allowManualWakeup;

        public ComponentSleepPackage()
        {
        }
        public ComponentSleepPackage(ComponentSleep sleep, EventType eventType, bool allow = false, bool result = false, string msg = "")
        {
            reason = msg;
            m_entityId = sleep.Entity.EntityId;
            m_type = eventType;
            allowManualWakeup = allow;
            m_result = result;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_entityId);
            writer.WriteEnum(m_type);
            writer.Write(allowManualWakeup);
            writer.Write(m_result);
            writer.Write(reason);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_entityId = reader.ReadUInt16();
            m_type = reader.ReadEnum<EventType>();
            allowManualWakeup = reader.ReadBoolean();
            m_result = reader.ReadBoolean();
            reason = reader.ReadString();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_entityId, (e) => {
                ComponentSleep sleep = e.FindComponent<ComponentSleep>();
                if (sleep == null) return;
                switch (m_type) {
                    case EventType.SleepRequest:
                        if (sleep.CanSleep(out string reason2))
                        {
                            sleep.Sleep(allowManualWakeup);
                        }
                        else
                        {
                            netNode.QueuePackage(new ComponentSleepPackage(sleep, EventType.Sleep, allowManualWakeup, false, reason2) { To = From });
                        }
                        break;
                    case EventType.Sleep:
#if DEBUG
                        Log.Information($"执行睡觉 allow:{allowManualWakeup} result:{m_result} reason:{reason}");
#endif
                        if (m_result) sleep.NetSleep(allowManualWakeup);
                        else
                        {
                            var player = sleep.Entity.FindComponent<ComponentPlayer>();
                            player.ComponentGui.DisplaySmallMessage(reason, Color.White, false, true);
                        }
                        break;
                    case EventType.WakeupRequest:
                        sleep.WakeUp();
                        break;
                    case EventType.WakeUp:
                        sleep.NetWakeUp();
                        break;
                }
            });
        }
    }
}
