using Bloom.Communication.Modbus;
using System.IO.Ports;
using System.Text;

namespace Bloom.Communication.Test
{
    public class ModbusAsciiTest
    {
        ModbusAscii modbusAscii;
        private void Init()
        {
            modbusAscii = new ModbusAscii("COM5", 9600, 8, Parity.None, StopBits.One);
        }

        [Fact]
        public void ReadCoilStatusTest() //线圈读取测试
        {
            Init();
            var result = modbusAscii.ReadCoils(1, 1, 0, 10);
            if (!result.IsSuccess)
            {
                throw new Exception("读取失败");
            }
        }


        [Fact]
        public void WriteCoilStatusTest() //线圈写入测试
        {
            Init();
            var result = modbusAscii.WriteCoils(1, 0, new List<bool> { false, false, false, true, true, false, true, true, false, false });
            if (!result.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }

        [Fact]
        public void ReadHoldingRegistersTest() //寄存器读取测试
        {
            Init();
            var result1 = modbusAscii.ReadRegisters<ushort>(1, 3, 0, 2);
            var result2 = modbusAscii.ReadRegisters<int>(1, 3, 2, 1);
            var result3 = modbusAscii.ReadRegisters<float>(1, 3, 4, 1);
            var result4 = modbusAscii.ReadRegisters<double>(1, 3, 6, 1);

            if (!result1.IsSuccess || !result2.IsSuccess || !result3.IsSuccess || !result4.IsSuccess)
            {
                throw new Exception("读取失败");
            }
        }

        [Fact]
        public void WriteHoldingRegistersTest() //寄存器写入测试
        {
            Init();
            var result1 = modbusAscii.WriteRegisters<ushort>(1, 0, new List<ushort> { 10, 50 });
            var result2 = modbusAscii.WriteRegisters<int>(1, 2, new List<int> { 123456 });
            var result3 = modbusAscii.WriteRegisters<float>(1, 4, new List<float> { 3.12345f });
            var result4 = modbusAscii.WriteRegisters<double>(1, 6, new List<double> { 12345678.1526 });

            if (!result1.IsSuccess || !result2.IsSuccess || !result3.IsSuccess || !result4.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }

        [Fact]
        public void ReadByteTest() // 字节读取测试
        {
            Init();
            var result = modbusAscii.ReadBytes(1, 3, 10, 20);
            if (!result.IsSuccess) 
            {
                throw new Exception("读取失败");
            }

            var str = Encoding.UTF8.GetString(result.Value.ToArray());
        }

        [Fact]
        public void WriteByteTest() // 字节写入测试
        {
            Init();
            string str = "读取字节测试a";
            var result = modbusAscii.WriteBytes(1, 10, Encoding.UTF8.GetBytes(str).ToList());
            if (!result.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }
    }
}
