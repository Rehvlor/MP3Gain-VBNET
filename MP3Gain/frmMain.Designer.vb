<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmMain
    Inherits M3Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Me.mnuPopup = New System.Windows.Forms.ContextMenuStrip(Me.components)
        Me.mnuPopupRadio = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopupAlbum = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopupMaxAmp = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep12 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuPopupClearAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep13 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuPopupRadioGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopupAlbumGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopupConstantGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopupMaxNoclipGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopupGroupNoclip = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep21 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuPopupUndoGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep23 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuPopupRemoveTags = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep24 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuPopupPlayFile = New System.Windows.Forms.ToolStripMenuItem()
        Me.mPopupSys = New System.Windows.Forms.ContextMenuStrip(Me.components)
        Me.mnuPopRestore = New System.Windows.Forms.ToolStripMenuItem()
        Me.mPopExit = New System.Windows.Forms.ToolStripMenuItem()
        Me.NotifyIcon1 = New System.Windows.Forms.NotifyIcon(Me.components)
        Me.pnlMain = New M3Panel()
        Me.Frame2 = New M3GroupBox()
        Me.Frame3 = New M3GroupBox()
        Me.lblConvert = New M3Label()
        Me.cboFormat = New M3ComboBox()
        Me.cboQuality = New M3ComboBox()
        Me.cboSampleRate = New M3ComboBox()
        Me.chkNewFolder = New M3CheckBox()
        Me.txtFolder = New M3TextBox()
        Me.cmdFolderBrowse = New M3Button()
        Me.cmdFfmpeg = New M3Button()
        Me.txtTarget = New M3TextBox()
        Me.Label2 = New M3Label()
        Me.Label3 = New M3Label()
        Me.lblNoUndo = New M3Label()
        Me.lstvMain = New M3ListView()
        Me.cmdCancel = New M3Button()
        Me.cmdExit = New M3Button()
        Me.lblParallel = New M3Label()
        Me.nudParallel = New M3NumericUpDown()
        Me.lblParallelMax = New M3Label()
        Me.lblTotProg = New M3Label()
        Me.prgTot = New M3ProgressBar()
        Me.Toolbar1 = New System.Windows.Forms.ToolStrip()
        Me.tbAddFiles = New System.Windows.Forms.ToolStripButton()
        Me.tbAddFolder = New System.Windows.Forms.ToolStripButton()
        Me.tbSep3 = New System.Windows.Forms.ToolStripSeparator()
        Me.tbAnalysis = New System.Windows.Forms.ToolStripSplitButton()
        Me.tbmRadioAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.tbmAlbumAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.tbmSepAnalysis = New System.Windows.Forms.ToolStripSeparator()
        Me.tbmClearAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.tbGain = New System.Windows.Forms.ToolStripSplitButton()
        Me.tbmRadioGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.tbmAlbumGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.tbmConstantGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.tbSep6 = New System.Windows.Forms.ToolStripSeparator()
        Me.tbSep9 = New System.Windows.Forms.ToolStripSeparator()
        Me.tbStart = New System.Windows.Forms.ToolStripButton()
        Me.tbClearFiles = New System.Windows.Forms.ToolStripButton()
        Me.tbClearAll = New System.Windows.Forms.ToolStripButton()
        Me.stbStat = New System.Windows.Forms.StatusStrip()
        Me.stbPanel1 = New System.Windows.Forms.ToolStripStatusLabel()
        Me.stbPanel2 = New System.Windows.Forms.ToolStripStatusLabel()
        Me.stbPanel3 = New System.Windows.Forms.ToolStripStatusLabel()
        Me.stbFilesLeft = New System.Windows.Forms.ToolStripStatusLabel()
        Me.stbPercent = New System.Windows.Forms.ToolStripStatusLabel()
        Me.MenuStrip1 = New System.Windows.Forms.MenuStrip()
        Me.mnuFile = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuLoadAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSaveAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep14 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuAddFile = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuAddFolder = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep1 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuSelectAll = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSelectNone = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSelectReverse = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep10 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuClearFiles = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuClearAll = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep5 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuExit = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuRadio = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuAlbum = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep2 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuMaxAmp = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep9 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuClearAnalysis = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuRadioGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuAlbumGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuConstantGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep11 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuMaxNoClipGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuGroupNoClip = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep20 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuUndoGain = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuOptions = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuAlwaysTop = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSelectedFiles = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuEachAlbum = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuAddSubs = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuKeepTime = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuReckless = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuDontAddClipping = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuTagHead = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSkipTags = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuReCalcTags = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSkipTagsWhileAdding = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep22 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuDeleteTags = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuLogs = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep3 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuToolbar = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuToolBarBig = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuToolbarSmall = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuToolbarText = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuToolbarNone = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuFileDisplayOptions = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPathWithFile = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuFileOnly = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPathSepFile = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSysTray = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuBeep = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep4 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuResetColumns = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuResetWarnings = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep7 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuAdvancedOptions = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuLanguageList = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuLanguage = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuHelp = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuContents = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep8 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuDisclaimer = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuSep6 = New System.Windows.Forms.ToolStripSeparator()
        Me.mnuAbout = New System.Windows.Forms.ToolStripMenuItem()
        Me.mnuPopup.SuspendLayout()
        Me.mPopupSys.SuspendLayout()
        Me.pnlMain.SuspendLayout()
        Me.Frame2.SuspendLayout()
        Me.Frame3.SuspendLayout()
        CType(Me.nudParallel, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.Toolbar1.SuspendLayout()
        Me.stbStat.SuspendLayout()
        Me.MenuStrip1.SuspendLayout()
        Me.SuspendLayout()
        '
        'mnuPopup
        '
        Me.mnuPopup.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuPopupRadio, Me.mnuPopupAlbum, Me.mnuPopupMaxAmp, Me.mnuSep12, Me.mnuPopupClearAnalysis, Me.mnuSep13, Me.mnuPopupRadioGain, Me.mnuPopupAlbumGain, Me.mnuPopupConstantGain, Me.mnuPopupMaxNoclipGain, Me.mnuPopupGroupNoclip, Me.mnuSep21, Me.mnuPopupUndoGain, Me.mnuSep23, Me.mnuPopupRemoveTags, Me.mnuSep24, Me.mnuPopupPlayFile})
        Me.mnuPopup.Name = "mnuPopup"
        '
        'mnuPopupRadio
        '
        Me.mnuPopupRadio.Text = "Track Analysis"
        Me.mnuPopupRadio.Name = "mnuPopupRadio"
        '
        'mnuPopupAlbum
        '
        Me.mnuPopupAlbum.Text = "Album Analysis"
        Me.mnuPopupAlbum.Name = "mnuPopupAlbum"
        '
        'mnuPopupMaxAmp
        '
        Me.mnuPopupMaxAmp.Text = "Max No-clip analysis"
        Me.mnuPopupMaxAmp.Name = "mnuPopupMaxAmp"
        '
        'mnuSep12
        '
        Me.mnuSep12.Name = "mnuSep12"
        '
        'mnuPopupClearAnalysis
        '
        Me.mnuPopupClearAnalysis.Text = "Clear Analysis"
        Me.mnuPopupClearAnalysis.Name = "mnuPopupClearAnalysis"
        '
        'mnuSep13
        '
        Me.mnuSep13.Name = "mnuSep13"
        '
        'mnuPopupRadioGain
        '
        Me.mnuPopupRadioGain.Text = "Apply Track Gain"
        Me.mnuPopupRadioGain.Name = "mnuPopupRadioGain"
        '
        'mnuPopupAlbumGain
        '
        Me.mnuPopupAlbumGain.Text = "Apply Album Gain"
        Me.mnuPopupAlbumGain.Name = "mnuPopupAlbumGain"
        '
        'mnuPopupConstantGain
        '
        Me.mnuPopupConstantGain.Text = "Apply Constant Gain..."
        Me.mnuPopupConstantGain.Name = "mnuPopupConstantGain"
        '
        'mnuPopupMaxNoclipGain
        '
        Me.mnuPopupMaxNoclipGain.Text = "Apply Max No-clip Gain for Each file"
        Me.mnuPopupMaxNoclipGain.Name = "mnuPopupMaxNoclipGain"
        '
        'mnuPopupGroupNoclip
        '
        Me.mnuPopupGroupNoclip.Text = "Apply Max &No-clip Gain for Album"
        Me.mnuPopupGroupNoclip.Name = "mnuPopupGroupNoclip"
        '
        'mnuSep21
        '
        Me.mnuSep21.Name = "mnuSep21"
        '
        'mnuPopupUndoGain
        '
        Me.mnuPopupUndoGain.Text = "Undo Gain changes"
        Me.mnuPopupUndoGain.Name = "mnuPopupUndoGain"
        '
        'mnuSep23
        '
        Me.mnuSep23.Name = "mnuSep23"
        '
        'mnuPopupRemoveTags
        '
        Me.mnuPopupRemoveTags.Text = "Remove Tags from files"
        Me.mnuPopupRemoveTags.Name = "mnuPopupRemoveTags"
        '
        'mnuSep24
        '
        Me.mnuSep24.Name = "mnuSep24"
        '
        'mnuPopupPlayFile
        '
        Me.mnuPopupPlayFile.Text = "Play mp3 file"
        Me.mnuPopupPlayFile.Name = "mnuPopupPlayFile"
        '
        'mPopupSys
        '
        Me.mPopupSys.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuPopRestore, Me.mPopExit})
        Me.mPopupSys.Name = "mPopupSys"
        '
        'mnuPopRestore
        '
        Me.mnuPopRestore.Text = "&Restore"
        Me.mnuPopRestore.Name = "mnuPopRestore"
        '
        'mPopExit
        '
        Me.mPopExit.Text = "E&xit"
        Me.mPopExit.Name = "mPopExit"
        '
        'NotifyIcon1
        '
        Me.NotifyIcon1.ContextMenuStrip = Me.mPopupSys
        Me.NotifyIcon1.Text = "MP3 Gain & Convert"
        Me.NotifyIcon1.Visible = False
        '
        'pnlMain
        '
        Me.pnlMain.Controls.Add(Me.Frame2)
        Me.pnlMain.Controls.Add(Me.Frame3)
        Me.pnlMain.Controls.Add(Me.lblNoUndo)
        Me.pnlMain.Controls.Add(Me.lstvMain)
        Me.pnlMain.Controls.Add(Me.cmdCancel)
        Me.pnlMain.Controls.Add(Me.cmdExit)
        Me.pnlMain.Controls.Add(Me.lblTotProg)
        Me.pnlMain.Controls.Add(Me.prgTot)
        Me.pnlMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlMain.Location = New System.Drawing.Point(0, 98)
        Me.pnlMain.Size = New System.Drawing.Size(636, 340)
        Me.pnlMain.TabIndex = 0
        Me.pnlMain.Name = "pnlMain"
        '
        'Frame2
        '
        Me.Frame2.Controls.Add(Me.txtTarget)
        Me.Frame2.Controls.Add(Me.Label2)
        Me.Frame2.Controls.Add(Me.Label3)
        Me.Frame2.Controls.Add(Me.lblParallel)
        Me.Frame2.Controls.Add(Me.nudParallel)
        Me.Frame2.Controls.Add(Me.lblParallelMax)
        Me.Frame2.Location = New System.Drawing.Point(12, 10)
        Me.Frame2.Size = New System.Drawing.Size(277, 41)
        Me.Frame2.TabIndex = 11
        Me.Frame2.TabStop = False
        Me.Frame2.Name = "Frame2"
        '
        'txtTarget
        '
        Me.txtTarget.Location = New System.Drawing.Point(128, 13)
        Me.txtTarget.Size = New System.Drawing.Size(40, 20)
        Me.txtTarget.TabIndex = 14
        Me.txtTarget.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.txtTarget.MaxLength = 5
        Me.txtTarget.Name = "txtTarget"
        '
        'Label2
        '
        Me.Label2.Location = New System.Drawing.Point(8, 16)
        Me.Label2.Size = New System.Drawing.Size(118, 13)
        Me.Label2.Text = "Target ""Normal"" Volume:"
        Me.Label2.AutoSize = True
        Me.Label2.TabIndex = 12
        Me.Label2.Name = "Label2"
        '
        'Frame3
        '
        Me.Frame3.Controls.Add(Me.lblConvert)
        Me.Frame3.Controls.Add(Me.cboFormat)
        Me.Frame3.Controls.Add(Me.cboQuality)
        Me.Frame3.Controls.Add(Me.cboSampleRate)
        Me.Frame3.Controls.Add(Me.chkNewFolder)
        Me.Frame3.Controls.Add(Me.txtFolder)
        Me.Frame3.Controls.Add(Me.cmdFolderBrowse)
        Me.Frame3.Controls.Add(Me.cmdFfmpeg)
        Me.Frame3.Location = New System.Drawing.Point(12, 54)
        Me.Frame3.Size = New System.Drawing.Size(600, 41)
        Me.Frame3.TabIndex = 21
        Me.Frame3.TabStop = False
        Me.Frame3.Name = "Frame3"
        '
        'lblConvert
        '
        Me.lblConvert.Location = New System.Drawing.Point(8, 16)
        Me.lblConvert.Size = New System.Drawing.Size(85, 13)
        Me.lblConvert.Text = "Conversion:"
        Me.lblConvert.AutoSize = True
        Me.lblConvert.TabIndex = 22
        Me.lblConvert.Name = "lblConvert"
        '
        'cboFormat
        '
        Me.cboFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboFormat.Location = New System.Drawing.Point(96, 12)
        Me.cboFormat.Size = New System.Drawing.Size(70, 21)
        Me.cboFormat.TabIndex = 23
        Me.cboFormat.Name = "cboFormat"
        '
        'cboQuality
        '
        Me.cboQuality.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboQuality.Location = New System.Drawing.Point(96, 12)
        Me.cboQuality.Size = New System.Drawing.Size(160, 21)
        Me.cboQuality.TabIndex = 23
        Me.cboQuality.Name = "cboQuality"
        '
        'cboSampleRate
        '
        Me.cboSampleRate.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSampleRate.Location = New System.Drawing.Point(96, 12)
        Me.cboSampleRate.Size = New System.Drawing.Size(100, 21)
        Me.cboSampleRate.TabIndex = 23
        Me.cboSampleRate.Name = "cboSampleRate"
        '
        'chkNewFolder
        '
        Me.chkNewFolder.Location = New System.Drawing.Point(258, 14)
        Me.chkNewFolder.Size = New System.Drawing.Size(80, 17)
        Me.chkNewFolder.Text = "New folder:"
        Me.chkNewFolder.AutoSize = True
        Me.chkNewFolder.TabIndex = 24
        Me.chkNewFolder.UseVisualStyleBackColor = True
        Me.chkNewFolder.Name = "chkNewFolder"
        '
        'txtFolder
        '
        Me.txtFolder.Location = New System.Drawing.Point(340, 13)
        Me.txtFolder.Size = New System.Drawing.Size(180, 20)
        Me.txtFolder.TabIndex = 25
        Me.txtFolder.Name = "txtFolder"
        '
        'cmdFolderBrowse
        '
        Me.cmdFolderBrowse.Location = New System.Drawing.Point(522, 12)
        Me.cmdFolderBrowse.Size = New System.Drawing.Size(30, 22)
        Me.cmdFolderBrowse.Text = "..."
        Me.cmdFolderBrowse.TabIndex = 26
        Me.cmdFolderBrowse.UseVisualStyleBackColor = True
        Me.cmdFolderBrowse.Name = "cmdFolderBrowse"
        '
        'cmdFfmpeg
        '
        Me.cmdFfmpeg.Location = New System.Drawing.Point(556, 12)
        Me.cmdFfmpeg.Size = New System.Drawing.Size(70, 22)
        Me.cmdFfmpeg.Text = "ffmpeg..."
        Me.cmdFfmpeg.AutoSize = True
        Me.cmdFfmpeg.TabIndex = 27
        Me.cmdFfmpeg.UseVisualStyleBackColor = True
        Me.cmdFfmpeg.Name = "cmdFfmpeg"
        '
        'Label3
        '
        Me.Label3.Location = New System.Drawing.Point(182, 16)
        Me.Label3.Size = New System.Drawing.Size(81, 13)
        Me.Label3.Text = "dB  (default 89.0)"
        Me.Label3.AutoSize = True
        Me.Label3.TabIndex = 13
        Me.Label3.Name = "Label3"
        '
        'lblParallel
        '
        Me.lblParallel.Location = New System.Drawing.Point(280, 16)
        Me.lblParallel.Size = New System.Drawing.Size(130, 13)
        Me.lblParallel.Text = "Files at the same time:"
        Me.lblParallel.AutoSize = True
        Me.lblParallel.TabIndex = 18
        Me.lblParallel.Name = "lblParallel"
        '
        'nudParallel
        '
        Me.nudParallel.Location = New System.Drawing.Point(412, 13)
        Me.nudParallel.Size = New System.Drawing.Size(45, 20)
        Me.nudParallel.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudParallel.Maximum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudParallel.Value = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudParallel.TabIndex = 19
        Me.nudParallel.Name = "nudParallel"
        '
        'lblParallelMax
        '
        Me.lblParallelMax.Location = New System.Drawing.Point(460, 16)
        Me.lblParallelMax.Size = New System.Drawing.Size(40, 13)
        Me.lblParallelMax.Text = "(max 1)"
        Me.lblParallelMax.AutoSize = True
        Me.lblParallelMax.TabIndex = 20
        Me.lblParallelMax.Name = "lblParallelMax"
        '
        'lblNoUndo
        '
        Me.lblNoUndo.AutoSize = True
        Me.lblNoUndo.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblNoUndo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.lblNoUndo.BackColor = System.Drawing.SystemColors.Window
        Me.lblNoUndo.Location = New System.Drawing.Point(554, 34)
        Me.lblNoUndo.Size = New System.Drawing.Size(63, 15)
        Me.lblNoUndo.Text = " NO UNDO "
        Me.lblNoUndo.Visible = False
        Me.lblNoUndo.TabIndex = 17
        Me.lblNoUndo.Name = "lblNoUndo"
        '
        'lstvMain
        '
        Me.lstvMain.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lstvMain.Location = New System.Drawing.Point(8, 104)
        Me.lstvMain.Size = New System.Drawing.Size(619, 176)
        Me.lstvMain.TabIndex = 0
        Me.lstvMain.View = System.Windows.Forms.View.Details
        Me.lstvMain.FullRowSelect = True
        Me.lstvMain.HideSelection = False
        Me.lstvMain.MultiSelect = True
        Me.lstvMain.AllowColumnReorder = True
        Me.lstvMain.AllowDrop = True
        Me.lstvMain.LabelEdit = False
        Me.lstvMain.UseCompatibleStateImageBehavior = False
        Me.lstvMain.Name = "lstvMain"
        '
        'cmdCancel
        '
        Me.cmdCancel.Location = New System.Drawing.Point(264, 287)
        Me.cmdCancel.Size = New System.Drawing.Size(97, 25)
        Me.cmdCancel.Text = "&Cancel"
        Me.cmdCancel.TabIndex = 1
        Me.cmdCancel.UseVisualStyleBackColor = True
        Me.cmdCancel.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom), System.Windows.Forms.AnchorStyles)
        Me.cmdCancel.Enabled = False
        Me.cmdCancel.Name = "cmdCancel"
        '
        'cmdExit
        '
        Me.cmdExit.Location = New System.Drawing.Point(530, 287)
        Me.cmdExit.Size = New System.Drawing.Size(97, 25)
        Me.cmdExit.Text = "E&xit"
        Me.cmdExit.TabIndex = 2
        Me.cmdExit.UseVisualStyleBackColor = True
        Me.cmdExit.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cmdExit.Name = "cmdExit"
        '
        'lblTotProg
        '
        Me.lblTotProg.Location = New System.Drawing.Point(14, 317)
        Me.lblTotProg.Size = New System.Drawing.Size(70, 13)
        Me.lblTotProg.Text = "Total progress"
        Me.lblTotProg.AutoSize = True
        Me.lblTotProg.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblTotProg.TabIndex = 9
        Me.lblTotProg.Name = "lblTotProg"
        '
        'prgTot
        '
        Me.prgTot.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.prgTot.Location = New System.Drawing.Point(88, 315)
        Me.prgTot.Size = New System.Drawing.Size(539, 17)
        Me.prgTot.TabIndex = 6
        Me.prgTot.Name = "prgTot"
        '
        'Toolbar1
        '
        Me.Toolbar1.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.tbAddFiles, Me.tbAddFolder, Me.tbSep3, Me.tbAnalysis, Me.tbGain, Me.tbSep6, Me.tbClearFiles, Me.tbClearAll, Me.tbSep9, Me.tbStart})
        Me.Toolbar1.Location = New System.Drawing.Point(0, 24)
        Me.Toolbar1.TabIndex = 5
        Me.Toolbar1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden
        Me.Toolbar1.ImageScalingSize = New System.Drawing.Size(48, 48)
        Me.Toolbar1.Padding = New System.Windows.Forms.Padding(4, 2, 4, 2)
        Me.Toolbar1.Name = "Toolbar1"
        '
        'tbAddFiles
        '
        Me.tbAddFiles.Text = "Add File(s)"
        Me.tbAddFiles.ToolTipText = "Add mp3 file(s) to the list"
        Me.tbAddFiles.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbAddFiles.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbAddFiles.Name = "tbAddFiles"
        '
        'tbAddFolder
        '
        Me.tbAddFolder.Text = "Add Folder"
        Me.tbAddFolder.ToolTipText = "Add all mp3 files in a folder"
        Me.tbAddFolder.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbAddFolder.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbAddFolder.Name = "tbAddFolder"
        '
        'tbSep3
        '
        Me.tbSep3.Name = "tbSep3"
        '
        'tbAnalysis
        '
        Me.tbAnalysis.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.tbmRadioAnalysis, Me.tbmAlbumAnalysis, Me.tbmSepAnalysis, Me.tbmClearAnalysis})
        Me.tbAnalysis.Text = "Track Analysis"
        Me.tbAnalysis.ToolTipText = "Do Replay Gain analysis on files"
        Me.tbAnalysis.Enabled = False
        Me.tbAnalysis.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbAnalysis.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbAnalysis.Name = "tbAnalysis"
        '
        'tbmRadioAnalysis
        '
        Me.tbmRadioAnalysis.Text = "Track Analysis"
        Me.tbmRadioAnalysis.Visible = False
        Me.tbmRadioAnalysis.Name = "tbmRadioAnalysis"
        '
        'tbmAlbumAnalysis
        '
        Me.tbmAlbumAnalysis.Text = "Album Analysis"
        Me.tbmAlbumAnalysis.Name = "tbmAlbumAnalysis"
        '
        'tbmSepAnalysis
        '
        Me.tbmSepAnalysis.Name = "tbmSepAnalysis"
        '
        'tbmClearAnalysis
        '
        Me.tbmClearAnalysis.Text = "Clear Analysis"
        Me.tbmClearAnalysis.Name = "tbmClearAnalysis"
        '
        'tbGain
        '
        Me.tbGain.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.tbmRadioGain, Me.tbmAlbumGain, Me.tbmConstantGain})
        Me.tbGain.Text = "Track Gain"
        Me.tbGain.ToolTipText = "Save volume changes to files"
        Me.tbGain.Enabled = False
        Me.tbGain.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbGain.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbGain.Name = "tbGain"
        '
        'tbmRadioGain
        '
        Me.tbmRadioGain.Text = "Track Gain"
        Me.tbmRadioGain.Visible = False
        Me.tbmRadioGain.Name = "tbmRadioGain"
        '
        'tbmAlbumGain
        '
        Me.tbmAlbumGain.Text = "Album Gain"
        Me.tbmAlbumGain.Name = "tbmAlbumGain"
        '
        'tbmConstantGain
        '
        Me.tbmConstantGain.Text = "Constant Gain"
        Me.tbmConstantGain.Name = "tbmConstantGain"
        '
        'tbSep6
        '
        Me.tbSep6.Name = "tbSep6"
        '
        'tbClearFiles
        '
        Me.tbClearFiles.Text = "Clear File(s)"
        Me.tbClearFiles.ToolTipText = "Remove selected file(s) from list"
        Me.tbClearFiles.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbClearFiles.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbClearFiles.Enabled = False
        Me.tbClearFiles.Name = "tbClearFiles"
        '
        'tbSep9
        '
        Me.tbSep9.Name = "tbSep9"
        '
        'tbStart
        '
        Me.tbStart.Text = "Start"
        Me.tbStart.ToolTipText = "Process the files"
        Me.tbStart.Enabled = False
        Me.tbStart.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbStart.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbStart.Name = "tbStart"
        '
        'tbClearAll
        '
        Me.tbClearAll.Text = "Clear All"
        Me.tbClearAll.ToolTipText = "Remove all files from list"
        Me.tbClearAll.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.tbClearAll.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.SizeToFit
        Me.tbClearAll.Enabled = False
        Me.tbClearAll.Name = "tbClearAll"
        '
        'stbStat
        '
        Me.stbStat.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.stbPanel1, Me.stbPanel2, Me.stbFilesLeft, Me.stbPanel3, Me.stbPercent})
        Me.stbStat.Location = New System.Drawing.Point(0, 438)
        Me.stbStat.TabIndex = 3
        Me.stbStat.ShowItemToolTips = False
        Me.stbStat.Name = "stbStat"
        '
        'stbPanel1
        '
        Me.stbPanel1.Spring = True
        Me.stbPanel1.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.stbPanel1.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Right
        Me.stbPanel1.Name = "stbPanel1"
        '
        'stbPanel2
        '
        Me.stbPanel2.Visible = False
        Me.stbPanel2.AutoSize = False
        Me.stbPanel2.Size = New System.Drawing.Size(60, 17)
        Me.stbPanel2.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Right
        Me.stbPanel2.Name = "stbPanel2"
        '
        'stbFilesLeft
        '
        Me.stbFilesLeft.Visible = False
        Me.stbFilesLeft.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.stbFilesLeft.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Right
        Me.stbFilesLeft.Name = "stbFilesLeft"
        '
        'stbPanel3
        '
        Me.stbPanel3.Text = "0"
        Me.stbPanel3.AutoSize = False
        Me.stbPanel3.Size = New System.Drawing.Size(50, 17)
        Me.stbPanel3.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.stbPanel3.Name = "stbPanel3"
        '
        'stbPercent
        '
        Me.stbPercent.Visible = False
        Me.stbPercent.AutoSize = False
        Me.stbPercent.Size = New System.Drawing.Size(40, 17)
        Me.stbPercent.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.stbPercent.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.stbPercent.Name = "stbPercent"
        '
        'MenuStrip1
        '
        Me.MenuStrip1.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuFile, Me.mnuAnalysis, Me.mnuGain, Me.mnuOptions, Me.mnuLanguageList, Me.mnuHelp})
        Me.MenuStrip1.Location = New System.Drawing.Point(0, 0)
        Me.MenuStrip1.TabIndex = 20
        Me.MenuStrip1.Name = "MenuStrip1"
        '
        'mnuFile
        '
        Me.mnuFile.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuLoadAnalysis, Me.mnuSaveAnalysis, Me.mnuSep14, Me.mnuAddFile, Me.mnuAddFolder, Me.mnuSep1, Me.mnuSelectAll, Me.mnuSelectNone, Me.mnuSelectReverse, Me.mnuSep10, Me.mnuClearFiles, Me.mnuClearAll, Me.mnuSep5, Me.mnuExit})
        Me.mnuFile.Text = "&File"
        Me.mnuFile.Name = "mnuFile"
        '
        'mnuLoadAnalysis
        '
        Me.mnuLoadAnalysis.Text = "L&oad Analysis results"
        Me.mnuLoadAnalysis.Name = "mnuLoadAnalysis"
        '
        'mnuSaveAnalysis
        '
        Me.mnuSaveAnalysis.Text = "&Save Analysis results"
        Me.mnuSaveAnalysis.Enabled = False
        Me.mnuSaveAnalysis.Name = "mnuSaveAnalysis"
        '
        'mnuSep14
        '
        Me.mnuSep14.Name = "mnuSep14"
        '
        'mnuAddFile
        '
        Me.mnuAddFile.Text = "Add &Files"
        Me.mnuAddFile.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.F), System.Windows.Forms.Keys)
        Me.mnuAddFile.Name = "mnuAddFile"
        '
        'mnuAddFolder
        '
        Me.mnuAddFolder.Text = "Add Fol&der"
        Me.mnuAddFolder.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.D), System.Windows.Forms.Keys)
        Me.mnuAddFolder.Name = "mnuAddFolder"
        '
        'mnuSep1
        '
        Me.mnuSep1.Name = "mnuSep1"
        '
        'mnuSelectAll
        '
        Me.mnuSelectAll.Text = "Select &All Files"
        Me.mnuSelectAll.Enabled = False
        Me.mnuSelectAll.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.A), System.Windows.Forms.Keys)
        Me.mnuSelectAll.Name = "mnuSelectAll"
        '
        'mnuSelectNone
        '
        Me.mnuSelectNone.Text = "Select &No Files"
        Me.mnuSelectNone.Enabled = False
        Me.mnuSelectNone.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.N), System.Windows.Forms.Keys)
        Me.mnuSelectNone.Name = "mnuSelectNone"
        '
        'mnuSelectReverse
        '
        Me.mnuSelectReverse.Text = "In&vert selection"
        Me.mnuSelectReverse.Enabled = False
        Me.mnuSelectReverse.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.V), System.Windows.Forms.Keys)
        Me.mnuSelectReverse.Name = "mnuSelectReverse"
        '
        'mnuSep10
        '
        Me.mnuSep10.Name = "mnuSep10"
        '
        'mnuClearFiles
        '
        Me.mnuClearFiles.Text = "&Clear selected file(s)"
        Me.mnuClearFiles.Enabled = False
        Me.mnuClearFiles.Name = "mnuClearFiles"
        '
        'mnuClearAll
        '
        Me.mnuClearAll.Text = "C&lear All files"
        Me.mnuClearAll.Enabled = False
        Me.mnuClearAll.Name = "mnuClearAll"
        '
        'mnuSep5
        '
        Me.mnuSep5.Name = "mnuSep5"
        '
        'mnuExit
        '
        Me.mnuExit.Text = "E&xit"
        Me.mnuExit.Name = "mnuExit"
        '
        'mnuAnalysis
        '
        Me.mnuAnalysis.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuRadio, Me.mnuAlbum, Me.mnuSep2, Me.mnuMaxAmp, Me.mnuSep9, Me.mnuClearAnalysis})
        Me.mnuAnalysis.Text = "&Analysis"
        Me.mnuAnalysis.Name = "mnuAnalysis"
        '
        'mnuRadio
        '
        Me.mnuRadio.Text = "&Track Analysis"
        Me.mnuRadio.Enabled = False
        Me.mnuRadio.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.T), System.Windows.Forms.Keys)
        Me.mnuRadio.Name = "mnuRadio"
        '
        'mnuAlbum
        '
        Me.mnuAlbum.Text = "&Album Analysis"
        Me.mnuAlbum.Enabled = False
        Me.mnuAlbum.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.U), System.Windows.Forms.Keys)
        Me.mnuAlbum.Name = "mnuAlbum"
        '
        'mnuSep2
        '
        Me.mnuSep2.Visible = False
        Me.mnuSep2.Name = "mnuSep2"
        '
        'mnuMaxAmp
        '
        Me.mnuMaxAmp.Text = "&Max No-clip analysis"
        Me.mnuMaxAmp.Enabled = False
        Me.mnuMaxAmp.Visible = False
        Me.mnuMaxAmp.Name = "mnuMaxAmp"
        '
        'mnuSep9
        '
        Me.mnuSep9.Name = "mnuSep9"
        '
        'mnuClearAnalysis
        '
        Me.mnuClearAnalysis.Text = "&Clear Analysis"
        Me.mnuClearAnalysis.Enabled = False
        Me.mnuClearAnalysis.Name = "mnuClearAnalysis"
        '
        'mnuGain
        '
        Me.mnuGain.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuRadioGain, Me.mnuAlbumGain, Me.mnuConstantGain, Me.mnuSep11, Me.mnuMaxNoClipGain, Me.mnuGroupNoClip, Me.mnuSep20, Me.mnuUndoGain})
        Me.mnuGain.Text = "&Modify Gain"
        Me.mnuGain.Name = "mnuGain"
        '
        'mnuRadioGain
        '
        Me.mnuRadioGain.Text = "Apply &Track Gain"
        Me.mnuRadioGain.Enabled = False
        Me.mnuRadioGain.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.G), System.Windows.Forms.Keys)
        Me.mnuRadioGain.Name = "mnuRadioGain"
        '
        'mnuAlbumGain
        '
        Me.mnuAlbumGain.Text = "Apply &Album Gain"
        Me.mnuAlbumGain.Enabled = False
        Me.mnuAlbumGain.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.B), System.Windows.Forms.Keys)
        Me.mnuAlbumGain.Name = "mnuAlbumGain"
        '
        'mnuConstantGain
        '
        Me.mnuConstantGain.Text = "Apply &Constant Gain..."
        Me.mnuConstantGain.Enabled = False
        Me.mnuConstantGain.ShortcutKeys = CType((System.Windows.Forms.Keys.Control Or System.Windows.Forms.Keys.O), System.Windows.Forms.Keys)
        Me.mnuConstantGain.Name = "mnuConstantGain"
        '
        'mnuSep11
        '
        Me.mnuSep11.Visible = False
        Me.mnuSep11.Name = "mnuSep11"
        '
        'mnuMaxNoClipGain
        '
        Me.mnuMaxNoClipGain.Text = "Apply Ma&x No-clip Gain for Each file"
        Me.mnuMaxNoClipGain.Enabled = False
        Me.mnuMaxNoClipGain.Visible = False
        Me.mnuMaxNoClipGain.Name = "mnuMaxNoClipGain"
        '
        'mnuGroupNoClip
        '
        Me.mnuGroupNoClip.Text = "Apply Max &No-clip Gain for Album"
        Me.mnuGroupNoClip.Enabled = False
        Me.mnuGroupNoClip.Visible = False
        Me.mnuGroupNoClip.Name = "mnuGroupNoClip"
        '
        'mnuSep20
        '
        Me.mnuSep20.Name = "mnuSep20"
        '
        'mnuUndoGain
        '
        Me.mnuUndoGain.Text = "&Undo Gain changes"
        Me.mnuUndoGain.Enabled = False
        Me.mnuUndoGain.Name = "mnuUndoGain"
        '
        'mnuOptions
        '
        Me.mnuOptions.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuAlwaysTop, Me.mnuSelectedFiles, Me.mnuEachAlbum, Me.mnuAddSubs, Me.mnuKeepTime, Me.mnuReckless, Me.mnuDontAddClipping, Me.mnuTagHead, Me.mnuLogs, Me.mnuSep3, Me.mnuToolbar, Me.mnuFileDisplayOptions, Me.mnuSysTray, Me.mnuBeep, Me.mnuSep4, Me.mnuResetColumns, Me.mnuResetWarnings, Me.mnuSep7, Me.mnuAdvancedOptions})
        Me.mnuOptions.Text = "&Options"
        Me.mnuOptions.Name = "mnuOptions"
        '
        'mnuAlwaysTop
        '
        Me.mnuAlwaysTop.Text = "Always on &Top"
        Me.mnuAlwaysTop.Name = "mnuAlwaysTop"
        '
        'mnuSelectedFiles
        '
        Me.mnuSelectedFiles.Text = "Work on &Selected files only"
        Me.mnuSelectedFiles.Name = "mnuSelectedFiles"
        '
        'mnuEachAlbum
        '
        Me.mnuEachAlbum.Text = "&Each folder is album"
        Me.mnuEachAlbum.Checked = True
        Me.mnuEachAlbum.CheckState = System.Windows.Forms.CheckState.Checked
        Me.mnuEachAlbum.Visible = False
        Me.mnuEachAlbum.Name = "mnuEachAlbum"
        '
        'mnuAddSubs
        '
        Me.mnuAddSubs.Text = "Add S&ubfolders"
        Me.mnuAddSubs.Checked = True
        Me.mnuAddSubs.CheckState = System.Windows.Forms.CheckState.Checked
        Me.mnuAddSubs.Name = "mnuAddSubs"
        '
        'mnuKeepTime
        '
        Me.mnuKeepTime.Text = "&Preserve file date/time"
        Me.mnuKeepTime.Name = "mnuKeepTime"
        '
        'mnuReckless
        '
        Me.mnuReckless.Text = "&No check for Layer I or II"
        Me.mnuReckless.Name = "mnuReckless"
        '
        'mnuDontAddClipping
        '
        Me.mnuDontAddClipping.Text = "Don't clip when doing Track Gain"
        Me.mnuDontAddClipping.Name = "mnuDontAddClipping"
        '
        'mnuTagHead
        '
        Me.mnuTagHead.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuSkipTags, Me.mnuReCalcTags, Me.mnuSkipTagsWhileAdding, Me.mnuSep22, Me.mnuDeleteTags})
        Me.mnuTagHead.Text = "Ta&gs"
        Me.mnuTagHead.Name = "mnuTagHead"
        '
        'mnuSkipTags
        '
        Me.mnuSkipTags.Text = "&Ignore (do not read or write tags)"
        Me.mnuSkipTags.Name = "mnuSkipTags"
        '
        'mnuReCalcTags
        '
        Me.mnuReCalcTags.Text = "&Re-calculate (do not read tags)"
        Me.mnuReCalcTags.Name = "mnuReCalcTags"
        '
        'mnuSkipTagsWhileAdding
        '
        Me.mnuSkipTagsWhileAdding.Text = "Don't check while adding files"
        Me.mnuSkipTagsWhileAdding.Name = "mnuSkipTagsWhileAdding"
        '
        'mnuSep22
        '
        Me.mnuSep22.Name = "mnuSep22"
        '
        'mnuDeleteTags
        '
        Me.mnuDeleteTags.Text = "Remove Tags from files"
        Me.mnuDeleteTags.Enabled = False
        Me.mnuDeleteTags.Name = "mnuDeleteTags"
        '
        'mnuLogs
        '
        Me.mnuLogs.Text = "&Logs..."
        Me.mnuLogs.Name = "mnuLogs"
        '
        'mnuSep3
        '
        Me.mnuSep3.Name = "mnuSep3"
        '
        'mnuToolbar
        '
        Me.mnuToolbar.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuToolBarBig, Me.mnuToolbarSmall, Me.mnuToolbarText, Me.mnuToolbarNone})
        Me.mnuToolbar.Text = "Tool&bar"
        Me.mnuToolbar.Name = "mnuToolbar"
        '
        'mnuToolBarBig
        '
        Me.mnuToolBarBig.Text = "&Big"
        Me.mnuToolBarBig.Checked = True
        Me.mnuToolBarBig.CheckState = System.Windows.Forms.CheckState.Checked
        Me.mnuToolBarBig.Name = "mnuToolBarBig"
        '
        'mnuToolbarSmall
        '
        Me.mnuToolbarSmall.Text = "&Small"
        Me.mnuToolbarSmall.Name = "mnuToolbarSmall"
        '
        'mnuToolbarText
        '
        Me.mnuToolbarText.Text = "&Text only"
        Me.mnuToolbarText.Name = "mnuToolbarText"
        '
        'mnuToolbarNone
        '
        Me.mnuToolbarNone.Text = "&None"
        Me.mnuToolbarNone.Name = "mnuToolbarNone"
        '
        'mnuFileDisplayOptions
        '
        Me.mnuFileDisplayOptions.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuPathWithFile, Me.mnuFileOnly, Me.mnuPathSepFile})
        Me.mnuFileDisplayOptions.Text = "&Filename Display"
        Me.mnuFileDisplayOptions.Name = "mnuFileDisplayOptions"
        '
        'mnuPathWithFile
        '
        Me.mnuPathWithFile.Text = "Show Path\File"
        Me.mnuPathWithFile.Checked = True
        Me.mnuPathWithFile.CheckState = System.Windows.Forms.CheckState.Checked
        Me.mnuPathWithFile.Name = "mnuPathWithFile"
        '
        'mnuFileOnly
        '
        Me.mnuFileOnly.Text = "Show File only"
        Me.mnuFileOnly.Name = "mnuFileOnly"
        '
        'mnuPathSepFile
        '
        Me.mnuPathSepFile.Text = "Show Path && File"
        Me.mnuPathSepFile.Name = "mnuPathSepFile"
        '
        'mnuSysTray
        '
        Me.mnuSysTray.Text = "Minimi&ze to Tray"
        Me.mnuSysTray.Name = "mnuSysTray"
        '
        'mnuBeep
        '
        Me.mnuBeep.Text = "&Beep when finished"
        Me.mnuBeep.Name = "mnuBeep"
        '
        'mnuSep4
        '
        Me.mnuSep4.Name = "mnuSep4"
        '
        'mnuResetColumns
        '
        Me.mnuResetColumns.Text = "Reset Default Column &Widths"
        Me.mnuResetColumns.Name = "mnuResetColumns"
        '
        'mnuResetWarnings
        '
        Me.mnuResetWarnings.Text = "Reset ""Warning"" &messages"
        Me.mnuResetWarnings.Name = "mnuResetWarnings"
        '
        'mnuSep7
        '
        Me.mnuSep7.Name = "mnuSep7"
        '
        'mnuAdvancedOptions
        '
        Me.mnuAdvancedOptions.Text = "&Advanced..."
        Me.mnuAdvancedOptions.Name = "mnuAdvancedOptions"
        '
        'mnuLanguageList
        '
        Me.mnuLanguageList.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuLanguage})
        Me.mnuLanguageList.Text = "&Language"
        Me.mnuLanguageList.Visible = False
        Me.mnuLanguageList.Name = "mnuLanguageList"
        '
        'mnuLanguage
        '
        Me.mnuLanguage.Text = "Original (U.S. English)"
        Me.mnuLanguage.Checked = True
        Me.mnuLanguage.CheckState = System.Windows.Forms.CheckState.Checked
        Me.mnuLanguage.Name = "mnuLanguage"
        '
        'mnuHelp
        '
        Me.mnuHelp.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuContents, Me.mnuSep8, Me.mnuDisclaimer, Me.mnuSep6, Me.mnuAbout})
        Me.mnuHelp.Text = "&Help"
        Me.mnuHelp.Name = "mnuHelp"
        '
        'mnuContents
        '
        Me.mnuContents.Text = "&Contents"
        Me.mnuContents.Name = "mnuContents"
        '
        'mnuSep8
        '
        Me.mnuSep8.Name = "mnuSep8"
        '
        'mnuDisclaimer
        '
        Me.mnuDisclaimer.Text = "D&isclaimer..."
        Me.mnuDisclaimer.Name = "mnuDisclaimer"
        '
        'mnuSep6
        '
        Me.mnuSep6.Name = "mnuSep6"
        '
        'mnuAbout
        '
        Me.mnuAbout.Text = "&About..."
        Me.mnuAbout.Name = "mnuAbout"
        '
        'frmMain
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.ClientSize = New System.Drawing.Size(636, 460)
        Me.Text = "MP3 Gain & Convert"
        Me.MinimumSize = New System.Drawing.Size(354, 316)
        Me.Controls.Add(Me.pnlMain)
        Me.Controls.Add(Me.Toolbar1)
        Me.Controls.Add(Me.stbStat)
        Me.Controls.Add(Me.MenuStrip1)
        Me.MainMenuStrip = Me.MenuStrip1
        Me.CancelButton = Me.cmdCancel
        Me.KeyPreview = False
        Me.Name = "frmMain"
        Me.MenuStrip1.ResumeLayout(False)
        Me.MenuStrip1.PerformLayout()
        Me.stbStat.ResumeLayout(False)
        Me.stbStat.PerformLayout()
        Me.Toolbar1.ResumeLayout(False)
        Me.Toolbar1.PerformLayout()
        CType(Me.nudParallel, System.ComponentModel.ISupportInitialize).EndInit()
        Me.Frame2.ResumeLayout(False)
        Me.Frame2.PerformLayout()
        Me.Frame3.ResumeLayout(False)
        Me.Frame3.PerformLayout()
        Me.pnlMain.ResumeLayout(False)
        Me.pnlMain.PerformLayout()
        Me.mPopupSys.ResumeLayout(False)
        Me.mPopupSys.PerformLayout()
        Me.mnuPopup.ResumeLayout(False)
        Me.mnuPopup.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents mnuPopup As System.Windows.Forms.ContextMenuStrip
    Friend WithEvents mnuPopupRadio As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPopupAlbum As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPopupMaxAmp As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep12 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuPopupClearAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep13 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuPopupRadioGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPopupAlbumGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPopupConstantGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPopupMaxNoclipGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPopupGroupNoclip As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep21 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuPopupUndoGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep23 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuPopupRemoveTags As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep24 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuPopupPlayFile As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mPopupSys As System.Windows.Forms.ContextMenuStrip
    Friend WithEvents mnuPopRestore As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mPopExit As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents NotifyIcon1 As System.Windows.Forms.NotifyIcon
    Friend WithEvents pnlMain As M3Panel
    Friend WithEvents Frame2 As M3GroupBox
    Friend WithEvents Frame3 As M3GroupBox
    Friend WithEvents lblConvert As M3Label
    Friend WithEvents cboFormat As M3ComboBox
    Friend WithEvents cboQuality As M3ComboBox
    Friend WithEvents cboSampleRate As M3ComboBox
    Friend WithEvents chkNewFolder As M3CheckBox
    Friend WithEvents txtFolder As M3TextBox
    Friend WithEvents cmdFolderBrowse As M3Button
    Friend WithEvents cmdFfmpeg As M3Button
    Friend WithEvents txtTarget As M3TextBox
    Friend WithEvents Label2 As M3Label
    Friend WithEvents Label3 As M3Label
    Friend WithEvents lblNoUndo As M3Label
    Friend WithEvents lstvMain As M3ListView
    Friend WithEvents cmdCancel As M3Button
    Friend WithEvents cmdExit As M3Button
    Friend WithEvents lblParallel As M3Label
    Friend WithEvents nudParallel As M3NumericUpDown
    Friend WithEvents lblParallelMax As M3Label
    Friend WithEvents lblTotProg As M3Label
    Friend WithEvents prgTot As M3ProgressBar
    Friend WithEvents Toolbar1 As System.Windows.Forms.ToolStrip
    Friend WithEvents tbSep9 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents tbStart As System.Windows.Forms.ToolStripButton
    Friend WithEvents tbAddFiles As System.Windows.Forms.ToolStripButton
    Friend WithEvents tbAddFolder As System.Windows.Forms.ToolStripButton
    Friend WithEvents tbSep3 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents tbAnalysis As System.Windows.Forms.ToolStripSplitButton
    Friend WithEvents tbmRadioAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tbmAlbumAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tbmSepAnalysis As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents tbmClearAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tbGain As System.Windows.Forms.ToolStripSplitButton
    Friend WithEvents tbmRadioGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tbmAlbumGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tbmConstantGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tbSep6 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents tbClearFiles As System.Windows.Forms.ToolStripButton
    Friend WithEvents tbClearAll As System.Windows.Forms.ToolStripButton
    Friend WithEvents stbStat As System.Windows.Forms.StatusStrip
    Friend WithEvents stbPanel1 As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents stbPanel2 As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents stbPanel3 As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents stbFilesLeft As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents stbPercent As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents MenuStrip1 As System.Windows.Forms.MenuStrip
    Friend WithEvents mnuFile As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuLoadAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSaveAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep14 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuAddFile As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuAddFolder As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep1 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuSelectAll As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSelectNone As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSelectReverse As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep10 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuClearFiles As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuClearAll As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep5 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuExit As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuRadio As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuAlbum As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep2 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuMaxAmp As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep9 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuClearAnalysis As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuRadioGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuAlbumGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuConstantGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep11 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuMaxNoClipGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuGroupNoClip As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep20 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuUndoGain As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuOptions As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuAlwaysTop As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSelectedFiles As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuEachAlbum As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuAddSubs As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuKeepTime As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuReckless As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuDontAddClipping As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuTagHead As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSkipTags As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuReCalcTags As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSkipTagsWhileAdding As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep22 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuDeleteTags As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuLogs As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep3 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuToolbar As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuToolBarBig As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuToolbarSmall As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuToolbarText As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuToolbarNone As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuFileDisplayOptions As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPathWithFile As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuFileOnly As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuPathSepFile As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSysTray As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuBeep As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep4 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuResetColumns As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuResetWarnings As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep7 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuAdvancedOptions As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuLanguageList As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuLanguage As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuHelp As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuContents As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep8 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuDisclaimer As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents mnuSep6 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents mnuAbout As System.Windows.Forms.ToolStripMenuItem
End Class
