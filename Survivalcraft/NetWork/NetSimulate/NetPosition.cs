using Engine;

namespace Game.NetWork
{
    public class NetPosition:NetSimulate<Vector3>
    {
        public NetPosition(Vector3 vector) : base(vector)
        {
            LerpFunc = Vector3.Lerp;
        }
    }
}
