using AdonisUI.Controls;
using HorizontDrilling.ViewModels;
using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace HorizontDrilling.Views
{
    //[ValueConversion(typeof(bool), typeof(Visibility))]
    //public class DrityToVisibilityConverter : IValueConverter
    //{

    //    #region IValueConverter Members 
    //    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    //    {
    //        if (value is bool && targetType == typeof(Visibility))
    //        {
    //            bool val = (bool)value;
    //            return val? Visibility.Visible: Visibility.Collapsed;
    //        }
    //        return Visibility.Collapsed;
    //    }

    //    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    //    {

    //        if (value is Visibility && targetType == typeof(bool))
    //        {
    //            Visibility val = (Visibility)value;
    //            if (val == Visibility.Visible)
    //                return true;
    //            else
    //                return false;
    //        }
    //        throw new ArgumentException("Invalid argument/return type. Expected argument: Visibility and return type: bool");
    //    }
    //    #endregion
    //}

    internal static class WindowExtensions
    {
        // from winuser.h
        private const int GWL_STYLE = -16,
                          WS_MAXIMIZEBOX = 0x10000,
                          WS_MINIMIZEBOX = 0x20000;

        [DllImport("user32.dll")]
        extern private static int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        extern private static int SetWindowLong(IntPtr hwnd, int index, int value);

        internal static void HideMinimizeAndMaximizeButtons(this Window window)
        {
            IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            var currentStyle = GetWindowLong(hwnd, GWL_STYLE);

            SetWindowLong(hwnd, GWL_STYLE, (currentStyle & ~WS_MAXIMIZEBOX & ~WS_MINIMIZEBOX));
        }
    }
    /// <summary>
    /// Логика взаимодействия для FileSaveDialog.xaml
    /// </summary>
    public partial class CloseAllVD : AdonisWindow
    {
        //public BoxResult Result { get; set; } = BoxResult.Cancel;
        public CloseAllVD()
        {
            InitializeComponent();
            //DataContext ??= new CloseAllVM(null);
            //if (DataContext is CloseAllVM vm)
            //{
            //    vm.CloseRequested += OnCloseRequested;
            //}
            this.Owner = App.Current.MainWindow;
            SourceInitialized += (o, e) =>
            {
                MinimizeButton.Visibility = Visibility.Collapsed;
                MaximizeRestoreButton.Visibility = Visibility.Collapsed;
                //this.HideMinimizeAndMaximizeButtons();
            };
        }

        private void OnCloseRequested(bool? result)
        {
            DialogResult = result;
            Close();
        }
    }
}
