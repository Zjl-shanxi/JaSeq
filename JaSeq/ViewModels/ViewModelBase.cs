using SensorAutoTestServiceStandard;

namespace JaSeq.ViewModels;

//public class ViewModelBase : ReactiveObject
//{
//}

//public class ATSViewModelBaseV3 : ATSViewModelBase
//{
//    public static bool IsMode_Web { get; set; }
//    //public static DispatcherQueue? UIThread { get; set; }
//}

public class ATSViewModelBaseV2<T> : ATSViewModelBase where T : ATSModelBase, new()
{
    //public static System.ServiceModel.Dispatcher UIThread { get; set; }

    protected T? _model;

    public virtual T Model
    {
        get
        {
            if (_model == null)
            {
                _model = new T();
            }

            return _model;
        }
        set
        {
            SetProperty(ref _model, value);
            return;
            //if (UIThread == null)
            //{
            //    _model = value;
            //    return;
            //}
            //if (UIThread.HasThreadAccess)
            //{
            //    SetProperty(ref _model, value);
            //    return;
            //}
            //else
            //{
            //    UIThread.TryEnqueue(() =>
            //    {
            //        Model = value;
            //    });
            //}

            //if (Thread.CurrentThread == UIThreadth)
            //{
            //    SetProperty(ref _model, value);
            //    return;
            //}
            //UIThread.RunAsync(CoreDispatcherPriority.Normal, () =>
            //{
            //    _model = value;
            //    OnPropertyChanged("Model");
            //});
            //UIThread.Invoke((Action)delegate
            //{
            //    _model = value;
            //    OnPropertyChanged("Model");
            //}, new object[0]);
        }
    }
}
