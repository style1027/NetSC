#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Game.Server.Event
{
    public interface IBlockChangeEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        bool ChangeCell(int x, int y, int z, int oldValue, int newValue, ComponentMiner componentMiner);
    }
    public static class BlockChangeEventManager
    {
        private static List<IBlockChangeEventHandle> HandleList = new List<IBlockChangeEventHandle>();

        public static void AddObject(IBlockChangeEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == false)
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IBlockChangeEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == true)
            {
                HandleList.Remove(handleObject);
            }
        }

        public static bool ChangeCell(int x, int y, int z, int oldValue, int newValue, ComponentMiner componentMiner = null)
        {
            bool pass = true;
            foreach (var handler in HandleList)
            {
                try
                {
                    pass &= handler.ChangeCell(x, y, z, oldValue, newValue, componentMiner);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.ChangeCell:" + e.Message);
                }
            }
            return pass;
        }
    }
}
#endif