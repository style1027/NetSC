using Engine;

namespace Game.NetWork
{
    public class NetPosition:NetSimulate<Vector3>
    {
        public NetPosition(Vector3 vector) : base(vector)
        {
            LerpFunc = delegate (Vector3 b, Vector3 e, float f) {
                if (f <= 1f)
                {
                    return Vector3.Lerp(b, e, f);
                }
                else return e;
            };
        }
    }
}
