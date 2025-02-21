using Engine;
using TemplatesDatabase;
using Game.NetWork;
namespace Game;

public class SubsystemHammerBlockBehavior : SubsystemBlockBehavior
{
    public SubsystemFurnitureBlockBehavior m_subsystemFurnitureBlockBehavior;

    public override int[] HandledBlocks => new int[0];

    public override bool OnUse(Ray3 ray, ComponentMiner componentMiner)
    {
        TerrainRaycastResult? terrainRaycastResult = componentMiner.Raycast<TerrainRaycastResult>(ray, RaycastMode.Digging);
        if (terrainRaycastResult.HasValue)
        {
            if (CommonLib.WorkType == WorkType.Local || componentMiner.ComponentPlayer.PlayerData.IsMainPlayer)
            {
                m_subsystemFurnitureBlockBehavior.ScanDesign(terrainRaycastResult.Value.CellFace, ray.Direction, componentMiner);
            }
            return true;
        }
        return false;
    }

    public override void Load(ValuesDictionary valuesDictionary)
    {
        base.Load(valuesDictionary);
        m_subsystemFurnitureBlockBehavior = Project.FindSubsystem<SubsystemFurnitureBlockBehavior>(throwOnError: true);
    }
}
