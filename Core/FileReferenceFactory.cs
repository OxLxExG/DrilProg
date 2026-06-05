using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using Global;

namespace Core
{
    public record ItemReference(string Path, string ItemTypeName, bool IsLazy = false)
    {
        public ItemReference() : this(string.Empty, string.Empty, false) { }
    }

    public record ChildFileReference(List<ItemReference> Items)
    {
        public ChildFileReference() : this(new List<ItemReference>()) { }
    }

    public record FileReference(
        string? FullPath,
        Type? ModelType,
        object? Model,
        List<FileReference>? Children = null);

    public class CancelDialogException : Exception { };

    public record SaveFile(string DirtyFileName, IList<SaveFile>? ChildDirty = null);

    public static class FileReferenceFactory
    {
        private static FileReference? _root;

        public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged;

        /// <summary>
        /// Глобальный корень текущего открытого проекта.
        /// Используется моделями для поиска родителей.
        /// </summary>
        public static FileReference? Root
        {
            get => _root;
            set
            {
                if (ReferenceEquals(_root, value)) return;

                _root?.Dispose();
                _root = value;
                StaticPropertyChanged?.Invoke(null, new PropertyChangedEventArgs(nameof(Root)));
            }
        }

        #region Вспомогательные методы

        private static string ToAbs(string? baseFile, string path)
        {
            if (string.IsNullOrEmpty(path) || Path.IsPathRooted(path)) return path;
            if (string.IsNullOrEmpty(baseFile)) return Path.GetFullPath(path);
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(baseFile)!, path));
        }

        private static Type? ResolveType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return null;
            var type = Type.GetType(typeName);
            if (type != null) return type;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(typeName);
                if (type != null) return type;
            }
            return null;
        }

        /// <summary>
        /// Рекурсивный поиск родительской модели по дереву Root.
        /// </summary>
        public static T? FindParentModel<T>(object childModel) where T : class
        {
            if (Root == null) return null;
            return FindParentRecursive(Root, childModel) as T;
        }

        private static object? FindParentRecursive(FileReference current, object targetModel)
        {
            if (current.Children == null) return null;
            foreach (var child in current.Children)
            {
                if (ReferenceEquals(child.Model, targetModel)) return current.Model;
                var found = FindParentRecursive(child, targetModel);
                if (found != null) return found;
            }
            return null;
        }

        #endregion

        #region Основные операции: Load, Save, FixPaths

        public static FileReference Load(Type modelType, string? file = null)
        {
            object? model = null;
            if (!string.IsNullOrEmpty(file) && File.Exists(file))
            {
                    // Ищем статический Serializer или создаем дефолтный
                    var serializer = (modelType.GetProperty("Serializer", BindingFlags.Public | BindingFlags.Static)
                        ?.GetValue(null) as XmlSerializer) ?? new XmlSerializer(modelType);

                    using var reader = new StreamReader(file);
                    model = serializer.Deserialize(reader);
                    if (model is ILoadedDoc ld) ld.Loaded();
            }

            model ??= Activator.CreateInstance(modelType);

            // Используем IDelayDirtyDoc, чтобы сеттеры при загрузке не пачкали модель
            using (var delay = (model as ISuppressDirtyDoc)?.DelayDirty())
            {
                if (model is IDirtyDoc dirty) dirty.ResetDirty();

                var children = new List<FileReference>();
                var childProps = modelType.GetProperties().Where(p => p.PropertyType == typeof(ChildFileReference));

                foreach (var prop in childProps)
                {
                    if (prop.GetValue(model) is ChildFileReference childData && childData.Items != null)
                    {
                        foreach (var itemRef in childData.Items)
                        {
                            if (itemRef.IsLazy) continue;
                            Type? targetType = ResolveType(itemRef.ItemTypeName);
                            if (targetType != null)
                                children.Add(Load(targetType, ToAbs(file, itemRef.Path)));
                        }
                    }
                }
                return new FileReference(file, modelType, model, children.Count > 0 ? children : null);
            }
        }

        public static void Save(FileReference fileRef)
        {
            if (fileRef.Model == null || string.IsNullOrEmpty(fileRef.FullPath)) return;

            // Нормализуем пути перед сохранением (абсолютные -> относительные)
            FixPaths(fileRef);

            // Рекурсивное сохранение детей
            if (fileRef.Children != null)
                foreach (var child in fileRef.Children) Save(child);

            // Сохраняем сам файл, если он Dirty или не поддерживает IDirtyDoc
            if (!File.Exists(fileRef.FullPath) || (fileRef.Model is not IDirtyDoc dirtyDoc || dirtyDoc.IsDirty))
            {
                    var serializer = (fileRef.ModelType?.GetProperty("Serializer", BindingFlags.Public | BindingFlags.Static)
                        ?.GetValue(null) as XmlSerializer) ?? new XmlSerializer(fileRef.ModelType!);

                    string? dir = Path.GetDirectoryName(fileRef.FullPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                    using var writer = new StreamWriter(fileRef.FullPath);
                   serializer.Serialize(writer, fileRef.Model);

                    (fileRef.Model as IDirtyDoc)?.ResetDirty();
            }
        }

        private static void FixPaths(FileReference root)
        {
            if (string.IsNullOrEmpty(root.FullPath) || root.Model == null) return;
            var props = root.ModelType?.GetProperties().Where(p => p.PropertyType == typeof(ChildFileReference));
            foreach (var p in props!)
            {
                if (p.GetValue(root.Model) is ChildFileReference data && data.Items != null)
                {
                    string baseDir = Path.GetDirectoryName(root.FullPath)!;
                    for (int i = 0; i < data.Items.Count; i++)
                    {
                        if (Path.IsPathRooted(data.Items[i].Path))
                        {
                            data.Items[i] = data.Items[i] with
                            {
                                Path = Path.GetRelativePath(baseDir, data.Items[i].Path)
                            };
                        }
                    }
                }
            }
        }

        #endregion

        #region Управление иерархией: Add, Remove, Move

        public static FileReference AddChild(FileReference root, FileReference child, bool isLazy = false)
        {
            if (root.Model == null) return root;

            var childType = child.ModelType ?? child.Model?.GetType()
                ?? throw new ArgumentException("Child model type is not specified.", nameof(child));

            if (string.IsNullOrEmpty(child.FullPath))
                throw new ArgumentException("Child full path is not specified.", nameof(child));

            var prop = root.ModelType?.GetProperties().FirstOrDefault(p => p.PropertyType == typeof(ChildFileReference));
            if (prop == null) return root;

            var absPath = Path.GetFullPath(child.FullPath);
            var pathForXml = !string.IsNullOrEmpty(root.FullPath)
                ? Path.GetRelativePath(Path.GetDirectoryName(root.FullPath)!, absPath)
                : absPath;

            var data = prop.GetValue(root.Model) as ChildFileReference;
            var newItem = new ItemReference(pathForXml, childType.FullName!, isLazy);
            var itemExists = false;

            if (data == null || data.Items == null)
                prop.SetValue(root.Model, new ChildFileReference(new List<ItemReference> { newItem }));
            else
            {
                for (var i = data.Items.Count - 1; i >= 0; i--)
                {
                    var item = data.Items[i];
                    var itemType = ResolveType(item.ItemTypeName);
                    var sameItem = itemType == childType
                        && string.Equals(ToAbs(root.FullPath, item.Path), absPath, StringComparison.OrdinalIgnoreCase);

                    if (!sameItem) continue;

                    if (itemExists)
                    {
                        data.Items.RemoveAt(i);
                    }
                    else
                    {
                        itemExists = true;
                        if (item.Path != pathForXml || item.ItemTypeName != childType.FullName || item.IsLazy != isLazy)
                            data.Items[i] = newItem;
                    }
                }

                if (!itemExists)
                    data.Items.Add(newItem);
            }

            if (root.Model is IDirtyDoc dirty)
                dirty.IsDirty = true;

            if (isLazy) return root;

            var childRef = child.Model == null
                ? Load(childType, absPath)
                : child with { FullPath = absPath, ModelType = childType };

            var existingChildren = root.Children ?? new List<FileReference>();
            var newChildren = new List<FileReference>();
            var childAdded = false;

            foreach (var existingChild in existingChildren)
            {
                var sameChild = existingChild.ModelType == childType
                    && !string.IsNullOrEmpty(existingChild.FullPath)
                    && string.Equals(Path.GetFullPath(existingChild.FullPath), absPath, StringComparison.OrdinalIgnoreCase);

                if (!sameChild)
                {
                    newChildren.Add(existingChild);
                    continue;
                }

                if (childAdded) continue;

                newChildren.Add(childRef);
                childAdded = true;
            }

            if (!childAdded)
                newChildren.Add(childRef);

            return root with { Children = newChildren };
        }

        public static FileReference RemoveChild(FileReference root, object childModelToRemove)
        {
            if (root.Children == null || childModelToRemove == null || root.Model == null) return root;
            var targetRef = root.Children.FirstOrDefault(c => ReferenceEquals(c.Model, childModelToRemove));
            if (targetRef == null) return root;

            var prop = root.ModelType?.GetProperties().FirstOrDefault(p => p.PropertyType == typeof(ChildFileReference));
            if (prop?.GetValue(root.Model) is ChildFileReference data && data.Items != null)
            {
                string targetAbs = Path.GetFullPath(targetRef.FullPath!);
                var item = data.Items.FirstOrDefault(i => string.Equals(ToAbs(root.FullPath, i.Path), targetAbs, StringComparison.OrdinalIgnoreCase));
                if (item != null)
                {
                    data.Items.Remove(item);
                    if (root.Model is IDirtyDoc dirty) dirty.IsDirty = true;
                }
            }
            var newChildren = root.Children.Where(c => c != targetRef).ToList();
            return root with { Children = newChildren.Count > 0 ? newChildren : null };
        }

        //public static FileReference Move(FileReference root, FileReference target, string newPath)
        //{
        //    string absNewPath = Path.GetFullPath(newPath);
        //    if (root?.Model != null && !string.IsNullOrEmpty(root.FullPath) && !string.IsNullOrEmpty(target.FullPath))
        //    {
        //        string relOld = Path.GetRelativePath(Path.GetDirectoryName(root.FullPath)!, target.FullPath);
        //        string relNew = Path.GetRelativePath(Path.GetDirectoryName(root.FullPath)!, absNewPath);

        //        var props = root.ModelType?.GetProperties().Where(p => p.PropertyType == typeof(ChildFileReference));
        //        foreach (var p in props!)
        //            if (p.GetValue(root.Model) is ChildFileReference d && d.Items != null)
        //            {
        //                var item = d.Items.FirstOrDefault(x => x.Path == relOld);
        //                if (item != null)
        //                {
        //                    d.Items[d.Items.IndexOf(item)] = item with { Path = relNew };
        //                    if (root.Model is IDirtyDoc dirty) dirty.IsDirty = true;
        //                }
        //            }
        //    }

        //    // Обновление внутренних путей перемещаемого объекта (для его детей)
        //    if (target.Model != null && target.Children != null)
        //    {
        //        var props = target.ModelType?.GetProperties().Where(p => p.PropertyType == typeof(ChildFileReference));
        //        foreach (var p in props!)
        //            if (p.GetValue(target.Model) is ChildFileReference d && d.Items != null)
        //            {
        //                for (int i = 0; i < d.Items.Count; i++)
        //                    d.Items[i] = d.Items[i] with { Path = Path.GetRelativePath(Path.GetDirectoryName(absNewPath)!, ToAbs(target.FullPath, d.Items[i].Path)) };
        //                if (target.Model is IDirtyDoc dirty) dirty.IsDirty = true;
        //            }
        //    }

        //    if (!string.IsNullOrEmpty(target.FullPath) && File.Exists(target.FullPath))
        //        File.Move(target.FullPath, absNewPath, true);

        //    var moved = target with { FullPath = absNewPath };
        //    Save(moved);
        //    return moved;
        //}

        #endregion

        /// <summary>
        /// Формирует дерево для диалога сохранения (только для ISaveWithDialogDoc).
        /// </summary>
        public static SaveFile? GetSaveDialogTree(FileReference root)
        {
            var childSaves = root.Children?.Select(GetSaveDialogTree).Where(c => c != null).Cast<SaveFile>().ToList();
            bool needsDialog = root.Model is ISaveWithDialogDoc { IsNeedSaveWithDialog: true };

            if (needsDialog || (childSaves?.Count > 0))
            {
                string name = Path.GetFileName(root.FullPath ?? "Untitled");
                if (needsDialog) name += "*";
                return new SaveFile(name, childSaves?.Count > 0 ? childSaves : null);
            }
            return null;
        }
    }
}
