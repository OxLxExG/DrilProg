using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core;
using Global;
using HorizontDrilling.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Xml.Serialization;

namespace HorizontDrilling.ViewModels
{
    [XmlInclude(typeof(BusPBVM))]
    [XmlInclude(typeof(BusUSO32VM))]
    public abstract partial class BusVM : ModelIdVM, IBusVM 
    {
        private ObservableCollection<DeviceVM> _childViewModels = new();

        [XmlIgnore] public object? Parent { get; set; }
        public ObservableCollection<DeviceVM> ChildViewModels
        {
            get => _childViewModels;
            set
            {
                value ??= new ObservableCollection<DeviceVM>();
                if (ReferenceEquals(_childViewModels, value)) return;

                UnsubscribeChildViewModels(_childViewModels);
                if (SetProperty(ref _childViewModels, value))
                {
                    SubscribeChildViewModels(_childViewModels);
                    OnDirtyAffectedVMChanged();
                }
            }
        }

        [XmlAttribute][ObservableProperty] private string _name = string.Empty;

        [XmlAttribute][ObservableProperty] private ConVM? _vMConn;
        [XmlIgnore] protected bool DelEnable { get; set; } = true;
        protected bool disposedValue;

        public BusVM()
        {
            SubscribeChildViewModels(_childViewModels);
        }

        public BusVM(ItemMBase model) : this()
        {
            SetModelId(model);
        }

        public BusVM(object? parent, ItemMBase model) : this(model)
        {
            Parent = parent;
        }

        public virtual bool ShouldSerializeName() => !string.IsNullOrEmpty(Name);
        public virtual bool ShouldSerializeVMConn() => VMConn != null;

        protected void SetModelId(ItemMBase model) => ModelId = model.Id;

        protected void SetDrity(bool value)
        {
            if (value)
                OnDirtyAffectedVMChanged();
        }

        public abstract bool CanAccept(DeviceVM device);

        public void ResetDevices()
        {
            ChildViewModels.Clear();
        }

        public void AddDevice(DeviceVM device)
        {
            if (ChildViewModels.Contains(device)) return;

            device.Parent = this;
            ChildViewModels.Add(device);
        }

        private void SubscribeChildViewModels(ObservableCollection<DeviceVM>? value)
        {
            if (value == null) return;

            value.CollectionChanged += OnChildViewModelsChanged;
            foreach (var item in value)
            {
                item.Parent = this;
                item.DirtyAffectedVMChanged += OnChildDirtyAffectedVMChanged;
            }
        }

        private void UnsubscribeChildViewModels(ObservableCollection<DeviceVM>? value)
        {
            if (value == null) return;

            value.CollectionChanged -= OnChildViewModelsChanged;
            foreach (var item in value)
                item.DirtyAffectedVMChanged -= OnChildDirtyAffectedVMChanged;
        }

        private void OnChildViewModelsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (DeviceVM item in e.NewItems)
                {
                    item.Parent = this;
                    item.DirtyAffectedVMChanged += OnChildDirtyAffectedVMChanged;
                }

            if (e.OldItems != null)
                foreach (DeviceVM item in e.OldItems)
                    item.DirtyAffectedVMChanged -= OnChildDirtyAffectedVMChanged;

            OnDirtyAffectedVMChanged();
        }

        private void OnChildDirtyAffectedVMChanged(object? sender, EventArgs e) => OnDirtyAffectedVMChanged();

        protected virtual void Remove() { }

        protected override void Dispose(bool disposing)
        {
            if (disposedValue) return;
            if (disposing)
            {
                UnsubscribeChildViewModels(_childViewModels);
            }
            base.Dispose(disposing);
            disposedValue = true;
        }
    }

    public interface IBusVM
    {
        Guid ModelId { get; }
        ObservableCollection<DeviceVM> ChildViewModels { get; }
        bool CanAccept(DeviceVM device);
        void ResetDevices();
        void AddDevice(DeviceVM device);
    }

}
