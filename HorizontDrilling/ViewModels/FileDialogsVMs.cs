using Core;
using HorizontDrilling.Models;
using HorizontDrilling.Properties;

namespace HorizontDrilling.ViewModels
{
    public class VMProjectDialog : VMFileDialog
    {
        public readonly string Title = Resources.nfile_Open_ALL;
        public readonly string InitialDirectory = ProjectWorkspaceSettings.InitialDirectory;
        public readonly object[] CustomPlaces = ProjectWorkspaceSettings.CustomPlaces;
    }

    public class OpenProjectDialogVM : VMProjectDialog
    {
        public readonly string Filter = $"{Resources.nfile_Flt_ALL} (.vst, .vstgrp)|*.vst;*.vstgrp";
    }
    public class AddVisitDialogVM : VMProjectDialog
    {
        public readonly string Filter = $"{Resources.nfile_Flt_ALL} (.vst)|*.vst";
    }
}
