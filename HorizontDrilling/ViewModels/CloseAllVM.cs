using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;

namespace HorizontDrilling.ViewModels
{
    public partial class CloseAllVM : VMBase
    {
        public static void ShowDialog(FileReference root)
        {
            var saveTree = FileReferenceFactory.GetSaveDialogTree(root);
            if (saveTree == null) return;
            var dialog = ServiceProvider.GetRequiredService<IDialogService>();
            var vm = new CloseAllVM(saveTree);
            if (dialog.ShowDialog(vm) != true) throw new CancelDialogException();
        }
        [ObservableProperty]
        private ObservableCollection<SaveFile> _items = new();

        [ObservableProperty]
        private bool _hasItems;
        public CloseAllVM(SaveFile? root)
        {
            Load(root);
        }

        public event Action<bool?>? CloseRequested;

        public  void Load(SaveFile? root)
        {            
            Items = root == null ? new ObservableCollection<SaveFile>() : new ObservableCollection<SaveFile>([root]);
            HasItems = Items.Count > 0;
        }

        [RelayCommand]
        private void Save()
        {
            CloseRequested?.Invoke(true);
        }

        [RelayCommand]
        private void NoSave()
        {
            CloseRequested?.Invoke(false);
        }

        [RelayCommand]
        private void Cancel()
        {
            CloseRequested?.Invoke(null);
        }
    }
}
