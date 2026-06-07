using Bloom.Communication.Component;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Bloom.Communication.Modbus
{
    /// <summary>
    /// Modbus TCP协议实现
    /// </summary>
    public class ModbusTcp : ModbusBase
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="timeout">读取超时时间</param>
        public ModbusTcp(string ip, int port = 502, int timeout = 1000)
        {
            // 通信单元是收当前对象的构造函数决定的
            this.communicationUnit = new Ethernet(ip, port, timeout);
        }

        /// <summary>
        /// 事务处理标识符，每次请求加1，范围0-65535
        /// </summary>
        int txId = 0;

        /// <summary>
        /// 读取
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">寄存器数量</param>
        /// <param name="respLen">正常相应长度</param>
        /// <returns></returns>
        protected override List<byte> Read(byte slaveNum, byte funcCode, ushort startAddr, ushort count, ushort respLen)
        {
            // 组建请求报文
            List<byte> dataBytes = this.CreateReadPDU(slaveNum, funcCode, startAddr, count);

            // 拼接ADU头
            List<byte> headerBytes = new List<byte>();

            // 设置事务处理标识符
            txId++;
            txId %= 65536;
            headerBytes.Add((byte)(txId >> 8)); // 高字节 还可以写成(byte)(tid >> 8)
            headerBytes.Add((byte)(txId & 0xFF)); // 低字节 还可以写成(byte)(tid & 0xFF)

            // pid
            headerBytes.Add(0x00);
            headerBytes.Add(0x00);

            // len
            headerBytes.Add((byte)(dataBytes.Count >> 8));
            headerBytes.Add((byte)(dataBytes.Count & 0xFF));

            headerBytes.AddRange(dataBytes);

            // 打开/检查通信组件的状态
            Result connn = this.communicationUnit.Open(100);
            if (!connn.IsSuccess)
            {
                throw new Exception(connn.Message);
            }

            // 发送请求报文
            Result<byte> resp = this.communicationUnit.SendAndReceive(
                headerBytes,    // 发送的请求报文 
                0,              // 正常响应字节
                0);             // 异常响应报文长度

            if (!resp.IsSuccess)
                throw new Exception(resp.Message);

            // 将Header部分移除
            resp.Value.RemoveRange(0, 6);

            // 检查异常报文
            if (resp.Value[1] > 0x80)
            {
                byte errorCode = resp.Value[2];
                throw new Exception(Errors[errorCode]);
            }

            // 解析
            List<byte> datas = resp.Value.GetRange(3, resp.Value.Count - 3);
            return datas;
        }

        /// <summary>
        /// 写入
        /// </summary>
        /// <param name="bytes"></param>
        /// <exception cref="Exception"></exception>
        protected override void Write(List<byte> bytes)
        {
            // 拼接ADU头
            List<byte> headerBytes = new List<byte>();

            // 事务处理标识符
            txId++;
            txId %= 65536;
            headerBytes.Add((byte)(txId >> 8));      // 高字节 
            headerBytes.Add((byte)(txId & 0xFF));    // 低字节

            // pid
            headerBytes.Add(0x00);
            headerBytes.Add(0x00);

            // len
            headerBytes.Add((byte)(bytes.Count >> 8));
            headerBytes.Add((byte)(bytes.Count & 0xFF));

            headerBytes.AddRange(bytes);

            // 打开/检查通信组件的状态
            Result connn = this.communicationUnit.Open(100);
            if (!connn.IsSuccess)
            {
                throw new Exception(connn.Message);
            }

            // 发送请求报文
            Result<byte> resp = this.communicationUnit.SendAndReceive(
                headerBytes,    // 发送的请求报文 
                0,              // 正常返回的长度
                0);             // 异常响应报文长度

            if (!resp.IsSuccess)
                throw new Exception(resp.Message);

            // 将Header部分移除
            resp.Value.RemoveRange(0, 6);

            // 检查异常报文
            if (resp.Value[1] > 0x80)
            {
                byte errorCode = resp.Value[2];
                throw new Exception(Errors[errorCode]);
            }
        }

        /// <summary>
        /// 异步读取
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">寄存器数量</param>
        /// <param name="callbackt">回调函数</param>
        public void ReadRegistersAsync<T>(byte slaveNum, byte funcCode, ushort startAddr, ushort count, Action<Result<T>> callbackt)
        {
            // 此数据类型的字节长度
            int typeByteLen = Marshal.SizeOf(typeof(T));

            // 如果读取多个寄存器，长度是单个寄存器的两倍
            ushort len = count > 1 ? (ushort)(typeByteLen * 2) : (ushort)typeByteLen;

            // 组建请求报文
            List<byte> dataBytes = this.CreateReadPDU(slaveNum, funcCode, startAddr, len);

            // 拼接ADU头
            List<byte> headerBytes = new List<byte>();

            // 事务处理标识符
            txId++;
            txId %= 65536;
            headerBytes.Add((byte)(txId >> 8));
            headerBytes.Add((byte)(txId & 0xFF));

            // pid
            headerBytes.Add(0x00);
            headerBytes.Add(0x00);

            // len
            headerBytes.Add((byte)(dataBytes.Count >> 8));
            headerBytes.Add((byte)(dataBytes.Count & 0xFF));

            headerBytes.AddRange(dataBytes);

            Result conn = this.communicationUnit.Open();
            if (!conn.IsSuccess)
            {
                throw new Exception(conn.Message);
            }

            (this.communicationUnit as Ethernet).SendAsync(
                   headerBytes, resp =>
                   {
                       // 通信单元异步返回的结果
                       // 这个结果里可以拿到返回的报文字节
                       if (!resp.IsSuccess)
                           throw new Exception(resp.Message);

                       // 将Header部分移除
                       resp.Value.RemoveRange(0, 6);

                       // 检查异常报文
                       if (resp.Value[1] > 0x80)
                       {
                           byte errorCode = resp.Value[2];
                           throw new Exception(Errors[errorCode]);
                       }
                       // 解析
                       List<byte> datas = resp.Value.GetRange(3, resp.Value.Count - 3);

                       Result<T> result = new Result<T>();
                       result.Value.AddRange(this.ReadValuesByBytes<T>(datas));
                       callbackt?.Invoke(result);
                   });
        }
    }
}
