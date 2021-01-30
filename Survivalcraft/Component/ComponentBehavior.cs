using Game.NetWork;
using GameEntitySystem;

namespace Game
{
	public abstract class ComponentBehavior : Component
	{
		public bool m_active;
		public abstract float ImportanceLevel
		{
			get;
		}

		public virtual bool IsActive
		{
			get {
				return m_active;
			}
			set {
				m_active = value;
				if (CommonLib.MType < 2) {
					ComponentFrame componentFrame = Entity.FindComponent<ComponentFrame>();
					CommonLib.SendOpratePackage(CommonLib.SerializeComponentBehavior(componentFrame.CreatetureID,value),CommonLib.PackageFlag.ComponentBehavior);
				}
			}
		}

		public virtual string DebugInfo => string.Empty;
	}
}
