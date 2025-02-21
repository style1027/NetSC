using Engine;
using Game.NetWork;
using GameEntitySystem;
using System;
using TemplatesDatabase;

namespace Game;

public class ComponentFrame : Component
{
    private Vector3 m_position;

    private Quaternion m_rotation;

    private bool m_cachedMatrixValid;

    private Matrix m_cachedMatrix;
    //简易内存修改检测
    private SafeFloat m_px = new SafeFloat();
    private SafeFloat m_py = new SafeFloat();
    private SafeFloat m_pz = new SafeFloat();
    public virtual Vector3 Position
    {
        get
        {
            //赋值前进行一遍数值检查，如果不对，就?
            if (m_position.X != m_px.Get() || m_position.Y != m_py.Get() || m_position.Z != m_pz.Get())
            {
                Program.RamDataChangeException(GetType().FullName, "Position");
            }
            return m_position;
        }
        set
        {
            if (value != m_position)
            {
                m_cachedMatrixValid = false;
                m_position = value;
                m_px.Set(value.X);
                m_py.Set(value.Y);
                m_pz.Set(value.Z);
                PositionChanged?.Invoke(this);
            }
        }
    }

    public Quaternion Rotation
    {
        get
        {
            return m_rotation;
        }
        set
        {
            value = Quaternion.Normalize(value);
            if (value != m_rotation)
            {
                m_cachedMatrixValid = false;
                m_rotation = value;
                RotationChanged?.Invoke(this);
            }
        }
    }

    public Matrix Matrix
    {
        get
        {
            if (!m_cachedMatrixValid)
            {
                m_cachedMatrix = Matrix.CreateFromQuaternion(Rotation);
                m_cachedMatrix.Translation = Position;
            }
            return m_cachedMatrix;
        }
    }

    public event Action<ComponentFrame> PositionChanged;

    public event Action<ComponentFrame> RotationChanged;

    public Quaternion? SendRotation;

    public Vector3? SendPosition;

    public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
    {
        Position = valuesDictionary.GetValue<Vector3>("Position");
        Rotation = valuesDictionary.GetValue<Quaternion>("Rotation");
        RotationChanged += (obj) => {
            SendRotation = obj.Rotation;
        };
        PositionChanged += (obj) => {
            SendPosition = obj.Position;
        };
    }

    public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
    {
        valuesDictionary.SetValue("Position", Position);
        valuesDictionary.SetValue("Rotation", Rotation);
    }
}
