
namespace Core
{
    /// <summary>
    /// открытие самодельных диалоговых окон 
    /// на основе идеи преобразования имен
    /// DialogNameVM => DialogNameVD
    /// </summary>
    public interface IDialogService
    {
        bool? ShowDialog<TViewModel>(TViewModel viewModel) where TViewModel : VMBase;
    }
    /// <summary>
    /// открытие стандартных файловых диалоговых окон 
    /// VMFileDialog.FileName - результат диалога
    /// </summary>
    public class VMFileDialog : VMBase
    {
        //string? _FileName;
        public string? FileName { get; set; }//{ get => _FileName;  set => SetProperty(ref _FileName, value); }
    }

    // 
    /// <summary>
    /// AbstractFileDialogView класс обертка для Openfiledialog, savefiledialog
    /// ViewModel типа DataContext 
    /// </summary>
    public abstract class AbstractFileDialogView
    {
        // Data Context
        public VMFileDialog? ViewModel { get; set; }
        // Openfile dialog ,  save file dialog
        public abstract bool? ShowDialog();

    }

    /// <summary>
    /// открытие файловых диалоговых окон 
    /// на основе идеи преобразования имен
    /// DialogNameVM => DialogNameVD
    /// </summary>
    public interface IFileDialogService
    {
        bool? ShowDialog<TViewModel>(TViewModel viewModel) where TViewModel : VMFileDialog;
    }
}
