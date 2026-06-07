using Bloom.Communication.Common;
using Bloom.Communication.Component;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;

namespace Bloom.Communication.Modbus
{
    /// <summary>
    /// Modbus ASCII协议实现
    /// </summary>
    public class ModbusAscii : ModbusBase
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="portName">串口名称</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="dataBit">数据位</param>
        /// <param name="parity">校验位</param>
        /// <param name="stopBits">停止位</param>
        /// <param name="readTimeout">读取超时时间</param>
        public ModbusAscii(string portName, int baudRate, int dataBit, Parity parity, StopBits stopBits, int timeout = 1000)
        {
            this.communicationUnit = new Serial(portName, baudRate, dataBit, parity, stopBits, timeout);
        }

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">请求寄存器数量</param>
        /// <param name="respLen">正常响应字节数</param>
        /// <returns></returns>
        protected override List<byte> Read(byte slaveNum, byte funcCode, ushort startAddr, ushort count, ushort respLen)
        {
            // 组建请求报文
            List<byte> bytes = this.CreateReadPDU(slaveNum, funcCode, startAddr, count);

            // 添加LRC校验
            bytes = LRC.AddLRC(bytes.ToArray()).ToList();

            // 拼接ASCII格式报文
            var bytesStrArray = bytes.Select(b => b.ToString("X2")).ToList();
            string bytesStr = ":" + string.Join("", bytesStrArray) + "\r\n";
            List<byte> asciiBytes = new List<byte>(Encoding.ASCII.GetBytes(bytesStr));

            // 打开/检查通信组件的状态
            Result conn = this.communicationUnit.Open();
            if (!conn.IsSuccess)
            {
                throw new Exception(conn.Message);
            }

            // 发送请求报文
            Result<byte> response = this.communicationUnit.SendAndReceive(
                asciiBytes,                 // 发送的请求报文 
                (respLen + 4) * 2 + 3,      // 正常响应字节数    基础报文4个字节  数据部分respLen个字节  转成Ascii编码   *2   3个头尾字符
                13);                        // 异常响应报文长度  基础报文4个字节  数据部分1个字节  转成Ascii编码   *2   3个头尾字符

            if (!response.IsSuccess)
                throw new Exception(response.Message);

            // 从Ascii报文转换成数据报文
            List<byte> dataBytes = new List<byte>();
            string asciiStr = Encoding.ASCII.GetString(response.Value.ToArray(), 0, response.Value.Count);
            for (int i = 1; i < asciiStr.Length - 2; i += 2)
            {
                string temp = asciiStr[i].ToString() + asciiStr[i + 1].ToString();
                dataBytes.Add(Convert.ToByte(temp, 16));
            }

            // 校验检查（使用已解码的二进制数据）
            if (!LRC.CheckLRC(dataBytes.ToArray()))
            {
                throw new Exception("LRC校验检查不匹配");
            }

            // 检查异常报文
            if (dataBytes[1] > 0x80)
            {
                byte errorCode = dataBytes[2];
                throw new Exception(Errors[errorCode]);
            }

            // 解析
            List<byte> datas = dataBytes.GetRange(3, dataBytes.Count - 4);
            return datas;
        }

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="bytes">写入字节</param>
        protected override void Write(List<byte> bytes)
        {
            // 添加LRC校验
            bytes = LRC.AddLRC(bytes.ToArray()).ToList();

            // 拼接ASCII格式报文
            var bytesStrArray = bytes.Select(b => b.ToString("X2")).ToList();
            string bytesStr = ":" + string.Join("", bytesStrArray) + "\r\n";
            List<byte> asciiBytes = new List<byte>(Encoding.ASCII.GetBytes(bytesStr));

            // 打开/检查通信组件的状态
            Result conn = this.communicationUnit.Open();
            if (!conn.IsSuccess)
            {
                throw new Exception(conn.Message);
            }

            // 发送请求报文
            Result<byte> response = this.communicationUnit.SendAndReceive(
                asciiBytes,     // 发送的请求报文 
                7 * 2 + 3,      // 正常返回的长度    7 = 地址(1) + 功能码(1) + 字节数(1) + 数据(4) + LRC(1)  转成Ascii编码*2  3个头尾字符
                4 * 2 + 3);     // 异常响应报文长度   

            if (!response.IsSuccess)
                throw new Exception(response.Message);

            // 从Ascii报文转换成数据报文
            List<byte> dataBytes = new List<byte>();
            string asciiStr = Encoding.ASCII.GetString(response.Value.ToArray(), 0, response.Value.Count);
            for (int i = 1; i < asciiStr.Length - 2; i += 2)
            {
                string temp = asciiStr[i].ToString() + asciiStr[i + 1].ToString();
                dataBytes.Add(Convert.ToByte(temp, 16));
            }

            // 校验检查（使用已解码的二进制数据）
            if (!LRC.CheckLRC(dataBytes.ToArray()))
            {
                throw new Exception("LRC校验检查不匹配");
            }

            // 检查异常报文
            if (dataBytes[1] > 0x80)
            {
                byte errorCode = dataBytes[2];
                throw new Exception(Errors[errorCode]);
            }
        }
    }
}
