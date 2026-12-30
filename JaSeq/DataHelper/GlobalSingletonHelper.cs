using Avalonia.Platform.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace JaSeq.DataHelper
{
    internal class GlobalSingletonHelper
    {
        /// <summary>
        /// 文件选择对象
        /// </summary>
        public static IStorageProvider StorageProvider { get; set; }

        /// <summary>
        /// 弹出层级
        /// </summary>
        public static TopLevel TopLevel { get; set; }
    }
}
