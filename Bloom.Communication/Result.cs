using System;
using System.Collections.Generic;

namespace Bloom.Communication
{
    /// <summary>
    /// 日记记录委托定义
    /// </summary>
    /// <param name="message"></param>
    /// <param name="ex"></param>
    public delegate void LoggerDelegate(string message, Exception ex = null);

    /// <summary>
    /// Result
    /// </summary>
    public class Result
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; } = true;

        /// <summary>
        /// 错误信息
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// 异常
        /// </summary>
        public Exception Exception { get; set; }
    }

    /// <summary>
    /// 返回结果
    /// </summary>
    public class Result<T> : Result
    {
        public List<T> Value { get; set; } = new List<T>();

        public Result() : this(true, "OK") { }

        public Result(bool isSuccess, string message) : this(isSuccess, message, new List<T>()) { }

        public Result(bool isSuccess, string message, List<T> value)
        {
            this.IsSuccess = isSuccess; Message = message; Value = value;
        }
    }
}
