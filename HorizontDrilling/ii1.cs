using CommunityToolkit.Mvvm.ComponentModel;
using Core;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace ii
{
    #region ИНТЕРФЕЙСЫ И АТРИБУТЫ
    public interface ISaveWithDialogDoc { bool IsNeedSaveWithDialog { get; } }
    public interface IDirtyDoc { bool IsDirty { get; set; } void ResetDirty(); }
    public interface IDelayDirtyDoc { IDisposable DelayDirty(); bool IsDirtySuppressed { get; } }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class DirtyAffectedAttribute : Attribute { }

    public interface IDockManagerSerialization
    {
        void Serialize(XmlWriter writer);
        void Deserialize(XmlReader reader);
    }
    #endregion

    #region ТРЕКЕРЫ (ДЕЛЕГАТЫ ЛОГИКИ)

    public class DelayDirtyTracker : IDelayDirtyDoc
    {
        private int _suppressedCount;
        public bool IsDirtySuppressed => _suppressedCount > 0;
        public void BeginUpdate() => Interlocked.Increment(ref _suppressedCount);
        public void EndUpdate() => Interlocked.Exchange(ref _suppressedCount, Math.Max(0, _suppressedCount - 1));
        public IDisposable DelayDirty() => new DirtySuppressor(this);

        private class DirtySuppressor : IDisposable
        {
            private readonly DelayDirtyTracker _t;
            public DirtySuppressor(DelayDirtyTracker t) { _t = t; _t.BeginUpdate(); }
            public void Dispose() => _t.EndUpdate();
        }
    }

    public class DirtyTracker : IDirtyDoc
    {
        private readonly INotifyPropertyChanged _parent;
        private readonly Action<string> _onNotify;
        private readonly IDelayDirtyDoc? _delay;
        private bool _isDirty;
        private static readonly ConcurrentDictionary<PropertyInfo, bool> _cache = new();

        public DirtyTracker(INotifyPropertyChanged parent, Action<string> onNotify, IDelayDirtyDoc? delay = null)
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
            var prop = _parent.GetType().GetProperty(propName);
            if (prop != null && _cache.GetOrAdd(prop, p => Attribute.IsDefined(p, typeof(DirtyAffectedAttribute))))
                IsDirty = true;
        }
    }
    #endregion

    #region БАЗОВАЯ ИЕРАРХИЯ GLOBAL

    public abstract partial class projectRoot : ObservableObject { }
    public abstract partial class ViewModelAbstract : projectRoot { }
    public abstract partial class ModelAbstract : projectRoot { }

    public abstract partial class ViewModelWithDirty : ViewModelAbstract, IDirtyDoc, IDelayDirtyDoc
    {
        private readonly DelayDirtyTracker _delayT = new();
        private readonly DirtyTracker _dirtyT;

        public ViewModelWithDirty()
        {
            _dirtyT = new DirtyTracker(this, name => OnPropertyChanged(name), _delayT);
            this.PropertyChanged += (s, e) => _dirtyT.HandleChange(e.PropertyName!);
        }

        [XmlIgnore] public bool IsDirty { get => _dirtyT.IsDirty; set => _dirtyT.IsDirty = value; }
        public void ResetDirty() => _dirtyT.ResetDirty();
        public bool IsDirtySuppressed => _delayT.IsDirtySuppressed;
        public IDisposable DelayDirty() => _delayT.DelayDirty();
    }

    public abstract partial class ModelWithDirty : ModelAbstract, IDirtyDoc, IDelayDirtyDoc
    {
        private readonly DelayDirtyTracker _delayT = new();
        private readonly DirtyTracker _dirtyT;

        public ModelWithDirty()
        {
            _dirtyT = new DirtyTracker(this, name => OnPropertyChanged(name), _delayT);
            this.PropertyChanged += (s, e) => _dirtyT.HandleChange(e.PropertyName!);
        }

        [XmlIgnore] public bool IsDirty { get => _dirtyT.IsDirty; set => _dirtyT.IsDirty = value; }
        public void ResetDirty() => _dirtyT.ResetDirty();
        public bool IsDirtySuppressed => _delayT.IsDirtySuppressed;
        public IDisposable DelayDirty() => _delayT.DelayDirty();
    }
    #endregion

    #region ФАБРИКА И МЕНЕДЖЕРЫ

    public record FileReference(string? FullPath, Type? ModelType, object? Model, List<FileReference>? Children = null);

    public static class FileReferenceFactory
    {
        public static FileReference? Root { get; set; }

        public static FileReference Load(Type type, string? file = null)
        {
            object? model = null;
            if (File.Exists(file))
            {
                var ser = (type.GetProperty("Serializer")?.GetValue(null) as XmlSerializer) ?? new XmlSerializer(type);
                using var rd = new StreamReader(file);
                model = ser.Deserialize(rd);
            }
            model ??= Activator.CreateInstance(type);

            using (var delay = (model as IDelayDirtyDoc)?.DelayDirty())
            {
                if (model is IDirtyDoc d) d.ResetDirty();
                // ... логика загрузки детей ...
                return new FileReference(file, type, model);
            }
        }
    }

    public partial class RootDockMamagerVM : ViewModelWithDirty
    {
        #region Collections

        [XmlArray("Documents")]
        [ObservableProperty]
        private ObservableCollection<DocumentVM> _docs = new();

        [XmlArray("Tools")]
        [ObservableProperty]
        private ObservableCollection<ToolVM> _tools = new();

        [ObservableProperty]
        [XmlIgnore]
        private VMBaseForm? _activeDocument;

        #endregion

        #region Static Current Instance (Локальный Singleton)

        /// <summary>
        /// Возвращает менеджер доков, принадлежащий текущему активному корню (проекту).
        /// Позволяет UI-слою находить нужный контекст для AvalonDock.
        /// </summary>
        [XmlIgnore]
        public static RootDockMamagerVM? Current =>
            FileReferenceFactory.Root?.Children?
            .FirstOrDefault(c => c.Model is RootDockMamagerVM)?.Model as RootDockMamagerVM;

        #endregion

        #region Constructor

        public RootDockMamagerVM()
        {
            // Подписываемся на изменения коллекций. 
            // Благодаря DirtyTracker, если вызван DelayDirty(), IsDirty не станет true.
            _docs.CollectionChanged += (s, e) => IsDirty = true;
            _tools.CollectionChanged += (s, e) => IsDirty = true;
        }

        #endregion

        #region Logic API

        public event EventHandler<VMBaseForm>? FormAdded;
        public event EventHandler<VMBaseForm>? FormClosed;
        public event EventHandler<ActiveDocumentChangedEventArgs>? ActiveDocumentChanging;

        /// <summary>
        /// Проверяет наличие формы по ContentID.
        /// </summary>
        public VMBaseForm? Contains(string id)
        {
            return (VMBaseForm?)_tools.FirstOrDefault(t => t.ContentID == id)
                   ?? _docs.FirstOrDefault(t => t.ContentID == id);
        }

        /// <summary>
        /// Добавляет форму в соответствующую коллекцию.
        /// </summary>
        public void Add(VMBaseForm vm)
        {
            if (vm is ToolVM t) _tools.Add(t);
            else if (vm is DocumentVM d) _docs.Add(d);

            FormAdded?.Invoke(this, vm);
        }

        /// <summary>
        /// Удаляет форму из коллекции.
        /// </summary>
        public void Remove(VMBaseForm vm)
        {
            if (vm is ToolVM t) _tools.Remove(t);
            else if (vm is DocumentVM d) _docs.Remove(d);

            FormClosed?.Invoke(this, vm);
        }

        /// <summary>
        /// Возвращает существующую форму или создает новую через реестр фабрик.
        /// </summary>
        public VMBaseForm? AddOrGet(string contentID)
        {
            var existing = Contains(contentID);
            if (existing != null) return existing;

            // Извлекаем префикс (например, из "Visit_45" получаем "Visit")
            string rootID = contentID.Split('_').First();

            if (_formRegistry.TryGetValue(rootID, out var factory))
            {
                var form = factory();
                form.ContentID = contentID;
                Add(form);
                return form;
            }

            return null;
        }

        // Автоматический вызов при смене активного документа (Source Generator)
        partial void OnActiveDocumentChanging(VMBaseForm? oldValue, VMBaseForm? newValue)
        {
            ActiveDocumentChanging?.Invoke(this, new ActiveDocumentChangedEventArgs
            {
                OldActive = oldValue,
                NewActive = newValue
            });
        }

        #endregion

        #region Registry for Serialization & Factories

        private static readonly Dictionary<string, Func<VMBaseForm>> _formRegistry = new();
        private static readonly List<Type> _knownTypes = new();

        /// <summary>
        /// Регистрация типа формы для корректной работы десериализации и AddOrGet.
        /// </summary>
        public static void RegisterForm<T>(string rootId, Func<VMBaseForm> factory) where T : VMBaseForm
        {
            _formRegistry[rootId] = factory;
            if (!_knownTypes.Contains(typeof(T))) _knownTypes.Add(typeof(T));
        }

        /// <summary>
        /// Статический сериализатор, знающий обо всех зарегистрированных типах форм.
        /// </summary>
        public static XmlSerializer Serializer => new XmlSerializer(typeof(RootDockMamagerVM), _knownTypes.ToArray());

        #endregion
    }

    public class ActiveDocumentChangedEventArgs : EventArgs
    {
        public VMBaseForm? OldActive { get; set; }
        public VMBaseForm? NewActive { get; set; }
    }
    public class RootDockMamagerView : ViewModelWithDirty, IXmlSerializable
    {
        public XmlSchema? GetSchema() => null;
        public void ReadXml(XmlReader reader)
        {
            using (RootDockMamagerVM.Current?.DelayDirty())
                VMBase.ServiceProvider.GetRequiredService<IDockManagerSerialization>().Deserialize(reader);
        }
        public void WriteXml(XmlWriter writer) =>
            VMBase.ServiceProvider.GetRequiredService<IDockManagerSerialization>().Serialize(writer);
    }
    #endregion
}
