using ERD.Base;
using ERD.Build;
using ERD.Build.Models;
using ERD.Common;
using ERD.DatabaseScripts;
using ERD.DatabaseScripts.Compare;
using ERD.DatabaseScripts.Engineering;
using ERD.FileManagement;
using ERD.Git;
using ERD.Git.Models.GitModels;
using ERD.Models;
using ERD.Viewer.Build;
using ERD.Viewer.Comparer;
using ERD.Viewer.Database;
using ERD.Viewer.Git;
using ERD.Viewer.Tools;
using ERD.Viewer.Tools.Common;
using GeneralExtensions;
using Microsoft.Win32;
using Newtonsoft.Json;
using REPORT.Builder;
using REPORT.Builder.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using ViSo.Common;
using ViSo.Dialogs.Controls;
using ViSo.Dialogs.Input;
using ViSo.Dialogs.ModelViewer;
using WPF.Tools.BaseClasses;
using WPF.Tools.Exstention;
using WPF.Tools.Functions;
using WPF.Tools.ModelViewer;
using WPF.Tools.ToolModels;

namespace ERD.Viewer
{
    public partial class MainWindow : WindowBase
    {
        private Dictionary<string, ErdCanvasModel> canvasDictionary = new Dictionary<string, ErdCanvasModel>();

        private List<string> connectionsInMenue = new List<string>();

        private CanvasLocksListener listener = new CanvasLocksListener();

        public MainWindow()
        {
            InitializeComponent();

            this.Closing += this.MainWindow_Closing;

            this.DataContext = this;

            EventParser.ParseErrorObject += this.Error_Parsed;

            EventParser.ParseMessageObject += this.Message_Parsed;

            EventParser.ParseQueryObject += this.Query_Parsed;

            this.listener.FileChanged += this.ProjectFiles_Changed;

            this.listener.FileLockChanged += this.ProjectLocks_Changed;

            Connections.Instance.ConnectionChanged += this.Connections_Changed;

            this.Loaded += this.MainWindow_Loaded;
        }

        #region MAIN WINDOW EVENTS
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _ = SetTitleAsync();
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            try
            {
                foreach (ErdCanvasModel segment in this.canvasDictionary.Values)
                {
                    string lockedByFileUser = CanvasLocks.Instance.LockedByUser(segment.ModelSegmentControlName);

                    if (lockedByFileUser.IsNullEmptyOrWhiteSpace())
                    {
                        // No Lock Applied
                        continue;
                    }

                    if (segment.IsLocked)
                    {
                        // The user worked on this file but did not save the changes
                        CanvasLocks.Instance.UnlockFile(segment.ModelSegmentControlName);
                    }
                }

                CanvasLocks.Instance.RemoveUserFileLockObject();

                this.Dispatcher.InvokeShutdown();
            }
            catch (Exception err)
            {
                // DO NOTHING. Deconstructing
            }
        }

        #endregion

        #region MENU EVENTS

        #region FILE EVENTS

        private void NewProject_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ProjectSetup setup = new ProjectSetup(new ProjectModel(), new DatabaseModel());

                bool? result = setup.ShowDialog();

                if (result.HasValue && !result.Value)
                {
                    return;
                }

                General.ProjectModel = setup.SelectedProjectModel;

                Connections.Instance.SetDefaultDatabaseModel(setup.SelectedDatabaseModel, false);

                this.ActivateMenu();

                this.LoadToolsStack();

                this.LoadConnectionsMenue();

                this.listener.StartWatcher();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void OpenProject_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog dlg = new OpenFileDialog();

                dlg.Filter = $"(*.{FileTypes.eprj})|*.{FileTypes.eprj}";

                bool? result = dlg.ShowDialog();

                if (!result.HasValue || !result.Value)
                {
                    return;
                }

                this.OpenProject(dlg.FileName);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void CloneRepository_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GitCloneRequestModel request = new GitCloneRequestModel();

                ModelView.OnItemBrowse += this.CloneRepository_OnItemBrowseEvent;

                if (ModelView.ShowDialog("Clone Repository", request).IsFalse())
                {
                    return;
                }

                ERDGit.Clone(request);

                string projectFileName = Directory.GetFiles(request.LocalPath, $"*.{FileTypes.eprj}", SearchOption.AllDirectories).FirstOrDefault();

                this.OpenProject(projectFileName);

                while (General.ProjectModel == null)
                {
                    Sleep.ThreadWaitSeconds(1);
                }

                bool needUpdate = false;

                if (string.IsNullOrWhiteSpace(General.ProjectModel.GitUsername))
                {
                    General.ProjectModel.GitUsername = request.Username.Encrypt();
                    needUpdate = true;
                }

                if (string.IsNullOrWhiteSpace(General.ProjectModel.GitPassword))
                {
                    General.ProjectModel.GitPassword = request.Password.Encrypt();
                    needUpdate = true;
                }

                if (needUpdate)
                {
                    this.SaveModel();

                    MessageBox.Show("The Clone process caused some changes to the files that must be pushed back to the server. Please do a Commit and Push to the server.");
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                this.SaveModel();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void ExitProject_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                this.Close();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        #endregion

        #region PROJECT EVENTS

        private void EditProject_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (General.ProjectModel == null)
                {
                    MessageBox.Show("No Project Selected");

                    return;
                }

                ProjectSetup setup = new ProjectSetup(General.ProjectModel, Connections.Instance.DefaultDatabaseModel);

                setup.AutoSize = true;

                bool? result = setup.ShowDialog();

                if (result.HasValue && !result.Value)
                {
                    return;
                }

                this.listener.StartWatcher();

                this.LoadConnectionsMenue();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void AddCanvas_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ErdCanvasModel segment = new ErdCanvasModel() { SegmentTables = new List<TableModel>() };

                ErdTabSetup tab = new ErdTabSetup(segment);

                bool? result = tab.ShowDialog();

                if (!result.HasValue || !result.Value)
                {
                    return;
                }

                if (canvasDictionary.ContainsKey(segment.ModelSegmentControlName))
                {
                    MessageBox.Show($"Duplicate Names {segment.ModelSegmentName} not allowed");

                    return;
                }

                this.AddCanvasObject(segment);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        #endregion

        #region GIT EVENTS

        private void Fetch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string remoteName = ERDGit.GetCurrentBranchRemoteName(General.ProjectModel.FileDirectory);

                GitAuthentication auth = new GitAuthentication
                {
                    Username = General.ProjectModel.GitUsername.Decrypt(),
                    Password = General.ProjectModel.GitPassword.Decrypt()
                };

                ERDGit.Fetch(General.ProjectModel.FileDirectory, remoteName, auth);

                int changes = ERDGit.GetIncomingChangeCount(General.ProjectModel.FileDirectory);

                MessageBox.Show($"Incoming changes: {changes}");
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void Pull_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GitIdentity identity = new GitIdentity();

                if (ModelView.ShowDialog("Pull Changes", identity).IsFalse())
                {
                    return;
                }

                PullResult result = ERDGit.Pull(General.ProjectModel.FileDirectory, identity, new GitAuthentication
                {
                    Username = General.ProjectModel.GitUsername.Decrypt(),
                    Password = General.ProjectModel.GitPassword.Decrypt()
                });

                if (result.HasConflicts)
                {
                    (bool isResolved, bool requireReload) = this.CheckConfilcts();

                    if (!isResolved)
                    {
                        return;
                    }
                }

                this.ReloadProject();

                MessageBox.Show("Pull Completed");
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void Commit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GitCommitRequest request = new GitCommitRequest();

                if (ModelView.ShowDialog("Commit and Push Changes", request).IsFalse())
                {
                    return;
                }

                GitAuthentication auth = new GitAuthentication
                {
                    Username = General.ProjectModel.GitUsername.Decrypt(),
                    Password = General.ProjectModel.GitPassword.Decrypt()
                };

                ERDGit.StageAll(General.ProjectModel.FileDirectory);

                ERDGit.Commit(General.ProjectModel.FileDirectory, request);

                MessageBox.Show("Commit Completed");
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void Push_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                IReadOnlyList<GitFileStatus> changes = ERDGit.GetStatus(General.ProjectModel.FileDirectory);

                if (changes.Count > 0)
                {
                    MessageBox.Show($"There are {changes.Count} chage(s) that must be committed first.");
                    return;
                }

                IReadOnlyList<GitRemoteInfo> remotes = ERDGit.GetRemotes(General.ProjectModel.FileDirectory);

                string remoteName = remotes.Count == 1 ? remotes[0].Name : string.Empty;

                if (remotes.Count > 1)
                {
                    GitRemoteSelect request = new GitRemoteSelect();

                    if (ModelView.ShowDialog("Commit and Push Changes", request).IsFalse())
                    {
                        return;
                    }

                    remoteName = request.RemoteName;
                }

                GitAuthentication auth = new GitAuthentication
                {
                    Username = General.ProjectModel.GitUsername.Decrypt(),
                    Password = General.ProjectModel.GitPassword.Decrypt()
                };

                ERDGit.Push(General.ProjectModel.FileDirectory, remoteName, auth);

                MessageBox.Show("Push Completed");
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void PendingChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                IReadOnlyList<GitFileStatus> changes = ERDGit.GetStatus(General.ProjectModel.FileDirectory);

                if (changes.Count == 0)
                {
                    MessageBox.Show("There are not pending changes");
                    return;
                }

                int maxLength = changes.Max(c => c.Path.Length) + 5;
                int totalLength = maxLength + changes.Max(t => t.Status.Length);

                StringBuilder changeMessage = new StringBuilder();

                changeMessage.AppendLine("Filename".PadRight(maxLength) + "Changes");

                changeMessage.AppendLine(new string('-', totalLength));

                foreach (GitFileStatus change in changes)
                {
                    changeMessage.AppendLine($"{change.Path.PadRight(maxLength)}{change.Status}");
                }

                MonospacedMessageBox messageBox = new MonospacedMessageBox()
                {
                    Message = changeMessage.ToString(),
                    MinWidth = 600,
                    MinHeight = 400
                };

                ControlDialog.ShowDialog("Changes", messageBox, string.Empty, showCancelButton: false, autoSize: true);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void NewBranch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string fileDir = General.ProjectModel.FileDirectory;

                GitBranchInfo branch = ERDGit.GetCurrentBranch(fileDir);

                string titleMessage = $"Would you like to create a new branch from '{branch.Name}'?";

                if (InputBox.ShowDialog(this, true, titleMessage, "Branch Name").IsFalse())
                {
                    return;
                }

                ERDGit.CreateBranch(fileDir, InputBox.Result);

                this.SetBranchNameMessage(fileDir);

                MessageBox.Show($"Branch '{InputBox.Result}' created and checked out.");
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void GetRemoteBranch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                IReadOnlyList<GitBranchInfo> remoteBranches = ERDGit.GetRemoteBranches(General.ProjectModel.FileDirectory);
                List<DataItemModel> branchList = new List<DataItemModel>();

                branchList.Add(new DataItemModel { DisplayValue = "<Select>", ItemKey = string.Empty });

                foreach (GitBranchInfo item in remoteBranches)
                {
                    branchList.Add(new DataItemModel { DisplayValue = item.Name, ItemKey = item.CanonicalName });
                }

                GitRemoteBranches remotes = new GitRemoteBranches();

                remotes.Branches = branchList.ToArray();

                if (ModelView.ShowDialog("Select Branch", remotes).IsFalse())
                {
                    return;
                }              

                ERDGit.CreateBranchFromRemote(General.ProjectModel.FileDirectory, remotes.BranchName);

                this.ReloadProject();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void ChangeBranch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (this.DiscardPendingChanges() == false) // The user selected NO
                {
                    return;
                }

                GitLocalBranches localBranches = new GitLocalBranches();

                if (ModelView.ShowDialog("Select Branch", localBranches).IsFalse())
                {
                    return;
                }

                GitBranchInfo currentBranch = ERDGit.GetCurrentBranch(General.ProjectModel.FileDirectory);

                if (currentBranch.Name == localBranches.BranchName)
                {
                    MessageBox.Show($"You are already on branch '{currentBranch.Name}'");
                    return;
                }

                ERDGit.Checkout(General.ProjectModel.FileDirectory, localBranches.BranchName);

                (bool isResolved, bool requireReload) = this.CheckConfilcts();

                this.ReloadProject();
                                
                this.SetBranchNameMessage(General.ProjectModel.FileDirectory);

            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void ResolveConflicts_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GitConflictResolver resolver = new GitConflictResolver();
                resolver.Owner = this;
                resolver.ShowDialog();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }   
        }

        private void ViewBranchHistory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string fileDir = General.ProjectModel.FileDirectory;

                IReadOnlyList<GitCommitInfo> history = ERDGit.GetHistory(fileDir);

                int maxLength = history.Max(c => c.Author.Length) + 5;
                int totalLength = maxLength + history.Max(t => t.Message.Length);

                StringBuilder changeMessage = new StringBuilder();

                changeMessage.AppendLine("Filename".PadRight(maxLength) + "Changes");

                changeMessage.AppendLine(new string('-', totalLength));

                foreach (GitCommitInfo change in history)
                {
                    changeMessage.AppendLine($"{change.Author.PadRight(maxLength)}{change.Message}");
                }

                MonospacedMessageBox messageBox = new MonospacedMessageBox()
                {
                    Message = changeMessage.ToString(),
                    MinWidth = 600,
                    MinHeight = 400
                };

                ControlDialog.ShowDialog("Changes", messageBox, string.Empty, showCancelButton: false, autoSize: true);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void ManageBranches_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GitBranchManager manager = new GitBranchManager();

                manager.Owner = this;

                manager.ShowDialog();

                if (manager.BranchChanged)
                {
                    (bool isResolved, bool requireReload) = this.CheckConfilcts();
                    this.ReloadProject();
                    this.SetBranchNameMessage(General.ProjectModel.FileDirectory);
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
            finally
            {
            }
        }

        private void OpenInBrowser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                IReadOnlyList<GitRemoteInfo> remotes = ERDGit.GetRemotes(General.ProjectModel.FileDirectory);

                string remoteName = remotes.Count == 1 ? remotes[0].Name : string.Empty;

                if (remotes.Count > 1)
                {
                    GitRemoteSelect request = new GitRemoteSelect();

                    if (ModelView.ShowDialog("Commit and Push Changes", request).IsFalse())
                    {
                        return;
                    }

                    remoteName = request.RemoteName;
                }

                ERDGit.OpenInBrowser(General.ProjectModel.FileDirectory, remoteName);

            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void GitCredentials_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GitCredentialModel gitCredentials = new GitCredentialModel
                {
                    Username = General.ProjectModel.GitUsername.Decrypt(),
                    Password = General.ProjectModel.GitPassword.Decrypt()
                };

                if (ModelView.ShowDialog("Git Credentials", gitCredentials).IsFalse())
                {
                    return;
                }
                    
                General.ProjectModel.GitUsername = gitCredentials.Username.Encrypt();                    
                General.ProjectModel.GitPassword = gitCredentials.Password.Encrypt();

                this.SaveModel();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        #endregion

        #region DATABASE EVENTS

        private void GetDbTables_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MenuItem item = (MenuItem)e.Source;

                this.ReverseEngineer(item);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void RefreshFromDB_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MenuItem item = (MenuItem)e.Source;

                this.RefreshFromDB(item);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void CompareToDB_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MenuItem item = (MenuItem)e.Source;

                this.ComapreToDatabase(item);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void ForwardEngineer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MenuItem item = (MenuItem)e.Source;

                Connections.Instance.SetConnection(item, true);

                ForwardEngineer forward = new ForwardEngineer();

                forward.ForwardEngineeringCompleted += this.ForwardEngineering_Completed;

                List<TableModel> tablesList = new List<TableModel>();

                List<TableMenuItem> deleteList = new List<TableMenuItem>();

                foreach (TableMenuItem menuItem in this.uxTableStack.FindVisualControls(typeof(TableMenuItem)).Where(t => ((TableMenuItem)t).TableModelObject.IsDeleted))
                {
                    tablesList.Add(menuItem.TableModelObject);

                    deleteList.Add(menuItem);
                }

                foreach (ErdCanvasModel canvas in this.canvasDictionary.Values)
                {
                    tablesList.AddRange(canvas.SegmentTables);
                }

                forward.BuildDatabase(tablesList.ToArray(), false);

                foreach (TableMenuItem xItem in deleteList)
                {
                    this.uxTableStack.Children.Remove(xItem);
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void ScriptDbChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ForwardEngineer forward = new ForwardEngineer();

                List<TableModel> tablesList = new List<TableModel>();

                List<TableMenuItem> deleteList = new List<TableMenuItem>();

                foreach (TableMenuItem menuItem in this.uxTableStack.FindVisualControls(typeof(TableMenuItem)).Where(t => ((TableMenuItem)t).TableModelObject.IsDeleted))
                {
                    tablesList.Add(menuItem.TableModelObject);

                    deleteList.Add(menuItem);
                }

                foreach (ErdCanvasModel canvas in this.canvasDictionary.Values)
                {
                    tablesList.AddRange(canvas.SegmentTables);
                }

                forward.BuildDatabase(tablesList.ToArray(), true);

                foreach (TableMenuItem xItem in deleteList)
                {
                    this.uxTableStack.Children.Remove(xItem);
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        #endregion

        #region BUILD EVENTS

        private void ScriptBuildSetup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (this.canvasDictionary == null ||
                    this.canvasDictionary.Count == 0 ||
                    this.canvasDictionary.First().Value.SegmentTables == null ||
                    this.canvasDictionary.First().Value.SegmentTables.Count == 0 ||
                    this.canvasDictionary.First().Value.SegmentTables[0].Columns == null ||
                    this.canvasDictionary.First().Value.SegmentTables[0].Columns.Length == 0)
                {
                    throw new ApplicationException("You need at least one Canvas, with at least one Table and some Columns to use this function.");
                }

                BuildSetup setup = new BuildSetup(this.canvasDictionary.First().Value, this.canvasDictionary.Values.ToList());

                setup.ShowDialog();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private void ScriptBuildRun_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BuildScript.Setup == null)
                {
                    MessageBox.Show("Setup required");

                    return;
                }

                BuildClasses builder = new BuildClasses();

                builder.ScriptFiles(this.canvasDictionary.Values.ToArray(), this.Dispatcher);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        #endregion

        #region REPORT BUILDER EVENTS

        private void ReportSystemSetup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ReportSystemSetup setup = new ReportSystemSetup(General.ProjectModel.FileDirectory);

                if (ControlDialog.ShowDialog("Setup", setup, "Save", autoSize: true).IsFalse())
                {
                    return;
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private void SelectReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ReportSelector selector = new ReportSelector(General.ProjectModel.FileDirectory);

                ControlDialog.Show("Reports", selector, string.Empty, showOkButton: false);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        #endregion

        #region HELP AND ABOUT EVENTS

        private void About_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                About about = new About();

                ControlDialog.ShowDialog("About", about, string.Empty, showCancelButton: false, autoSize: true);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private async void ReferenceDocument_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string documentText = Properties.Resources.ResourceManager
                    .GetObject("ERD_Viewer_User_Manual") as string
                    ?? throw new InvalidOperationException("Manual resource not found.");

                DocumentHelper.ShowMarkDownDocument(documentText);

                //Markdown markdown = new Markdown();
                //FlowDocument flowDocument = markdown.Transform(documentText);

                //flowDocument.FontFamily = new FontFamily("Arial");
                //flowDocument.FontSize = 12;
                //flowDocument.PageWidth = 816;
                //flowDocument.PageHeight = 1056;
                //flowDocument.PagePadding = new Thickness(60);
                //flowDocument.ColumnWidth = double.PositiveInfinity;

                //string xpsPath = Path.Combine(Path.GetTempPath(), $"ERD-{Guid.NewGuid():N}.xps");

                //using (var xps = new XpsDocument(xpsPath, FileAccess.ReadWrite))
                //{
                //    var paginator11 = ((IDocumentPaginatorSource)flowDocument).DocumentPaginator;

                //    XpsDocument.CreateXpsDocumentWriter(xps).Write(paginator11);
                //}

                //using (XpsDocument xps = new XpsDocument(xpsPath, FileAccess.Read))
                //{
                //    FixedDocumentSequence sequence = xps.GetFixedDocumentSequence();

                //    DocumentViewer viewer = new DocumentViewer
                //    {
                //        Document = sequence
                //    };

                //    Window window = new Window
                //    {
                //        Title = "XPS Test",
                //        Width = 900,
                //        Height = 700,
                //        Content = viewer
                //    };

                //    window.ShowDialog();
                //}
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        #endregion

        #endregion

        #region GENERAL EVENT HANDLERS

        private void CloneRepository_OnItemBrowseEvent(object sender, object model, string buttonKey)
        {
            try
            {
                switch (buttonKey)
                {
                    case "Password":
                        MessageBox.Show("This was only tested on GitHub, and there I had to create a Token. The user name was the name in the URL and the password was the token that I created at 'Profile picture → Settings → Developer settings → Personal access tokens → Fine-grained tokens → Generate new token'. Permission 'Contents' selected");
                        break;

                    default:
                        System.Windows.Forms.FolderBrowserDialog folder = new System.Windows.Forms.FolderBrowserDialog();

                        if (folder.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                        {
                            return;
                        }

                        ModelViewObject viewObj = (ModelViewObject)sender;

                        viewObj["Repository Local Path"].SetValue(folder.SelectedPath);

                        break;
                }

            }
            catch (Exception err)
            {
                MessageBox.Show(err.GetFullExceptionMessage());
            }
        }

        private void Connections_Changed(object sender, DatabaseModel model)
        {
            try
            {
                this.Dispatcher.Invoke(() =>
                {
                    this.SetForwardEngineerOptions(Connections.Instance.IsDefaultConnection);
                });
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private object Query_Parsed(object sender, ParseQueryEventArguments e)
        {
            switch (e.Title)
            {
                case "QueryTablesStack":

                    List<TableMenuItem> tablesStackResult = new List<TableMenuItem>();

                    foreach (TableMenuItem menuItem in this.uxTableStack.FindVisualControls(typeof(TableMenuItem)).Where(t => !((TableMenuItem)t).TableModelObject.IsDeleted))
                    {
                        tablesStackResult.Add(menuItem);
                    }

                    return tablesStackResult;

                case "TableObjectCanvasQuery":

                    string tableName = e.Arguments[0].ToString();

                    return this.canvasDictionary.Values.FirstOrDefault(t => t.SegmentTables.Any(a => a.TableName == tableName));

                case "GetAllErdCanvasesAsList":

                    return this.canvasDictionary.Values.ToList();

                default:
                    return null;
            }
        }

        private void Message_Parsed(object sender, ParseMessageEventArguments e)
        {
            try
            {
                switch (e.Title)
                {
                    case "DatabaseConnection":

                        this.Dispatcher.Invoke(() =>
                        {
                            this.uxDatabaseConnection.Content = $"Connection: {e.Message}";
                        });

                        break;

                    case "SetForwardEngineerOption":

                        this.Dispatcher.Invoke(() =>
                        {
                            this.SetForwardEngineerOptions(false);
                        });

                        break;

                    default:

                        this.Dispatcher.Invoke(() =>
                        {
                            this.uxMessage.Content = $"{(e.Title.IsNullEmptyOrWhiteSpace() ? string.Empty : $"{e.Title}: ")}{e.Message} ";
                        });

                        break;
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private void Error_Parsed(object sender, Exception err)
        {
            MessageBox.Show(err.InnerExceptionMessage());
        }

        private void ForwardEngineering_Completed(object sender, bool completed)
        {
            if (completed)
            {
                if (Connections.Instance.IsDefaultConnection)
                {
                    this.RefreshColumnIds();
                }

                this.SetForwardEngineerOptions(true);

                this.SaveModel();
            }
        }

        private void TableSearch_Changed(object sender, RoutedEventArgs e)
        {
            UIElement[] tables = this.uxTableStack.FindVisualControls(typeof(TableMenuItem));

            if (this.uxTableSearch.Text.IsNullEmptyOrWhiteSpace())
            {
                foreach (TableMenuItem item in this.uxTableStack.FindVisualControls(typeof(TableMenuItem)))
                {
                    item.Visibility = Visibility.Visible;
                }

                return;
            }

            string searchText = this.uxTableSearch.Text.ToLower();

            foreach (TableMenuItem item in this.uxTableStack.FindVisualControls(typeof(TableMenuItem)))
            {
                item.Visibility = item.TableModelObject.TableName.ToLower().Contains(searchText) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void CanvasTable_Added(object sender, TableModel table)
        {
            try
            {
                UIElement[] tables = this.uxTableStack.FindVisualControls(typeof(TableMenuItem));

                string itemName = table.TableName.MakeAlphaNumeric();

                TableMenuItem tableItem = tables.FirstOrDefault(t => ((TableMenuItem)t).Name == itemName) as TableMenuItem;

                if (tableItem == null)
                {
                    tableItem = new TableMenuItem(table);

                    tableItem.TableMenuItemDoubleClick += this.TableMenuItem_DoubleClick;

                    this.uxTableStack.Children.Insert(0, tableItem);
                }

                string segmentName = ((TableCanvas)sender).ErdSegment.ModelSegmentName;

                tableItem.SetErdCanvas(segmentName, segmentName.IsNullEmptyOrWhiteSpace());
            }
            catch (Exception err)
            {
                MessageBox.Show(err.Message);
            }
        }

        private void CanvasTable_Removed(object sender, TableModel tableModel)
        {
            try
            {
                TableCanvas canvas = (TableCanvas)sender;

                this.canvasDictionary[canvas.ErdSegment.ModelSegmentControlName].SegmentTables.Remove(tableModel);

                UIElement[] tables = this.uxTableStack.FindVisualControls(typeof(TableMenuItem));

                string itemName = tableModel.TableName
                    .Replace(' ', '_')
                    .Replace(".", string.Empty);

                TableMenuItem tableItem = tables.FirstOrDefault(t => ((TableMenuItem)t).Name == itemName) as TableMenuItem;

                if (tableItem != null)
                {
                    tableItem.SetErdCanvas((tableModel.IsDeleted ? "DELETED" : string.Empty), true);
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.Message);
            }
        }

        private void TableMenuItem_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                TableMenuItem item = (TableMenuItem)sender;

                if (item.ErdCanvas.IsNullEmptyOrWhiteSpace())
                {
                    return;
                }

                this.uxTabControl.SetActive(item.ErdCanvas);

                TableCanvas tab = (TableCanvas)this.uxTabControl[item.ErdCanvas];

                TableModel table = tab[item.TableName];

                tab.BringToView(table.CanvasLocation);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.Message);
            }
        }

        private void ProjectFiles_Changed(object sender, string fullPathName, ErdCanvasModel changedModel)
        {
            this.LoadModelChanges(changedModel, fullPathName);
        }

        private void ProjectLocks_Changed(object sender, string fullPathName, FileSystemEventArgs e)
        {
            this.SetLocks(fullPathName);
        }

        private void ReleaseNotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ReleaseNotes notes = new ReleaseNotes();

                ControlDialog.ShowDialog("Release Notes", notes, string.Empty, showCancelButton: false, autoSize: true);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private async void InstallUpdates_Cliked(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (VersionManager.CheckForUpdatesFailed)
                {
                    string message = "Sorry, the check for updates failed." + Environment.NewLine + Environment.NewLine +
                                     "We are tying to read this file:" + Environment.NewLine +
                                     VersionManager.VersionFileURL + Environment.NewLine + Environment.NewLine +
                                     "Please contact your systems administrator for support on accessing the above file.";

                    MessageBox.Show(message);

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = VersionManager.VersionFileURL,
                        UseShellExecute = true
                    });
                }
                else
                {
                    #region Version check passed and normal install updates process

                    string message = $"Would you like to Download and Install version {VersionManager.ServerVersion} now?";

                    if (MessageBox.Show(message, "New Version", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                    {
                        return;
                    }

                    if (General.ProjectModel != null)
                    {
                        string saveModelMessage = string.Format("Would you like to save your work?{0}{0}" +
                                                  " - Yes, to save and Continue with updates{0}" +
                                                  " - No, to Continue with updates{0}" +
                                                  " - Cancel to no save and cancel updates{0}", Environment.NewLine);

                        MessageBoxResult result = MessageBox.Show(saveModelMessage, "Save", MessageBoxButton.YesNoCancel);

                        if (result == MessageBoxResult.Cancel)
                        {
                            return;
                        }
                        else if (result == MessageBoxResult.Yes)
                        {
                            this.SaveModel();
                        }
                        else if (result != MessageBoxResult.No)
                        {
                            return;
                        }
                    }

                    this.uxInstallUpdates.IsEnabled = false;
                    this.uxInstallUpdates.Content = "Downloading Updates...";

                    VersionManager version = new VersionManager();
                    version.Update_Downloaded += this.Update_Downloaded;

                    _ = version.DownloadAndInstallUpdatesAsyn(Application.Current.Dispatcher);

                    #endregion
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private void Update_Downloaded(object sender, UpdateDownloadedEventArgs e)
        {
            MessageBox.Show(this, "The update has been downloaded and is ready to install. An attempt will be made to save current changes.", "Update Ready",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            try
            {
                this.SaveModel();
            }
            catch
            {
                // Do Nothing
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = e.InstallerPath,
                UseShellExecute = true
            });

            Application.Current.Shutdown();
        }

        #endregion

        #region PRIVATE ASYNC METHODS

        private async void ReverseEngineer(object sender)
        {
            try
            {
                Exception error = null;

                await Task.Factory.StartNew(() =>
                {
                    try
                    {
                        this.Dispatcher.Invoke(() =>
                        {
                            Connections.Instance.SetConnection((MenuItem)sender, true);
                        });

                        ReverseEngineer reverse = new ReverseEngineer(this.Dispatcher);

                        List<TableModel> taleModelsList = reverse.GetTables();

                        this.Dispatcher.Invoke(() =>
                        {
                            this.UpdateTableList(taleModelsList);
                        });
                    }
                    catch (Exception innerErr)
                    {
                        error = innerErr;
                    }

                    EventParser.ParseMessage(this, this.Dispatcher, string.Empty, "Completed");

                });

                if (error != null)
                {
                    MessageBox.Show(error.InnerExceptionMessage());
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private async void RefreshFromDB(MenuItem sender)
        {
            try
            {
                Exception error = null;

                Connections.Instance.SetConnection(sender, true);

                ReverseEngineer reverse = new ReverseEngineer(this.Dispatcher);

                string[] skipCompareRead = new string[] { "OriginalPosition", "FriendlyName", "IsForeignkey", "IsVertualRelation", "ForeignKeyTable",
                "ForeignKeyColumn", "ForeignConstraintName", "ForeignKeyColumnValue", "Description"};

                await Task.Factory.StartNew(() =>
                {
                    try
                    {
                        foreach (ErdCanvasModel segment in this.canvasDictionary.Values)
                        {
                            Dictionary<string, List<ColumnObjectModel>> tableAndColumns = reverse.GetInTableColumns(segment.SegmentTables.Select(tn => tn.TableName).ToArray());

                            foreach (TableModel table in segment.SegmentTables)
                            {
                                table.PrimaryKeyClusterConstraintName = reverse.GetTablePrimaryKeyCluster(table.TableName);

                                if (!tableAndColumns.ContainsKey(table.TableName))
                                {   // The table is on the canvas but not in the database
                                    // New table, or exists in the default DB but not in the connection DB
                                    continue;
                                }

                                List<ColumnObjectModel> databaseColumnList = tableAndColumns[table.TableName];

                                foreach (ColumnObjectModel databaseColumn in databaseColumnList)
                                {
                                    ColumnObjectModel tableColumn = table.Columns.FirstOrDefault(cn => cn.ColumnName == databaseColumn.ColumnName);

                                    if (tableColumn != null)
                                    {
                                        if (!segment.IsLocked && tableColumn.AreEqual(databaseColumn, skipCompareRead).IsFalse())
                                        {   // This runs slow as it is so we try not to perform unnecessary dispatcher work
                                            // Lock canvas
                                            this.Dispatcher.Invoke(() =>
                                            {
                                                segment.SetLock(true, true);
                                            });
                                        }

                                        tableColumn.IsIdentity = databaseColumn.IsIdentity;

                                        tableColumn.AllowNulls = databaseColumn.AllowNulls;

                                        tableColumn.MaxLength = databaseColumn.MaxLength;

                                        tableColumn.Precision = databaseColumn.Precision;

                                        tableColumn.Scale = databaseColumn.Scale;

                                        tableColumn.SqlDataType = databaseColumn.SqlDataType;

                                        tableColumn.InPrimaryKey = databaseColumn.InPrimaryKey;

                                        tableColumn.Column_Id = databaseColumn.Column_Id;

                                        tableColumn.IsIndexed = databaseColumn.IsIndexed;

                                        tableColumn.IndexName = databaseColumn.IndexName;

                                        if (Connections.Instance.IsDefaultConnection)
                                        {
                                            tableColumn.OriginalPosition = databaseColumn.OriginalPosition;
                                        }

                                        if (databaseColumn.IsForeignkey)
                                        {
                                            // Protect Virtual Relations
                                            if (!segment.IsLocked && databaseColumn.IsForeignkey != tableColumn.IsForeignkey)
                                            {   // This runs slow as it is so we try not to perform unnecessary dispatcher work
                                                this.Dispatcher.Invoke(() =>
                                                {
                                                    segment.SetLock(true, true);
                                                });
                                            }

                                            tableColumn.IsForeignkey = databaseColumn.IsForeignkey;

                                            List<ForeignKeyObjectModel> columnKeys = tableColumn.ForeignKeys.Where(v => v.IsVertualRelation == true)
                                            .ToList();

                                            columnKeys.AddRange(databaseColumn.ForeignKeys);

                                            tableColumn.ForeignKeys = columnKeys;
                                        }
                                        else if (tableColumn.IsForeignkey || tableColumn.ForeignKeys.Any(v => v.IsVertualRelation == false))
                                        {
                                            tableColumn.IsForeignkey = false;

                                            List<ForeignKeyObjectModel> vertualKeys = tableColumn.ForeignKeys.Where(v => v.IsVertualRelation == true)
                                            .ToList();

                                            tableColumn.ForeignKeys = vertualKeys;
                                        }

                                        continue;
                                    }

                                    table.Columns = table.Columns.Add(databaseColumn);

                                    // Lock Canvas
                                    if (!segment.IsLocked)
                                    {   // This runs slow as it is so we try not to perform unnecessary dispatcher work
                                        this.Dispatcher.Invoke(() =>
                                        {
                                            segment.SetLock(true, true);
                                        });
                                    }
                                }

                                foreach (ColumnObjectModel tableColumn in table.Columns)
                                {
                                    if (databaseColumnList.Any(db => db.ColumnName == tableColumn.ColumnName))
                                    {
                                        continue;
                                    }

                                    table.Columns = table.Columns.Remove(tableColumn);
                                }
                            }
                        }
                    }
                    catch (Exception err)
                    {
                        error = err;
                    }
                });

                if (error != null)
                {
                    MessageBox.Show(error.InnerExceptionMessage());
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private async void ComapreToDatabase(MenuItem sender)
        {
            try
            {
                Connections.Instance.SetConnection(sender, true);

                DatabaseCompare comparer = new DatabaseCompare(this.Dispatcher);

                List<TableModel> tablesList = new List<TableModel>();

                List<CompareResultModel> result = null;

                foreach (ErdCanvasModel canvas in this.canvasDictionary.Values)
                {
                    tablesList.AddRange(canvas.SegmentTables);
                }

                foreach (TableMenuItem menuItem in this.uxTableStack.FindVisualControls(typeof(TableMenuItem)).Where(t => !((TableMenuItem)t).TableModelObject.IsDeleted))
                {
                    if (!tablesList.Any(ta => ta.TableName == menuItem.TableName))
                    {
                        tablesList.Add(menuItem.TableModelObject);
                    }
                }

                await Task.Factory.StartNew(() =>
                {
                    result = comparer.RunComparison(tablesList);
                });

                if (result.Count == 0)
                {
                    MessageBox.Show("No Differences found between Database and ERD Model.");

                    return;
                }

                CompreResults compare = new CompreResults(result);

                compare.AutoSize = true;

                compare.Owner = this;

                compare.Topmost = true;

                compare.Show();
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private async void OpenProject(string fileName)
        {
            try
            {
                Exception error = null;

                await Task.Factory.StartNew(() =>
                {
                    try
                    {
                        Paths.WaitFileRelease(fileName);

                        string[] fileLines = File.ReadAllLines(fileName);

                        #region PROJECT & DATABASE

                        General.ProjectModel = JsonConvert.DeserializeObject(fileLines[1], typeof(ProjectModel)) as ProjectModel;

                        General.ProjectModel.FileDirectory = Path.GetDirectoryName(fileName);

                        this.listener.StartWatcher();

                        DatabaseModel databaseModel = JsonConvert.DeserializeObject(fileLines[4], typeof(DatabaseModel)) as DatabaseModel;

                        if (databaseModel.IsEncrypted)
                        {
                            databaseModel.Password = databaseModel.Password.Decrypt();

                            databaseModel.IsEncrypted = false;
                        }

                        Connections.Instance.SetDefaultDatabaseModel(databaseModel, false);

                        if (fileLines.Length > 5)
                        {
                            for (int x = 5; x < fileLines.Length; ++x)
                            {
                                string read = fileLines[x];

                                if (read == "BUILD_SETUP")
                                {
                                    ++x;

                                    continue;
                                }

                                AltDatabaseModel alternativeConnection = JsonConvert.DeserializeObject(fileLines[x], typeof(AltDatabaseModel)) as AltDatabaseModel;

                                if (alternativeConnection.IsEncrypted)
                                {
                                    alternativeConnection.Password = alternativeConnection.Password.Decrypt();

                                    alternativeConnection.IsEncrypted = false;
                                }

                                Connections.Instance.AlternativeModels.Add(alternativeConnection.ConnectionName, alternativeConnection);
                            }
                        }

                        #endregion

                        #region BUILD_SETUP

                        string buildFileName = Path.Combine(General.ProjectModel.FileDirectory, $"{General.ProjectModel.ModelName}.{FileTypes.estp}");

                        if (File.Exists(buildFileName))
                        {
                            Paths.WaitFileRelease(buildFileName);

                            string buildFile = File.ReadAllText(buildFileName);

                            BuildSetupModel buildSetup = JsonConvert.DeserializeObject(buildFile, typeof(BuildSetupModel)) as BuildSetupModel;

                            BuildScript.Setup = buildSetup;
                        }

                        #endregion

                        this.Dispatcher.Invoke(() =>
                        {
                            EventParser.ParseMessage(this, "Loading", General.ProjectModel.ModelName);
                        });

                        Integrity.KeepColumnsUnique = General.ProjectModel.KeepColumnsUnique;

                        Integrity.AllowDatabaseRelations = General.ProjectModel.AllowRelations;

                        Integrity.AllowVertualRelations = General.ProjectModel.AllowVertualRelations;

                        DirectoryInfo dir = new DirectoryInfo(General.ProjectModel.FileDirectory);

                        foreach (FileInfo fileInfo in dir.GetFiles($"{General.ProjectModel.ModelName}.*.{FileTypes.eclu}"))
                        {
                            Paths.WaitFileRelease(fileInfo.FullName);

                            string[] fileData = File.ReadAllLines(fileInfo.FullName);
                            int loadIndex = fileData[0].Contains(ERDGit.HEAD) ? 1 : 0;

                            ErdCanvasModel segment = JsonConvert.DeserializeObject(fileData[loadIndex], typeof(ErdCanvasModel)) as ErdCanvasModel;

                            segment.SetLock(false, false);

                            EventParser.ParseMessage(this, this.Dispatcher, "Adding Canvas", segment.ModelSegmentControlName);

                            this.Dispatcher.Invoke(() =>
                            {
                                this.AddCanvasObject(segment);
                            });
                        }

                        ReverseEngineer reverse = new ReverseEngineer(this.Dispatcher);

                        List<TableModel> taleModelsList = reverse.GetTables();

                        this.Dispatcher.Invoke(() =>
                        {
                            this.UpdateTableList(taleModelsList);

                            this.ActivateMenu();

                            this.LoadToolsStack();

                            this.LoadConnectionsMenue();

                            this.uxTabControl.SetActive(0);

                            this.uxMessage.DisplaySeconds = 5;

                            EventParser.ParseMessage(this, string.Empty, "Load Completed");
                        });
                    }
                    catch (Exception innerErr)
                    {
                        error = innerErr;
                    }

                });

                if (error != null)
                {
                    throw error;
                }

                this.SetLocks(string.Empty);

                if (ERDGit.IsRepository(General.ProjectModel.FileDirectory))
                {
                    (bool isResolved, bool requireReload) = this.CheckConfilcts();

                    if (requireReload)
                    {
                        this.ReloadProject();
                    }
                }
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
        }

        private async void RefreshColumnIds()
        {
            if (!Connections.Instance.IsDefaultConnection)
            {
                return;
            }

            Exception error = null;

            ForwardEngineer forward = new ForwardEngineer();

            DataAccess dataAccess = new DataAccess(Connections.Instance.DatabaseModel);

            await Task.Factory.StartNew(() =>
            {
                try
                {
                    foreach (ErdCanvasModel canvas in this.canvasDictionary.Values)
                    {
                        foreach (TableModel table in canvas.SegmentTables)
                        {
                            EventParser.ParseMessage(this, this.Dispatcher, "Refresh table Columns", table.TableName);

                            foreach (ColumnObjectModel column in table.Columns)
                            {
                                if (column.Column_Id == int.MaxValue || (column.InPrimaryKey && column.OriginalPosition == 0))
                                {
                                    string sqlQuery = SQLQueries.DatabaseQueries.DatabaseColumnKeysQuery(table.TableName, column.ColumnName);

                                    XDocument sqlResult = dataAccess.ExecuteQuery(sqlQuery);

                                    column.Column_Id = sqlResult.Root.Element("Row_0").Element("COLUMN_ID").Value.ToInt32();

                                    string positionValue = sqlResult.Root.Element("Row_0").Element("ORDINAL_POSITION").Value;

                                    column.OriginalPosition = positionValue.IsNullEmptyOrWhiteSpace() ? 0 : positionValue.ToInt32();
                                }
                            }
                        }
                    }
                }
                catch (Exception err)
                {
                    error = err;
                }
            });

            if (error != null)
            {
                MessageBox.Show(error.InnerExceptionMessage());
            }

            foreach (ErdCanvasModel canvas in this.canvasDictionary.Values)
            {
                foreach (TableModel table in canvas.SegmentTables)
                {
                    table.HasModelChanged = false;

                    foreach (ColumnObjectModel column in table.Columns)
                    {
                        column.HasModelChanged = false;
                    }
                }
            }


        }

        private async void LoadModelChanges(ErdCanvasModel changedModel, string fullPathName)
        {
            try
            {
                await Task.Factory.StartNew(() =>
                {
                    try
                    {
                        if (!this.canvasDictionary.ContainsKey(changedModel.ModelSegmentName))
                        {
                            EventParser.ParseMessage(this, this.Dispatcher, "Adding Canvas", changedModel.ModelSegmentControlName);

                            this.Dispatcher.Invoke(() =>
                            {
                                int activeTabIndex = this.uxTabControl.SelectedIndex;

                                this.AddCanvasObject(changedModel);

                                this.uxTabControl.SetActive(activeTabIndex);
                            });
                        }
                        else
                        {
                            TableCanvas canvas = this.uxTabControl.Items
                                .FirstOrDefault(cn => ((TableCanvas)cn).ErdSegment.ModelSegmentControlName == changedModel.ModelSegmentControlName)
                                .To<TableCanvas>();

                            canvas.RefreshModel(changedModel);
                        }
                    }
                    catch (Exception err)
                    {

                    }

                });
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }

            this.SetLocks(fullPathName);
        }

        private async void SetLocks(string fullPathName)
        {
            try
            {
                await Task.Factory.StartNew(() =>
                {
                    try
                    {
                        List<string> lockedFiles = CanvasLocks.Instance.GetLockedFiles();

                        foreach (TableCanvas canvas in this.uxTabControl.Items)
                        {
                            canvas.CheckLockStatus(lockedFiles);
                        }
                    }
                    catch (Exception err)
                    {

                    }
                });
            }
            catch (Exception err)
            {
                MessageBox.Show(err.InnerExceptionMessage());
            }
            finally
            {
                // The initial lock was set in
                // ERD.FileManagement.CanvasLocksListener
                // private void File_Changed(object sender, FileSystemEventArgs e)
                lock (CanvasLocks.Instance.IgnoreFiles)
                {
                    CanvasLocks.Instance.IgnoreFiles.Remove(fullPathName);
                }
            }
        }

        private async Task SetTitleAsync()
        {
            try
            {
                string thisVersion = General.GetProductVersion("ViSo.Viewer");

                Title = General.ProjectModel == null
                    ? $"ViSo-nice (Version {thisVersion})"
                    : $"ViSo-nice (Version {thisVersion}) - {General.ProjectModel.ModelName}";

                VersionManager version = new VersionManager();

                if (await version.HaveUpdatesAsync(thisVersion))
                {
                    if (VersionManager.CheckForUpdatesFailed)
                    {
                        this.uxInstallUpdates.Content = "Updates Failed";
                    }

                    this.uxInstallUpdates.Visibility = Visibility.Visible;
                    this.uxInstallUpdates.StartAnimation();

                    await Task.Delay(TimeSpan.FromSeconds(10));

                    this.uxInstallUpdates.EndAnimation();
                }
            }
            catch
            {
                Title = General.ProjectModel == null
                    ? "ViSo-nice"
                    : $"ViSo-nice - {General.ProjectModel.ModelName}";
            }
        }

        #endregion

        #region PRIVATE METHODS

        private bool DiscardPendingChanges()
        {
            IReadOnlyList<GitFileStatus> changes = ERDGit.GetStatus(General.ProjectModel.FileDirectory);

            if (changes.Count > 0)
            {
                string complexMessage = "There are pending changes in your current branch.\n\n" +
                    "Selecting Yes will permanently discard these changes and continue " +
                    "checking out the new branch.\n\n" +
                    "Selecting No will cancel the checkout and keep you on the current branch.\n\n" +
                    "Do you want to discard the pending changes?";

                MessageBoxResult changeResult = MessageBox.Show(complexMessage, "Pending Changes", MessageBoxButton.YesNo);

                if (changeResult == MessageBoxResult.No)
                {
                    return false;
                }

                ERDGit.DiscardChanges(General.ProjectModel.FileDirectory);

            }

            return true;
        }

        private void ReloadProject()
        {
            this.uxTabControl.ClearItems();
            this.canvasDictionary.Clear();
            this.connectionsInMenue.Clear();
            
            string projectFileName = Directory.GetFiles(General.ProjectModel.FileDirectory, $"*.{FileTypes.eprj}", SearchOption.AllDirectories).FirstOrDefault();
            this.OpenProject(projectFileName);
        }

        private void SaveModel()
        {
            string saveFileFullName = Path.Combine(General.ProjectModel.FileDirectory, $"{General.ProjectModel.ModelName}.{FileTypes.eprj}");

            if (General.ProjectModel.FileDirectory.IsNullEmptyOrWhiteSpace())
            {
                SaveFileDialog dlg = new SaveFileDialog();

                dlg.Filter = $"(*.{FileTypes.eprj})|*.{FileTypes.eprj}";

                dlg.FileName = $"{General.ProjectModel.ModelName}.{FileTypes.eprj}";

                bool? result = dlg.ShowDialog();

                if (!result.HasValue || !result.Value)
                {
                    return;
                }

                saveFileFullName = dlg.FileName;
            }

            StringBuilder project = new StringBuilder();

            #region PROJECT

            project.AppendLine("PROJECT");

            General.ProjectModel.HasModelChanged = false;

            Connections.Instance.DefaultDatabaseModel.HasModelChanged = false;

            project.AppendLine(JsonConvert.SerializeObject(General.ProjectModel));

            project.AppendLine();

            #endregion

            #region DATABASE

            project.AppendLine("DATABASE");

            Connections.Instance.DefaultDatabaseModel.Password = Connections.Instance.DefaultDatabaseModel.Password.Encrypt();

            Connections.Instance.DefaultDatabaseModel.IsEncrypted = true;

            // Do this to prevent leaking of sensitive information
            Connections.Instance.DefaultDatabaseModel.HasModelChanged = false; 

            project.AppendLine(JsonConvert.SerializeObject(Connections.Instance.DefaultDatabaseModel));

            Connections.Instance.DefaultDatabaseModel.Password = Connections.Instance.DefaultDatabaseModel.Password.Decrypt();

            Connections.Instance.DefaultDatabaseModel.IsEncrypted = false;

            foreach (KeyValuePair<string, AltDatabaseModel> connectionKey in Connections.Instance.AlternativeModels)
            {
                connectionKey.Value.Password = connectionKey.Value.Password.Encrypt();

                connectionKey.Value.IsEncrypted = true;

                // Do this to prevent leaking of sensitive information
                connectionKey.Value.HasModelChanged = false;

                project.AppendLine(JsonConvert.SerializeObject(connectionKey.Value));

                connectionKey.Value.Password = connectionKey.Value.Password.Decrypt();

                connectionKey.Value.IsEncrypted = false;
            }

            File.WriteAllText(saveFileFullName, project.ToString());

            #endregion

            CanvasLocks.Instance.RemoveUserLocks(Environment.UserName);

            string directory = Path.GetDirectoryName(saveFileFullName);

            foreach (ErdCanvasModel segment in this.canvasDictionary.Values.Where(il => il.IsLocked))
            {   // Save only the files that was worked on

                segment.SetLock(false, false);

                string segmentName = $"{General.ProjectModel.ModelName}.{segment.ModelSegmentControlName}.{FileTypes.eclu}";

                string segmentFilFullName = Path.Combine(directory, segmentName);

                lock (CanvasLocks.Instance.IgnoreFiles)
                {
                    CanvasLocks.Instance.IgnoreFiles.Add(segmentFilFullName);
                }

                File.WriteAllText(segmentFilFullName, JsonConvert.SerializeObject(segment));
            }

            this.uxMessage.Content = "Project Saved";

            lock (CanvasLocks.Instance.IgnoreFiles)
            {
                CanvasLocks.Instance.IgnoreFiles.Clear();
            }
        }

        private void ActivateMenu()
        {
            _ = this.SetTitleAsync();

            this.uxNewProject.IsEnabled = false;

            this.uxOpenProject.IsEnabled = false;

            this.uxCloneRepository.IsEnabled = false;

            this.uxMenuSaveProject.IsEnabled = true;

            this.uxMenuProject.IsEnabled = true;

            this.uxMenuGit.IsEnabled = true;

            this.uxMenuDatabase.IsEnabled = true;

            this.uxMenuBuild.IsEnabled = true;

            this.uxMenuReport.IsEnabled = true;

            this.SetGitMenu();
        }

        private void SetGitMenu()
        {
            string fileDir = General.ProjectModel.FileDirectory;
            bool haveGit = ERDGit.IsRepository(fileDir);

            this.uxCommit.IsEnabled = haveGit;

            this.uxFetch.IsEnabled = haveGit;
            this.uxPull.IsEnabled = haveGit;
            this.uxPush.IsEnabled = haveGit;
            this.uxPendingChanges.IsEnabled = haveGit;

            this.uxNewBranch.IsEnabled = haveGit;
            this.uxGetRemoteBranch.IsEnabled = haveGit;
            this.uxChangeBranch.IsEnabled = haveGit;
            this.uxResolveConflicts.IsEnabled = haveGit;
            this.uxViewBranchHistory.IsEnabled = haveGit;
            this.uxManageBranches.IsEnabled = haveGit;

            this.uxOpenInBrowser.IsEnabled = haveGit;
            this.uxGitCredentials.IsEnabled = haveGit;

            if (haveGit)
            {
                this.SetBranchNameMessage(fileDir);
            }
        }

        private void SetBranchNameMessage(string fileDir)
        {
            GitBranchInfo info = ERDGit.GetCurrentBranch(fileDir);

            this.uxGitBranch.Content = $"Branch: {info.Name}";
        }

        private (bool isResolved, bool requireReload) CheckConfilcts()
        {
            int conflicts = 0;
            bool requireReload = false;

        ENVALIDATECONFLICT:

            bool isResolved = false;

            if (conflicts > 0)
            {
                this.uxMenuSaveProject.IsEnabled = false;
                GitConflictResolver resolver = new GitConflictResolver();
                resolver.Owner = this;
                resolver.ShowDialog();
                isResolved = resolver.Resolved;
                requireReload = true;
            }

            conflicts = ERDGit.GetConflicts(General.ProjectModel.FileDirectory).Count;

            this.uxResolveConflicts.Header = conflicts > 0 ? $"Resolve Conflicts ({conflicts})" : "Resolve Conflicts";

            if (conflicts > 0)
            {
                goto ENVALIDATECONFLICT;
            }

            return (isResolved, requireReload);
        }

        private void LoadConnectionsMenue()
        {
            if (Connections.Instance.AlternativeModels.Count > 0)
            {
                this.uxGetDbTables.Click -= this.GetDbTables_Click;

                this.uxRefreshFromDB.Click -= this.RefreshFromDB_Click;

                this.uxForwardEngineer.Click -= this.ForwardEngineer_Click;

                if (!this.connectionsInMenue.Contains(Connections.Instance.DefaultConnectionName))
                {
                    this.connectionsInMenue.Add(Connections.Instance.DefaultConnectionName);

                    MenuItem defaultReverseItem = new MenuItem { Header = $"{Connections.Instance.DefaultConnectionName} ({Connections.Instance.DefaultDatabaseName})", Tag = Connections.Instance.DefaultConnectionName };

                    MenuItem defaultRefreshItem = new MenuItem { Header = $"{Connections.Instance.DefaultConnectionName} ({Connections.Instance.DefaultDatabaseName})", Tag = Connections.Instance.DefaultConnectionName };

                    MenuItem defaultCompareItem = new MenuItem { Header = $"{Connections.Instance.DefaultConnectionName} ({Connections.Instance.DefaultDatabaseName})", Tag = Connections.Instance.DefaultConnectionName };

                    MenuItem defaultForwardItem = new MenuItem { Header = $"{Connections.Instance.DefaultConnectionName} ({Connections.Instance.DefaultDatabaseName})", Tag = Connections.Instance.DefaultConnectionName };

                    defaultReverseItem.Click += this.GetDbTables_Click;

                    defaultRefreshItem.Click += this.RefreshFromDB_Click;

                    defaultForwardItem.Click += this.ForwardEngineer_Click;

                    this.uxGetDbTables.Items.Add(defaultReverseItem);

                    this.uxRefreshFromDB.Items.Add(defaultRefreshItem);

                    this.uxCompareToDB.Items.Add(defaultCompareItem);

                    this.uxForwardEngineer.Items.Add(defaultForwardItem);
                }

                foreach (KeyValuePair<string, AltDatabaseModel> connectionKey in Connections.Instance.AlternativeModels)
                {
                    if (this.connectionsInMenue.Contains(connectionKey.Key))
                    {
                        continue;
                    }

                    this.connectionsInMenue.Add(connectionKey.Key);

                    MenuItem reverseItem = new MenuItem { Header = $"{connectionKey.Key} ({connectionKey.Value.DatabaseName})", Tag = connectionKey.Key };

                    MenuItem refreshItem = new MenuItem { Header = $"{connectionKey.Key} ({connectionKey.Value.DatabaseName})", Tag = connectionKey.Key };

                    MenuItem compareItem = new MenuItem { Header = $"{connectionKey.Key} ({connectionKey.Value.DatabaseName})", Tag = connectionKey.Key };

                    MenuItem forwardItem = new MenuItem { Header = $"{connectionKey.Key} ({connectionKey.Value.DatabaseName})", Tag = connectionKey.Key };

                    reverseItem.Click += this.GetDbTables_Click;

                    refreshItem.Click += this.RefreshFromDB_Click;

                    forwardItem.Click += this.ForwardEngineer_Click;

                    this.uxGetDbTables.Items.Add(reverseItem);

                    this.uxRefreshFromDB.Items.Add(refreshItem);

                    this.uxCompareToDB.Items.Add(compareItem);

                    this.uxForwardEngineer.Items.Add(forwardItem);
                }
            }
        }

        private void AddCanvasObject(ErdCanvasModel segment)
        {
            if (segment.SegmentTables == null)
            {
                segment.SegmentTables = new List<TableModel>();
            }

            this.canvasDictionary.Add(segment.ModelSegmentControlName, segment);

            TableCanvas canvas = new TableCanvas(segment, Connections.Instance.DatabaseModel) { Name = segment.ModelSegmentControlName, Title = segment.ModelSegmentName };

            canvas.TableAdded += this.CanvasTable_Added;

            canvas.TableRemoved += this.CanvasTable_Removed;

            this.uxTabControl.Items.Add(canvas);

            this.UpdateTableList(segment.SegmentTables);
        }

        private void UpdateTableList(List<TableModel> tablesList)
        {
            if (tablesList == null || tablesList.Count == 0)
            {
                return;
            }

            UIElement[] tables = this.uxTableStack.FindVisualControls(typeof(TableMenuItem));

            double maxWidth = tables.HasElements() ? tables.Max(m => ((TableMenuItem)m).DesiredNameWidth) : 0;

            foreach (TableModel tableItem in tablesList.OrderBy(n => n.SchemaName)
                                                       .ThenBy(t => t.TableName))
            {
                string itemName = tableItem.TableName.MakeAlphaNumeric();

                UIElement tableElement = tables.FirstOrDefault(t => ((TableMenuItem)t).Name == itemName);

                if (tableElement != null)
                {
                    continue;
                }

                TableMenuItem item = new TableMenuItem(tableItem) { Name = itemName };

                item.TableMenuItemDoubleClick += this.TableMenuItem_DoubleClick;

                double desiredWidth = item.DesiredNameWidth;

                if (desiredWidth > maxWidth)
                {
                    maxWidth = desiredWidth;
                }

                Integrity.MapTable(tableItem);

                tables = tables.Add(item);

                this.uxTableStack.Children.Add(item);
            }

            foreach (UIElement menuItemElement in tables)
            {
                ((TableMenuItem)menuItemElement).DesiredNameWidth = maxWidth;
            }
        }

        private void LoadToolsStack()
        {
            TableMenuItem tableTool = new TableMenuItem(new TableModel { TableName = "Table", SchemaName = string.Empty, IsNewTable = true }) { Name = "Table" };

            tableTool.TableMenuItemDoubleClick += this.TableMenuItem_DoubleClick;

            this.uxToolsStack.Children.Add(tableTool);

            if (General.ProjectModel.AllowRelations)
            {
                RelationMenuItem databaseRelation = new RelationMenuItem(RelationTypesEnum.DatabaseRelation);

                this.uxToolsStack.Children.Add(databaseRelation);
            }

            if (General.ProjectModel.AllowVertualRelations)
            {
                RelationMenuItem vertualRelation = new RelationMenuItem(RelationTypesEnum.VirtualRelation);

                this.uxToolsStack.Children.Add(vertualRelation);
            }
        }

        private void SetForwardEngineerOptions(bool isEnabled)
        {
            if (this.uxForwardEngineer.Items == null || this.uxForwardEngineer.Items.Count == 0)
            {
                return;
            }

            foreach (MenuItem item in this.uxForwardEngineer.Items)
            {
                if (item.Tag.ParseToString() == Connections.Instance.DefaultConnectionName)
                {
                    continue;
                }

                item.IsEnabled = isEnabled;
            }
        }


        #endregion        
    }
}
