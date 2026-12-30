using Avalonia.Platform.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;

namespace JaSeq.DataHelper
{

    [SupportedOSPlatform("browser")]

    public partial class DataJsInterop
    {
        [JSImport("showJsMsg", "dataJs.js")]
        internal static partial void ShowJsMsg([JSMarshalAs<JSType.String>] string msg);


        [JSImport("set_JwtToken_Msg", "dataJs.js")]
        internal static partial void Set_JwtToken_Msg([JSMarshalAs<JSType.String>] string msg);


        [JSImport("get_JwtToken_Msg", "dataJs.js")]
        internal static partial string Get_JwtToken_Msg();


        [JSImport("get_JwtToken_TS", "dataJs.js")]
        internal static partial string Get_JwtToken_TS();


        [JSImport("set_JwtToken_TS", "dataJs.js")]
        internal static partial void Set_JwtToken_TS([JSMarshalAs<JSType.String>] string msg);


        [JSImport("set_SoftwariConfigure", "dataJs.js")]
        internal static partial void Set_SoftwariConfigure([JSMarshalAs<JSType.String>] string msg);

        [JSImport("get_SoftwariConfigure", "dataJs.js")]
        internal static partial string Get_SoftwariConfigure();

        [JSImport("get_DevID", "dataJs.js")]
        internal static partial string Get_DevID();






        [JSImport("set_Data_KeyValue", "dataJs.js")]
        internal static partial string Set_Data_KeyValue([JSMarshalAs<JSType.String>] string key, [JSMarshalAs<JSType.String>] string value);

        [JSImport("get_Data_KeyValue", "dataJs.js")]
        internal static partial string Get_Data_KeyValue([JSMarshalAs<JSType.String>] string key);


        public static string ddd()
        {
            if (OperatingSystem.IsBrowser())
            {
                var m1 = (Get_JwtToken_Msg());
                Set_JwtToken_Msg(DateTime.Now.ToString());
                ShowJsMsg("sss.123456");
                return m1;
            }
            else
            {
                return "m2";
            }

        }
    }
}
