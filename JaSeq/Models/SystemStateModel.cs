using Avalonia.Threading;
using JaSeq.ViewModels;
using SensorAutoTestServiceStandard;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JaSeq.Models
{
    public class SystemStateModel : ATSModelBase
    {
        private int _cnt;
        public int Cnt
        {
            get { return _cnt; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => Cnt = value);
                }
                else
                {
                    SetProperty(ref _cnt, value);
                }
            }
        }

        private string _userPhone = "";
        public string UserPhone
        {
            get { return _userPhone; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => UserPhone = value);
                }
                else
                {
                    SetProperty(ref _userPhone, value);
                }
            }
        }

        private string _userName = "";
        public string UserName
        {
            get { return _userName; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => UserName = value);
                }
                else
                {
                    SetProperty(ref _userName, value);
                }
            }
        }

        public string JwtToken { get; set; }

        #region NewString

        private bool _isLoginVisible = false;

        /// <summary>
        /// 是否显示登录页。当前版本取消登录页，启动后直接进入主页面，该标记保留供后续使用。
        /// </summary>
        public bool IsLoginVisible
        {
            get { return _isLoginVisible; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => IsLoginVisible = value);
                }
                else
                {
                    SetProperty(ref _isLoginVisible, value);
                }
            }
        }

        private bool _loadIsEnable = false;

        /// <summary>
        /// 是否正在加载
        /// </summary>
        public bool LoadIsEnable
        {
            get { return _loadIsEnable; }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => LoadIsEnable = value);
                }
                else
                {
                    SetProperty(ref _loadIsEnable, value);
                }
            }
        }


        #endregion
    }
}
