// Game.ModInfo
using Game;
using System;

[Serializable]
public struct ModInfo : IEquatable<ModInfo>
{
	public string Name;

	public string Description;

	public uint Version;

	public string ScVersion;

	public string Url;

	public string UpdateUrl;

	public string AuthorList;

	public string Credits;

	public string Logo;

	public string Screenshots;

	public string Parent;

	public string Dependency;

	public string Dependants;

	public bool UseDependencyInfo;

	public ModInfo(string name, string description, uint version, string scversion, string url, string updateUrl, string authorList, string credits, string logo, string screenshots, string parent, string dependency, string dependants = null, bool usedependencyInfo = false)
	{
		Name = name;
		Description = description;
		Version = version;
		ScVersion = scversion;
		Url = url;
		UpdateUrl = updateUrl;
		AuthorList = authorList;
		Credits = credits;
		Logo = logo;
		Screenshots = screenshots;
		Parent = parent;
		Dependency = dependency;
		Dependants = dependants;
		UseDependencyInfo = usedependencyInfo;
	}

	public override bool Equals(object obj)
	{
		return obj is ModInfo info && ToString() == info.ToString();
	}

	public bool Equals(ModInfo other) => ToString() == other.ToString();

	public override int GetHashCode() => ToString().GetHashCode();

	public override string ToString()
	{
		return $"{Name} {Version} - {Description} ({Url})";
	}
}
