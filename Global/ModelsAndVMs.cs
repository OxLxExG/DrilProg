using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;

namespace Global
{
    public interface ISaveWithDialogDoc { bool IsNeedSaveWithDialog { get; } }
    public interface IDirtyDoc { bool IsDirty { get; set; } void ResetDirty(); }
    public interface ISuppressDirtyDoc { IDisposable DelayDirty(); bool IsDirtySuppressed { get; } }
    public interface IVMDoc { void SetModel(ModelAbstract model); void SyncWithModel(); }
    public interface ILoadedDoc { void Loaded(); }


    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class DirtyAffectedAttribute : Attribute { }

    public abstract partial class projectAny : ObservableObject { }
    public abstract partial class ViewModelAbstract : projectAny { }
    public abstract partial class ModelAbstract : projectAny { }

    #region ТРЕКЕРЫ (ДЕЛЕГАТЫ ЛОГИКИ)

    public class SuppressDirtyTracker : ISuppressDirtyDoc
    {
        private int _suppressedCount;
        public bool IsDirtySuppressed => _suppressedCount > 0;
        public void BeginUpdate() => Interlocked.Increment(ref _suppressedCount);
        public void EndUpdate()=> Interlocked.Decrement(ref _suppressedCount);  
        public IDisposable DelayDirty() => new DirtySuppressor(this);

        private class DirtySuppressor : IDisposable
        {
            private readonly SuppressDirtyTracker _t;
            public DirtySuppressor(SuppressDirtyTracker t) { _t = t; _t.BeginUpdate(); }
            public void Dispose() => _t.EndUpdate();
        }
    }

    public class DirtyTracker : IDirtyDoc
    {
        private readonly INotifyPropertyChanged _parent;
        private readonly Action<string> _onNotify;
        private readonly ISuppressDirtyDoc? _delay;
        private bool _isDirty;
        private static readonly ConcurrentDictionary<(Type, string), bool> _cache = new();

        public DirtyTracker(INotifyPropertyChanged parent, Action<string> onNotify, ISuppressDirtyDoc? delay = null)
        {
            _parent = parent;
            _onNotify = onNotify;
            _delay = delay;
        }

        public bool IsDirty
        {
            get => _isDirty;
            set { if (_isDirty == value) return; _isDirty = value; _onNotify(nameof(IsDirty)); }
        }

        public void ResetDirty() => IsDirty = false;

        public void HandleChange(string propName)
        {
            if (_isDirty || (_delay?.IsDirtySuppressed ?? false) || propName == nameof(IsDirty)) return;

            var type = _parent.GetType();

            // Пытаемся получить результат из кэша. 
            // Если его нет — только тогда идем в рефлексию (GetProperty + IsDefined)
            bool isDirtyAffected = _cache.GetOrAdd((type, propName), key =>
            {
                var prop = key.Item1.GetProperty(key.Item2);
                return prop != null && Attribute.IsDefined(prop, typeof(DirtyAffectedAttribute));
            });

            if (isDirtyAffected)
                IsDirty = true;
        }
    }
    #endregion

}
