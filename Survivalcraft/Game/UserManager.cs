using Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game
{
	public static class UserManager
	{
		public static List<UserInfo> m_users;

		public static UserInfo ActiveUser
		{
			get
			{
				return GetUsers().FirstOrDefault();
			}
			set
			{
			}
		}

		static UserManager()
		{
			m_users = new List<UserInfo>();
			string text;
			try
			{
				if (!Storage.FileExists(ModsManager.userDataPath))
				{
					text = Guid.NewGuid().ToString();
					Storage.WriteAllText(ModsManager.userDataPath, text);
				}
				else
				{
					text = Storage.ReadAllText(ModsManager.userDataPath);
				}
			}
			catch (Exception)
			{
				text = Guid.NewGuid().ToString();
			}
			m_users.Add(new UserInfo(text.ToString(), "Windows User"));
		}

		public static IEnumerable<UserInfo> GetUsers()
		{
			return new ReadOnlyList<UserInfo>(m_users);
		}

		public static UserInfo GetUser(string uniqueId)
		{
			return GetUsers().FirstOrDefault((UserInfo u) => u.UniqueId == uniqueId);
		}
	}
}
