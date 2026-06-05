using CommunityToolkit.Mvvm.ComponentModel;
using Core;
using Global;
using HorizontDrilling.Models;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Xml.Serialization;


namespace HorizontDrilling.ViewModels
{
    public abstract partial class ModelIdVM : VMBase, IDisposable
    {
        private static readonly ConcurrentDictionary<PropertyInfo, bool> _dirtyAffectedVMCache = new();

        public event EventHandler? DirtyAffectedVMChanged;

        public ModelIdVM()
        {
            PropertyChanged += (_, e) =>
            {
                HandleDirtyAffectedVMChange(e.PropertyName);
                //Debug.WriteLine($"PropertyChanged = {e.PropertyName}");
            };
        }

        private void HandleDirtyAffectedVMChange(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName)) return;

            var prop = GetType().GetProperty(propertyName);
            if (prop == null || !_dirtyAffectedVMCache.GetOrAdd(prop, p => Attribute.IsDefined(p, typeof(DirtyAffectedAttribute))))
                return;

            OnDirtyAffectedVMChanged();
        }

        protected virtual void OnDirtyAffectedVMChanged() => DirtyAffectedVMChanged?.Invoke(this, EventArgs.Empty);

        // Хранится в .vstvm, чтобы найти объект в .xml после загрузки
        [XmlAttribute]
        public Guid ModelId { get; set; } = Guid.NewGuid();

        private DynamicItemsAdapter? _dynAdapter;
        public DynamicItemsAdapter DynAdapter
        {
            get
            {
                if (_dynAdapter == null) _dynAdapter = new DynamicItemsAdapter();
                return _dynAdapter;
            }
        }

        [ObservableProperty]
        [property: DirtyAffected]
        private bool _isSelected;
        partial void OnIsSelectedChanged(bool oldValue, bool newValue)
        {
            if (newValue) _dynAdapter?.ActivateMenu();
            else _dynAdapter?.DeActivateMenu();

        }

        [ObservableProperty]
        [property: DirtyAffected]
        private bool _isExpanded = true;

        [ObservableProperty]
        [property: DirtyAffected]
        private bool _isSubHeaderVisible=true;
        protected bool _disposedValue;


        // Метод Dispose интерфейса IDisposable
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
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
    }

    /// <summary>
    /// Базовый класс для одиночной вью-модели, связанной с ItemM по ID.
    /// </summary>
    public abstract partial class ItemVM : ModelIdVM
    {
        public ItemVM() : base() { }

        [XmlIgnore]
        public abstract ItemM BaseModel { get; }

        public abstract void SetModel(ItemM model);
    }

    /// <summary>
    /// Типизированная реализация ItemVM.
    /// </summary>
    public abstract partial class ItemVM<T> : ItemVM where T : ItemM
    {
        protected T? _model;

        [XmlIgnore]
        public T Model => _model!;

        [XmlIgnore]
        public override ItemM BaseModel => _model!;
        public ItemVM() : base() { }
        public ItemVM(T model) : this() { SetModel(model); }
        public override void SetModel(ItemM model)
        {
            if (model is T typedModel)
            {
                _model = typedModel;
                ModelId = _model.Id;
                OnPropertyChanged(nameof(Model));
                OnPropertyChanged(nameof(BaseModel));
            }
        }
    }

    [XmlInclude(typeof(DevicePBVM))]
    [XmlInclude(typeof(TelesysVM))]
    public partial class DeviceVM : ItemVM<Device>
    {
        [XmlIgnore] public object? Parent { get; set; }
        public DeviceVM() : base() { }
        public DeviceVM(Device m) : base(m) { }

    }
}
