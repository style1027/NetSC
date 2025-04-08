using Game;

namespace SurvivalcraftServer;

/// <summary>
/// 服务器配置
/// </summary>
public class ServerSetting
{
    /// <summary>
    /// 是否进行社区登录验证
    /// </summary>
    public bool CheckLogin { get; set; } = false;

    /// <summary>
    /// 用户社区名称
    /// </summary>
    public string UserName { get; set; } = "default_username";

    /// <summary>
    /// 用户社区密码
    /// </summary>
    public string Password { get; set; } = "default_password";

    /// <summary>
    /// 验证码
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// 是否自动运行
    /// </summary>
    public bool Autorun { get; set; } = false;

    /// <summary>
    /// 自动生成存档
    /// </summary>
    public bool AutoGenerateWorld { get; set; } = false;

    /// <summary>
    /// 存档位置
    /// </summary>
    public string WorldPath { get; set; } = string.Empty;

    /// <summary>
    /// 存档名称
    /// </summary>
    public string WorldName { get; set; } = "ScWorld";

    /// <summary>
    /// 存档种子
    /// </summary>
    public string WorldSeed { get; set; } = string.Empty;

    /// <summary>
    /// 存档需要社区登录
    /// </summary>
    public bool WorldNeedLogin { get; set; } = false;

    /// <summary>
    /// 存档密码
    /// </summary>
    public string WorldPassword { get; set; } = string.Empty;

    /// <summary>
    /// 存档关键字屏蔽
    /// </summary>
    public string WorldKeywordBlocking { get; set; } = string.Empty;

    /// <summary>
    /// 最大玩家数
    /// </summary>
    public ushort WorldMaxPlayers { get; set; } = 20;

    /// <summary>
    /// 存档时间速度
    /// </summary>
    public float WorldDaySpeed { get; set; } = 1.0f;

    /// <summary>
    /// 存档回复速度
    /// </summary>
    public float WorldRecoverySpeed { get; set; } = 1.0f;

    /// <summary>
    /// 禁用方块
    /// </summary>
    public string WorldDisableBlocks { get; set; } = string.Empty;

    /// <summary>
    /// 出生位置是否随机
    /// </summary>
    public bool RandomSpawnPosition { get; set; } = false;

    /// <summary>
    /// 存档模式
    /// </summary>
    public GameMode GameMode { get; set; } = GameMode.Harmless;
}
