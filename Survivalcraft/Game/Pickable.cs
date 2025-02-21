using Engine;

namespace Game;

public class Pickable : WorldItem
{
    public int Count;
    public Vector3? FlyToPosition;
    public Matrix? StuckMatrix;
    public bool SplashGenerated = true;
    public bool PlayPickupSound = false;
    //联机增加参数
    public ushort Id = 0;
    public Vector3? LastPosition;
    public byte? GetPickPlayer;
    public Vector3 PostionFix;
    public bool PlaySound;
    public float distance;
    public bool Net_ToRemove;
}
