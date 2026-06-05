using Core;
using Global;
using HorizontDrilling.Properties;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;

namespace HorizontDrilling.Models
{
    public enum NewVisitType
    {
        AddVisit,
        SingleVisit,
        NewGroup
    }

    public sealed record VisitCreationRequest(
        NewVisitType Type,
        string RootDirectory,
        string VisitName,
        string? GroupName,
        bool SameDirectory);

    public sealed record VisitCreationPlan(
        NewVisitType Type,
        string VisitName,
        string RootDirectory,
        string? GroupName,
        bool SameDirectory,
        string VisitFile,
        string? GroupFile,
        bool VisitExists,
        bool GroupExists);

    public partial class ProjectWorkspaceSettings: projectAny
    {        
        public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged;

        public static StringCollection WorkDirs => Settings.Default.WorkDirs;

        public static string RootDir => Settings.Default.CurrentWorkDir;

        public static string GroupName => Settings.Default.CurrentGroupName;

        public static string VisitName => Settings.Default.CurrentVisitName;

        //ClosedFiles
        public static StringCollection LastClosedFiles => Settings.Default.ClosedFiles;


        // Свойство теперь с сеттером для уведомлений
        public static StringCollection LastClosedProjects
        {
            get => Settings.Default.ClosedProjectGroup;
            set
            {
                if (Settings.Default.ClosedProjectGroup != value)
                {
                    Settings.Default.ClosedProjectGroup = value;
                }
                // Уведомление теперь живет здесь
                // гарантироваванный вызов StaticPropertyChanged даже при замене элементов внутри коллекции
                StaticPropertyChanged?.Invoke(null, new PropertyChangedEventArgs(nameof(LastClosedProjects)));
            }
        }
        public static bool CurrentRootIsGroup =>
            !string.IsNullOrWhiteSpace(Settings.Default.CurrentRoot)
            && Path.GetExtension(Settings.Default.CurrentRoot).Equals(".vstgrp", StringComparison.OrdinalIgnoreCase);

        public static bool CurrentGroupSameDirectory
        {
            get
            {
                if (!CurrentRootIsGroup)
                    return true;

                var groupDir = Path.GetDirectoryName(Settings.Default.CurrentRoot);
                if (string.IsNullOrWhiteSpace(groupDir))
                    return true;

                var visitRef = FileReferenceFactory.Root?.Children?
                    .FirstOrDefault(child => !string.IsNullOrWhiteSpace(child.FullPath)
                        && Path.GetExtension(child.FullPath).Equals(".vst", StringComparison.OrdinalIgnoreCase));

                if (visitRef?.FullPath == null)
                    return true;

                var visitDir = Path.GetDirectoryName(visitRef.FullPath);
                return !string.IsNullOrWhiteSpace(visitDir)
                    && visitDir.IsSameFiles(groupDir);
            }
        }

        public static string InitialDirectory =>
            !string.IsNullOrWhiteSpace(RootDir)
                ? RootDir
                : WorkDirs.Count > 0
                    ? WorkDirs[0]!
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        public static object[] CustomPlaces => WorkDirs.Cast<object>().Concat(new object[]
        {
            $"{Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments)}\\Горизонт\\WorkProg\\Projects\\",
            new Guid("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),
            new Guid("1777F761-68AD-4D8A-87BD-30B759FA33DD"),
        }).ToArray();

        public static void AddWorkDir(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder)) return;

            // Находим и удаляем старые записи через ToList (чтобы не было ошибки модификации коллекции во время обхода)
            WorkDirs.Cast<string>().Where(x => x?.IsSameFiles(folder) == true).ToList()
                    .ForEach(x => WorkDirs.Remove(x));

            WorkDirs.Insert(0, folder);
            Settings.Default.CurrentWorkDir = folder;
            Settings.Default.Save();
        }
        public static bool CheckFileExists()
        {
            if (LastClosedProjects == null) return false;

            var existingFiles = LastClosedProjects.Cast<string>()
                .Where(f => File.Exists(f))
                .ToList();

            if (existingFiles.Count != LastClosedProjects.Count)
            {
                // Чтобы сработал сеттер и StaticPropertyChanged, создаем новую коллекцию
                var newCollection = new StringCollection();
                newCollection.AddRange(existingFiles.ToArray());

                LastClosedProjects = newCollection; // Вызывает StaticPropertyChanged
                return true;
            }

            return false;
        }

        public static void AddLastClosedFile(string? file)
        {
            if (string.IsNullOrWhiteSpace(file) || !File.Exists(file)) return;

            // Если файл уже есть, ничего не делаем
            if (LastClosedProjects != null && LastClosedProjects.Contains(file)) return;

            // Создаем копию/новую коллекцию для вызова сеттера
            var current = LastClosedProjects ?? new StringCollection();
            current.Insert(0, file);

            LastClosedProjects = current; // Вызывает StaticPropertyChanged
            CheckFileExists();
        }

        public static void RemoveLastClosedFile(string file)
        {
            if (LastClosedProjects != null && LastClosedProjects.Contains(file))
            {
                // Создаем копию/новую коллекцию для вызова сеттера
                var current = LastClosedProjects;
                current.Remove(file);

                LastClosedProjects = current; // Вызывает StaticPropertyChanged
            }
            CheckFileExists();
        }
        public static string RemoveWorkDir(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder)) return InitialDirectory;

            for (var i = WorkDirs.Count - 1; i >= 0; i--)
            {
                var item = WorkDirs[i];
                if (item != null && item.IsSameFiles(folder))
                    WorkDirs.RemoveAt(i);
            }

            var nextFolder = WorkDirs.Count > 0
                ? WorkDirs[0]!
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            Settings.Default.CurrentWorkDir = nextFolder;
            Settings.Default.Save();

            return nextFolder;
        }
    }

    public static class ProjectRootService
    {
        public static void CloseRoot(bool EmptyCurrentRoot = false)
        {
            ProjectWorkspaceSettings.AddLastClosedFile(FileReferenceFactory.Root?.FullPath);
            FileReferenceFactory.Root = null;
            if (EmptyCurrentRoot)
            {
                Settings.Default.CurrentRoot = string.Empty;
            }
            Settings.Default.Save();
        }

        public static void OpenRoot(string file)
        {
            var root = LoadRootReference(file);
            ProjectLinker.Link(root);
            FileReferenceFactory.Root = root;
            ProjectWorkspaceSettings.RemoveLastClosedFile(file);
            UpdateCurrentRootSettings(file);
        }

        //private static void TestAddTrip()
        //{
        //    var tripvm = AddTrip(GetCurrentVisitReference());

        //    tripvm.Model.DTimStart = DateTime.Now - TimeSpan.FromDays(1);

        //    var cons = new SerialVM { BaudRate = 125000, PortName = "COM5", };
        //    var conn = new NetVM { Host = "localhost", Port=55555  };

        //    tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_CAL) }, new BusPBVM { VMConn = cons });

        //    var busVM = new BusPBVM { VMConn = conn };

        //    tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_Ind) }, busVM);
        //    tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_NNK) }, busVM);
        //    tripvm.AddDevice(new DeviceTelesystem(), new BusUSO32VM { VMConn = new NopConVM() });            
        //}
        //private static void TestAddTrip()
        //{
        //    var tripvm = AddTrip(GetCurrentVisitReference());

        //    tripvm.Model.DTimStart = DateTime.Now - TimeSpan.FromDays(1);

        //    var cons = new SerialVM { BaudRate = 125000, PortName = "COM5", };
        //    var conn = new NetVM { Host = "localhost", Port=55555  };

        //    tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_CAL) }, new BusPBVM { VMConn = cons });

        //    var busVM = new BusPBVM { VMConn = conn };

        //    tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_Ind) }, busVM);
        //    tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_NNK) }, busVM);
        //    tripvm.AddDevice(new DeviceTelesystem(), new BusUSO32VM { VMConn = new NopConVM() });            
        //}

        public static void CreateNewProject(VisitCreationPlan plan)
        {
            var rootFile = plan.Type == NewVisitType.SingleVisit
                ? plan.VisitFile
                : plan.GroupFile ?? throw new InvalidOperationException("Group file is required.");

            if (plan.Type is NewVisitType.SingleVisit or NewVisitType.NewGroup)
            {
                CloseRoot();
                FileReferenceFactory.Root = LoadRootReference(rootFile);
                ProjectLinker.Link(FileReferenceFactory.Root);

            }

            if (plan.Type is NewVisitType.AddVisit or NewVisitType.NewGroup)
            {
                AddVisit(plan.VisitFile);
            }

            if (FileReferenceFactory.Root != null)
            {
                FileReferenceFactory.Save(FileReferenceFactory.Root);
            }

            UpdateCurrentRootSettings(rootFile, plan);
        }

        public static void AddNewVisit(VisitCreationPlan plan)
        {
            AddVisit(plan.VisitFile);
            Settings.Default.CurrentVisitName = plan.VisitName;
            ProjectWorkspaceSettings.AddWorkDir(plan.RootDirectory);
            Settings.Default.Save();
            if (FileReferenceFactory.Root != null)
                FileReferenceFactory.Save(FileReferenceFactory.Root);
        }

        public static void AddVisit(string visitFile)
        {
            if (FileReferenceFactory.Root == null)
                throw new InvalidOperationException("Current root is not loaded.");

            FileReferenceFactory.Root = RootFileRefFactory.AddVisitToGroup(FileReferenceFactory.Root, visitFile);
            ProjectLinker.Link(FileReferenceFactory.Root);


        }

        //private static void MarkDocumentDirty(FileReference fileRef)
        //{
        //    ProjectLinker.Link(FileReferenceFactory.Root);

        //    if (fileRef.Model is IDirtyDoc dirtyDoc)
        //        dirtyDoc.IsDirty = true;

        //    if (GetViewModelDocument(fileRef) is IDirtyDoc dirtyVMDoc)
        //        dirtyVMDoc.IsDirty = true;

        //    if (RootDockManagerVM.Current is { IsDirtySuppressed: false } dockManager)
        //        dockManager.IsDirty = true;
        //}

        //private static IVMDoc? GetViewModelDocument(FileReference fileRef) =>
        //    fileRef.Children?
        //        .FirstOrDefault(child => child.Model is IVMDoc)?
        //        .Model as IVMDoc;

        //private static VisitVM? GetVisitViewModel(FileReference visitRef) =>
        //    GetViewModelDocument(visitRef) as VisitVM;

        //private static FileReference GetCurrentVisitReference()
        //{
        //    if (FileReferenceFactory.Root == null)
        //        throw new InvalidOperationException("Current root is not loaded.");

        //    var visitRefs = GetVisitReferences(FileReferenceFactory.Root).ToArray();
        //    return visitRefs.Length == 1
        //        ? visitRefs[0]
        //        : throw new InvalidOperationException("Visit must be specified when current root contains several visits.");
        //}

        //private static FileReference? FindVisitReference(FileReference? node, Visit visit)
        //{
        //    if (node == null) return null;

        //    if (node.Model is Visit nodeVisit
        //        && (ReferenceEquals(nodeVisit, visit) || nodeVisit.Id == visit.Id))
        //        return node;

        //    return node.Children?
        //        .Select(child => FindVisitReference(child, visit))
        //        .FirstOrDefault(found => found != null);
        //}

        //private static FileReference? FindVisitReferenceContainingTrip(FileReference? node, Trip trip)
        //{
        //    if (node == null) return null;

        //    if (node.Model is Visit visit
        //        && visit.Childs?.OfType<Trip>().Any(item => ReferenceEquals(item, trip) || item.Id == trip.Id) == true)
        //        return node;

        //    return node.Children?
        //        .Select(child => FindVisitReferenceContainingTrip(child, trip))
        //        .FirstOrDefault(found => found != null);
        //}

        private static IEnumerable<FileReference> GetVisitReferences(FileReference node)
        {
            if (node.Model is Visit)
                yield return node;

            if (node.Children == null) yield break;
            foreach (var child in node.Children)
            {
                foreach (var visitRef in GetVisitReferences(child))
                    yield return visitRef;
            }
        }

        private static FileReference LoadRootReference(string file)
        {
            var ext = Path.GetExtension(file);
            return ext.Equals(".vstgrp", StringComparison.OrdinalIgnoreCase)
                ? RootFileRefFactory.LoadGroup(file)
                : ext.Equals(".vst", StringComparison.OrdinalIgnoreCase)
                    ? RootFileRefFactory.LoadRootVisit(file)
                    : throw new InvalidDataException(ext);
        }

        private static void UpdateCurrentRootSettings(string rootFile, VisitCreationPlan? plan = null)
        {
            var ext = Path.GetExtension(rootFile);
            var fileName = Path.GetFileNameWithoutExtension(rootFile);
            var rootDir = plan?.RootDirectory ?? GetRootDirectory(rootFile, ext);

            Settings.Default.CurrentRoot = rootFile;
            Settings.Default.CurrentWorkDir = rootDir;
            Settings.Default.CurrentGroupName = plan?.GroupName ?? (ext.Equals(".vstgrp", StringComparison.OrdinalIgnoreCase) ? fileName : string.Empty);
            Settings.Default.CurrentVisitName = plan?.VisitName ?? (ext.Equals(".vst", StringComparison.OrdinalIgnoreCase) ? fileName : string.Empty);
            Settings.Default.IsSingleVisit = ext.Equals(".vst", StringComparison.OrdinalIgnoreCase);
            if (plan != null)
                ProjectWorkspaceSettings.AddWorkDir(rootDir);
            else
                Settings.Default.Save();
        }

        private static string GetRootDirectory(string rootFile, string ext)
        {
            var dir = Directory.GetParent(rootFile);
            if (dir == null) return string.Empty;

            if (ext.Equals(".vst", StringComparison.OrdinalIgnoreCase) && dir.Parent != null)
                return dir.Parent.FullName;

            if (ext.Equals(".vstgrp", StringComparison.OrdinalIgnoreCase)
                && dir.Parent != null
                && string.Equals(dir.Name, Path.GetFileNameWithoutExtension(rootFile), StringComparison.OrdinalIgnoreCase))
            {
                return dir.Parent.FullName;
            }

            return dir.FullName;
        }
    }
}
