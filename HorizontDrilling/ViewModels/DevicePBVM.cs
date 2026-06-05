using CommunityToolkit.Mvvm.Input;
using Core;
using HorizontDrilling.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Controls;
using System.Xml.Serialization;

namespace HorizontDrilling.ViewModels
{
    public partial class DevicePBVM : DeviceVM
    {
        [XmlIgnore]
        public DevicePB DevicePBModel => (DevicePB)base.Model;

        [XmlIgnore] public string MaskPort => DevicePBModel != null ? Convert.ToString(DevicePBModel.SupportUartSpeed, 2) : string.Empty;

        public DevicePBVM() : base() { InitializeDynamicItems(); }
        public DevicePBVM(DevicePB m) : base(m) { InitializeDynamicItems(); }

        bool Freeze;

        private void InitializeDynamicItems()
        {
            DynAdapter.OnActivateDynItems += ActivateDynItems;
        }

        private void ActivateDynItems()
        {
            if (Parent is BusPBVM bvm)
            {
                var ftb = new CheckToolButton
                {

                    ToolTip = new ToolTip { Content = $"Циклоопрос устройства {Model?.Name}" },
                    ContentID = "Cycle" + ContentID,
                    //IconSource = "pack://application:,,,/Images/CycleDev.png",
                    Content = new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Images/CycleDev.png")) },
                    Priority = 101,
                    IsChecked = Freeze,
                    Command = new RelayCommand(() => Freeze = !Freeze),
                };
                ToolBarServer.Add("ToolGlyph", ftb);
                DynAdapter.DynamicItems.Add(ftb);
            }
        }
    }
}
