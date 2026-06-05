using Core;
using HorizontDrilling.ViewModels;
using Microsoft.Win32;
using System;
using System.Linq;

namespace HorizontDrilling.Views
{
    public class FileOpenDialog: AbstractFileDialogView
    {
        protected OpenFileDialog AssignDialog(OpenFileDialog fo)
        {
            VMProjectDialog vm = (VMProjectDialog)ViewModel!;
            if (vm is OpenProjectDialogVM opvm) fo.Filter = opvm.Filter;
            else if (vm is AddVisitDialogVM avvm) fo.Filter = avvm.Filter;
            fo.Title = vm.Title;
            fo.InitialDirectory = vm.InitialDirectory;
            fo.CustomPlaces = vm.CustomPlaces.Select(x => x is Guid g ? new FileDialogCustomPlace(g) : new FileDialogCustomPlace(x.ToString())).ToList();
            return fo;
        }
        public override bool? ShowDialog()
        {
            var of = AssignDialog(new OpenFileDialog
            {
                CheckFileExists = true,
                CheckPathExists = true,
            });
            var res = of.ShowDialog();
            ViewModel?.FileName = of.FileName;
            return res;
        }
        
    }
    public class OpenProjectDialogVD : FileOpenDialog { }
    public class AddVisitDialogVD : FileOpenDialog { }

}
