using System.IO;
using System.Linq;
using System.Xml.Linq;
using Engine;
using Newtonsoft.Json.Linq;
using XmlUtilities;

namespace Game;

public class VersionConverter23To24 : VersionConverter
{
    public override string SourceVersion => "2.3";

    public override string TargetVersion => "2.4";

    public override void ConvertProjectXml(XElement projectNode)
    {
        XmlUtils.SetAttributeValue(projectNode, "Version", TargetVersion);
        foreach (XElement item in from e in projectNode.Element("Subsystems").Elements()
                                  where XmlUtils.GetAttributeValue(e, "Name", string.Empty) == "GameInfo"
                                  select e)
        {
            XElement xElement = XmlUtils.AddElement(item, "Value");
            xElement.SetAttributeValue("Name", "AreSeasonsChanging");
            xElement.SetAttributeValue("Type", "bool");
            xElement.SetAttributeValue("Value", "false");
            XElement xElement2 = XmlUtils.AddElement(item, "Value");
            xElement2.SetAttributeValue("Name", "TimeOfYear");
            xElement2.SetAttributeValue("Type", "float");
            xElement2.SetAttributeValue("Value", IntervalUtils.Midpoint(SubsystemSeasons.SummerStart, SubsystemSeasons.AutumnStart));
        }
    }

    public static string ConvertProjectJson(string json)
    {
        // 将字符串解析为 JObject
        JObject jsonObject = JObject.Parse(json);

        // 修改 Version 到 "2.4"
        JArray versionArray = (JArray)jsonObject["Version"];
        versionArray[1] = "2.4";

        // 获取 GameInfo JObject
        JObject gameInfo = (JObject)jsonObject["Subsystems"]["GameInfo"];

        // 在 GameInfo 中加入 TimeOfYear
        gameInfo["TimeOfYear"] = new JArray { "float", IntervalUtils.Midpoint(SubsystemSeasons.SummerStart, SubsystemSeasons.AutumnStart) };

        // 在 GameInfo 中加入 AreSeasonsChanging
        gameInfo["AreSeasonsChanging"] = new JArray { "bool", true };

        // 将修改后的 JObject 转换回字符串
        return jsonObject.ToString();
    }

    public override void ConvertWorld(string directoryName)
    {
        // 版本 2.4 区块高度更新为 512，因此需要将 2.3 版本扩展到 512，将 Region 的高度扩展到 512
        ExtendChunkHeightTo512(directoryName);

        string path = Storage.GetSystemPath(Storage.CombinePaths(directoryName, "Project.json"));
        string json = File.ReadAllText(path);
        string convertedJson = ConvertProjectJson(json);
        File.WriteAllText(path, convertedJson);
    }

    /// <summary>
    /// 版本 2.4 区块高度更新为 512，因此需要将 2.3 版本扩展到 512，将 Region 的高度扩展到 512
    /// </summary>
    private void ExtendChunkHeightTo512(string directoryName)
    {
        Log.Information("将 Region 的高度扩展到 512");
        using var terrainSerializer23 = new TerrainSerializer23(directoryName);
        var regionDirectoryName = Storage.CombinePaths(directoryName, "Regions");
        terrainSerializer23.ExtendHeightTo512(regionDirectoryName);
    }
}
