using Engine;

namespace Game.NetWork
{
    public class NetVector2:NetSimulate<Vector2>
    {
        public NetVector2(Vector2 vector) : base(vector)
        {
            LerpFunc = Vector2.Lerp;
        }

    }
}
