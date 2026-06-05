using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core;
using Global;
using HorizontDrilling.Models;
using System;
using System.Linq;
using System.Text;
using System.Windows.Controls;

namespace HorizontDrilling.ViewModels
{
    public partial class BusPBVM : BusVM
    {
        const string PBNAME = "ПБ 1ware";
        public BusPBVM() : base() 
        {
            Name = PBNAME;
            DynAdapter.OnActivateDynItems += ActivateDynItems;
            DynAdapter.OnDeActivateDynItems += DeActivateDynItems;

        }
        private void DeActivateDynItems()
        {
            //  var l = ServiceProvider.GetRequiredService<ILogger<BusPBVM>>();
            //  l.LogTrace("~~DeActivateDynItems {} ", ContentID);
        }
        bool Freeze;
        private void ActivateDynItems()
        {
            if (!ChildViewModels.Any()) return;
            StringBuilder sb = new StringBuilder();
            foreach (var di in ChildViewModels!) if (di is DevicePBVM pb && pb.Model is DevicePB d) { sb.Append($" {d.Name}"); }
            var ftb = new CheckToolButton
            {

                ToolTip = new ToolTip { Content = $"Циклоопрос устройств: {sb}" },
                ContentID = "Cycle" + ContentID,
                Content = new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Images/Cycle.png")) },
                Priority = 101,
                IsChecked = Freeze,
                // binding  buttonVM.Command=>formVM.Freeze=>buttonVM.IsChecked
                Command = new RelayCommand(() => Freeze = !Freeze),
            };

            ToolBarServer.Add("ToolGlyph", ftb);
            DynAdapter.DynamicItems.Add(ftb);

            var m = new MenuItemVM { ContentID = "bus", Header = "bus", Priority = 1 };
            MenuItemServer.Add("ROOT", m);
            //var range = new PriorityItemBase[]  { m };
            DynAdapter.DynamicItems.Add(m);
            //  var l = ServiceProvider.GetRequiredService<ILogger<BusPBVM>>();
            //  l.LogTrace("ActivateDynItems {} ", ContentID);
        }



        public override bool CanAccept(DeviceVM device)
        {
            return device is DevicePBVM;
        }
        #region Interval
        [ObservableProperty]
        [property: DirtyAffected]
        private int _interval = 2100;
        public bool ShouldSerializeInterval() => Interval != 2100;
        #endregion

        public override bool ShouldSerializeName() => Name != PBNAME;
    }
}
