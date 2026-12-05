using System.Windows.Controls;
using Sms.Debugger.ViewModels;

namespace Sms.Debugger.Views;

public partial class DebugView : UserControl
{
    public DebugView()
    {
        InitializeComponent();
        DataContext = new DebugViewModel();
    }
}
