using System.Windows.Controls;
using Sms.Tools.Services;
using Sms.Tools.ViewModels;

namespace Sms.Tools.Views;

public partial class CoverageView : UserControl
{
    public CoverageView()
    {
        InitializeComponent();
        DataContext = new CoverageViewModel(new InstructionService());
    }
}
