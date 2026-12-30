using JaSeq.DataHelper;
using JaSeq.Models;
using System;

namespace JaSeq.ViewModels
{
    public class SystemStateVM : ATSViewModelBaseV2<MainModel>
    {


        public DataClient DataClient { get; set; }

        /*
        protected void DoBackWorksOnce_Cnt()
        {
            Model.SystemState.Cnt++;
        }


        public override SensorResponse StartDaemon()
        {
            InsertBackWorkOne(DoBackWorksOnce_Cnt, 100);
            return base.StartDaemon();
        }


        public ReactiveCommand<Unit, Unit> SubmitCommand
        {
            get
            {
                return ReactiveCommand.Create(() =>
                {
                    Model.SystemState.Cnt += 1000;
                });
            }
        }
        */
    }
}
