using Bloom.Communication.Modbus;
using System.IO.Ports;
using System.Text;

namespace Bloom.Communication.Test
{
    public class ModbusTcpTest
    {
        ModbusTcp modbusTcp;
        private void Init()
        {
            modbusTcp = new ModbusTcp("127.0.0.1", 502);
        }

        [Fact]
        public void ReadCoilStatusTest() //线圈读取测试
        {
            Init();
            var result = modbusTcp.ReadCoils(1, 1, 0, 10);
            if (!result.IsSuccess)
            {
                throw new Exception("读取失败");
            }
        }


        [Fact]
        public void WriteCoilStatusTest() //线圈写入测试
        {
            Init();
            var result = modbusTcp.WriteCoils(1, 0, new List<bool> { false, true, true, true, true, false, true, true, false, false });
            if (!result.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }

        [Fact]
        public void ReadHoldingRegistersTest() //寄存器读取测试
        {
            Init();
            var result1 = modbusTcp.ReadRegisters<ushort>(1, 3, 0, 2);
            var result2 = modbusTcp.ReadRegisters<int>(1, 3, 2, 1);
            var result3 = modbusTcp.ReadRegisters<float>(1, 3, 4, 1);
            var result4 = modbusTcp.ReadRegisters<double>(1, 3, 6, 1);

            if (!result1.IsSuccess || !result2.IsSuccess || !result3.IsSuccess || !result4.IsSuccess)
            {
                throw new Exception("读取失败");
            }
        }

        [Fact]
        public void WriteHoldingRegistersTest() //寄存器写入测试
        {
            Init();
            var result1 = modbusTcp.WriteRegisters<ushort>(1, 0, new List<ushort> { 10, 11 });
            var result2 = modbusTcp.WriteRegisters<int>(1, 2, new List<int> { 1234567 });
            var result3 = modbusTcp.WriteRegisters<float>(1, 4, new List<float> { 3.145f });
            var result4 = modbusTcp.WriteRegisters<double>(1, 6, new List<double> { 1234567.1526 });

            if (!result1.IsSuccess || !result2.IsSuccess || !result3.IsSuccess || !result4.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }

        [Fact]
        public void ReadByteTest() // 字节读取测试
        {
            Init();
            var result = modbusTcp.ReadBytes(1, 3, 10, 20);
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
            string str = "读取字节测试";
            var result = modbusTcp.WriteBytes(1, 10, Encoding.UTF8.GetBytes(str).ToList());
            if (!result.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }
    }
}
