

using Core;
using Global;
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace HorizontDrilling.Views
{

    [RegService(typeof(IDialogService))]
    public class DialogService : IDialogService
    {
        public bool? ShowDialog<TViewModel>(TViewModel viewModel) where TViewModel : VMBase
        {
            var viewName = typeof(TViewModel).Name.Replace("VM", "VD");
            var viewType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.Name == viewName);

            // 2. Создаем экземпляр View через DI
            // Если View не зарегистрирована в DI, используем ActivatorUtilities
            //var view = (Window)ActivatorUtilities.CreateInstance(_serviceProvider, viewType);

            var view = Activator.CreateInstance(viewType!) as Window;
            //viewModel = (TViewModel)Activator.CreateInstance(typeof(TViewModel))!;

            // 3. Устанавливаем DataContext
            view?.DataContext = viewModel;

            // 4. Открываем модально
            return view?.ShowDialog();
        }
    }


    [RegService(typeof(IFileDialogService))]
    public class CommonDialogService : IFileDialogService
    {
        public bool? ShowDialog<TViewModel>(TViewModel viewModel) where TViewModel : VMFileDialog
        {
            var viewName = typeof(TViewModel).Name.Replace("VM", "VD");
            var viewType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.Name == viewName);


            var view = Activator.CreateInstance(viewType!) as AbstractFileDialogView;

            // 3. Устанавливаем DataContext
            view?.ViewModel = viewModel;

            // 4. Открываем модально
            return view?.ShowDialog();
        }
    }

    [ValueConversion(typeof(bool), typeof(Visibility))]
    public class BoolToVisibilityConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool && targetType == typeof(Visibility))
            {
                bool val = (bool)value;
                if (parameter is string s)
                {
                    val = s == "invers" ? !val : val;
                }
                return val ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {

            if (value is Visibility && targetType == typeof(bool))
            {
                Visibility val = (Visibility)value;
                if (val == Visibility.Visible)
                    return true;
                else
                    return false;
            }
            throw new ArgumentException("Invalid argument/return type. Expected argument: Visibility and return type: bool");
        }
    }
    public class ValidateFileNameRule : ValidationRule
    {
        public string ErrorText { get; set; } = string.Empty;

        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            var fn = (string)value;

            var isValid = !string.IsNullOrEmpty(fn) &&
              fn.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) < 0;
            //&& !File.Exists(System.IO.Path.Combine(sourceFolder, fn));

            if (isValid) return new ValidationResult(true, null);

            else return new ValidationResult(false, ErrorText);
        }
    }

}

