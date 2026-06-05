using AdonisUI;
using CommunityToolkit.Mvvm.Input;
using Core;
using Global;
using HorizontDrilling.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace HorizontDrilling.ViewModels
{
    [RegService(typeof(IMenuItemClient))]
    public class ThemeFactory : IMenuItemClient
    {
        void IMenuItemClient.AddStaticMenus(IMenuItemServer mis)
        {
            IToolServer ts = VMBase.ServiceProvider.GetRequiredService<IToolServer>();

            var tb = new CheckToolButton
            {
                ContentID = "CidTheme",
                Content = "\ue708",
                Priority = -1000,
                Command = new RelayCommand(() =>
                {
                    IToolServer ts = VMBase.ServiceProvider.GetRequiredService<IToolServer>();
                    CheckToolButton c = ts.Contains("CidTheme") as CheckToolButton ?? throw new Exception("CidTheme not found");
                    ResourceLocator.SetColorScheme(Application.Current.Resources, !c.IsChecked ? ResourceLocator.LightColorScheme : ResourceLocator.DarkColorScheme);
                    ThemeEvent.DoThemeChanged(c, c.IsChecked);
                })                
            };

            ts.Add("ToolText", tb);
        }
    }

    internal class CloseProgramCommand : VMBase, ICommand
    {
        public static void Shutdown()
        {
            try
            {
                if (FileReferenceFactory.Root != null) CloseAllVM.ShowDialog(FileReferenceFactory.Root);                
            }
            catch (CancelDialogException)
            {
                return;
            }
            Application.Current.Shutdown();

        }
#pragma warning disable CS0067
        public event EventHandler? CanExecuteChanged;
#pragma warning restore CS0067

        public bool CanExecute(object? parameter)
        {
            return true;
        }
        public void Execute(object? parameter)
        {
            Shutdown();
        }
    }

    [ValueConversion(typeof(FileReference), typeof(string))]
    public class RootFileReferenceToStringConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // values[0] — это FileReference (Root)
            // values[1] — это bool (IsDirty)

            if (values[0] is FileReference rd)
            {
                string path = rd.FullPath ?? "";
                bool isDirty = values[1] is bool b && b; // Проверка на true

                return $"{path}{(isDirty ? "*" : "")}";
            }

            return "*";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    //public class RootFileReferenceToStringConverter : IValueConverter
    //{
    //    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    //    {
    //        if (targetType == typeof(string))
    //        {
    //            if (value != null && value is FileReference rd) 
    //            {
    //                return (rd.FullPath) + ((rd.Model as IDirtyDoc)?.IsDirty == true ? "*" : ""); 
    //            }
    //            return "*";
    //        }
    //        return Binding.DoNothing;
    //    }
    //    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    //    {
    //        throw new NotImplementedException();
    //    }
    //}
    [RegService(null)]
    public class MainVindowVM : VMBase
    {
        /// <summary>        
        /// т.к VM незнает про View создаем статические делегаты
        /// для управления View из VM без дата Binding
        /// делегатам присваивается значение во View
        /// делегаты выполняются из VM
        /// </summary>
        //public static Action? ActionHideDockManager { get; set; }
        //public static Action? ActionShowDockManager { get; set; }
      //  public static Action<string>? ActionSaveDockManager { get; set; }
     //   public static Action<string>? ActionLoadDockManager { get; set; }
        /// <summary>
        ///  меню VM, тулы VM
        /// </summary>        
        public MenuVM MenuVM { get; private set; }
        public ToolBarVM ToolGlyphVM { get; private set; }
        public ToolBarVM ToolTextVM { get; private set; }
        //public RootDockManagerVM? DockManager => RootDockManagerVM.Current;
        //public FileReference? RootReference => FileReferenceFactory.Root;
        //public string RootTitle => string.IsNullOrWhiteSpace(FileReferenceFactory.Root?.FullPath)
        //    ? string.Empty
        //    : Path.GetFileName(FileReferenceFactory.Root.FullPath);
        public MainVindowVM(MenuVM m, IToolServer t)
        {
            ToolGlyphVM = new ToolBarVM { ContentID = "ToolGlyph" };
            ToolTextVM = new ToolBarVM { ContentID = "ToolText" };
            t.AddBar(ToolGlyphVM);
            t.AddBar(ToolTextVM);
            MenuVM = m;
        }
        //public void RefreshRoot()
        //{
        //    OnPropertyChanged(nameof(DockManager));
        //    OnPropertyChanged(nameof(RootReference));
        //    OnPropertyChanged(nameof(RootTitle));
        //}
        public ICommand CloseProgramCommand => new CloseProgramCommand();
        //public ICommand MaximizeWindowCommand => new RelayCommand(() => CurWindowState = WindowState.Maximized);
        //public ICommand MinimizeWindowCommand => new RelayCommand(() => CurWindowState = WindowState.Minimized);
        //public ICommand RestoreWindowCommand => new RelayCommand(() => CurWindowState = WindowState.Normal);
        //public void OnMainFormLoaded(object sender, RoutedEventArgs e)
        //{
        //    //LayoutsService.eventHandler = DocIsVisibleChanged;
        //   // dockManager.IsVisibleChanged += (s, e) => DocIsVisibleChanged(this, EventArgs.Empty);

        //   // DocIsVisibleChanged(this, EventArgs.Empty);

        //    //if (Properties.Settings.Default.Height > 0 && Properties.Settings.Default.Width > 0)
        //    //{
        //    //    mainForm.Top = Properties.Settings.Default.Top;
        //    //    mainForm.Left = Properties.Settings.Default.Left;
        //    //    mainForm.Height = Properties.Settings.Default.Height;
        //    //    mainForm.Width = Properties.Settings.Default.Width;
        //    //    if (Properties.Settings.Default.Maximized) mainForm.WindowState = WindowState.Maximized;
        //    //    tbMenu.Band = Properties.Settings.Default.ToolBarMenu_Band;
        //    //    tbMenu.BandIndex = Properties.Settings.Default.ToolBarMenu_Index;
        //    //    tbGlyph.Band = Properties.Settings.Default.ToolBarGlyph_Band;
        //    //    tbGlyph.BandIndex = Properties.Settings.Default.ToolBarGlyph_Index;
        //    //    tbTxt.Band = Properties.Settings.Default.ToolBarTxt_Band;
        //    //    tbTxt.BandIndex = Properties.Settings.Default.ToolBarTxt_Index;
        //    //}
        //    //mainForm.Closing += (s, e) =>
        //    //{
        //    //    Properties.Settings.Default.Top = mainForm.RestoreBounds.Top;
        //    //    Properties.Settings.Default.Left = mainForm.RestoreBounds.Left;
        //    //    Properties.Settings.Default.Height = mainForm.RestoreBounds.Height;
        //    //    Properties.Settings.Default.Width = mainForm.RestoreBounds.Width;
        //    //    Properties.Settings.Default.Maximized = mainForm.WindowState == WindowState.Maximized;
        //    //    Properties.Settings.Default.ToolBarMenu_Band = tbMenu.Band;
        //    //    Properties.Settings.Default.ToolBarMenu_Index = tbMenu.BandIndex;
        //    //    Properties.Settings.Default.ToolBarGlyph_Band = tbGlyph.Band;
        //    //    Properties.Settings.Default.ToolBarGlyph_Index = tbGlyph.BandIndex;
        //    //    Properties.Settings.Default.ToolBarTxt_Band = tbTxt.Band;
        //    //    Properties.Settings.Default.ToolBarTxt_Index = tbTxt.BandIndex;
        //    //    Properties.Settings.Default.Save();
        //    //};
        //}
        //public T AddToLayout<T>(bool CanClose = true, bool CanHide = false, bool CanAutoHide = true, bool CanFloat = true, bool CanDockAsTabbedDocument = true)
        //    where T : class
        //{
        //    throw new NotImplementedException();
        //T context = _serviceProvider.GetRequiredService<T>();
        //if (context is DockUserControl) AddToLayout(context);
        //else
        //{
        //    var l = new LayoutAnchorable();
        //    l.Content = context;
        //    l.CanClose = CanClose;
        //    l.CanHide = CanHide;
        //    l.CanAutoHide = CanAutoHide;
        //    l.CanFloat = CanFloat;
        //    l.CanDockAsTabbedDocument = CanDockAsTabbedDocument;
        //    l.AddToLayout(dockManager, AnchorableShowStrategy.Most);
        //    l.Show();
        //}
        //return context;
        //  }
        //public void AddToLayout(object content)
        //{
        //    if (content is DockUserControl u)
        //    {
        //        u.AddToLayout(dockManager, DocIsVisibleChanged);
        //        //var d = new LayoutDocument();
        //        //d.Title = "u.Title";
        //        //d.Content = u;
        //        //mainWindow.AddToLayoutDocument(d);
        //    }
        //}
        //public void DocIsVisibleChanged(object? sender, EventArgs e)
        //{
        //    MenuVM.Hiddens.IsEnable = (dockManager.Layout.Hidden.Count > 0) && dockManager.IsVisible;
        //}
    }
}
