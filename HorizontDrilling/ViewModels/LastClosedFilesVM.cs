using CommunityToolkit.Mvvm.Input;
using Core;
using Global;
using HorizontDrilling.Models;
using System;
using System.Collections.Specialized;
using System.IO;
using System.Threading.Tasks;

namespace HorizontDrilling.ViewModels
{
    using static HorizontDrilling.Models.MMenus;

    internal class ClosedFileItem : CommandMenuItemVM
    {
        internal ClosedFileItem(Action<ClosedFileItem> ToOwner, int idx, string fileName) : base()
        {
            ContentID = fileName;
            string name = Path.GetFileName(fileName) ?? string.Empty;
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Header = $"{idx}. {name} ({path})";
            Command = new RelayCommand(() => ToOwner(this));
        }
    }

    internal abstract class LastRootMenuVM : MenuItemVM
    {
        protected readonly Func<StringCollection> _itemsProvider;
        public LastRootMenuVM(rootMenu m, Func<StringCollection> itemsProvider) 
        {
            ContentID = m.ContentID;
            Header = m.Header;
            Priority = m.Priority;
            _itemsProvider = itemsProvider;
            ProjectWorkspaceSettings.StaticPropertyChanged += (o, e) =>
            {
                if (e.PropertyName == nameof(ProjectWorkspaceSettings.LastClosedProjects) ||
                    e.PropertyName == nameof(ProjectWorkspaceSettings.LastClosedFiles))
                {
                    CheckEnableAndUpdateSubMenus();
                }
            };             
            CheckEnableAndUpdateSubMenus();
        }
        private void CheckEnableAndUpdateSubMenus()
        {
            IsEnable = _itemsProvider().Count > 0;
            Items.Clear();
            int idx = 1;
            foreach (string? file in _itemsProvider())
            {
                Items.Add(new ClosedFileItem(ToOwner, idx, file!));
                idx++;
            }
        }
        private void ToOwner(ClosedFileItem item)
        {
            ProjectRootService.CloseRoot();
            ProjectRootService.OpenRoot(item.ContentID!);
            MenuVM.UpdateAddProjectEnable();
        }
    }

    [RegService(null)]
    internal class LastGroupMenuVM : LastRootMenuVM
    {
        public LastGroupMenuVM() : base(LastVisitGroups, () => ProjectWorkspaceSettings.LastClosedProjects) { }
    }
    [RegService(null)]
    internal class LastFileMenuVM : LastRootMenuVM
    {
        public LastFileMenuVM() : base(LastFiles, () => ProjectWorkspaceSettings.LastClosedFiles) { }
    }
}
