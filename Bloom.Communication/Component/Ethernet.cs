using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Bloom.Communication.Component
{
    /// <summary>
    /// 以太网通信单元
    /// </summary>
    public class Ethernet : ICommunicationUnit
    {
        private Socket socket;
        private string IP { get; set; }
        private int Port { get; set; }
        private int Timeout { get; set; }

        bool isOpen = false;

        ManualResetEvent TimeoutObject = new ManualResetEvent(false);

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="timeout">读取超时时间</param>
        public Ethernet(string ip, int port, int timeout = 1000)
        {
            IP = ip;
            Port = port;
            Timeout = timeout;

            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
            {
                ReceiveTimeout = Timeout,
                SendTimeout = Timeout
            };
        }

        /// <summary>
        /// 打开连接
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public Result Open(int timeout = 1000)
        {
            Result result = new Result();
            try
            {
                Stopwatch stopwatch = new Stopwatch();
                stopwatch.Start();
                while (stopwatch.ElapsedMilliseconds < timeout)
                {
                    if (!(!socket.Connected || (socket.Poll(200, SelectMode.SelectRead) && (socket.Available == 0))))
                    {
                        result.IsSuccess = true;
                        return result;
                    }
                    try
                    {
                        isOpen = false;
                        socket?.Close();
                        socket.Dispose();
                        socket = null;

                        socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
                        {
                            ReceiveTimeout = Timeout,
                            SendTimeout = Timeout
                        };

                        socket.BeginConnect(IP, Port, callback =>
                        {
                            var cbSocket = callback.AsyncState as Socket;
                            if (cbSocket != null)
                            {
                                isOpen = cbSocket.Connected;

                                if (cbSocket.Connected)
                                    cbSocket.EndConnect(callback);

                            }
                            TimeoutObject.Set();
                        }, socket);

                        TimeoutObject.WaitOne(timeout, false);
                        if (isOpen)
                        {
                            result.IsSuccess = true;
                            break;
                        }
                    }
                    catch (SocketException ex)
                    {
                        if (ex.ErrorCode == 10060)
                            throw new Exception(ex.Message);
                    }
                    catch (Exception) { }
                }
                if (socket == null || !socket.Connected || ((socket.Poll(200, SelectMode.SelectRead) && (socket.Available == 0))))
                {
                    throw new Exception("网络连接失败");
                }
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
            }
            return result;
        }

        /// <summary>
        /// 关闭
        /// </summary>
        /// <returns></returns>
        public Result Close()
        {
            Result result = new Result();
            try
            {
                if (socket != null && socket.Connected)
                {
                    socket.Shutdown(SocketShutdown.Both);
                    socket.Dispose();
                    socket = null;
                }
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
                result.Exception = ex;
            }

            return result;
        }

        /// <summary>
        /// 发送并接收报文
        /// </summary>
        /// <param name="bytes">请求字节</param>
        /// <param name="receiveLen">正常返回长度</param>
        /// <param name="errorLen">错误返回长度</param>
        /// <returns></returns>
        public Result<byte> SendAndReceive(List<byte> bytes, int receiveLen, int errorLen)
        {
            Result<byte> result = new Result<byte>();
            try
            {
                // 同步
                socket.Send(bytes.ToArray(), 0, bytes.Count, SocketFlags.None);

                // 获取头部
                byte[] headerBytes = new byte[6];
                int count = socket.Receive(headerBytes, 0, 6, SocketFlags.None);
                if (count == 0)
                    throw new Exception("未接收到响应数据");

                // 数据PDU部分数据
                int pduLen = BitConverter.ToInt16(new byte[] { headerBytes[5], headerBytes[4] });
                byte[] pduBytes = new byte[pduLen];
                count = socket.Receive(pduBytes, 0, pduLen, SocketFlags.None);
                if (count == 0)
                    throw new Exception("未接收到响应数据");

                result.Value.AddRange(headerBytes);
                result.Value.AddRange(pduBytes);
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
            }

            return result;
        }

        // 异步：从发送到接收的这个过程
        private readonly object lockObj = new object();

        /// <summary>
        /// 异步发送并接收报文
        /// </summary>
        /// <param name="bytes">请求报文</param>
        /// <param name="callback">回调函数</param>
        /// <exception cref="Exception"></exception>
        public void SendAsync(List<byte> bytes, Action<Result<byte>> callback)
        {
            /// 有三方式可以做为异步解决方案
            /// 1、按同步思路调整为异步，使用Task
            /// 2、使用Socket的BeginReceive方法
            /// 3、发送与接收分离
            socket.Send(bytes.ToArray(), 0, bytes.Count, SocketFlags.None);

            Task.Run(() =>
            {
                lock (lockObj)
                {
                    Result<byte> result = new Result<byte>();

                    // 获取头部
                    byte[] headerBytes = new byte[6];
                    int count = socket.Receive(headerBytes, 0, 6, SocketFlags.None);
                    if (count == 0)
                        throw new Exception("未接收到响应数据");

                    // 数据PDU部分数据
                    int pduLen = BitConverter.ToInt16(new byte[] { headerBytes[5], headerBytes[4] });
                    byte[] pduBytes = new byte[pduLen];
                    count = socket.Receive(pduBytes, 0, pduLen, SocketFlags.None);
                    if (count == 0)
                        throw new Exception("未接收到响应数据");

                    result.Value.AddRange(headerBytes);
                    result.Value.AddRange(pduBytes);

                    callback?.Invoke(result);
                }
            });
        }

        /// <summary>
        /// 安全关闭连接
        /// </summary>
        /// <param name="socket"></param>
        private void SafeClose(Socket socket)
        {
            try
            {
                if (socket?.Connected ?? false) socket?.Shutdown(SocketShutdown.Both); //正常关闭连接
            }
            catch { }

            try
            {
                socket?.Close();
            }
            catch { }
        }

        /// <summary>
        /// 打开
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        Result ICommunicationUnit.Open(int timeout)
        {
            return Open(timeout);
        }

        /// <summary>
        /// 关闭
        /// </summary>
        /// <returns></returns>
        Result ICommunicationUnit.Close()
        {
            return Close();
        }
    }
}
