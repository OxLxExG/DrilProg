using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Global;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Windows.Threading;
using System.Xml.Serialization;

namespace Core
{
    public interface IFormsRegistrator
    {
        void Register();
    }

    public class FormsRegistrator : IFormsRegistrator
    {
        FormsRegistrator(Type type)
        {
            this.type = type;
        }

        Type type { get; }

        void IFormsRegistrator.Register() => RootDockManagerVM.RegisterForm(type, type.Name, () => (VMBaseForm)VMBase.ServiceProvider.GetRequiredService(type));
        public static void RegFormAction(IConfiguration context, IServiceCollection services, Type type, RegServiceAttribute attr)
        {
            services.AddTransient(type);
            services.AddTransient(typeof(IFormsRegistrator), s => new FormsRegistrator(type));
        }
    }
    public class FormsRegistrator<T> : IFormsRegistrator where T : VMBaseForm
    {
        // Теперь используем статический метод регистрации нового менеджера
        void IFormsRegistrator.Register() =>
            RootDockManagerVM.RegisterForm<T>(typeof(T).Name, () => VMBase.ServiceProvider.GetRequiredService<T>());
    }

    public static class ServicesFormsRegistratorExt
    {
        public static IServiceCollection RegisterForm<T>(this IServiceCollection s) where T : VMBaseForm
        {
            s.AddTransient<T>();
            s.AddTransient<IFormsRegistrator, FormsRegistrator<T>>();
            return s;
        }
    }


    public partial class DynamicItemsAdapter : IDisposable
    {
        public delegate void ActivateHandler();
        public event ActivateHandler? OnActivateDynItems;
        public event ActivateHandler? OnDeActivateDynItems;

        public List<PriorityItemBase> DynamicItems { get; } = new();

        private readonly DispatcherTimer _activateTimer;
        private readonly DispatcherTimer _deActivateTimer;
        private bool _disposedValue;

        public DynamicItemsAdapter()
        {
            _activateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _activateTimer.Tick += (s, e) => UserActivate();

            _deActivateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _deActivateTimer.Tick += (s, e) => UserDeactivate();
        }

        public void ActivateMenu()
        {
            _deActivateTimer.Stop();
            _activateTimer.Start();
        }

        public void DeActivateMenu()
        {
            _activateTimer.Stop();
            _deActivateTimer.Start();
        }

        public void UserActivate()
        {
            _activateTimer.Stop();
            if (DynamicItems.Count == 0)
            {
                OnActivateDynItems?.Invoke();
            }
        }

        public void UserDeactivate()
        {
            _deActivateTimer.Stop();

            // Объединяем два условия в один блок
            if (DynamicItems.Count > 0)
            {
                // Вызываем событие пользователя для зануления его локальных ссылок
                OnDeActivateDynItems?.Invoke();

                // Автоматически очищаем глобальные сервера за пользователя
                VMBase.ToolBarServer.Remove(DynamicItems.OfType<ToolItem>());
                VMBase.MenuItemServer.Remove(DynamicItems.OfType<MenuItemVM>());

                // Очищаем локальный список динамических элементов окна
                DynamicItems.Clear();
            }
        }

        public void Dispose()
        {
            if (!_disposedValue)
            {
                // 1. Останавливаем таймеры
                _activateTimer.Stop();
                _deActivateTimer.Stop();

                // 2. ЕСЛИ В КЛАССЕ ОСТАЛИСЬ ЭЛЕМЕНТЫ — ЖЕСТКО ВЫЧИЩАЕМ ИХ ИЗ СЕРВЕРОВ
                // (событие OnDeActivateDynItems НЕ вызываем, так как окно уже уничтожается)
                if (DynamicItems.Count > 0)
                {
                    VMBase.ToolBarServer.Remove(DynamicItems.OfType<ToolItem>());
                    VMBase.MenuItemServer.Remove(DynamicItems.OfType<MenuItemVM>());
                    DynamicItems.Clear();
                }

                // 3. Отписываем события для предотвращения утечек памяти
                OnActivateDynItems = null;
                OnDeActivateDynItems = null;

                _disposedValue = true;
            }
            GC.SuppressFinalize(this);
        }
    }



public abstract partial class VMBaseForm : VMBase, IDisposable
    {
        private static readonly ConcurrentDictionary<PropertyInfo, bool> _dirtyAffectedDMCache = new();
        private DynamicItemsAdapter? _dynAdapter;
        private bool _disposedValue;

        protected VMBaseForm()
        {
            PropertyChanged += (_, e) => HandleDirtyAffectedDMChange(e.PropertyName);
        }

        private void HandleDirtyAffectedDMChange(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName)) return;

            var prop = GetType().GetProperty(propertyName);
            if (prop == null || !_dirtyAffectedDMCache.GetOrAdd(prop, p => Attribute.IsDefined(p, typeof(DirtyAffectedAttribute))))
                return;

            if (RootDockManagerVM.Current is { IsDirtySuppressed: false } dockManager)
                dockManager.IsDirty = true;
        }

        [XmlIgnore] public DynamicItemsAdapter DynAdapter => _dynAdapter ??= new DynamicItemsAdapter();

        #region Close

        /// <summary>
        /// Команда закрытия формы. 
        /// Генератор создаст свойство CloseCommand и свяжет его с CanClose.
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanClose))]
        public virtual void Close()
        {
            // Очищаем адаптер меню (таймеры и ссылки)
            _dynAdapter?.Dispose();

            // Удаляем форму из текущего менеджера вкладок
            RootDockManagerVM.Current?.Remove(this);
        }

        /// <summary>
        /// Свойство, определяющее возможность закрытия (например, проверка прав или состояния).
        /// </summary>
        #region CanClose

        [ObservableProperty]
        [XmlIgnore]
        private bool _canClose = true;
        #endregion

        #endregion

        #region Focus
        //public delegate void OnFocusHandler(object sender);
        //public static event OnFocusHandler? OnFocus;
        //public void Focus()
        //{
        //    OnFocus?.Invoke(this);
        //}
        // Используем современный Action
        public static event Action<object>? OnFocusRequest;

        public void Focus()
        {
            IsVisible = true;

            // 1. Активируем свойства для AvalonDock (внутри главного окна)
            IsActive = true;
            IsSelected = true;

            // 2. Просим View найти и сфокусировать окно (в том числе плавающее)
            OnFocusRequest?.Invoke(this);
        }
        #endregion

        #region Title
        [ObservableProperty]
        [property: DirtyAffected]
        [XmlIgnore]
        private string _title = string.Empty;
        #endregion

        #region IsVisible

        public static event Action<object?>? OnVisibleRequest;

        [ObservableProperty]
        [property: DirtyAffected]
        [XmlIgnore]
        private bool _isVisible = true;

        partial void OnIsVisibleChanged(bool value)
        {
            if (!value)
                _dynAdapter?.DeActivateMenu();
            else if (IsActive)
                _dynAdapter?.ActivateMenu();

            // Уведомление о смене видимости
            OnVisibleRequest?.Invoke(this);
           // RootDockManagerVM.Current?.OnVisibleChange(this);
        }

        //public static void OnVisibleChange(VMBaseForm? sender) => DockManagerVM.OnVisibleChange(sender);

        //[XmlIgnore] public bool _isVisible = true;
        //[XmlIgnore]
        //public bool IsVisible
        //{
        //    get => _isVisible;
        //    set
        //    {
        //        if (value != _isVisible)
        //        {
        //            _isVisible = value;

        //            if (!_isVisible) dynamicItemsAdapter?.DeActivateMenu();
        //            else if (_isActive) dynamicItemsAdapter?.ActivateMenu();

        //            OnPropertyChanged(nameof(IsVisible));
        //            OnVisibleChange(this);
        //        }
        //    }
        //}
        #endregion

        #region Icon        
        [ObservableProperty]
        [XmlIgnore]
        private string? _iconSource;
        [XmlIgnore] public bool IconSourceEnable => IconSource != null;
        [XmlIgnore] public bool IconSourceIsUri => IconSource != null && Uri.TryCreate(IconSource, UriKind.Absolute, out var _);
        [XmlIgnore] public bool IconSourceIsNotUri => IconSource != null && !Uri.TryCreate(IconSource, UriKind.Absolute, out var _);
        #endregion

        #region IsSelected

        [ObservableProperty]
        [property: DirtyAffected]
        [XmlIgnore]
        private bool _isSelected;

        //protected delegate void SelectHandler();
        //protected event SelectHandler? OnSelect;
        //protected event SelectHandler? OnDeSelect;
        //private bool _isSelected = false;
        //[XmlIgnore]
        //public bool IsSelected
        //{
        //    get { return _isSelected; }
        //    set
        //    {
        //        if (_isSelected != value)
        //        {
        //            if (_isSelected && !value)
        //                OnDeSelect?.Invoke();
        //            else
        //                OnSelect?.Invoke();

        //            _isSelected = value;
        //            OnPropertyChanged(nameof(IsSelected));
        //        }
        //    }
        //}

        #endregion

        #region IsActive

        //private event ActivateHandler? OnActivate;
        //private event ActivateHandler? OnDeActivate;
        [ObservableProperty]
        [property: DirtyAffected]
        [XmlIgnore]
        private bool _isActive;

        // Логика видимости переписана через частичный метод генератора

        partial void OnIsActiveChanged(bool value)
        {
            if (value && IsVisible)
                DynAdapter.ActivateMenu();
            else
                _dynAdapter?.DeActivateMenu();
        }
        //[XmlIgnore]
        //public bool IsActive
        //{
        //    get { return _isActive; }
        //    set
        //    {
        //        if (_isActive != value)
        //        {
        //            if (_isActive && !value)
        //                dynamicItemsAdapter?.DeActivateMenu(); // OnDeActivate?.Invoke();
        //            else
        //                dynamicItemsAdapter?.ActivateMenu(); // OnActivate?.Invoke();

        //            _isActive = value;
        //            OnPropertyChanged(nameof(IsActive));
        //        }
        //    }
        //}

        #endregion

        #region FloatingWidth
        [XmlIgnore] public double FloatingWidth { get; set; } = 0.0;

        #endregion

        #region FloatingHeight

        [XmlIgnore] public double FloatingHeight { get; set; } = 0.0;

        #endregion

        #region FloatingLeft

        [XmlIgnore] public double FloatingLeft { get; set; } = 0.0;

        #endregion

        #region FloatingTop

        [XmlIgnore] public double FloatingTop { get; set; } = 0.0;
        #endregion

        #region CanFloat
        [XmlIgnore] public bool CanFloat { get; set; } = true;
        #endregion

        #region ToolTip
        [XmlIgnore] public bool ToolTipEnable => ToolTip != null;
        [XmlIgnore] public string? ToolTip { get; set; } = null;
        #endregion


        // Метод Dispose интерфейса IDisposable
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        // Защищенный метод для переопределения в наследниках
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    // ОСВОБОЖДАЕМ УПРАВЛЯЕМЫЕ РЕСУРСЫ
                    if (_dynAdapter != null)
                    {
                        _dynAdapter.Dispose();
                        _dynAdapter = null; // Хорошая практика
                    }
                }

                // Освобождение неуправляемых ресурсов (если есть) здесь
                _disposedValue = true;
            }
        }

        // Если VMBaseForm — это ViewModel, убедитесь, 
        // что вызываете Dispose() при закрытии окна/формы.
    
    }
    public partial class DocumentVM : VMBaseForm
    {
        #region Description
        [XmlIgnore] public string? Description { get; set; } = null;

        [XmlIgnore] public bool DescriptionEnable => Description != null;
        #endregion

        #region CanMove
        [XmlIgnore] public bool CanMove { get; set; } = true;
        #endregion
    }

    [Flags]
    public enum ShowStrategy : byte
    {
        Most = 0x0001,
        Left = 0x0002,
        Right = 0x0004,
        Top = 0x0010,
        Bottom = 0x0020,
    }

    public partial class ToolVM : VMBaseForm
    {
        public ToolVM() : base()
        {
            CanClose = false;
        }
        #region AutoHideWidth
        [XmlIgnore] public double AutoHideWidth { get; set; } = 200;

        #endregion

        #region AutoHideMinWidth

        [XmlIgnore] public double AutoHideMinWidth { get; set; } = 20;

        #endregion

        #region AutoHideHeight

        [XmlIgnore] public double AutoHideHeight { get; set; } = 200;
        #endregion

        #region AutoHideMinHeight

        [XmlIgnore] public double AutoHideMinHeight { get; set; } = 20;

        #endregion

        #region CanHide

        [XmlIgnore] public bool CanHide { get; set; } = true;

        #endregion

        #region CanAutoHide

        [XmlIgnore] public bool CanAutoHide { get; set; } = true;

        #endregion

        #region CanDockAsTabbedDocument

        [XmlIgnore] public bool CanDockAsTabbedDocument { get; set; } = true;
        #endregion

        #region ShowStrategy
        [XmlIgnore] public ShowStrategy? ShowStrategy { get; set; } = null;
        #endregion
    }
}
