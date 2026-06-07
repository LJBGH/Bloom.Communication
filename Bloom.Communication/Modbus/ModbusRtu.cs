using Bloom.Communication.Common;
using Bloom.Communication.Component;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;

namespace Bloom.Communication.Modbus
{
    /// <summary>
    /// Modbus RTU协议实现
    /// </summary>
    public class ModbusRtu : ModbusBase
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="portName">串口名称</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="dataBit">数据位</param>
        /// <param name="parity">奇偶校验</param>
        /// <param name="stopBits">停止位</param>
        /// <param name="timeout">读取超时时间</param>
        public ModbusRtu(string portName, int baudRate, int dataBit, Parity parity, StopBits stopBits, int timeout = 1000)
        {
            this.communicationUnit = new Serial(portName, baudRate, dataBit, parity, stopBits, timeout);
        }

        #region 读

        /// <summary>
        /// 读取数据请求
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">请求寄存器数量</param>
        /// <param name="resLength">正常响应字节数</param>
        /// <returns></returns>
        protected override List<byte> Read(byte slaveNum, byte funcCode, ushort startAddr, ushort count, ushort resLength)
        {
            // 组建请求报文
            List<byte> dataBytes = this.CreateReadPDU(slaveNum, funcCode, startAddr, count);

            // 计算并拼接CRC校验码
            dataBytes = CRC.AddCRC16(dataBytes.ToArray()).ToList();

            // 打开通信组件的状态
            Result connn = Open(1000);
            if (!connn.IsSuccess)
                throw new Exception(connn.Message);

            // 发送请求报文
            Result<byte> response = this.communicationUnit.SendAndReceive(
                dataBytes,          // 发送的请求报文 
                resLength + 5,      // 正常响应字节
                5);                 // 异常响应报文长度
            if (!response.IsSuccess)
                throw new Exception(response.Message);

            // CRC校验检查
            if (!CRC.CheckCRC16(response.Value.ToArray()))
                throw new Exception("CRC校验检查不匹配");

            // 检查异常报文
            if (response.Value[1] > 0x80)
            {
                byte errorCode = response.Value[2];
                throw new Exception(Errors[errorCode]);
            }

            // 解析
            List<byte> datas = response.Value.GetRange(3, response.Value.Count - 5);
            return datas;
        }
        #endregion

        #region 写

        /// <summary>
        /// 写如保持寄存器（默认使用多写）
        /// </summary>
        /// <param name="bytes"></param>
        protected override void Write(List<byte> bytes)
        {
            // 计算并拼接CRC校验码
            bytes = CRC.AddCRC16(bytes.ToArray()).ToList();

            // 打开通信组件的状态
            Result connn = Open(1000);
            if (!connn.IsSuccess)
                throw new Exception(connn.Message);

            // 发送请求报文
            Result<byte> response = this.communicationUnit.SendAndReceive(
                bytes,      // 发送的请求报文 
                8,          // 正常返回的长度
                5);         // 异常响应报文长度

            if (!response.IsSuccess)
                throw new Exception(response.Message);

            // CRC校验检查
            if (!CRC.CheckCRC16(response.Value.ToArray()))
                throw new Exception("CRC校验检查不匹配");

            // 检查异常报文
            if (response.Value[1] > 0x80)
            {
                byte errorCode = response.Value[2];
                throw new Exception(Errors[errorCode]);
            }
        }
        #endregion
    }
}
