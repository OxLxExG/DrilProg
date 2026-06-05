using Communications.MetaData;
using CommunityToolkit.Mvvm.ComponentModel;
using Core;
using Global;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Xml.Serialization;
using static Communications.MetaData.BinaryParser;

namespace HorizontDrilling.Models
{
    #region БАЗОВЫЕ КЛАССЫ МОДЕЛЕЙ (СЛОЙ COMPLEX/ITEM)

    /// <summary>
    /// Базовый элемент модели с уникальным ID.
    /// </summary>
    public abstract partial class ItemMBase : ModelAbstract
    {
        [ObservableProperty]
        private Guid _id = Guid.NewGuid();

    }

public abstract partial class ItemM : ItemMBase
    {
        private static readonly ConcurrentDictionary<PropertyInfo, bool> _dirtyAffectedMCache = new();

        public event EventHandler? DirtyAffectedMChanged;

        public ItemM()
        {
            PropertyChanged += (_, e) => HandleDirtyAffectedMChange(e.PropertyName);
        }

        private void HandleDirtyAffectedMChange(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName)) return;

            var prop = GetType().GetProperty(propertyName);
            if (prop == null || !_dirtyAffectedMCache.GetOrAdd(prop, p => Attribute.IsDefined(p, typeof(DirtyAffectedAttribute))))
                return;

            OnDirtyAffectedMChanged();
        }

        protected virtual void OnDirtyAffectedMChanged() => DirtyAffectedMChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Модель с поддержкой вложенной коллекции и глубоким отслеживанием IsDirty.
    /// </summary>
    public abstract partial class ComplexM : ItemM
    {
        [ObservableProperty]
        [property: DirtyAffected]
        private ObservableCollection<ItemM>? _childs;

        // Вызывается генератором ПЕРЕД сменой коллекции (для отписки)
        partial void OnChildsChanging(ObservableCollection<ItemM>? value)
        {
            if (Childs != null)
            {
                Childs.CollectionChanged -= OnChildsCollectionChanged;
                foreach (var item in Childs) item.DirtyAffectedMChanged -= OnItemDirtyAffectedMChanged;
            }
        }

        // Вызывается генератором ПОСЛЕ смены коллекции (для подписки)
        partial void OnChildsChanged(ObservableCollection<ItemM>? value)
        {
            if (value != null)
            {
                value.CollectionChanged += OnChildsCollectionChanged;
                foreach (var item in value) item.DirtyAffectedMChanged += OnItemDirtyAffectedMChanged;
            }
        }

        private void OnChildsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnDirtyAffectedMChanged();

            if (e.NewItems != null)
                foreach (ItemM item in e.NewItems) item.DirtyAffectedMChanged += OnItemDirtyAffectedMChanged;

            if (e.OldItems != null)
                foreach (ItemM item in e.OldItems) item.DirtyAffectedMChanged -= OnItemDirtyAffectedMChanged;
        }

        private void OnItemDirtyAffectedMChanged(object? sender, EventArgs e) => OnDirtyAffectedMChanged();

        public bool ShouldSerializeChilds() => Childs != null && Childs.Count > 0;

        public virtual void ItemsAdd(ItemM item)
        {
            Childs ??= new ObservableCollection<ItemM>();
            if (!Childs.Contains(item)) Childs.Add(item);
        }

        // Оставляем типизированный для удобства в коде моделей
        protected void ItemsAdd<T>(ItemM item) where T : ItemM => ItemsAdd(item);

        public virtual void ItemsRemove(ItemM item)
        {
            if (Childs != null)
            {
                Childs.Remove(item);
                if (Childs.Count == 0) Childs = null;
            }
        }
    }
    #endregion

    #region УСТРОЙСТВА (DEVICES)

    [XmlInclude(typeof(DeviceTelesystem2))]
    [XmlInclude(typeof(DeviceTelesystem))]
    [XmlInclude(typeof(DevicePB))]
    public partial class Device : ItemM
    {
        [XmlIgnore]
        public static readonly Device Empty = new Device();
        [ObservableProperty][property: DirtyAffected] private string _name = "Empty Device";
    }

    public sealed partial class DeviceTelesystem2 : Device { }
    public sealed partial class DeviceTelesystem : Device
    {
        public DeviceTelesystem()
        {
            Name = "Telesystem-1";
        }
    }

    public record class RamReadInfo(string RAMFileName, int From, int Too)
    {
        public RamReadInfo() : this(string.Empty, 0, 0) { }
    }

    public sealed partial class DevicePB : Device
    {
        [ObservableProperty][property: DirtyAffected] private RamReadInfo? _ramReadInfo;
        public bool ShouldSerializeRamReadInfo() => RamReadInfo != null;

        [ObservableProperty][property: DirtyAffected] private int _timeout = 2097;
        public bool ShouldSerializeTimeout() => Timeout != 2097;


        [XmlElement("struct_t", Namespace = "http://tempuri.org")]
        [ObservableProperty][property: DirtyAffected] private StructDef _metaData = StructDef.Empty;
        public bool ShouldSerializeMetaData() => MetaData != StructDef.Empty;

        #region property Device PB Meta Data 
        partial void OnMetaDataChanged(StructDef value)
        {
            Name = value.name;
        }

        public int Address => GetD<int>(Atr.adr);
        public string info => GetD<string>(Atr.info);
        public int chip => GetD<int>(Atr.chip);
        public int serial => GetD<int>(Atr.serial);
        public int SupportUartSpeed => GetD<int>(Atr.SupportUartSpeed);
        public int NoPowerDataCount => GetD<int>(Atr.NoPowerDataCount);
        private T GetD<T>(Atr atr)
        {
            var v = MetaData.attrs.FirstOrDefault(a => a.Atr == atr);
            return v.Value != null ? (T)v.Value : default!;
        }
        #endregion
    }

    #endregion

    #region РЕЙС И ВИЗИТ (TRIP & VISIT)

    public partial class Trip : ComplexM
    {
        [ObservableProperty][property: DirtyAffected] private int _tripStatus;
        [ObservableProperty][property: DirtyAffected] private DateTime? _dTimStart;
        [ObservableProperty][property: DirtyAffected] private DateTime? _dTimStop;
        [ObservableProperty][property: DirtyAffected] private DateTime? _dTimStartDrilling;
        [ObservableProperty][property: DirtyAffected] private DateTime? _dTimStopDrilling;
        [ObservableProperty][property: DirtyAffected] private string? _reasonTrip;
        [ObservableProperty][property: DirtyAffected] private DateTime? _delay;

        public bool ShouldSerializeDTimStart() => DTimStart.HasValue;
        public bool ShouldSerializeDTimStop() => DTimStop.HasValue;

        public void ItemsAdd(Device item) => ItemsAdd<Device>(item);
        public void ItemsRemove(Device item) => ItemsRemove(item);
    }

    public partial class VisitBaseDoc : ComplexM
    {
        // 1. Ссылки на внешние файлы (ФАБРИЧНЫЕ ДЕТИ)
        [ObservableProperty]
        [property: DirtyAffected]
        private ChildFileReference _child = new(new List<ItemReference>());

        public VisitBaseDoc() { }
    }
    public partial class Visit : VisitBaseDoc, IDirtyDoc, ISuppressDirtyDoc, ISaveWithDialogDoc
    {
        private readonly SuppressDirtyTracker _delayT = new();
        private bool _isDirty;

        public const string NS = "http://tempuri.org";

        [ObservableProperty][property: DirtyAffected] private DateTime? _dTimStart;
        [ObservableProperty][property: DirtyAffected] private DateTime? _dTimStop;

        [XmlIgnore]
        public bool IsDirty
        {
            get => _isDirty;
            set => SetProperty(ref _isDirty, value);
        }

        public void ResetDirty() => IsDirty = false;
        public bool IsDirtySuppressed => _delayT.IsDirtySuppressed;
        public IDisposable DelayDirty() => _delayT.DelayDirty();
        public bool IsNeedSaveWithDialog => IsDirty;

        protected override void OnDirtyAffectedMChanged()
        {
            if (!IsDirtySuppressed)
                IsDirty = true;

            base.OnDirtyAffectedMChanged();
        }

        public bool ShouldSerializeDTimStart() => DTimStart.HasValue;
        public bool ShouldSerializeDTimStop() => DTimStop.HasValue;

        // Visit использует Childs для хранения Trip-ов
        public void ItemsAdd(Trip item) => ItemsAdd<Trip>(item);
        public void ItemsRemove(Trip item) => ItemsRemove(item);

        public static XmlSerializer Serializer => new XmlSerializer(typeof(Visit), null, new[]
        {
                typeof(DevicePB),
                typeof(DeviceTelesystem),
                typeof(DeviceTelesystem2),
                typeof(Trip),
            }, null, NS, null);
        }
    #endregion
}
