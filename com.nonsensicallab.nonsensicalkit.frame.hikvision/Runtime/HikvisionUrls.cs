using Frame.Core.Network;

namespace NonsensicalKit.Frame.Hikvision
{
    /// <summary>海康 RCS 路径。不放进 <c>frame.wms</c> 的 WmsUrls。</summary>
    public static class HikvisionUrls
    {
        public static string PostQueryAgvStatus(string serverKey) =>
            URLS.Api(serverKey, "/rcms-dps/rest/queryAgvStatus");

        public static string PostQueryTaskStatus(string serverKey) =>
            URLS.Api(serverKey, "/rcms/services/rest/hikRpcService/queryTaskStatus");
    }
}
