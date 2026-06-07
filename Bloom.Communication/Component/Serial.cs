using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Threading.Tasks;

namespace Bloom.Communication.Component
{
    /// <summary>
    /// 串口通信单元
    /// </summary>
    public class Serial : ICommunicationUnit
    {
        /// <summary>
        /// Modbus rtu  3.5   1.5 字符时间
        /// </summary>
        public int readTimeout { get; set; } = 50;

        /// <summary>
        /// 串口对象
        /// </summary>
        private SerialPort serialPort;

        /// <summary>
        /// 是否自动打开关闭
        /// </summary>
        protected bool isAutoOpen = true;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="portName">串口名称</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="dataBit">数据位</param>
        /// <param name="parity">校验位</param>
        /// <param name="stopBits">停止位</param>
        /// <param name="timeout">超时时间</param>
        public Serial(string portName, int baudRate, int dataBit, Parity parity, StopBits stopBits, int timeout = 1000)
        {
            if (serialPort == null) serialPort = new SerialPort();
            serialPort.PortName = portName;
            serialPort.BaudRate = baudRate;
            serialPort.DataBits = dataBit;
            serialPort.Parity = parity;
            serialPort.StopBits = stopBits;
            serialPort.ReadTimeout = timeout;
            serialPort.WriteTimeout = timeout;
        }

        /// <summary>
        /// 是否已打开
        /// </summary>
        public bool IsOpen => serialPort?.IsOpen ?? false;

        /// <summary>
        /// 打开
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public Result Open(int timeout)
        {
            Result result = new Result();
            serialPort?.Close();
            try
            {
                Stopwatch stopwatch = new Stopwatch();
                stopwatch.Start();
                while (stopwatch.ElapsedMilliseconds < timeout)
                {
                    if (serialPort.IsOpen)
                        break;

                    try
                    {
                        serialPort.Open();
                        break;
                    }
                    catch (System.IO.IOException)
                    {
                        Task.Delay(1).GetAwaiter().GetResult();
                    }
                }
                stopwatch.Stop();
                if (!serialPort.IsOpen)
                    throw new Exception("串口打开失败");
            }
            catch (Exception e)
            {
                result.IsSuccess = false;
                result.Message = e.Message;
            }

            isAutoOpen = false;
            return result;
        }

        /// <summary>
        /// 关闭
        /// </summary>
        public Result Close()
        {
            Result result = new Result();
            try
            {
                serialPort.DiscardInBuffer();
                serialPort.DiscardOutBuffer();
            }
            catch { /* 丢弃缓冲区数据失败不影响关闭 */ }

            try
            {
                serialPort.Close();
                serialPort.Dispose();
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
            }

            isAutoOpen = true;
            return result;
        }

        /// <summary>
        /// 发送并接收
        /// </summary>
        /// <param name="req"></param>
        /// <param name="receiveLen"></param>
        /// <param name="errorLen"></param>
        /// <returns></returns>
        public Result<byte> SendAndReceive(List<byte> bytes, int receiveLen, int errorLen)
        {
            Result<byte> result = new Result<byte>();

            if (serialPort?.IsOpen != true)
            {
                result.IsSuccess = false;
                result.Message = "串口已关闭";
                return result;
            }

            // 发送
            serialPort.Write(bytes.ToArray(), 0, bytes.Count);

            List<byte> respBytes = new List<byte>();
            try
            {
                while (respBytes.Count < receiveLen)
                {
                    byte data = (byte)serialPort.ReadByte();
                    respBytes.Add(data);
                }
            }
            catch (TimeoutException)
            {
                if (respBytes.Count != errorLen)
                {
                    result.IsSuccess = false;
                    result.Message = "接收报文超时";
                }
            }
            catch (Exception e)
            {
                result.IsSuccess = false;
                result.Message = e.Message;
            }
            finally
            {
                result.Value = respBytes;
            }

            return result;
        }
    }
}
