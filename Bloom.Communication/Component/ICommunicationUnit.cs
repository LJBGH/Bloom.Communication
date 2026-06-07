using System.Collections.Generic;

namespace Bloom.Communication.Component
{
    /// <summary>
    /// 通信单元
    /// </summary>
    public interface ICommunicationUnit
    {
        ///// <summary>
        ///// 连接超时时间
        ///// </summary>
        //public int ConnectTimeout { get; set; }

        ///// <summary>
        ///// 是否已打开连接
        ///// </summary>
        //public bool IsOpen { get; set; }

        /// <summary>
        /// 打开动作
        /// </summary>
        /// <param name="timeout">超时时间（毫秒）</param>
        /// <returns></returns>
        public Result Open(int timeout = 1000);

        /// <summary>
        /// 关闭连接
        /// </summary>
        public Result Close();

        /// <summary>
        /// 发送与接收报文
        /// </summary>
        /// <param name="bytes">请求报文</param>
        /// <param name="receiveLen">接收长度</param>
        /// <param name="errorLen">错误长度</param>
        /// <returns></returns>
        public Result<byte> SendAndReceive(List<byte> bytes, int receiveLen, int errorLen);
    }
}
