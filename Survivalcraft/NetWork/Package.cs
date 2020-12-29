using System;
using Engine;
namespace Game.NetWork
{

    [Serializable]

    public struct Package
    {
        public int id;//客户id
        public Vector3 position;
        public string msg;
    }
}
