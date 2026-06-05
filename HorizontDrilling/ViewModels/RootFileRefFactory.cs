using Core;
using Global;
using HorizontDrilling.Models;
using HorizontDrilling.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HorizontDrilling
{
    /// <summary>
    /// Специализированная фабрика для управления корневыми структурами проектов.
    /// Автоматически достраивает связи между моделью данных и визуальным состоянием проекта.
    /// </summary>
        public static class RootFileRefFactory
        {
            #region Служебные методы

            private static string GetTmpFile(string mainFile, string newExt)
            {
                var dir = Path.Combine(Path.GetDirectoryName(mainFile) ?? "", ".hb");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, Path.GetFileNameWithoutExtension(mainFile) + newExt);
            }

            private static FileReference EnsureStructure(FileReference root, string file, string extVM, string extDMVM, string extDMView, Type vmType)
            {
                if (root.Model == null) return root;

                // Достраиваем структуру, если компонентов не хватает
                if (!(root.Children?.Any(c => c.ModelType == vmType) ?? false))
                    root = FileReferenceFactory.AddChild(root, new FileReference(GetTmpFile(file, extVM), vmType, null));

                if (!(root.Children?.Any(c => c.Model is RootDockManagerVM) ?? false))
                    root = FileReferenceFactory.AddChild(root, new FileReference(GetTmpFile(file, extDMVM), typeof(RootDockManagerVM), null));

                if (!(root.Children?.Any(c => c.Model is RootDockManagerView) ?? false))
                    root = FileReferenceFactory.AddChild(root, new FileReference(GetTmpFile(file, extDMView), typeof(RootDockManagerView), null));

                return root;
            }

            #endregion

            #region Чистые методы загрузки

            public static IEnumerable<FileReference> GetRoots(FileReference? root)
            {
                if (root == null)
                    return Enumerable.Empty<FileReference>();

                if (root.Model is Visit)
                    return new[] { root };

                if (root.Model is VisitGroupModel)
                    return root.Children?.Where(child => child.Model is Visit || child.ModelType == typeof(Visit))
                        ?? Enumerable.Empty<FileReference>();

                return Enumerable.Empty<FileReference>();
            }

            public static IEnumerable<VisitVM> GetRootsVisitVM(FileReference? root)
            {
                return GetRoots(root)
                    .Select(GetVisitVM)
                    .Where(visitVM => visitVM != null)
                    .Cast<VisitVM>();
            }
            public static ModelIdVM? FindByModelIDVM(Guid id)
            {
                return GetRootsVisitVM(FileReferenceFactory.Root)
                    .Select(visitVM => FindByModelIDVM(visitVM, id))
                    .FirstOrDefault(vm => vm != null);
            }

            private static ModelIdVM? FindByModelIDVM(ModelIdVM modelIdVM, Guid id)
            {
                if (modelIdVM.ModelId == id)
                    return modelIdVM;

                IEnumerable<ModelIdVM> childViewModels = modelIdVM switch
                {
                    VisitVM visitVM => visitVM.ChildViewModels,
                    TripVM tripVM => tripVM.TreeChildViewModels,
                    BusVM busVM => busVM.ChildViewModels,
                    _ => Enumerable.Empty<ModelIdVM>()
                };

                foreach (var childViewModel in childViewModels)
                {
                    var foundViewModel = FindByModelIDVM(childViewModel, id);
                    if (foundViewModel != null)
                        return foundViewModel;
                }

                return null;
            }

        private static VisitVM? GetVisitVM(FileReference visitRef)
            {
                if (visitRef.Model is VisitVM visitVM)
                    return visitVM;

                return visitRef.Children?
                    .Select(child => child.Model)
                    .OfType<VisitVM>()
                    .FirstOrDefault();
            }

            public static FileReference LoadGroup(string file)
            {
                var root = FileReferenceFactory.Load(typeof(VisitGroupModel), file);
                root = EnsureStructure(root, file, ".grpvm", ".grpdmvm", ".grpdm", typeof(VisitGroupVM));
                MarkNewFilesDirty(root);
                return root;
            }

            public static FileReference LoadRootVisit(string file)
            {
                var root = FileReferenceFactory.Load(typeof(Visit), file);
                root = EnsureStructure(root, file, ".vstvm", ".vstdmvm", ".vstdm", typeof(VisitVM));
                MarkNewFilesDirty(root);
                return root;
            }

            public static FileReference AddVisitToGroup(FileReference currentRoot, string visitFile)
            {
                if (currentRoot == null) throw new ArgumentNullException(nameof(currentRoot));

                FileReference visitRef;
                if (!File.Exists(visitFile))
                {
                    visitRef = new FileReference(visitFile, typeof(Visit), new Visit());
                    visitRef = FileReferenceFactory.AddChild(visitRef, new FileReference(GetTmpFile(visitFile, ".vstvm"), typeof(VisitVM), null));
                    MarkNewFilesDirty(visitRef);
                }
                else
                {
                    // Проверяем/лечим существующий визит перед добавлением
                    visitRef = FileReferenceFactory.Load(typeof(Visit), visitFile);
                    if (!(visitRef.Children?.Any(c => c.ModelType == typeof(VisitVM)) ?? false))
                    {
                        visitRef = FileReferenceFactory.AddChild(visitRef, new FileReference(GetTmpFile(visitFile, ".vstvm"), typeof(VisitVM), null));
                        MarkNewFilesDirty(visitRef);
                    }
                }

                // Просто возвращаем обновленное дерево
                return FileReferenceFactory.AddChild(currentRoot, visitRef);
            }

            private static void MarkNewFilesDirty(FileReference root)
            {
                if (!string.IsNullOrEmpty(root.FullPath)
                    && !File.Exists(root.FullPath)
                    && root.Model is IDirtyDoc dirtyDoc)
                {
                    dirtyDoc.IsDirty = true;
                }

                if (root.Children == null) return;
                foreach (var child in root.Children)
                    MarkNewFilesDirty(child);
            }

            #endregion
        }

}
