using Avalonia.Threading;
using SensorAutoTestServiceStandard;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JaSeq.Models
{
    public class SystemMapModel
    {
        public LastUserInfo UserInfo { get; set; } = new LastUserInfo();
    }

    public class LastUserInfo : ATSModelBase
    {
        #region OldString

        /**

               public string name { get; set; }

               public string phone { get; set; }


               public string token { get; set; }
        **/

        #endregion

        #region NewString

        private string _name;

        public string name
        {
            get { return _name; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => name = value);
                }
                else
                {
                    SetProperty(ref _name, value);
                }
            }
        }

        private string _phone;

        public string phone
        {
            get { return _phone; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => phone = value);
                }
                else
                {
                    SetProperty(ref _phone, value);
                }
            }
        }

        private string _token;

        public string token
        {
            get { return _token; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => token = value);
                }
                else
                {
                    SetProperty(ref _token, value);
                }
            }
        }

        #endregion
    }
}
