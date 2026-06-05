using CommunityToolkit.Mvvm.Input;
using Core;
using System.Linq;
using System.Windows;

namespace HorizontDrilling.ViewModels
{
    public class MenuHidden : CommandMenuItemVM { }

    public class MenuHiddens: OnSubMenuOpenMenuItemVM
    {
        public static MenuHiddens? Instance;

        public MenuHiddens() 
        {
            Instance = this;
          //  IconSource = "pack://application:,,,/Images/DockPane.PNG";
            Priority = 20;
            Header = Properties.Resources.m_Hidden;
            ContentID = RootMenusID.NHidden;

            VMBaseForm.OnVisibleRequest += f => IsEnable = HasHiddenForms();
            RootDockManagerVM.FormsCleared += (d, e) => IsEnable = false;
            RootDockManagerVM.FormsLoaded +=(d, e) => IsEnable = HasHiddenForms(); 


            IsEnable = HasHiddenForms();

            Items.Add(
                        new MenuHidden
                        {
                            Header = Properties.Resources.m_ShowAll,
                            Priority = 0,
                            Command = new RelayCommand(() =>
                            {
                                foreach (var form in RootDockManagerVM.Current?.Hiddens.ToArray() ?? [])
                                {
                                    form.IsVisible = true;
                                }

                                IsEnable = HasHiddenForms();
                            })
                        });
            Items.Add(  new Separator { Priority = 0 });

            OnSubMenuAction = () =>
            {
                while (Instance!.Items.Count > 2) Instance.Items.RemoveAt(Instance.Items.Count - 1);

                var hiddenForms = RootDockManagerVM.Current?.Hiddens.ToArray() ?? [];
                IsEnable = hiddenForms.Length > 0;

                foreach (var a in hiddenForms)
                {
                    Instance.Items.Add(new MenuHidden
                    {
                        Header = a.Title,
                        Priority = 100,
                        Command = new RelayCommand(() => a.IsVisible = true),
                    });
                }
            };
        }
        private static bool HasHiddenForms() =>
            RootDockManagerVM.Current?.Hiddens.Any() == true;
    }
}
