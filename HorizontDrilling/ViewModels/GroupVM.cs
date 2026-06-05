using Core;
using Global;
using HorizontDrilling.Models;
using System;
using System.Xml.Serialization;

namespace HorizontDrilling.ViewModels
{
    public class VisitGroupVM : ViewModelWithDirty, IVMDoc
    {
        private VisitGroupModel? _model;

        [XmlIgnore]
        public VisitGroupModel? Model => _model ?? FileReferenceFactory.FindParentModel<VisitGroupModel>(this);

        public void SetModel(VisitGroupModel model)
        {
            _model = model;
            OnPropertyChanged(nameof(Model));
        }

        public void SetModel(ModelAbstract model)
        {
            if (model is not VisitGroupModel groupModel)
                throw new ArgumentException($"Expected {nameof(VisitGroupModel)}.", nameof(model));

            SetModel(groupModel);
        }

        public void SyncWithModel()
        {
        }
    }

}
