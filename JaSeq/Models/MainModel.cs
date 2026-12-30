using Avalonia.Threading;

using SensorAutoTestServiceStandard;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JaSeq.Models
{
    public class MainModel : ATSModelBase
    {
        private SystemStateModel _systemState = new SystemStateModel();

        /// <summary>
        /// 系统状态类
        /// </summary>
        public SystemStateModel SystemState
        {
            get
            {
                return _systemState;
            }
            set
            {
                if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Invoke(() => SystemState = value);
                }
                else
                {
                    SetProperty(ref _systemState, value);
                }
            }
        }

        private SshForwardModel? _sshForward;

        /// <summary>
        /// SSH 代理（端口转发）页面数据节点。
        /// </summary>
        public SshForwardModel SshForward
        {
            get
            {
                if (_sshForward == null)
                {
                    _sshForward = new SshForwardModel();
                }

                return _sshForward;
            }
        }

        private LogPanelModel? _log;

        /// <summary>
        /// 右侧运行日志面板数据节点：面板展开状态、日志开关与公共日志集合。
        /// <para>所有模块的界面反馈都汇总到这里，避免逐条弹出右上角通知遮挡窗口按钮。</para>
        /// </summary>
        public LogPanelModel Log
        {
            get
            {
                if (_log == null)
                {
                    _log = new LogPanelModel();
                }

                return _log;
            }
        }



        private SystemMapModel? _systemparam;

        public SystemMapModel Systemparam
        {
            set
            {
                _systemparam = value;
            }
            get
            {
                if (_systemparam == null)
                {
                    _systemparam = new SystemMapModel();
                }

                return _systemparam;
            }
        }

      
    }
}
