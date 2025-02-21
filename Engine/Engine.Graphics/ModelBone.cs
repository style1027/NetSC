using System.Collections.Generic;

namespace Engine.Graphics;

public class ModelBone
{
    public List<ModelBone> m_childBones = new List<ModelBone>();

    public Matrix m_transform;

    public Model Model
    {
        get;
        set;
    }

    public int Index
    {
        get;
        set;
    }

    public string Name
    {
        get;
        set;
    }

    public Matrix Transform
    {
        get
        {
            return m_transform;
        }
        set
        {
            m_transform = value;
        }
    }

    public ModelBone ParentBone
    {
        get;
        set;
    }

    public ReadOnlyList<ModelBone> ChildBones => new ReadOnlyList<ModelBone>(m_childBones);

    public ModelBone()
    {
    }
}
