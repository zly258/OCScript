using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Transforms;
using ModelScript.Localization;
using System;
using System.Windows;
using System.Windows.Threading;
using System.Globalization;
using System.Windows.Forms.Integration;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Application.Services;
using ModelScript.Application.Runtime;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private void InitializeWindowEventHandlers()
        {
            BtnSave.Click += (s, e) => SaveSelectedScript();
            BtnRun.Click += (s, e) => RunSelectedScript();
            BtnReload.Click += (s, e) => LoadScripts();
            BtnExportModel.Click += (s, e) => ExportCurrentModel();
            BtnImportScript.Click += (s, e) => ImportScript();
            BtnExportScript.Click += (s, e) => ExportScript();
            BtnRibbonNewScript.Click += (s, e) => CreateNewScript();
            BtnOpenScriptMenu.Click += (s, e) => OpenSelectedScript();
            BtnLiveRefresh.Checked += (s, e) => QueueLiveRefresh();
            BtnLiveRefresh.Unchecked += (s, e) => _liveRefreshTimer.Stop();
            BtnUndo.Click += (s, e) => UndoEditorChange();
            BtnRedo.Click += (s, e) => RedoEditorChange();
            InitializePreviewMode();
            BtnRibbonParameter.Click += (s, e) => AddParameter();
            BtnRibbonExpression.Click += (s, e) => AddExpression();

            BtnRibbonPoint.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<PointCommand>());
            BtnRibbonLine.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<LineStringCommand>());
            BtnRibbonSpline.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<SplineLineCommand>());
            BtnRibbonArc.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<ArcLineCommand>());
            BtnRibbonEllipseArc.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<EllipseArcLineCommand>());
            BtnRibbonHelix.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<HelixCurveCommand>());
            BtnRibbonRectangle.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<RectangleShapeCommand>());
            BtnRibbonCircle.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<CircleShapeCommand>());
            BtnRibbonEllipse.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<EllipseShapeCommand>());
            BtnRibbonRegularPolygon.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<RegularPolygonShapeCommand>());
            BtnRibbonComboShape.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<ComboShapeCommand>());
            BtnRibbonBox.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<BoxSolidCommand>());
            BtnRibbonCylinder.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<CylinderSolidCommand>());
            BtnRibbonTube.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<TubeSolidCommand>());
            BtnRibbonCone.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<ConeSolidCommand>());
            BtnRibbonSphere.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<SphereSolidCommand>());
            BtnRibbonEllipsoid.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<EllipsoidSolidCommand>());
            BtnRibbonTorus.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<TorusSolidCommand>());
            BtnRibbonWedge.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<WedgeSolidCommand>());
            BtnRibbonOffset.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<OffsetSolidCommand>());
            BtnRibbonExtrude.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<ExtrudeSolidCommand>());
            BtnRibbonRevolve.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<RevolutionSolidCommand>());
            BtnRibbonSweep.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<SweepSolidCommand>());
            BtnRibbonLoft.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<LoftSolidCommand>());
            BtnRibbonFillet.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<FilletCommand>());
            BtnRibbonChamfer.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<ChamferCommand>());
            BtnRibbonBoolean.Click += (s, e) => AddCommand(ScriptCommandFactory.CreateCommand<BooleanSolidCommand>());
            BtnRibbonGroup.Click += (s, e) => CreateGroupCommand();

            BtnRibbonMove.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<MoveCommand>());
            BtnRibbonRotate.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<RotateCommand>());
            BtnRibbonScale.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<ScaleCommand>());
            BtnRibbonMirror.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<MirrorCommand>());
            BtnRibbonLineArray.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<LineArrayCommand>());
            BtnRibbonRectArray.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<RectangleArrayCommand>());
            BtnRibbonCircleArray.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<CircleArrayCommand>());
            BtnRibbonDiscreteArray.Click += (s, e) => AddTransform(ScriptCommandFactory.CreateTransform<DiscreteArrayCommand>());

            // 视口顶部工具栏
            BtnTopViewShaded.Click += (s, e) => SetViewportVisualStyle(ModelScript.Application.Runtime.ViewportVisualStyle.ShadedWithEdges);
            BtnTopViewTransparent.Click += (s, e) => SetViewportVisualStyle(ModelScript.Application.Runtime.ViewportVisualStyle.Transparent);
            BtnTopViewWireframe.Click += (s, e) => SetViewportVisualStyle(ModelScript.Application.Runtime.ViewportVisualStyle.Wireframe);
            BtnTopViewIso.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Isometric);
            BtnTopViewFront.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Front);
            BtnTopViewBack.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Back);
            BtnTopViewLeft.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Left);
            BtnTopViewRight.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Right);
            BtnTopViewTop.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Top);
            BtnTopViewBottom.Click += (s, e) => SetViewportView(ModelScript.Application.Runtime.ViewportStandardView.Bottom);
            BtnTopViewFit.Click += (s, e) => FitViewport();
            BtnTopViewRefresh.Click += (s, e) =>
            {
                if (_isPreviewMode)
                    RefreshPreviewModel();
                else
                    RefreshViewport();
            };

            // 建筑构件
            MenuSampleWall.Click += (s, e) => InstallSample("wall.json");
            MenuSampleColumn.Click += (s, e) => InstallSample("column.json");
            MenuSampleBeam.Click += (s, e) => InstallSample("beam.json");
            MenuSampleSlab.Click += (s, e) => InstallSample("slab.json");
            MenuSampleStaircase.Click += (s, e) => InstallSample("staircase.json");
            MenuSampleDoor.Click += (s, e) => InstallSample("door.json");
            MenuSampleWindow.Click += (s, e) => InstallSample("window.json");

            // 管道与设备
            MenuSamplePipe.Click += (s, e) => InstallSample("pipe.json");
            MenuSampleFlange.Click += (s, e) => InstallSample("flange.json");
            MenuSampleElbow.Click += (s, e) => InstallSample("elbow.json");
            MenuSampleTee.Click += (s, e) => InstallSample("tee.json");
            MenuSampleCross.Click += (s, e) => InstallSample("cross.json");
            MenuSampleValve.Click += (s, e) => InstallSample("valve.json");
            MenuSampleInstrument.Click += (s, e) => InstallSample("instrument.json");
            MenuSampleVessel.Click += (s, e) => InstallSample("vessel.json");
            MenuSamplePump.Click += (s, e) => InstallSample("pump.json");

            // 机械零件
            MenuSampleGear.Click += (s, e) => InstallSample("gear.json");

            // 全命令与参考综合展示
            MenuSampleAllCommands.Click += (s, e) => InstallSample("all-commands.json");

            // 中英文全库导入
            MenuInstallAllZh.Click += (s, e) => InstallAllSamples("zh-CN");
            MenuInstallAllEn.Click += (s, e) => InstallAllSamples("en-US");
            BtnSamples.Click += (s, e) => OpenSamplesMenu();
            BtnLanguageZhCn.Click += (s, e) => SwitchLanguage("zh-CN");
            BtnLanguageEnUs.Click += (s, e) => SwitchLanguage("en-US");

            TvScripts.SelectedItemChanged += TvScripts_SelectedItemChanged;
            TvScripts.SelectedItemChanged += (s, e) => HandlePreviewScriptSelection();
            TvCommands.SelectedItemChanged += TvCommands_SelectedItemChanged;
            TvScripts.MouseDoubleClick += TvScripts_MouseDoubleClick;
            TvCommands.MouseDoubleClick += TvCommands_MouseDoubleClick;
            MenuCopyLog.Click += (s, e) => CopySelectedLog();
            MenuCopyAllLog.Click += (s, e) => CopyAllLog();
            MenuClearLog.Click += (s, e) => LogList.Items.Clear();
            LogList.PreviewKeyDown += LogList_PreviewKeyDown;
        }

        private void UpdateSearchClearButtonState()
        {
            BtnClearScriptSearch.Visibility = string.IsNullOrEmpty(TbScriptSearch?.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void InitializeScriptContextMenuHandlers()
        {
            MenuReloadLib.Click += (s, e) => LoadScripts();
            MenuNewScript.Click += (s, e) => CreateNewScript();
            MenuNewGroup.Click += (s, e) => CreateNewGroup();
            MenuRenameScript.Click += (s, e) => RenameScriptOrGroup();
            MenuDeleteScript.Click += (s, e) => DeleteScriptOrGroup();
            MenuCopyScript.Click += (s, e) => CopyScriptOrGroup();
            MenuPasteScript.Click += (s, e) => PasteScriptOrGroup();
        }

        private void InitializeCommandContextMenuHandlers()
        {
            MenuRenameCommand.Click += (s, e) => RenameCommand();
            MenuDeleteCommand.Click += (s, e) => DeleteCommandOrTransform();
            MenuCopyCommand.Click += (s, e) => CopyCommandOrTransform();
            MenuPasteCommand.Click += (s, e) => PasteCommandOrTransform();
        }

        private void InitializeCommandDragDropHandlers()
        {
            TvCommands.PreviewMouseLeftButtonDown += TvCommands_PreviewMouseLeftButtonDown;
            TvCommands.PreviewMouseMove += TvCommands_PreviewMouseMove;
            TvCommands.Drop += TvCommands_Drop;
            TvCommands.DragOver += TvCommands_DragOver;
            TvCommands.DragLeave += TvCommands_DragLeave;
            TvCommands.AllowDrop = true;
        }

        private void InitializeScriptSearch()
        {
            TbScriptSearch.TextChanged += TbScriptSearch_TextChanged;
            BtnClearScriptSearch.Click += (s, e) => TbScriptSearch.Text = string.Empty;

            _scriptSearchTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(300)
            };
            _scriptSearchTimer.Tick += (s, e) =>
            {
                _scriptSearchTimer.Stop();
                ApplyScriptSearchFilter();
            };
        }

        private void ModelEditorWindow_Loaded(object sender, RoutedEventArgs e)
        {
            InitializeAgentEndpoint();
            InitializePropertyGrid();
            InitializeFeatureUi();
            InitializeInteraction();
            LoadScripts();
            UpdateUIStrings();
            LanguageManager.Instance.LanguageChanged += LanguageManager_LanguageChanged;
        }

        private void InitializePropertyGrid()
        {
            _propertyGrid = new System.Windows.Forms.PropertyGrid
            {
                ToolbarVisible = false,
                HelpVisible = false,
                PropertySort = System.Windows.Forms.PropertySort.Categorized,
                Dock = System.Windows.Forms.DockStyle.Fill,
                ViewBackColor = System.Drawing.Color.White,
                ViewForeColor = System.Drawing.Color.FromArgb(30, 41, 59),
                LineColor = System.Drawing.Color.FromArgb(226, 232, 240),
                CategoryForeColor = System.Drawing.Color.FromArgb(71, 85, 105),
                CategorySplitterColor = System.Drawing.Color.FromArgb(226, 232, 240),
                CommandsVisibleIfAvailable = false,
                Font = new System.Drawing.Font("Segoe UI", 9f)
            };

            _propertyGrid.MouseDoubleClick += PropertyGrid_MouseDoubleClick;
            _propertyGrid.KeyDown += PropertyGrid_KeyDown;
            _propertyGrid.PropertyValueChanged += (sender, args) =>
            {
                if (_isPreviewMode)
                    return;

                bool directGeometryEdit = _currentPropertyObject is BaseCommand or BaseTransformCommand;
                if (!directGeometryEdit)
                {
                    ScriptModelContextService.Normalize(GetSelectedScript());
                    _session.RefreshValues();
                }

                RefreshSelectedTreeHeader();
                MarkDirty(triggerLiveRefresh: !directGeometryEdit);
            };

            PropertyHost.Content = new WindowsFormsHost { Child = _propertyGrid };
            if (_currentPropertyObject != null)
                _propertyGrid.SelectedObject = _currentPropertyObject;
        }
    }
}
