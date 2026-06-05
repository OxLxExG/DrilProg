using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core;
using Global;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Xml.Serialization;
using HorizontDrilling.Models;

namespace HorizontDrilling.ViewModels
{


    public partial class TripVM : ComplexVM<Trip, ItemVM>
    {
        private ObservableCollection<BusVM> _busViewModels = new();

        [XmlIgnore] public VisitVM? ParentVisitVM { get; set; }

        public ObservableCollection<BusVM> BusViewModels
        {
            get => _busViewModels;
            set
            {
                value ??= new ObservableCollection<BusVM>();
                if (ReferenceEquals(_busViewModels, value)) return;

                UnsubscribeBusViewModels(_busViewModels);
                if (SetProperty(ref _busViewModels, value))
                {
                    SubscribeBusViewModels(_busViewModels);
                    OnPropertyChanged(nameof(TreeChildViewModels));
                    OnDirtyAffectedVMChanged();
                }
            }
        }

        [XmlIgnore]
        public System.Collections.Generic.IEnumerable<ModelIdVM> TreeChildViewModels =>
            BusViewModels.Cast<ModelIdVM>().Concat(ChildViewModels);

        public TripVM()
        {
            SubscribeBusViewModels(_busViewModels);
        }

        public TripVM(VisitVM parent, Trip model) : this()
        {
            ParentVisitVM = parent;
            SetModel(model);
        }

        public override void SetModel(ItemM model)
        {
            base.SetModel(model);
        }

        public override void SyncWithModel()
        {
            // Распределяем устройства по шинам из .vstvm.
            var busses = BusViewModels.OfType<IBusVM>().ToList();
            var busByDeviceId = GetSavedDeviceBusMap(busses);
            var existingDeviceVMs = GetSavedDeviceViewModels(busses)
                .Concat(ChildViewModels.OfType<DeviceVM>())
                .GroupBy(vm => vm.ModelId)
                .ToDictionary(group => group.Key, group => group.First());
            var allDevVMs = new System.Collections.Generic.List<DeviceVM>();

            if (Model.Childs != null)
            {
                foreach (var device in Model.Childs.OfType<Device>())
                {
                    if (existingDeviceVMs.TryGetValue(device.Id, out var deviceVM))
                    {
                        deviceVM.SetModel(device);
                    }
                    else
                    {
                        deviceVM = CreateDeviceViewModel(device);
                    }

                    allDevVMs.Add(deviceVM);
                }
            }

            foreach (var bus in busses)
                bus.ResetDevices();

            foreach (var device in ChildViewModels.OfType<DeviceVM>().ToList())
                ChildViewModels.Remove(device);

            foreach (var dvm in allDevVMs)
            {
                if (busByDeviceId.TryGetValue(dvm.ModelId, out var savedBus))
                {
                    savedBus.AddDevice(dvm);
                }
                else
                {
                    dvm.Parent = this;
                    ChildViewModels.Add(dvm);
                }
            }

            OnPropertyChanged(nameof(TreeChildViewModels));
        }

        public DeviceVM AddDevice(Device device, IBusVM? targetBus = null)
        {
            Model.ItemsAdd(device);

            var deviceVM = CreateDeviceViewModel(device);
            var bus = AttachTargetBus(targetBus)
                ?? BusViewModels.OfType<IBusVM>().FirstOrDefault(b => b.CanAccept(deviceVM));

            if (bus != null)
            {
                bus.AddDevice(deviceVM);
            }
            else
            {
                deviceVM.Parent = this;
                ChildViewModels.Add(deviceVM);
                OnPropertyChanged(nameof(TreeChildViewModels));
            }

            OnDirtyAffectedVMChanged();
            return deviceVM;
        }

        private IBusVM? AttachTargetBus(IBusVM? targetBus)
        {
            if (targetBus is BusVM bus)
            {
                bus.Parent = this;
                if (!BusViewModels.Contains(bus))
                    BusViewModels.Add(bus);
            }

            return targetBus;
        }

        private void SubscribeBusViewModels(ObservableCollection<BusVM>? value)
        {
            if (value == null) return;

            value.CollectionChanged += OnBusViewModelsChanged;
            foreach (var item in value)
            {
                item.Parent = this;
                item.DirtyAffectedVMChanged += OnChildDirtyAffectedVMChanged;
            }
        }

        private void UnsubscribeBusViewModels(ObservableCollection<BusVM>? value)
        {
            if (value == null) return;

            value.CollectionChanged -= OnBusViewModelsChanged;
            foreach (var item in value)
                item.DirtyAffectedVMChanged -= OnChildDirtyAffectedVMChanged;
        }

        private void OnBusViewModelsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (BusVM item in e.NewItems)
                {
                    item.Parent = this;
                    item.DirtyAffectedVMChanged += OnChildDirtyAffectedVMChanged;
                }

            if (e.OldItems != null)
                foreach (BusVM item in e.OldItems)
                    item.DirtyAffectedVMChanged -= OnChildDirtyAffectedVMChanged;

            OnPropertyChanged(nameof(TreeChildViewModels));
            OnDirtyAffectedVMChanged();
        }

        private void OnChildDirtyAffectedVMChanged(object? sender, EventArgs e)
        {
            OnDirtyAffectedVMChanged();
        }

        private static System.Collections.Generic.Dictionary<Guid, IBusVM> GetSavedDeviceBusMap(
            System.Collections.Generic.IEnumerable<IBusVM> busses)
        {
            var result = new System.Collections.Generic.Dictionary<Guid, IBusVM>();

            foreach (var bus in busses)
            {
                foreach (var device in bus.ChildViewModels)
                {
                    if (!result.ContainsKey(device.ModelId))
                        result.Add(device.ModelId, bus);
                }
            }

            return result;
        }

        private static System.Collections.Generic.IEnumerable<DeviceVM> GetSavedDeviceViewModels(
            System.Collections.Generic.IEnumerable<IBusVM> busses)
        {
            foreach (var bus in busses)
            {
                foreach (var device in bus.ChildViewModels)
                    yield return device;
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (_disposedValue) return;

            if (disposing)
            {
                // 1. Освобождаем ресурсы дочерних элементов
                if (BusViewModels != null)
                {
                    foreach (var child in BusViewModels)
                    {
                        // Безопасно пытаемся вызвать Dispose у каждого ребенка
                        (child as IDisposable)?.Dispose();
                    }

                    // После того как всем вызвали Dispose, очищаем коллекцию
                    //BusViewModels.Clear();
                }
            }

            base.Dispose(disposing);
        }
        protected override ItemVM CreateChildViewModel(ItemM m)
        {
            // Используется только для восстановления шин из .vstvm
            return m switch
            {
                //BusSerialM bm => new BusSerialVM(this, bm),
                //BusNetM bm => new BusNetVM(this, bm),
                //BusPBM bm => new BusPBVM(this, bm),
                _ => null!
            };
        }

        private static DeviceVM CreateDeviceViewModel(Device device) =>
            device switch
            {
                DeviceTelesystem t => new TelesysVM(t),
                DeviceTelesystem2 t => new TelesysVM(t),
                DevicePB pb => new DevicePBVM(pb),
                _ => new DeviceVM(device)
            };
    }
    
    public partial class VisitVM : ComplexVM<Visit, TripVM>, IDirtyDoc, ISuppressDirtyDoc, IVMDoc
        {
            private readonly SuppressDirtyTracker _delayT = new();
            private bool _isDirty;

            public VisitVM() : base() { }

            [XmlIgnore]
            public bool IsDirty
            {
                get => _isDirty;
                set => SetProperty(ref _isDirty, value);
            }

            public void ResetDirty() => IsDirty = false;
            public bool IsDirtySuppressed => _delayT.IsDirtySuppressed;
            public IDisposable DelayDirty() => _delayT.DelayDirty();

            public void SetModel(ModelAbstract model)
            {
                if (model is not Visit visit)
                    throw new ArgumentException($"Expected {nameof(Visit)}.", nameof(model));

               base.SetModel(visit);
            }

            protected override void OnDirtyAffectedVMChanged()
            {
                if (!IsDirtySuppressed)
                    IsDirty = true;

                base.OnDirtyAffectedVMChanged();
            }

            protected override TripVM CreateChildViewModel(ItemM childModel)
            {
                // Создаем VM рейса; данные устройств подтянет явный SyncWithModel при загрузке.
                return new TripVM(this, (Trip)childModel);
            }

            public override void SyncWithModel()
            {
                base.SyncWithModel();

                foreach (var trip in ChildViewModels)
                {
                    trip.ParentVisitVM = this;
                    trip.SyncWithModel();
                }
            }

            // Пример команды
            public TripVM AddTrip() => AddChild(new Trip());

            public bool RemoveTrip(TripVM tripVM) => RemoveChild(tripVM);
        }
    
}
