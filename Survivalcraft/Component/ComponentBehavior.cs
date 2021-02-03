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
		public StateMachine m_stateMachine = new StateMachine();

		public virtual bool IsActive
		{
			get {
				return m_active;
			}
			set {
				m_active = value;
			}
		}

		public virtual string DebugInfo => string.Empty;
	}
}
