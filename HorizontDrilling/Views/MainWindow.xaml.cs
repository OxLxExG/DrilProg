using AdonisUI;
using AdonisUI.Controls;
using Core;
using Global;
using HorizontDrilling.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using Xceed.Wpf.AvalonDock;
using Xceed.Wpf.AvalonDock.Layout;
using Xceed.Wpf.AvalonDock.Layout.Serialization;

namespace HorizontDrilling
{
    [ValueConversion(typeof(VMBaseForm), typeof(LayoutContent))]
    public class VMtoLayoutContentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null && targetType == typeof(LayoutContent)) 
            {
                LayoutRoot lr = VMBase.ServiceProvider.GetRequiredService<MainWindow>().dockManager.Layout;
                return lr.Descendents().OfType<LayoutContent>().FirstOrDefault(lc => lc.Content == value) ?? Binding.DoNothing;
            }
            return Binding.DoNothing;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is LayoutContent lc) return lc.Content;
            else return Binding.DoNothing; 
        }
    }
    public interface IDockManagerSerialization
    {
        void Serialize(System.Xml.XmlWriter writer);
        void Deserialize(System.Xml.XmlReader reader);
    }

    public class RootDockManagerView : IXmlSerializable
    {
        public XmlSchema? GetSchema() => null;
        public void ReadXml(XmlReader reader)
        {
            if (reader.IsEmptyElement)
            {
                reader.ReadStartElement();
                return;
            }

            reader.ReadStartElement();
            reader.MoveToContent();

            using (RootDockManagerVM.Current?.DelayDirty())
            {
                if (reader.NodeType == XmlNodeType.Element) 
                    VMBase.ServiceProvider.GetRequiredService<IDockManagerSerialization>().Deserialize(reader);
            }

            reader.MoveToContent();
            if (reader.NodeType == XmlNodeType.EndElement)
                reader.ReadEndElement();
        }
        public void WriteXml(XmlWriter writer) =>
            VMBase.ServiceProvider.GetRequiredService<IDockManagerSerialization>().Serialize(writer);

    }

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    [RegService(null)]
    public partial class MainWindow : AdonisWindow, IDockManagerSerialization
    {
        protected override void CloseClick(object sender, RoutedEventArgs e)
        {
            CloseProgramCommand.Shutdown();
        }
        public MainWindow(MainVindowVM vm)
        {
            InitializeComponent();

            DataContext = vm;
            
            VMBaseForm.OnFocusRequest += (o) =>
            {
                // 1. Пытаемся найти среди плавающих окон
                var floatingWindow = dockManager.FloatingWindows.FirstOrDefault(w =>
                    w.Model.Descendents()
                           .OfType<LayoutContent>()
                           .Any(lc => lc.Content == o));

                if (floatingWindow != null)
                {
                    floatingWindow.Focus();
                }
                else
                {
                    // 2. Если не в плавающем — фокус на сам DockingManager для вкладок
                    dockManager.Focus();
                }
            };
        }

        private void WindowMain_Loaded(object sender, RoutedEventArgs e)
        {
            if (Properties.Settings.Default.Height > 0 && Properties.Settings.Default.Width > 0)
            {
                WindowMain.Top = Properties.Settings.Default.Top;
                WindowMain.Left = Properties.Settings.Default.Left;
                WindowMain.Height = Properties.Settings.Default.Height;
                WindowMain.Width = Properties.Settings.Default.Width;
                if (Properties.Settings.Default.Maximized) WindowMain.WindowState = WindowState.Maximized;
                toolBarMenu.Band = Properties.Settings.Default.ToolBarMenu_Band;
                toolBarMenu.BandIndex = Properties.Settings.Default.ToolBarMenu_Index;
                toolBarButtonGliph.Band = Properties.Settings.Default.ToolBarGlyph_Band;
                toolBarButtonGliph.BandIndex = Properties.Settings.Default.ToolBarGlyph_Index;
                toolBarButtonText.Band = Properties.Settings.Default.ToolBarTxt_Band;
                toolBarButtonText.BandIndex = Properties.Settings.Default.ToolBarTxt_Index;
            }
        }

        private void WindowMain_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Properties.Settings.Default.Top = WindowMain.RestoreBounds.Top;
            Properties.Settings.Default.Left = WindowMain.RestoreBounds.Left;
            Properties.Settings.Default.Height = WindowMain.RestoreBounds.Height;
            Properties.Settings.Default.Width = WindowMain.RestoreBounds.Width;
            Properties.Settings.Default.Maximized = WindowMain.WindowState == WindowState.Maximized;
            Properties.Settings.Default.ToolBarMenu_Band = toolBarMenu.Band;
            Properties.Settings.Default.ToolBarMenu_Index = toolBarMenu.BandIndex;
            Properties.Settings.Default.ToolBarGlyph_Band = toolBarButtonGliph.Band;
            Properties.Settings.Default.ToolBarGlyph_Index = toolBarButtonGliph.BandIndex;
            Properties.Settings.Default.ToolBarTxt_Band = toolBarButtonText.Band;
            Properties.Settings.Default.ToolBarTxt_Index = toolBarButtonText.BandIndex;
            Properties.Settings.Default.Save();
        }

        //private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        //{
        //    WindowMain.WindowState = WindowState.Minimized;
        //}

        //private void RestoreButton_Click(object sender, RoutedEventArgs e)
        //{
        //    WindowMain.WindowState = WindowState.Normal;
        //    RootFileDocumentVM.SetVMDrity();
        //}

        //private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        //{
        //    WindowMain.WindowState = WindowState.Maximized;
        //    RootFileDocumentVM.SetVMDrity();
        //}


        public void Serialize(XmlWriter writer)
        {
            // XmlLayoutSerializer — стандартный механизм AvalonDock
            var serializer = new XmlLayoutSerializer(dockManager);
            serializer.Serialize(writer);
        }

        public void Deserialize(XmlReader reader)
        {
            var serializer = new XmlLayoutSerializer(dockManager);

            // 1. Получаем доступ к текущему менеджеру через статический Current
            var currentManager = RootDockManagerVM.Current ?? throw new Exception("Нет доступа к текущему менеджеру при десериализации разметки");

            // 2. Используем IDelayDirtyDoc, чтобы загрузка разметки не выставила IsDirty = true
            using (currentManager?.DelayDirty())
            {
                serializer.LayoutSerializationCallback += (s, args) =>
                {
                    // 3. Восстанавливаем контент формы по её ContentId
                    // Если формы нет в коллекции, AddOrGet создаст её через реестр фабрик
                    var content = currentManager?.AddOrGet(args.Model.ContentId);

                    if (content != null)
                    {
                        args.Content = content;
                    }
                };

                // Выполняем десериализацию структуры окон
                serializer.Deserialize(reader);
            }
        }
    }
}
