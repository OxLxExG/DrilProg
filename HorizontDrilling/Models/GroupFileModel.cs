using CommunityToolkit.Mvvm.ComponentModel;
using Core;
using Global;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Xml.Serialization;

namespace HorizontDrilling.Models
{
    public partial class VisitGroupModel : BaseModel, ISaveWithDialogDoc
    {
        [ObservableProperty]
        [DirtyAffected]
        private ChildFileReference _child = new(new List<ItemReference>());

        [ObservableProperty]
        [DirtyAffected]
        private string _groupName = string.Empty;

        // Показывать в диалоге сохранения, если группа изменена
        public bool IsNeedSaveWithDialog => IsDirty;

        public VisitGroupModel() { }
    }
}
