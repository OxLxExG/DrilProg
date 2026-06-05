using CommunityToolkit.Mvvm.ComponentModel;
using Global;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Xml.Serialization;

namespace Core
{

    /// <summary>
    /// Менеджер документов и инструментов (логика вкладок).
    /// Наследует ViewModelWithDirty для автоматического отслеживания состояния интерфейса.
    /// </summary>
    public partial class RootDockManagerVM : ViewModelWithDirty, ILoadedDoc, IDisposable
    {
        #region Collections

        [XmlArray("Documents")]
        [ObservableProperty]
        [DirtyAffected]
        private ObservableCollection<DocumentVM> _docs = new();

        [XmlArray("Tools")]
        [ObservableProperty]
        [DirtyAffected]
        private ObservableCollection<ToolVM> _tools = new();

        #endregion

        #region ActiveDocument
        [ObservableProperty]
        [XmlIgnore]
        [property: XmlIgnore]
        [DirtyAffected]
        private VMBaseForm? _activeDocument;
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

        public IEnumerable<ToolVM> Hiddens => Tools.Where(t => !t.IsVisible/* && !t.IsClosed*/);

        #region Static Current Instance (Локальный Singleton)

        /// <summary>
        /// Возвращает менеджер доков, принадлежащий текущему активному корню (проекту).
        /// Позволяет UI-слою находить нужный контекст для AvalonDock.
        /// </summary>
        [XmlIgnore]
        private static RootDockManagerVM? _current;

        // СОБЫТИЕ ДОЛЖНО БЫТЬ ТАКИМ:
        // (волшебство для связывания
        // <a:DockingManager...
        // DataContext="{Binding Path=(c:RootDockManagerVM.Current)}")
        public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged;

        public static RootDockManagerVM? Current
        {
            get => _current;
            set
            {
                if (_current == value) return;
                _current = value;
                // Вызываем уведомление
                StaticPropertyChanged?.Invoke(null, new PropertyChangedEventArgs(nameof(Current)));
            }
        }
        #endregion

        #region Constructor

        public RootDockManagerVM()
        {
            Current = this;

            // Подписываемся на изменения коллекций. 
            // Благодаря DirtyTracker, если вызван DelayDirty(), IsDirty не станет true.
            _docs.CollectionChanged += (s, e) => IsDirty = true;
            _tools.CollectionChanged += (s, e) => IsDirty = true;
        }

        #endregion

        #region Logic API

        public static event EventHandler<VMBaseForm>? FormAdded;
        public static event EventHandler<VMBaseForm>? FormClosed;
        public static event EventHandler? FormsCleared;
        public static event EventHandler? FormsLoaded;
        public static event EventHandler<ActiveDocumentChangedEventArgs>? ActiveDocumentChanging;
        public void Loaded() => FormsLoaded?.Invoke(this, EventArgs.Empty);
        public void Clear()
        {
            ActiveDocument = null;
            // Сначала освобождаем ресурсы всех документов
            foreach (var doc in Docs)
            {
                (doc as IDisposable)?.Dispose();
            }

            // Затем всех инструментов
            foreach (var tool in Tools)
            {
                (tool as IDisposable)?.Dispose();
            }
            Docs.Clear();
            Tools.Clear();
            FormsCleared?.Invoke(this, EventArgs.Empty);
        }
        /// <summary>
        /// Проверяет наличие формы по ContentID.
        /// </summary>
        public VMBaseForm? Contains(string id)
        {
            return (VMBaseForm?)Tools.FirstOrDefault(t => t.ContentID == id)
                   ?? Docs.FirstOrDefault(t => t.ContentID == id);
        }

        /// <summary>
        /// Добавляет форму в соответствующую коллекцию.
        /// </summary>
        public void Add(VMBaseForm vm)
        {
            if (vm is ToolVM t) Tools.Add(t);
            else if (vm is DocumentVM d) Docs.Add(d);

            FormAdded?.Invoke(this, vm);
        }
        /// <summary>
        /// Удаляет форму из коллекции.
        /// </summary>
        public void Remove(VMBaseForm vm)
        {
            if (vm is ToolVM t) Tools.Remove(t);
            else if (vm is DocumentVM d) Docs.Remove(d);
            (vm as IDisposable)?.Dispose();
            FormClosed?.Invoke(this, vm);
        }
        /// <summary>
        /// Возвращает существующую форму или создает новую через реестр фабрик.
        /// </summary>
        public VMBaseForm? AddOrGet(string contentID)
        {
            var existing = Contains(contentID);
            if (existing != null) return existing;

            // Извлекаем префикс (например, из "Visit@45" получаем "Visit")
            string rootID = contentID.Split('@').First();

            if (_formRegistry.TryGetValue(rootID, out var factory))
            {
                var form = factory();
                form.ContentID = contentID;
                Add(form);
                return form;
            }

            return null;
        }

        #endregion
        private bool _isDisposed;

        public void Dispose()
        {
            if (_isDisposed) return;

            // Вызываем Clear, который уже умеет делать Dispose всем формам
            Clear();

            // Если вы подписывались на статические события, здесь нужно от них отписаться
            // Например: StaticPropertyChanged -= SomeHandler;

            _isDisposed = true;
            GC.SuppressFinalize(this);
        }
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

        public static void RegisterForm(Type type, string rootId, Func<VMBaseForm> factory)
        {
            _formRegistry[rootId] = factory;
            if (!_knownTypes.Contains(type)) _knownTypes.Add(type);
        }

        /// <summary>
        /// Статический сериализатор, знающий обо всех зарегистрированных типах форм.
        /// </summary>
        public static XmlSerializer Serializer => new XmlSerializer(typeof(RootDockManagerVM), _knownTypes.ToArray());

        #endregion
    }

    public class ActiveDocumentChangedEventArgs : EventArgs
    {
        public VMBaseForm? OldActive { get; set; }
        public VMBaseForm? NewActive { get; set; }
    }
}
