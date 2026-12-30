using SensorMmcGrpcClientStandard;

namespace JaSeq.DataHelper
{
    /// <summary>
    /// 数据接口基类：统一 gRPC 服务端地址，并为派生类提供鉴权用的 Token 注入入口。
    /// </summary>
    public class DataClient_Base : SensorGrpcClient
    {
        /// <summary>
        /// 初始化 gRPC 端点，与 Sensor_WorkHelper 客户端保持一致。
        /// </summary>
        public DataClient_Base()
        {
            GRPC_IP = "https://api-v2.sensor-smart.cn:32027/ding/pack";
            GRPC_Port = 29061;
        }
    }
}
