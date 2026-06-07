using Bloom.Communication.Common;
using Bloom.Communication.Component;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Bloom.Communication.Modbus
{
    /// <summary>
    /// Modbus基类
    /// </summary>
    public abstract class ModbusBase : IDisposable
    {
        /// <summary>
        /// 异常信息
        /// </summary>
        protected static Dictionary<int, string> Errors { get; } = new Dictionary<int, string>
        {
            { 0x01, "非法功能码"},
            { 0x02, "非法数据地址"},
            { 0x03, "非法数据值"},
            { 0x04, "从站设备故障"},
            { 0x05, "确认，从站需要一个耗时操作"},
            { 0x06, "从站忙"},
            { 0x08, "存储奇偶性差错"},
            { 0x0A, "不可用网关路径"},
            { 0x0B, "网关目标设备响应失败"}
        };

        /// <summary>
        /// 字节序
        /// </summary>
        public EndianType EndianType { get; set; } = EndianType.ABCD;

        /// <summary>
        /// 通信单元（包含串口、以太网）
        /// </summary>
        public ICommunicationUnit communicationUnit { get; set; }

        #region 虚方法 具体由Modbus协议实现子类来实现

        /// <summary>
        /// 读取数据，返回原始字节数据，由具体的Modbus协议实现类来实现
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">读取寄存器数量</param>
        /// <param name="resLen">响应长度</param>
        /// <returns></returns>
        protected virtual List<byte> Read(byte slaveNum, byte funcCode, ushort startAddr, ushort count, ushort resLen) { return null; }

        /// <summary>
        /// 写入数据，由具体的Modbus协议实现类来实现
        /// </summary>
        /// <param name="bytes">要写入的字节数据</param>
        protected virtual void Write(List<byte> bytes) { }

        #region 读
        /// <summary>
        /// 读取线圈（线圈状态 、输入线圈）
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="dataCount">读取数据个数（线圈数量）</param>
        /// <returns></returns>
        public virtual Result<bool> ReadCoils(byte slaveNum, byte funcCode, ushort startAddr, ushort dataCount)
        {
            Result<bool> result = new Result<bool>();
            try
            {
                // Modbus一次最大传输字节数为250，线圈状态一个字节8个状态，所以一次最多传输240*8个状态
                for (ushort i = 0; i < dataCount; i += 240 * 8)
                {
                    startAddr += i;
                    ushort perCount = (ushort)Math.Min(dataCount - i, 240 * 8);

                    List<byte> bytes = this.Read(slaveNum, funcCode, startAddr, perCount
                        , (ushort)(Math.Ceiling(perCount * 1.0 / 8)));

                    result.Value.AddRange(this.ReadStatusByBytes(bytes, dataCount));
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
        /// 线圈读取
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="variable">变量名（如40001）</param>
        /// <param name="count">读取数据个数（线圈数量）</param>
        /// <returns></returns>
        public virtual Result<bool> ReadCoils(byte slaveNum, string variable, ushort dataCount)
        {
            byte funcCode;
            ushort startAddr;

            // 做地址解析
            this.AnalysisAddress(variable, out funcCode, out startAddr);
            return ReadCoils(slaveNum, funcCode, startAddr, dataCount);
        }

        /// <summary>
        /// 读取寄存器（保持型寄存器、输入寄存器）
        /// </summary>
        /// <typeparam name="T">T</typeparam>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="dataCount">读取数据个数</param>
        /// <returns></returns>
        public virtual Result<T> ReadRegisters<T>(byte slaveNum, byte funcCode, ushort startAddr, ushort dataCount)
        {
            Result<T> result = new Result<T>();

            // 每个数据占用的字节长度
            int len = Marshal.SizeOf(typeof(T));

            try
            {
                //总请求寄存器数量 读取数据个数 * 每个数据占用字节数 / 每个寄存器字节数（2）
                int reqCount = dataCount * len / 2;

                // 分组读取，因为Modbue一次最大传输字节数为250，所以一次最多传120个寄存器
                for (ushort i = 0; i < reqCount; i += 120)
                {
                    startAddr += i;
                    var tempCount = (ushort)Math.Min(reqCount - i, 120);
                    List<byte> bytes = this.Read(
                        slaveNum,
                        funcCode,
                        startAddr,                  // 起始地址
                        tempCount,                  // 寄存器数量
                        (ushort)(tempCount * 2));   // 正常响应报文字节数

                    result.Value.AddRange(this.ReadValuesByBytes<T>(bytes));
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
        /// 寄存器读取
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="variable">变量名（如40001）</param>
        /// <param name="dataCount">读取数据个数</param>
        /// <returns></returns>
        public virtual Result<T> ReadRegisters<T>(byte slaveNum, string variable, ushort dataCount)
        {
            byte funcCode;
            ushort startAddr;

            // 做地址解析
            this.AnalysisAddress(variable, out funcCode, out startAddr);
            return ReadRegisters<T>(slaveNum, funcCode, startAddr, dataCount);
        }

        /// <summary>
        /// 任意字节获取：比如字符串，针对保持型寄存
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="bytesCount">字节数</param>
        /// <returns></returns>
        public virtual Result<byte> ReadBytes(byte slaveNum, byte funcCode, ushort startAddr, ushort bytesCount)
        {
            Result<byte> result = new Result<byte>();

            // 请求寄存器数量 读取字节数 / 每个寄存器字节数（2）
            ushort reqCount = (ushort)Math.Ceiling(bytesCount * 1.0 / 2);

            try
            {
                // 分组读取，因为Modbue一次最大传输字节数为250
                for (ushort i = 0; i < reqCount; i += 120)
                {
                    // 起始地址/请求长度
                    startAddr += i;

                    // 寄存器数量（单次请求）
                    var tempCount = (ushort)Math.Min(reqCount - i, 120);

                    List<byte> datas = this.Read(
                        slaveNum,
                        funcCode,
                        startAddr,                  // 起始地址
                        tempCount,                  // 寄存器数量
                        (ushort)(tempCount * 2));   // 一次读取字节数

                    result.Value.AddRange(datas);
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
        /// 任意字节读取，针对保持型寄存器
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="variable">变量名</param>
        /// <param name="byteCount">字节数</param>
        /// <returns></returns>
        public virtual Result<byte> ReadBytes(byte slaveNum, string variable, ushort byteCount)
        {
            byte funcCode;
            ushort startAddr;

            // 做地址解析
            this.AnalysisAddress(variable, out funcCode, out startAddr);
            return ReadBytes(slaveNum, funcCode, startAddr, byteCount);
        }

        #endregion

        #region 写

        /// <summary>
        /// 写线圈（线圈状态 、输入线圈）
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="datas">写入数据</param>
        /// <returns></returns>
        public virtual Result<bool> WriteCoils(byte slaveNum, ushort startAddr, List<bool> datas)
        {
            Result<bool> result = new Result<bool>();
            try
            {
                List<byte> writeBytes = this.CreateWritePDU(
                    slaveNum,
                    15,                 // 默认多个线圈写入
                    startAddr,
                    (ushort)datas.Count,
                    (byte)Math.Ceiling(datas.Count * 1.0 / 8));

                // 组装写入报文 
                List<byte> bytes = new List<byte>();
                int index = 0;
                for (int i = 0; i < datas.Count; i++)
                {
                    // 每8个一个字节
                    if (i % 8 == 0)
                        bytes.Add(0x00);  // 初始值

                    index = bytes.Count - 1;
                    if (datas[i])
                    {
                        byte temp = (byte)(1 << (i % 8));   // 1左移对应的位数，得到对应位的值
                        bytes[index] |= temp;               // 将对应位的值与当前字节进行按位或运算，设置该位为1
                    }
                }

                writeBytes.AddRange(bytes);
                this.Write(writeBytes);
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
            }

            return result;
        }

        /// <summary>
        /// 写保持型寄存器
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="slaveNum">设备编号</param>
        /// <param name="startAddrss">起始地址</param>
        /// <param name="datas">写入数据</param>
        /// <returns></returns>
        public virtual Result<bool> WriteRegisters<T>(byte slaveNum, ushort startAddrss, List<T> datas)
        {
            Result<bool> result = new Result<bool>();
            try
            {
                // 当前写入数据中每个数据所需要的字节数
                int len = Marshal.SizeOf(typeof(T));

                List<byte> writeBytes = this.CreateWritePDU(
                    slaveNum,
                    16,                 // 默认多个寄存器写入
                    startAddrss,
                    (ushort)(len * datas.Count / 2),
                    (byte)(len * datas.Count));

                // 组装写入报文  
                for (int i = 0; i < datas.Count; i++)
                {
                    // 获取每个数字的字节
                    dynamic tempData = datas[i];
                    byte[] temeByte = BitConverter.GetBytes(tempData);

                    // 调整字节序
                    temeByte = EndianConversion.ByteFormatting(temeByte);
                    writeBytes.AddRange(temeByte);
                }

                this.Write(writeBytes);
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
            }
            return result;
        }

        #endregion

        /// <summary>
        /// 以字节的形式写入多个寄存器，默认使用16功能码
        /// </summary>
        /// <param name="slaveNum"></param>
        /// <param name="startAddr"></param>
        /// <param name="bytes"></param>
        /// <returns></returns>
        public virtual Result<bool> WriteBytes(byte slaveNum, ushort startAddr, List<byte> bytes)
        {
            Result<bool> result = new Result<bool>();

            try
            {
                List<byte> reqBytes = this.CreateWritePDU(slaveNum, 16, startAddr,
                      (ushort)Math.Ceiling(bytes.Count * 1.0 / 2),// 寄存器数量
                      (byte)(bytes.Count + (bytes.Count % 2)));// 当只有奇数个字节的时候，被齐一个

                reqBytes.AddRange(bytes);
                if (bytes.Count % 2 > 0)
                    reqBytes.Add(0x00);
                // 调整顺序


                this.Write(reqBytes);
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
            }
            return result;
        }
        #endregion


        /// <summary>
        /// 地址解析，如40001、40100.1 由业务层面处理
        /// 
        /// </summary>
        /// <param name="address"></param>
        /// <param name="funcCode"></param>
        /// <param name="sa"></param>
        private void AnalysisAddress(string address, out byte funcCode, out ushort startAddr)
        {
            funcCode = 0;
            switch (address[0])
            {
                case '0':
                    funcCode = 1;
                    break;
                case '1':
                    funcCode = 2;
                    break;
                case '3':
                    funcCode = 4;
                    break;
                case '4':
                    funcCode = 3;
                    break;
            }

            startAddr = (ushort)(ushort.Parse(address.Substring(1)) - 1);
        }

        #region 通用方法

        /// <summary>
        /// 获取读取基础报文（设备地址+PDU）
        /// </summary>
        /// <param name="slaveNum">从站地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">读取寄存器数量</param>
        /// <returns></returns>
        public List<byte> CreateReadPDU(byte slaveNum, byte funcCode, ushort startAddr, ushort count)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(slaveNum);
            bytes.Add(funcCode);

            bytes.Add((byte)(startAddr >> 8));      // 高字节
            bytes.Add((byte)(startAddr & 0xFF));    //低字节

            bytes.Add((byte)(count >> 8));          // 高字节
            bytes.Add((byte)(count & 0xFF));        //低字节

            return bytes;
        }

        /// <summary>
        /// 获取写入基础报文（设备地址+PDU）
        /// </summary>
        /// <param name="slaveNum">设备地址</param>
        /// <param name="funcCode">功能码</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">写入寄存器数量</param>
        /// <param name="byteLen">字节长度</param>
        /// <returns></returns>
        public List<byte> CreateWritePDU(byte slaveNum, byte funcCode, ushort startAddr, ushort count, byte byteLen)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(slaveNum);
            bytes.Add(funcCode);

            bytes.Add((byte)(startAddr >> 8));
            bytes.Add((byte)(startAddr & 0xFF));

            // 写了入寄存器数量  保持型寄存器： ushort  一个寄存器   float   二个寄存器
            bytes.Add((byte)(count >> 8));
            bytes.Add((byte)(count & 0xFF));

            // 写入字节数
            bytes.Add(byteLen);
            return bytes;
        }

        /// <summary>
        /// 解析字节中的线圈状态
        /// </summary>
        /// <param name="bytes"></param>
        /// <param name="count"></param>
        /// <returns></returns>
        public List<bool> ReadStatusByBytes(List<byte> bytes, int count)
        {
            List<bool> result = new List<bool>();
            int sum = 0;
            for (int j = 0; j < bytes.Count; j++)
            {
                for (int k = 0; k < 8; k++)
                {
                    // 遍历每个字节中的每个位
                    byte temp = (byte)(1 << k);
                    result.Add((bytes[j] & temp) != 0);
                    sum++;
                    if (sum == count)
                        break;
                }
            }

            return result;
        }

        /// <summary>
        /// 字段转为对象数据列表（利用反射）
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="dataBytes">数据字节</param>
        /// <returns></returns>
        public List<T> ReadValuesByBytes<T>(List<byte> dataBytes)
        {
            List<T> result = new List<T>();

            // 获取类型占用的字节长度 
            int length = Marshal.SizeOf(typeof(T));

            #region 利用反射，根据数据类型获取对应转换方法
            Type tBitConverter = typeof(BitConverter);
            MethodInfo[] mis = tBitConverter.GetMethods(BindingFlags.Public | BindingFlags.Static);
            MethodInfo method = mis.FirstOrDefault(x => x.ReturnType == typeof(T) && x.GetParameters().Length == 2) as MethodInfo;
            if (method == null)
                throw new Exception("转换数据类型出错：未找到匹配的数据类型转换方法");
            #endregion

            for (int i = 0; i < dataBytes.Count; i += length)
            {
                byte[] tempBytes = dataBytes.GetRange(i, length).ToArray();
                tempBytes = EndianConversion.ByteFormatting(tempBytes);
                result.Add((T)method.Invoke(tBitConverter, new object[] { tempBytes, 0 }));
            }

            return result;
        }
        #endregion

        /// <summary>
        /// 打开
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public Result Open(int timeout = 1000)
        {
            return this.communicationUnit.Open(timeout);
        }

        /// <summary>
        /// 关闭
        /// </summary>
        public Result Close()
        {
            return this.communicationUnit.Close();
        }

        public void Dispose()
        {
            if (this.communicationUnit != null)
                this.Close();
        }
    }
}
