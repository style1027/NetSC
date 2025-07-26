using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Engine;
using Newtonsoft.Json;

namespace Game.NetWork
{
    /// <summary>
    /// FRP云端节点管理器
    /// 负责从云端获取FRP节点列表
    /// </summary>
    public class FrpCloudManager
    {
        /// <summary>
        /// 云端FRP节点数据结构
        /// </summary>
        public class CloudFrpNodeInfo
        {
            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("server_addr")]
            public string ServerAddr { get; set; }

            [JsonProperty("server_port")]
            public int ServerPort { get; set; }

            [JsonProperty("region")]
            public string Region { get; set; }

            [JsonProperty("token")]
            public string Token { get; set; }
        }
    }
}
