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
    public interface IFireEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        bool Fire(Ray3 ray, ComponentMiner componentMiner);
        bool FireTerrain(CellFace cellFace, ComponentMiner componentMiner);
    }
    public static class FireEventManager
    {
        private static List<IFireEventHandle> HandleList = new List<IFireEventHandle>();

        public static void AddObject(IFireEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == false)
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IFireEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == true)
            {
                HandleList.Remove(handleObject);
            }
        }


        public static bool Fire(Ray3 ray, ComponentMiner componentMiner)
        {
            bool flag = true;
            foreach (var handler in HandleList)
            {
                bool getBool = handler.Fire(ray, componentMiner);
                if (flag == true)
                {
                    flag = getBool;
                }
            }
            return flag;
        }

        public static bool FireTerrain(CellFace cellFace, ComponentMiner componentMiner)
        {
            bool flag = true;
            foreach (var handler in HandleList)
            {
                bool getBool = handler.FireTerrain(cellFace, componentMiner);
                if (flag == true)
                {
                    flag = getBool;
                }
            }
            return flag;
        }
    }
}
#endif