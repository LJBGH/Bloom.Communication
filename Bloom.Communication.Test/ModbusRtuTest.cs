using Bloom.Communication.Modbus;
using System.IO.Ports;
using System.Text;

namespace Bloom.Communication.Test
{
    public class ModbusRtuTest
    {
        ModbusRtu modbusRtu;
        private void Init()
        {
            modbusRtu = new ModbusRtu("COM5", 9600, 8, Parity.None, StopBits.One);
        }

        [Fact]
        public void ReadCoilStatusTest() //线圈读取测试
        {
            Init();
            var result = modbusRtu.ReadCoils(1, 1, 0, 10);
            if (!result.IsSuccess)
            {
                throw new Exception("读取失败");
            }
        }


        [Fact]
        public void WriteCoilStatusTest() //线圈写入测试
        {
            Init();
            var result = modbusRtu.WriteCoils(1, 0, new List<bool> { true, true, false, true, true, false, true, true, false, false });
            if (!result.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }

        [Fact]
        public void ReadHoldingRegistersTest() //寄存器读取测试
        {
            Init();
            var result1 = modbusRtu.ReadRegisters<ushort>(1, 3, 0, 2);
            var result2 = modbusRtu.ReadRegisters<int>(1, 3, 2, 1);
            var result3 = modbusRtu.ReadRegisters<float>(1, 3, 4, 1);
            var result4 = modbusRtu.ReadRegisters<double>(1, 3, 6, 1);

            if (!result1.IsSuccess || !result2.IsSuccess || !result3.IsSuccess || !result4.IsSuccess)
            {
                throw new Exception("读取失败");
            }
        }

        [Fact]
        public void WriteHoldingRegistersTest() //寄存器写入测试
        {
            Init();
            var result1 = modbusRtu.WriteRegisters<ushort>(1, 0, new List<ushort> { 20, 30 });
            var result2 = modbusRtu.WriteRegisters<int>(1, 2, new List<int> { 1234567 });
            var result3 = modbusRtu.WriteRegisters<float>(1, 4, new List<float> { 3.145f });
            var result4 = modbusRtu.WriteRegisters<double>(1, 6, new List<double> { 1234567.1526 });

            if (!result1.IsSuccess || !result2.IsSuccess || !result3.IsSuccess || !result4.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }

        [Fact]
        public void ReadByteTest() // 字节读取测试
        {
            Init();
            var result = modbusRtu.ReadBytes(1, 3, 10, 20);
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
            var result = modbusRtu.WriteBytes(1, 10, Encoding.UTF8.GetBytes(str).ToList());
            if (!result.IsSuccess)
            {
                throw new Exception("写入失败");
            }
        }
    }
}
