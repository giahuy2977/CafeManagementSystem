using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for InvoiceView.xaml (Tra cứu hóa đơn)
    /// </summary>
    public partial class InvoiceView : UserControl
    {
        public InvoiceView()
        {
            InitializeComponent();

            Loaded += (_, _) =>
            {
                if (DataContext is InvoiceViewModel vm)
                {
                    vm.LoadData();
                }
            };
        }
    }
}
