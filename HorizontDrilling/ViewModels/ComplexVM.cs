using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using HorizontDrilling.Models;

namespace HorizontDrilling.ViewModels
{
    public abstract partial class ComplexVM<TModel, TChildVM> : ItemVM<TModel>
        where TModel : ComplexM
        where TChildVM : ItemVM
    {
        [ObservableProperty]
        private ObservableCollection<TChildVM> _childViewModels = new();

        public ComplexVM()
        {
            // Слушаем изменения в UI для синхронизации в Модель
            SubscribeChildViewModels(_childViewModels);
        }
        public ComplexVM(TModel model) : this()
        {
            SetModel(model);
        }
        // ПРАВИЛЬНО: сигнатура совпадает с базовым ItemVM
        public override void SetModel(ItemM model)
        {
            base.SetModel(model);
        }

        partial void OnChildViewModelsChanging(ObservableCollection<TChildVM> value)
        {
            UnsubscribeChildViewModels(ChildViewModels);
        }

        partial void OnChildViewModelsChanged(ObservableCollection<TChildVM> value)
        {
            SubscribeChildViewModels(value);
            OnDirtyAffectedVMChanged();
        }

        private void SubscribeChildViewModels(ObservableCollection<TChildVM>? value)
        {
            if (value == null) return;

            value.CollectionChanged += OnChildViewModelsChanged;
            foreach (var item in value)
                item.DirtyAffectedVMChanged += OnChildDirtyAffectedVMChanged;
        }

        private void UnsubscribeChildViewModels(ObservableCollection<TChildVM>? value)
        {
            if (value == null) return;

            value.CollectionChanged -= OnChildViewModelsChanged;
            foreach (var item in value)
                item.DirtyAffectedVMChanged -= OnChildDirtyAffectedVMChanged;
        }

        private void OnChildDirtyAffectedVMChanged(object? sender, EventArgs e) => OnDirtyAffectedVMChanged();

        public virtual void SyncWithModel()
        {
            if (Model?.Childs == null)
            {
                ChildViewModels.Clear();
                return;
            }

            // Используем ID для сопоставления после загрузки
            var existingVMs = ChildViewModels.ToDictionary(vm => vm.ModelId);
            var orderedVMs = new List<TChildVM>();

            foreach (var m in Model.Childs)
            {
                if (existingVMs.TryGetValue(m.Id, out var vm))
                {
                    vm.SetModel(m);
                    orderedVMs.Add(vm);
                    existingVMs.Remove(m.Id);
                }
                else
                {
                    var newVM = CreateChildViewModel(m);
                    newVM.SetModel(m);
                    orderedVMs.Add(newVM);
                }
            }

            // Синхронизируем состав коллекции
            for (int i = 0; i < orderedVMs.Count; i++)
            {
                if (i >= ChildViewModels.Count)
                    ChildViewModels.Add(orderedVMs[i]);
                else if (ChildViewModels[i] != orderedVMs[i])
                    ChildViewModels[i] = orderedVMs[i];
            }
            while (ChildViewModels.Count > orderedVMs.Count)
                ChildViewModels.RemoveAt(ChildViewModels.Count - 1);
        }

        private void OnChildViewModelsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnDirtyAffectedVMChanged();

            if (e.NewItems != null)
                foreach (TChildVM item in e.NewItems)
                    item.DirtyAffectedVMChanged += OnChildDirtyAffectedVMChanged;

            if (e.OldItems != null)
                foreach (TChildVM item in e.OldItems)
                    item.DirtyAffectedVMChanged -= OnChildDirtyAffectedVMChanged;
        }

        public TChildVM AddChild(ItemM childModel)
        {
            if (Model == null)
                throw new InvalidOperationException("Model is not set.");

            var existingViewModel = ChildViewModels.FirstOrDefault(vm => vm.ModelId == childModel.Id);
            if (existingViewModel != null)
                return existingViewModel;

            var childViewModel = CreateChildViewModel(childModel);
            childViewModel.SetModel(childModel);

            Model.ItemsAdd(childModel);
            if (!ChildViewModels.Contains(childViewModel))
                ChildViewModels.Add(childViewModel);

            OnDirtyAffectedVMChanged();
            return childViewModel;
        }

        public bool RemoveChild(TChildVM childViewModel)
        {
            if (Model == null || childViewModel.BaseModel == null)
                return false;

            Model.ItemsRemove(childViewModel.BaseModel);
            bool removed = ChildViewModels.Remove(childViewModel);

            if (removed)
                OnDirtyAffectedVMChanged();

            return removed;
        }

        protected abstract TChildVM CreateChildViewModel(ItemM childModel);

        protected override void Dispose(bool disposing)
        {
            // Проверяем общий флаг из ModelIdVM
            if (_disposedValue) return;

            if (disposing)
            {
                // 1. Освобождаем ресурсы дочерних элементов
                if (ChildViewModels != null)
                {
                    foreach (var child in ChildViewModels)
                    {
                        // Безопасно пытаемся вызвать Dispose у каждого ребенка
                        (child as IDisposable)?.Dispose();
                    }

                    // После того как всем вызвали Dispose, очищаем коллекцию
                   // ChildViewModels.Clear();
                }
            }

            // 2. Вызываем базовый метод. 
            // В ModelIdVM выполнится очистка _dynAdapter 
            // и установится _disposedValue = true;
            base.Dispose(disposing);
        }
    }
}
