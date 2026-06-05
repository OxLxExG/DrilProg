using Core;
using HorizontDrilling.Models;
using HorizontDrilling.ViewModels;
using System;
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace HorizontDrilling.Views
{

    public class TreeViewEx: TreeView
    {
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new TreeViewItemSubHeader();// { SubHeaderTemplateSelector = SubHeaderTemplateSelector.Instance };
        }
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            if (element is TreeViewItemSubHeader h && h.SubHeaderTemplate == null && h.SubHeader == null)
            {
                if (SubHeaderTemplateSelector.Instance.SelectTemplate(item, h) is DataTemplate dt)
                {
                    DependencyObject o = dt.LoadContent();

                    if (o is FrameworkElement f) f.DataContext = item;

                    h.SubHeader = o;
                }
            }
        }
    }
    public class TreeViewItemSubHeader: TreeViewItem
    {
        public static readonly DependencyProperty HasSubHeaderProperty
            = DependencyProperty.Register("HasSubHeader", typeof(bool), typeof(TreeViewItemSubHeader), null);
        public static readonly DependencyProperty SubHeaderProperty
            = DependencyProperty.Register("SubHeader", typeof(object), typeof(TreeViewItemSubHeader), new FrameworkPropertyMetadata(
                                (object)null!,
                                new PropertyChangedCallback(OnSubHeaderChanged)));
        public static readonly DependencyProperty IsSubHeaderVisibleProperty =
            DependencyProperty.Register(
                nameof(IsSubHeaderVisible),
                typeof(bool),
                typeof(TreeViewItemSubHeader),
                new PropertyMetadata(false));
        public TreeViewItemSubHeader()
        {
            this.DefaultStyleKey = typeof(TreeViewItemSubHeader);
        }

        [Bindable(true)]
        public object SubHeader
        {
            get { return GetValue(SubHeaderProperty); }
            set { SetValue(SubHeaderProperty, value); }
        }
        [Bindable(false)]
        [Browsable(false)]
        public bool HasSubHeader
        {
            get => (bool) GetValue(HasSubHeaderProperty);
            protected set => SetValue(HasSubHeaderProperty, value);
        }
        public bool IsSubHeaderVisible
        {
            get => (bool)GetValue(IsSubHeaderVisibleProperty);
            set => SetValue(IsSubHeaderVisibleProperty, value);
        }

        [Bindable(true)]
        public static readonly DependencyProperty SubHeaderTemplateProperty =
                DependencyProperty.Register(
                        "SubHeaderTemplate",
                        typeof(DataTemplate),
                        typeof(TreeViewItemSubHeader),null);

        [Bindable(true), Category("Content")]
        public DataTemplate SubHeaderTemplate
        {
            get { return (DataTemplate)GetValue(SubHeaderTemplateProperty); }
            set { SetValue(SubHeaderTemplateProperty, value); }
        }
        protected static void OnSubHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) 
        {
            TreeViewItemSubHeader ctrl = (TreeViewItemSubHeader)d;

            if (e.NewValue != null) ((FrameworkElement)e.NewValue).DataContext = ctrl.DataContext;

            ctrl.SetValue(HasSubHeaderProperty, (e.NewValue != null) ? true : false);
        }
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new TreeViewItemSubHeader();// { SubHeaderTemplateSelector = SubHeaderTemplateSelector.Instance };
        }
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            if (element is TreeViewItemSubHeader h && h.SubHeaderTemplate == null && h.SubHeader == null)
            {
                if (SubHeaderTemplateSelector.Instance.SelectTemplate(item, h) is DataTemplate dt)
                {
                    DependencyObject o = dt.LoadContent();

                    if (o is FrameworkElement f) f.DataContext = item;

                    h.SubHeader = o;
                }
            }
        }

    }

    //public static class TreeViewItemStateBinding
    //{
    //    public static readonly DependencyProperty StateSourceProperty =
    //        DependencyProperty.RegisterAttached(
    //            "StateSource",
    //            typeof(object),
    //            typeof(TreeViewItemStateBinding),
    //            new PropertyMetadata(null, OnStateSourceChanged));

    //    private static readonly DependencyProperty SubscriptionProperty =
    //        DependencyProperty.RegisterAttached(
    //            "Subscription",
    //            typeof(StateSubscription),
    //            typeof(TreeViewItemStateBinding),
    //            new PropertyMetadata(null));

    //    private static readonly DependencyProperty IsApplyingProperty =
    //        DependencyProperty.RegisterAttached(
    //            "IsApplying",
    //            typeof(bool),
    //            typeof(TreeViewItemStateBinding),
    //            new PropertyMetadata(false));

    //    private static readonly DependencyProperty AreEventsHookedProperty =
    //        DependencyProperty.RegisterAttached(
    //            "AreEventsHooked",
    //            typeof(bool),
    //            typeof(TreeViewItemStateBinding),
    //            new PropertyMetadata(false));

    //    public static object? GetStateSource(DependencyObject obj)
    //    {
    //        return obj.GetValue(StateSourceProperty);
    //    }

    //    public static void SetStateSource(DependencyObject obj, object? value)
    //    {
    //        obj.SetValue(StateSourceProperty, value);
    //    }

    //    private static void OnStateSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    //    {
    //        if (d is not TreeViewItem item)
    //            return;

    //        HookTreeViewItemEvents(item);
    //        SetSubscription(item, null);

    //        if (e.NewValue is INotifyPropertyChanged notifySource)
    //        {
    //            SetSubscription(item, new StateSubscription(item, notifySource));
    //        }

    //        ApplyState(item);
    //    }

    //    private static void HookTreeViewItemEvents(TreeViewItem item)
    //    {
    //        if ((bool)item.GetValue(AreEventsHookedProperty))
    //            return;

    //        item.Loaded += OnLoaded;
    //        item.Unloaded += OnUnloaded;
    //        item.Expanded += OnExpanded;
    //        item.Collapsed += OnCollapsed;
    //        item.Selected += OnSelected;
    //        item.Unselected += OnUnselected;
    //        item.SetValue(AreEventsHookedProperty, true);
    //    }

    //    private static void OnLoaded(object sender, RoutedEventArgs e)
    //    {
    //        if (sender is TreeViewItem item)
    //        {
    //            if (item.GetValue(SubscriptionProperty) == null && GetStateSource(item) is INotifyPropertyChanged notifySource)
    //                SetSubscription(item, new StateSubscription(item, notifySource));

    //            ApplyState(item);
    //        }
    //    }

    //    private static void OnUnloaded(object sender, RoutedEventArgs e)
    //    {
    //        if (sender is TreeViewItem item)
    //            SetSubscription(item, null);
    //    }

    //    private static void OnExpanded(object sender, RoutedEventArgs e)
    //    {
    //        if (sender is TreeViewItem item && ReferenceEquals(e.OriginalSource, item))
    //            UpdateStateSource(item, nameof(TreeViewItem.IsExpanded), true);
    //    }

    //    private static void OnCollapsed(object sender, RoutedEventArgs e)
    //    {
    //        if (sender is TreeViewItem item && ReferenceEquals(e.OriginalSource, item))
    //            UpdateStateSource(item, nameof(TreeViewItem.IsExpanded), false);
    //    }

    //    private static void OnSelected(object sender, RoutedEventArgs e)
    //    {
    //        if (sender is TreeViewItem item && ReferenceEquals(e.OriginalSource, item))
    //            UpdateStateSource(item, nameof(TreeViewItem.IsSelected), true);
    //    }

    //    private static void OnUnselected(object sender, RoutedEventArgs e)
    //    {
    //        if (sender is TreeViewItem item && ReferenceEquals(e.OriginalSource, item))
    //            UpdateStateSource(item, nameof(TreeViewItem.IsSelected), false);
    //    }

    //    private static void ApplyState(TreeViewItem item)
    //    {
    //        var source = GetStateSource(item);
    //        if (source == null)
    //            return;

    //        item.SetValue(IsApplyingProperty, true);
    //        try
    //        {
    //            if (TryGetBoolProperty(source, nameof(TreeViewItem.IsExpanded), out var isExpanded))
    //                item.IsExpanded = isExpanded;

    //            if (TryGetBoolProperty(source, nameof(TreeViewItem.IsSelected), out var isSelected))
    //                item.IsSelected = isSelected;
    //        }
    //        finally
    //        {
    //            item.SetValue(IsApplyingProperty, false);
    //        }
    //    }

    //    private static void UpdateStateSource(TreeViewItem item, string propertyName, bool value)
    //    {
    //        if ((bool)item.GetValue(IsApplyingProperty))
    //            return;

    //        var source = GetStateSource(item);
    //        if (source != null)
    //            TrySetBoolProperty(source, propertyName, value);
    //    }

    //    private static bool TryGetBoolProperty(object source, string propertyName, out bool value)
    //    {
    //        value = false;
    //        var property = GetBoolProperty(source, propertyName);
    //        if (property?.GetValue(source) is bool propertyValue)
    //        {
    //            value = propertyValue;
    //            return true;
    //        }

    //        return false;
    //    }

    //    private static bool TrySetBoolProperty(object source, string propertyName, bool value)
    //    {
    //        var property = GetBoolProperty(source, propertyName);
    //        if (property is not { CanWrite: true })
    //            return false;

    //        property.SetValue(source, value);
    //        return true;
    //    }

    //    private static PropertyInfo? GetBoolProperty(object source, string propertyName)
    //    {
    //        var property = source.GetType().GetProperty(propertyName);
    //        return property?.PropertyType == typeof(bool) ? property : null;
    //    }

    //    private static void SetSubscription(TreeViewItem item, StateSubscription? subscription)
    //    {
    //        if (item.GetValue(SubscriptionProperty) is StateSubscription oldSubscription)
    //            oldSubscription.Dispose();

    //        item.SetValue(SubscriptionProperty, subscription);
    //    }

    //    private sealed class StateSubscription : IDisposable
    //    {
    //        private readonly TreeViewItem _item;
    //        private readonly INotifyPropertyChanged _source;

    //        public StateSubscription(TreeViewItem item, INotifyPropertyChanged source)
    //        {
    //            _item = item;
    //            _source = source;
    //            _source.PropertyChanged += OnPropertyChanged;
    //        }

    //        public void Dispose()
    //        {
    //            _source.PropertyChanged -= OnPropertyChanged;
    //        }

    //        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    //        {
    //            if (e.PropertyName is nameof(TreeViewItem.IsExpanded) or nameof(TreeViewItem.IsSelected))
    //                ApplyState(_item);
    //        }
    //    }
    //}

    //public class ContainerStyleSelector : StyleSelector
    //{
    //    public override Style SelectStyle(object item, DependencyObject container)
    //    {
    //        var res = AnyResuorceSelector.Get(HeaderTemplateSelector.Dictionary, item, "Style");
    //        return (res != null) ? (Style)res : base.SelectStyle(item, container);
    //    }
    //}

    public class ContainerStyleSelector : StyleSelector
    {
        public override Style SelectStyle(object item, DependencyObject container)
        {
            var res = AnyResuorceSelector.Get(HeaderTemplateSelector.Dictionary, item, "Style");
            return (res != null) ? (Style)res : base.SelectStyle(item, container);
        }
    }

    public class ProjectExplorerTemplateSelector : DataTemplateSelector
    {
        public override DataTemplate SelectTemplate(object item, DependencyObject parentItemsControl)
        {
            if (AnyResuorceSelector.Get(HeaderTemplateSelector.Dictionary, item, "Data") is DataTemplate r)
            {
                return r;
            }
            if (AnyResuorceSelector.Get(HeaderTemplateSelector.Dictionary, item, "Header") is DataTemplate header)
            {
                return header;
            }
            else return base.SelectTemplate(item, parentItemsControl);
        }
    }
    public class SubHeaderTemplateSelector : DataTemplateSelector
    {
        static SubHeaderTemplateSelector _Instance = null!;
        public static SubHeaderTemplateSelector Instance
        {
            get 
            {
                if (_Instance == null) _Instance = new SubHeaderTemplateSelector();
                return _Instance;
            }
        }
        public override DataTemplate SelectTemplate(object item, DependencyObject parentItemsControl)
        {
            var res = AnyResuorceSelector.Get(HeaderTemplateSelector.Dictionary, item, "SubHeader");
            if (res is HierarchicalDataTemplate r)
            {
                return r;
            }
            return (res != null) ? (DataTemplate)res : base.SelectTemplate(item, parentItemsControl);
        }
    }
    public class HeaderTemplateSelector : DataTemplateSelector
    {
        private static ResourceDictionary _dictionary;
        public static ResourceDictionary Dictionary => _dictionary;
        static HeaderTemplateSelector()
        {
            _dictionary = new ResourceDictionary();
            _dictionary.Source = new Uri("pack://application:,,,/Views/ProjectExplorerDictionary.xaml");
        }
        public override DataTemplate SelectTemplate(object item, DependencyObject parentItemsControl)
        {
            var res = AnyResuorceSelector.Get(_dictionary, item, "Header");
            if (res is HierarchicalDataTemplate r)
            {
                return r;
            }
            return (res != null) ? (DataTemplate)res : base.SelectTemplate(item, parentItemsControl);
        }
    }

    [ValueConversion(typeof(object), typeof(IEnumerable))]
    public class InstanceConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (string.Equals(parameter as string, "Self", StringComparison.OrdinalIgnoreCase))
            {
                return value is FileReference selfReference
                    ? new[] { selfReference }
                    : Enumerable.Empty<FileReference>();
            }

            if (value is FileReference fileReference)
            {
                var viewModel = FileReferenceToViewModelConverter.GetViewModel(fileReference);
                var viewModelChildren = viewModel?.GetType().GetProperty("ChildViewModels")?.GetValue(viewModel, null);
                return viewModelChildren is IEnumerable children
                    ? children
                    : Enumerable.Empty<object>();
            }

            if (value is IBusVM bus)
            {
                return bus.ChildViewModels;
            }

            var childViewModels = value?.GetType().GetProperty("ChildViewModels")?.GetValue(value, null);
            if (childViewModels is IEnumerable items)
            {
                return items;
            }

            return Binding.DoNothing;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    [ValueConversion(typeof(FileReference), typeof(object))]
    public class FileReferenceToViewModelConverter : IValueConverter
    {
        internal static object? GetViewModel(FileReference fileReference)
        {
            if (fileReference.Model is VisitVM or VisitGroupVM)
                return fileReference.Model;

            var childViewModel = fileReference.Children?
                .Select(child => child.Model)
                .FirstOrDefault(model => model is VisitVM or VisitGroupVM);

            if (childViewModel != null)
                return childViewModel;

            if (fileReference.Model is Visit visit)
            {
                var visitVM = new VisitVM();
                visitVM.SetModel(visit);
                return visitVM;
            }

            if (fileReference.Model is VisitGroupModel group)
            {
                var groupVM = new VisitGroupVM();
                groupVM.SetModel(group);
                return groupVM;
            }

            return null;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is FileReference fileReference
                ? GetViewModel(fileReference) ?? Binding.DoNothing
                : Binding.DoNothing;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    //[ValueConversion(typeof(ComplexFileDocumentVM), typeof(IEnumerable))]
    //public class VisitConverter : IValueConverter
    //{

    //    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    //    {
    //        if (value is VisitDocument g)// && targetType == typeof(IEnumerable))
    //        {
    //            return g.VisitVM.Items;
    //        }
    //        else if (value is ComplexVisitItemVM v)
    //        {
    //            return v.GetType().GetProperty("Items")!.GetValue(v, null)!; 
    //        }
    //        else return Binding.DoNothing;
    //    }

    //    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    //    {
    //        throw new NotImplementedException();
    //    }
    //}

    /// <summary>
    /// Логика взаимодействия для ProjectsExplorerUC.xaml
    /// </summary>
    public partial class ProjectsExplorerUC : UserControl
    {
        public ProjectsExplorerUC()
        {
            InitializeComponent();
        }
    }
}
