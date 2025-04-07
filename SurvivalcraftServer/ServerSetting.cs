namespace SurvivalcraftServer;

/// <summary>
/// 服务器配置
/// </summary>
public class ServerSetting
{
    /// <summary>
    /// 是否进行社区登录验证
    /// </summary>
    public bool CheckLogin { get; private set; } = false;

    /// <summary>
    /// 用户社区名称
    /// </summary>
    public string UserName { get; private set; } = "default_username";

    /// <summary>
    /// 用户社区密码
    /// </summary>
    public string Password { get; private set; } = "default_password";

    /// <summary>
    /// 验证码
    /// </summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>
    /// 是否自动运行
    /// </summary>
    public bool Autorun { get; private set; } = false;

    /// <summary>
    /// 自动生成存档
    /// </summary>
    public bool AutoGenerateWorld { get; private set; } = false;

    /// <summary>
    /// 存档位置
    /// </summary>
    public string WorldPath { get; private set; } = string.Empty;

    /// <summary>
    /// 存档名称
    /// </summary>
    public string WorldName { get; private set; } = "ScWorld";

    /// <summary>
    /// 存档种子
    /// </summary>
    public string WorldSeed { get; private set; } = string.Empty;

    /// <summary>
    /// 存档需要社区登录
    /// </summary>
    public bool WorldNeedLogin { get; private set; } = false;

    /// <summary>
    /// 存档密码
    /// </summary>
    public string WorldPassword { get; private set; } = string.Empty;

    /// <summary>
    /// 存档关键字屏蔽
    /// </summary>
    public string WorldKeywordBlocking { get; private set; } = string.Empty;

    /// <summary>
    /// 最大玩家数
    /// </summary>
    public int WorldMaxPlayers { get; private set; } = 20;

    /// <summary>
    /// 存档时间速度
    /// </summary>
    public double WorldDaySpeed { get; private set; } = 1.0f;

    /// <summary>
    /// 存档回复速度
    /// </summary>
    public double WorldRecoverySpeed { get; private set; } = 1.0f;

    /// <summary>
    /// 禁用方块
    /// </summary>
    public string WorldDisableBlocks { get; private set; } = string.Empty;

    /// <summary>
    /// 出生位置是否随机
    /// </summary>
    public bool RandomSpawnPosition { get; private set; } = false;

    /// <summary>
    /// 存档模式
    /// </summary>
    public string WorldMode { get; private set; } = "harmless";
}
