using Global;
using System;
using System.Xml.Serialization;

namespace HorizontDrilling.Models
{
    public abstract partial class BaseModel: ModelAbstract, IDirtyDoc, ISuppressDirtyDoc
    {
        private readonly SuppressDirtyTracker _delayT = new();
        private readonly DirtyTracker _dirtyT;

        public BaseModel()
        {
            _dirtyT = new DirtyTracker(this, name => OnPropertyChanged(name), _delayT);
            this.PropertyChanged += (s, e) => _dirtyT.HandleChange(e.PropertyName!);
        }

        [XmlIgnore] public bool IsDirty { get => _dirtyT.IsDirty; set => _dirtyT.IsDirty = value; }
        public void ResetDirty() => _dirtyT.ResetDirty();
        public bool IsDirtySuppressed => _delayT.IsDirtySuppressed;
        public IDisposable DelayDirty() => _delayT.DelayDirty();
    }
}
