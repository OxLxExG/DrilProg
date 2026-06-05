using CommunityToolkit.Mvvm.Input;
using Core;
using Global;

namespace WpfDialogs
{

    /// <summary>
    /// Логика взаимодействия для DocRoot.xaml
    /// </summary>
    [RegService(typeof(IMenuItemClient), IsSingle: false)]
    public partial class DocRoot : DockUserControl, IMenuItemClient
    {
        static CommandMenuItemVM? _menuCreate;
        public DocRoot()
        {
            if (_menuCreate == null)
            {
                _menuCreate = new CommandMenuItemVM
                {
                    ContentID = "globalDocRoot",
                    Header = "BLA 0",
                    Priority = 2000,
                    Command = new RelayCommand(() => RootDockManagerVM.Current?.AddOrGet(nameof(ToolVM))?.Focus())
                };
            }
            InitializeComponent();
        }
        void IMenuItemClient.AddStaticMenus(IMenuItemServer _menuItemServer)
        {
            _menuItemServer.Add(RootMenusID.NShow, new[]{ DocRoot._menuCreate!, });
        }
    }
}
