using System;
using System.Linq;

namespace Bloom.Communication.Common
{
    /// <summary>
    /// LRC验证（基于Modbus等标准）
    /// </summary>
    public class LRC
    {
        /// <summary>
        /// 计算LRC校验码并拼接到数据末尾
        /// </summary>
        /// <param name="value">原始数据</param>
        /// <returns>带LRC校验码的数据</returns>
        public static byte[] AddLRC(byte[] value)
        {
            if (value == null) return null;

            int sum = 0;
            foreach (byte b in value)
            {
                sum += b;
            }

            // 计算LRC：取反 + 1（即负数的低8位）
            byte lrc = (byte)(-sum); // 等价于 (256 - (sum % 256)) % 256
            return value.Concat(new byte[] { lrc }).ToArray();
        }

        /// <summary>
        /// 检查LRC校验码是否正确
        /// </summary>
        /// <param name="value">包含LRC校验码的数据</param>
        /// <returns>校验是否通过</returns>
        public static bool CheckLRC(byte[] value)
        {
            if (value == null || value.Length == 0)
                throw new ArgumentException("LRC参数为空或长度为0");

            int dataLength = value.Length - 1;
            byte[] data = new byte[dataLength];
            Array.Copy(value, 0, data, 0, dataLength);

            byte computedLrc = (byte)(-data.Sum(b => (int)b));
            return computedLrc == value[value.Length - 1];
        }
    }
}