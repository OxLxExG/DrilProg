using Communications.MetaData;
using CommunityToolkit.Mvvm.Input;
using Core;
using Global;
using HorizontDrilling.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;

namespace HorizontDrilling.ViewModels
{
    //    <!--<c:PriorityMenu Priority = "0" Name="NFile" Header="{x:Static res:Resources.m_File}">
    //    <c:PriorityMenu Priority = "11" Header="_Save" Command="{Binding DocLayoutSaveCommand}"/>
    //    <c:PriorityMenu Priority = "12" Header="_Restore" Command="{Binding DocLayoutRestoreCommand}"/>
    //    <c:PriorityMenu Priority = "13" Header="_Load" Command="{Binding DocLayoutLoadCommand}"/>
    //    <c:PriorityMenu Priority = "14" Header="_UnLoad" Command="{Binding DocLayoutUnloadCommand}"/>
    //    <c:PrioritySeparator Priority = "1000" />
    //    -->< !--< a:MenuItemEx Header = "_Avalon" /> -->< !--
    //    < c:PriorityMenu Priority = "1111" Header="E_xit" Command="{Binding CloseWindowCommand}" 
    //              CommandParameter="{Binding ElementName=WindowMain}"/>
    //</c:PriorityMenu>
    //<c:PriorityMenu Priority = "1" Name="NShow" Header="{x:Static res:Resources.m_Show}"/>
    //<c:PriorityMenu Priority = "2" Name="NHidden" Header="{x:Static res:Resources.m_Hidden}">
    //    <i:Interaction.Triggers>
    //        <i:EventTrigger EventName = "SubmenuOpened" >
    //            < i:InvokeCommandAction Command = "{Binding HiddenSubmenuOpenedCommand}"
    //                                   CommandParameter="{Binding ElementName=NHidden}"/>
    //        </i:EventTrigger>
    //    </i:Interaction.Triggers>
    //    <c:PriorityMenu Priority = "0" Name="NShowAll" Header="{x:Static res:Resources.m_ShowAll}"
    //              Command="{Binding ShowAllHiddenCommand}"
    //              CommandParameter="{Binding ElementName=NHidden}"/>
    //    <c:PrioritySeparator Priority = "100" Name="NShowAllSeparator"/>
    //</c:PriorityMenu>
    //<c:PriorityMenu Priority = "11" Name="NControll" Header="{x:Static res:Resources.m_Controll}" Visibility="Collapsed"/>
    //<c:PriorityMenu Priority = "12" Name="NMetrology" Header="{x:Static res:Resources.m_Metrology}" Visibility="Collapsed"/>-->
    //public class HiddenVM: OnSubMenuOpenMenuItemVM { }

    [RegService(null)]
    public partial class MenuVM : VMBase//, IMenuItemServer
    {
        static MenuItemVM? addRootMenu = null;
        static CommandMenuItemVM? addNewVisitMenu = null;
        static CommandMenuItemVM? addProjectMenu = null;
        public ObservableCollection<PriorityItem> RootItems => MenuServer.Items;
        public static void UpdateAddProjectEnable()
        {
            var isGroup = ProjectWorkspaceSettings.CurrentRootIsGroup;
            if (addRootMenu != null) addRootMenu.IsEnable = isGroup;
            if (addNewVisitMenu != null) addNewVisitMenu.IsEnable = isGroup;
            if (addProjectMenu != null) addProjectMenu.IsEnable = isGroup;
        }
        private TripVM AddTrip(VisitCreationPlan plan)
        {
            var visit = FileReferenceFactory.Root.FindByPath(plan.VisitFile);
            var visitVM = visit!.FindIVM();
            if (visitVM.Model is VisitVM visitViewModel)
            {
                var tripvm = visitViewModel.AddTrip();
                tripvm.Model.DTimStart = DateTime.Now - TimeSpan.FromDays(1);

                var cons = new SerialVM { BaudRate = 125000, PortName = "COM5", };
                var conn = new NetVM { Host = "localhost", Port = 55555 };

                tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_CAL) }, new BusPBVM { VMConn = cons });

                var busVM = new BusPBVM { VMConn = conn };

                tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_Ind) }, busVM);
                tripvm.AddDevice(new DevicePB { MetaData = BinaryParser.Parse(BinaryParser.Meta_NNK) }, busVM);
                tripvm.AddDevice(new DeviceTelesystem(), new BusUSO32VM { VMConn = new NopConVM() });

                return tripvm;
            }
            throw new InvalidOperationException("Failed to add trip to the specified visit.");
        }
        public MenuVM(IMenuItemServer menuItemServer) 
        {
            MMenus.CreateMenusStructure();
            addRootMenu = menuItemServer.Find(MMenus.AddProject.ParentStaticRootID);


            menuItemServer.Add(MMenus.NewProject.ParentStaticRootID, new CommandMenuItemVM(MMenus.NewProject)
            {
                IconSource = "pack://application:,,,/Images/NewProject.png",
                InputGestureText = "Ctrl+V",
                Command = new RelayCommand(() =>
                {
                    var dialog = ServiceProvider.GetRequiredService<IDialogService>();
                    var vm = new CreateVisitVM
                    {
                        CurrentGroupSelected = false
                    };

                    if (dialog.ShowDialog(vm) == true)
                    {
                        var plan = vm.BuildPlan();          
                        ProjectRootService.CreateNewProject(plan);
                        UpdateAddProjectEnable();
                        AddTrip(plan);

                    }
                })
            });

            menuItemServer.Add(MMenus.OpenALL.ParentStaticRootID, new CommandMenuItemVM(MMenus.OpenALL)
            {
                IconSource = "pack://application:,,,/Images/OpenProject.png",
                Command = new RelayCommand(() =>
                {
                    var dialog = ServiceProvider.GetRequiredService<IFileDialogService>();
                    var vm = new OpenProjectDialogVM();

                    if (dialog.ShowDialog(vm) == true && !string.IsNullOrEmpty(vm.FileName))
                    {
                        ProjectRootService.CloseRoot();
                        ProjectRootService.OpenRoot(vm.FileName);
                        UpdateAddProjectEnable();
                    }
                })
            });

            addNewVisitMenu = new CommandMenuItemVM(MMenus.AddNewVisit)
            {
                Command = new RelayCommand(() =>
                {
                    var dialog = ServiceProvider.GetRequiredService<IDialogService>();
                    var vm = new CreateVisitVM
                    {
                        CurrentGroupSelected = true
                    };

                    if (dialog.ShowDialog(vm) == true)
                    {
                        var plan = vm.BuildPlan();
                        ProjectRootService.AddNewVisit(plan);
                        UpdateAddProjectEnable();
                        AddTrip(plan);
                    }
                })
            };
            menuItemServer.Add(MMenus.AddNewVisit.ParentStaticRootID, addNewVisitMenu);

            addProjectMenu = new CommandMenuItemVM(MMenus.AddProject)
            {
                Command = new RelayCommand(() =>
                {
                    var dialog = ServiceProvider.GetRequiredService<IFileDialogService>();
                    var vm = new AddVisitDialogVM();

                    if (dialog.ShowDialog(vm) == true && !string.IsNullOrEmpty(vm.FileName))
                    {
                        ProjectRootService.AddVisit(vm.FileName);
                        UpdateAddProjectEnable();
                    }
                })
            };
            menuItemServer.Add(MMenus.AddProject.ParentStaticRootID, addProjectMenu);
            UpdateAddProjectEnable();

            menuItemServer.Add(RootMenusID.NFile, new MenuItemVM[]
            {
                        #region TEST Menus
                        //new CommandMenuItemVM
                        //{
                        //    Priority=1190,
                        //    Header="HIde Dock Manager",
                        //    Command= new RelayCommand(() =>
                        //        MainVindowVM.ActionHideDockManager?.Invoke())
                        //},
                        //new CommandMenuItemVM
                        //{
                        //    Priority=1199,
                        //    Header="Show Dock Manager",
                        //    Command= new RelayCommand(() =>
                        //        MainVindowVM.ActionShowDockManager?.Invoke())
                        //},
                        //new CommandMenuItemVM
                        //{
                        //    Priority=3199,
                        //    Header="Save Dock Manager",
                        //    Command= new RelayCommand(() =>
                        //    {
                        //        var d = FSave();
                        //        d.Title = Properties.Resources.nfile_Create;
                        //        d.Filter = "Text documents (.xml)|*.xml|Any documents (.doc)|*.doc|Any (*)|*";
                        //        d.DefaultExt = ".xml";
                        //        d.OverwritePrompt = true;
                        //        d.CreatePrompt = true;
                        //        d.CustomPlaces = new object[]
                        //        {
                        //            @"C:\Users\Public\Documents\Горизонт\WorkProg\Projects\",
                        //            @"C:\XE\Projects\Device2\_exe\Debug\Метрология\",
                        //            @"G:\Мой диск\mtr\",
                        //            new Guid("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),//документы
                        //            new Guid("1777F761-68AD-4D8A-87BD-30B759FA33DD"),//избрвнное
                        //        };
                        //        if (d.ShowDialog())
                        //        {
                        //            ServiceProvider.GetRequiredService<IDockManagerSerialization>().Serialize(d.FileName);
                        //        }
                        //    }),

                        //    //Command = new RelayCommand<string>(f =>MainVindowVM.ActionSaveDockManager?.Invoke(f !))
                        //    //OnSelectFileAction = f =>
                        //    //    MainVindowVM.ActionSaveDockManager?.Invoke(f)                            
                        //    //{
                        //    //    //var all = dockManager.Layout.Descendents().OfType<LayoutContent>().ToArray();
                        //    //    //foreach (var n in all)
                        //    //    //{
                        //    //    //    XmlSerializer writer = new XmlSerializer(typeof(FormBase));
                        //    //    //    //null,
                        //    //    //    //AbstractConnection.GetConnectionTypes(), null, null);
                        //    //    //    StringWriter s = new StringWriter();
                        //    //    //    writer.Serialize(s, n.Content);

                        //    //    //    n.ContentId = s.ToString();
                        //    //    //}
                        //    //    var serializer = new XmlLayoutSerializer(dockManager);
                        //    //    using (var stream = new StreamWriter(string.Format(@".\AvalonDock_{0}.xml", 1)))
                        //    //        serializer.Serialize(stream);
                        //    //})
                        //},
                        //new CommandMenuItemVM
                        //{
                        //    Priority=3199,
                        //    Header="Restore Dock Manager",
                        //    Command= new RelayCommand(() =>
                        //    {
                        //        var d = FOpen();
                        //        d.Title = Properties.Resources.nfile_Open;
                        //        d.Filter = "Text documents (.xml)|*.xml|Any documents (.doc)|*.doc|Any (*)|*";
                        //        d.DefaultExt = ".xml";
                        //        d.CustomPlaces = new object[]
                        //        {
                        //            @"C:\Users\Public\Documents\Горизонт\WorkProg\Projects\",
                        //            @"C:\XE\Projects\Device2\_exe\Debug\Метрология\",
                        //            @"G:\Мой диск\mtr\",
                        //            new Guid("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),//документы
                        //            new Guid("1777F761-68AD-4D8A-87BD-30B759FA33DD"),//избрвнное
                        //        };
                        //        if (d.ShowDialog())
                        //        {
                        //            DockManagerVM.Clear();
                        //            ServiceProvider.GetRequiredService<IDockManagerSerialization>().Deserialize(d.FileName);
                        //            VMBaseForm.OnVisibleChange(null);
                        //        }
                        //    }),
                        //    //Command = new RelayCommand<string>(f =>
                        //    //{
                        //    //    //DockManagerVM.Clear();
                        //    //    //MainVindowVM.ActionLoadDockManager?.Invoke(f!);
                        //    //    VMBaseForms.OnVisibleChange(this);

                        //    //})
                        //    //OnSelectFileAction = f =>
                        //    //{
                        //    //    DockManagerVM.Clear();
                        //    //    MainVindowVM.ActionLoadDockManager?.Invoke(f);
                        //    //    VMBaseForms.OnVisibleChange(this);
                        //    //},
                        //},
                        #endregion

                        new CommandMenuItemVM 
                        {
                            Priority = MMenus.SaveAll.Priority,
                            Header = MMenus.SaveAll.Header,
                            ContentID = MMenus.SaveAll.ContentID,
                            InputGestureText = "Ctrl+S",
                            Command = new RelayCommand(() =>
                            {
                                if (FileReferenceFactory.Root != null)
                                {
                                    FileReferenceFactory.Save(FileReferenceFactory.Root);
                                }
                            })
                        },
                        new CommandMenuItemVM 
                        {
                            Priority = MMenus.CloseAll.Priority,
                            Header = MMenus.CloseAll.Header, 
                            ContentID = MMenus.CloseAll.ContentID,
                            Command = new RelayCommand(() => 
                            {
                                ProjectRootService.CloseRoot(true);
                                RootDockManagerVM.Current = null;
                                UpdateAddProjectEnable();
                                
                                GC.Collect();
                                GC.WaitForPendingFinalizers();
                            })
                        },
                        new LastGroupMenuVM(),
                        new LastFileMenuVM(),
                        new CommandMenuItemVM
                        {
                            Priority =100000,
                            InputGestureText="Ctrl+X",
                            Header="E_xit",
                            Command = new CloseProgramCommand()                            
                        },

            }); 
            menuItemServer.Add(RootMenusID.ROOT,new MenuHiddens());
        }
    }
}
