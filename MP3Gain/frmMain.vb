'
'  frmMain.vb - Big main form for MP3GainGUI
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of frmMain.frm (part 1: state, start-up/shut-down,
'  layout, tool bar, menus and events).
'  See also frmMain.Files.vb and frmMain.Processing.vb.
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
'  This library is distributed in the hope that it will be useful,
'  but WITHOUT ANY WARRANTY; without even the implied warranty of
'  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
'  Lesser General Public License for more details.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Public Class frmMain

    ' ------------------------------------------------------------------ state
    Private ReadOnly mcollOriginalCaptions As New Dictionary(Of String, String)()
    Private ReadOnly strOrgButtonTip(8) As String
    Private ReadOnly strOrgButtonMenu(6) As String
    Public strCurLanguageFileName As String = ""
    Public sOrder As Boolean
    Public blnHaveUnicode As Boolean = True ' always True on Windows NT and later
    Private sortColumn As Integer
    Private blnAutoSort As Boolean = True    ' VB6 ListView.Sorted stayed True after a text sort
    Private glErrCount As Integer

    Private blnHaveAACGain As Boolean
    Private strAddFolderPath As String = ""
    Private strAddFilesPath As String = ""
    Private blnListChangeable As Boolean
    Private ReadOnly flsMaster As New Dictionary(Of String, Mp3Info)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly itemsByKey As New Dictionary(Of String, Mp3ListItem)(StringComparer.OrdinalIgnoreCase)
    Private blnCurrentlyProcessing As Boolean
    Private blnExitWhenDone As Boolean
    Private blnForceClose As Boolean
    Private blnAddAllReadOnly As Boolean
    Private blnIgnoreAllReadOnly As Boolean
    Private intPathFileStat As Integer
    Private intToolBarSize As Integer
    Private blnFirstLoad As Boolean
    Private blnInitDone As Boolean
    Private blnMaxAmpOnly As Boolean
    Private intAnalysisMode As Integer
    Private intGainMode As Integer
    Private dblGainAdjust As Double
    Private blnTargetIsChanging As Boolean
    Public blnRecklessWarning As Boolean
    Private strClipYes As String = "Y"
    Private strClipMaybe As String = "???"
    Private strSaveLogsPath As String = ""
    Private strSaveLogsFile As String = ""
    Public intCurLanguage As Integer
    Private sngShowAddedFilesTimer As Single
    Private sngETCStart As Single
    Private FiveMM As Single
    Private blnAddingUndoSpace As Boolean

    ' The VB6 form had two hidden text boxes (txtAlbumMonitor / txtProgWatch)
    ' that received the back end output; their Change events parsed it.
    ' Both are now parsed per job (AlbumParseState, BackEndJob.ProgBuffer).

    ''' <summary>VB6 control array mnuLanguage(): index 0 is "Original (U.S. English)".</summary>
    Public ReadOnly mnuLanguages As New List(Of ToolStripMenuItem)()
    ''' <summary>Name given to the language menu items created at run time.</summary>
    Public Const LanguageItemName As String = "mnuLanguageItem"

    Public Enum TagAction
        taUndoGain = &H1
        taDeleteTags = &H2
    End Enum

    ' ListSubItem indices (same numbers as VB6: SubItems(n) is column n)
    Private lsVolume As Integer
    Private lsClip As Integer
    Private lsRadioGain As Integer
    Private lsRadioClip As Integer
    Private lsMaxNoClip As Integer
    Private lsAlbumVolume As Integer
    Private lsAlbumGain As Integer
    Private lsAlbumClip As Integer
    Public glPath As Integer
    Public glFile As Integer
    Private lsMaxAmp As Integer
    ''' <summary>Columns added after the VB6 ones: file format, bit rate and the progress bar.</summary>
    Private Const lsFormat As Integer = 12
    Private Const lsBitrate As Integer = 13
    Private Const lsProgress As Integer = 14
    ''' <summary>Sample rate of the file (added after Progress, shown after Bitrate).</summary>
    Private Const lsSampleRate As Integer = 15
    ''' <summary>"#": position of the row in the list (drawn by M3ListView, the cell itself is empty).</summary>
    Private Const lsNumber As Integer = 16

    Public blnErrLog As Boolean
    Public strErrLog As String = ""
    Public blnAnalysisLog As Boolean
    Public strAnalysisLog As String = ""
    Public blnChangeLog As Boolean
    Public strChangeLog As String = ""
    Public blnStereoWarning As Boolean
    Public blnResetWarn As Boolean
    Public blnUseTempFiles As Boolean
    Public blnShowFileStatus As Boolean
    Public blnResetWarnResult As Boolean
    Public blnSkipTagsWarn As Boolean

    Private Const DEFAULTTARGET As Integer = 89
    Private Const FIVELOG10TWO As Double = 1.50514997831991

    Private Const PATHFILE As Integer = 0
    Private Const FILEONLY As Integer = 1
    Private Const PATHSEPFILE As Integer = 2

    ' tool bar pictures, VB6 ImageList index 1..9
    Private ReadOnly imgNames() As String = {"", "radio", "album", "radiogain", "albumgain", "constgain",
                                             "addfiles", "addfolder", "clearfiles", "clearall", "start"}
    Private ReadOnly imgSmall(10) As Image
    Private ReadOnly imgBig(10) As Image

    ' Maximizing menu items keep their shortcut only while they are visible
    Private ReadOnly maximizingShortcuts As New Dictionary(Of ToolStripMenuItem, Keys)()

    ' ------------------------------------------------------------------ construction
    Public Sub New()
        InitializeComponent()

        mnuLanguage.Tag = "ORIGINAL"
        mnuLanguages.Add(mnuLanguage)

        maximizingShortcuts(mnuMaxAmp) = Keys.Control Or Keys.M
        maximizingShortcuts(mnuMaxNoClipGain) = Keys.Control Or Keys.X
        maximizingShortcuts(mnuGroupNoClip) = Keys.Control Or Keys.L

        BuildToolbarIcons()
    End Sub

    ' ------------------------------------------------------------------ small helpers
    Private Function ListItems() As List(Of Mp3ListItem)
        Return lstvMain.Items.Cast(Of Mp3ListItem)().ToList()
    End Function

    Public Function GetListItem(strKey As String) As Mp3ListItem
        Dim it As Mp3ListItem = Nothing
        itemsByKey.TryGetValue(strKey, it)
        Return it
    End Function

    Private Function TwipsToPx(tw As Double) As Integer
        Return CInt(tw * Me.DeviceDpi / 1440.0)
    End Function

    Private Function PxToTwips(px As Integer) As Integer
        Return CInt(px * 1440.0 / Me.DeviceDpi)
    End Function

    Private Function TextWidth(s As String) As Single
        Return TextRenderer.MeasureText(s, lstvMain.Font).Width
    End Function

    Private Function RegGet(strKey As String, strDefault As String) As String
        Try
            Return GetSetting(RegApp, RegSection, strKey, strDefault)
        Catch
            Return strDefault
        End Try
    End Function

    Private Function RegBool(strKey As String, blnDefault As Boolean) As Boolean
        Dim s As String = RegGet(strKey, CStr(blnDefault))
        Dim b As Boolean
        If Boolean.TryParse(s, b) Then Return b
        Dim d As Double
        If Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, d) Then Return d <> 0
        Return blnDefault
    End Function

    Private Function RegNum(strKey As String, dblDefault As Double) As Double
        Dim s As String = RegGet(strKey, dblDefault.ToString(CultureInfo.InvariantCulture))
        Dim d As Double
        If Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, d) Then Return d
        If Double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, d) Then Return d
        Return dblDefault
    End Function

    Private Sub RegSave(strKey As String, value As Object)
        Try
            SaveSetting(RegApp, RegSection, strKey, Convert.ToString(value, CultureInfo.InvariantCulture))
        Catch
        End Try
    End Sub

    ''' <summary>VB6: SetWindowPos ... HWND_NOTOPMOST / frmX.Show vbModal, Me / SetWindowPos ... HWND_TOPMOST</summary>
    Private Function ShowModal(dlg As Form) As DialogResult
        Dim blnWasTop As Boolean = Me.TopMost
        If blnWasTop Then Me.TopMost = False
        Try
            Return dlg.ShowDialog(Me)
        Finally
            If blnWasTop Then Me.TopMost = True
        End Try
    End Function

    Private Sub SetStatus(strText As String)
        fnStatusText = Nothing
        strStatusBase = strText
        ShowStatusLine()
    End Sub

    ''' <summary>A status text that stays after the job: it is built again when the language changes.</summary>
    Private Sub SetStatus(getText As Func(Of String))
        fnStatusText = getText
        strStatusBase = getText()
        ShowStatusLine()
    End Sub

    ''' <summary>Builds the status texts again in the language just chosen.</summary>
    Private Sub RelocalizeStatusLine()
        If fnStatusText IsNot Nothing Then strStatusBase = fnStatusText()
        ShowStatusLine()
        ShowFilesLeft()
    End Sub

    ' ------------------------------------------------------------------ status line: text, percentage, files left
    ' The status text, the number of files still to do and the percentage each have their own
    ' field: "files left" just before the number of files in the list, the percentage after it.
    ' While the window is minimized the percentage is also shown in its title (task bar).
    Private strStatusBase As String = ""
    Private fnStatusText As Func(Of String)
    Private strStatusPercent As String = ""
    Private intFilesLeft As Integer = -1

    Private Sub ShowStatusLine()
        If stbPanel1.Text <> strStatusBase Then stbPanel1.Text = strStatusBase
    End Sub

    ''' <summary>The percentage field of the status bar (hidden when there is no percentage) and the title of the window.</summary>
    Private Sub ShowPercentField()
        If strStatusPercent <> "" Then
            Dim s As String = strStatusPercent & "%"
            If stbPercent.Text <> s Then stbPercent.Text = s
            stbPercent.Visible = True
        Else
            stbPercent.Visible = False
            stbPercent.Text = ""
        End If
        UpdateWindowTitle()
    End Sub

    ''' <summary>The title of the window: "MP3 Gain... 45%" while minimized and working (short, for the task bar).</summary>
    Private Sub UpdateWindowTitle()
        Dim s As String = AppTitle
        If Me.WindowState = FormWindowState.Minimized AndAlso strStatusPercent <> "" Then
            s = "MP3 Gain... " & strStatusPercent & "%"
        End If
        If Me.Text <> s Then Me.Text = s
    End Sub

    ''' <summary>Number of files still to do while the jobs run (-1 hides it).</summary>
    Private Sub SetFilesLeft(n As Integer)
        If n = intFilesLeft Then Exit Sub
        intFilesLeft = n
        ShowFilesLeft()
    End Sub

    ''' <summary>The "files left" field of the status bar, shown only while there are files to do.</summary>
    Private Sub ShowFilesLeft()
        If intFilesLeft > 0 Then
            Dim s As String = Replace(GetLocalString("frmMain.LCL_FILES_LEFT", "%%count%% file(s) left"), "%%count%%", CStr(intFilesLeft))
            If stbFilesLeft.Text <> s Then stbFilesLeft.Text = s
            stbFilesLeft.Visible = True
        Else
            stbFilesLeft.Visible = False
            stbFilesLeft.Text = ""
        End If
    End Sub

    ''' <summary>Removes the percentage (and the files left) from the status line and the tray tip, without the end-of-job beep.</summary>
    Private Sub ClearProgressStatus()
        blnPercentShown = False
        strStatusPercent = ""
        intFilesLeft = -1
        ShowStatusLine()
        ShowFilesLeft()
        ShowPercentField()
        modTrayToolTip(AppTitle)
    End Sub

    ''' <summary>Shows the percentage of the total progress bar on the status line (and in the tray tip).</summary>
    Private Sub ShowPercent(strPercent As String)
        blnPercentShown = True
        strStatusPercent = strPercent
        ShowPercentField()
        modTrayToolTip(AppTitle & " [" & strPercent & "%]")
    End Sub

    Private blnPercentShown As Boolean

    ''' <summary>prgTot.Value = prgTot.Value + n (kept inside the bar's range)</summary>
    Private Sub IncTot(n As Integer)
        prgTot.Value = Math.Max(prgTot.Minimum, Math.Min(prgTot.Maximum, prgTot.Value + n))
    End Sub

    ''' <summary>Common "start working" part of the VB6 routines.</summary>
    Private Sub BeginBusy()
        EnableJunk(False)
        Me.Cursor = Cursors.AppStarting
        cmdCancel.Enabled = True
        Me.AcceptButton = cmdCancel
    End Sub

    ''' <summary>Common "done working" part of the VB6 routines.</summary>
    Private Sub EndBusy()
        Me.AcceptButton = Nothing
        cmdCancel.Enabled = False
        Me.Cursor = Cursors.Default
        EnableJunk(True)
    End Sub

    ''' <summary>
    ''' VB6 "Unload Me" after a cancelled/finished job. The form is closed once no
    ''' job is running any more (a job can call another one, e.g. AlbumGain -> Album).
    ''' </summary>
    Private Sub UnloadMe()
        If Not IsHandleCreated Then Exit Sub
        BeginInvoke(New MethodInvoker(AddressOf DeferredClose))
    End Sub

    Private Sub DeferredClose()
        If blnCurrentlyProcessing Then Exit Sub ' the running job will call UnloadMe again
        blnForceClose = True
        Me.Close()
    End Sub

    Private Sub modTrayToolTip(strNewTip As String)
        ' NotifyIcon.Text is limited to 63 characters
        NotifyIcon1.Text = Strings.Left(strNewTip, 63)
    End Sub

    Private Function FormatTimeShow(lngTime As Long) As String
        Dim strOut As String
        strOut = Format(Int(lngTime / 3600), "0") & ":"
        strOut &= Format(Int((lngTime Mod 3600) / 60), "00") & ":"
        strOut &= Format(lngTime Mod 60, "00")
        Return strOut
    End Function

    Private Sub UpdateCaptionPercentage(strPercent As String)
        Try
            Dim sngEstimateTotal As Double
            Dim sngCurrentElapsed As Double

            If strPercent = "" Then
                ClearProgressStatus()
                If mnuBeep.Checked Then
                    Beep()
                End If
            Else
                If Not blnPercentShown Then
                    sngETCStart = CSng(DateAndTime.Timer)
                Else
                    sngCurrentElapsed = DateAndTime.Timer - sngETCStart
                    If sngCurrentElapsed < 0 Then ' we passed midnight since we started
                        sngCurrentElapsed += 86400 ' seconds in a 24-hour period
                    End If
                    If prgTot.Value > 0 Then
                        sngEstimateTotal = sngCurrentElapsed * (CDbl(prgTot.Maximum - prgTot.Minimum) / CDbl(prgTot.Value))
                        stbPanel2.Text = FormatTimeShow(CLng(sngEstimateTotal - sngCurrentElapsed))
                    End If
                End If

                ShowPercent(strPercent)
            End If
        Catch
        End Try
    End Sub

    Private Function PercentText() As String
        If prgTot.Maximum > 100 Then
            Return Format(CSng(prgTot.Value) * 100.0F / CSng(prgTot.Maximum), "0.0")
        Else
            Return CStr(CLng((prgTot.Value * 100) / prgTot.Maximum))
        End If
    End Function

    ''' <summary>The "If prgTot.Max > 100 Then UpdateCaptionPercentage ... Else ..." block of the VB6 code.</summary>
    Private Sub UpdateProgressCaption()
        UpdateCaptionPercentage(PercentText())
    End Sub

    ' ------------------------------------------------------------------ logs
    Private Sub LogErr(strErrMsg As String)
        NoteErrorForFinishingRow()
        Try
            If InStr(strErrMsg, "not a layer III file") > 0 Then
                strErrMsg = strErrMsg & vbCrLf & vbCrLf &
                    Replace(GetLocalString("frmMain.LCL_NO_CHECK", "If you think this is incorrect, you can try enabling the %%noLayerCheckOption%% option"),
                    "%%noLayerCheckOption%%",
                    DeMenufy(GetLocalString("frmMain.mnuReckless.Caption", "No check for Layer I or II")))
            End If

            If Not blnErrLog Then
                If MsgBox(strErrMsg & vbCrLf & vbCrLf &
                          GetLocalString("frmMain.LCL_ENTER_LOG", "Would you like to write these errors to a log file instead of seeing these pop-up messages?"),
                          MsgBoxStyle.DefaultButton2 Or MsgBoxStyle.YesNo Or MsgBoxStyle.Exclamation) = MsgBoxResult.Yes Then
                    ShowModal(frmLogs)
                End If
            End If

            If blnErrLog Then ' might have been modified since the last time we checked
                glErrCount += 1
                Try
                    File.AppendAllText(strErrLog, Now.ToString() & vbTab & strErrMsg & vbCrLf)
                Catch
                    MsgBox(Replace(GetLocalString("frmLogs.LCL_ERROR_LOG", "Can't open or modify Error log file %%filename%%"), "%%filename%%", strErrLog))
                    ShowLogsDialog()
                End Try
            End If
        Catch ex As Exception
            HandleError("LogErr", ex)
        End Try
    End Sub

    Private Sub LogChange(strFile As String, intChange As Integer)
        If Not blnChangeLog Then Exit Sub
        Try
            File.AppendAllText(strChangeLog, Now.ToString() & vbTab & strFile & vbTab & Format(CDbl(intChange) * 1.505, "0.0") & vbCrLf)
        Catch
            MsgBox(Replace(GetLocalString("frmLogs.LCL_CHANGE_LOG", "Can't open or modify Change log file %%filename%%"), "%%filename%%", strChangeLog))
            ShowLogsDialog()
        End Try
    End Sub

    Private Sub LogRadioAnalysis(strFile As String, lngCurrMaxAmp As Double, dblRadio As Double)
        If Not blnAnalysisLog Then Exit Sub
        Try
            File.AppendAllText(strAnalysisLog, Now.ToString() & vbTab & strFile & vbTab & "TrackdB: " &
                               Str(dblRadio) & vbTab & "MaxAmp: " & CStr(lngCurrMaxAmp) & vbCrLf)
        Catch
            MsgBox(Replace(GetLocalString("frmLogs.LCL_ANALYSIS_LOG", "Can't open or modify Analysis log file %%filename%%"), "%%filename%%", strAnalysisLog))
            ShowLogsDialog()
        End Try
    End Sub

    Private Sub LogAlbumAnalysis(strFile As String, dblAlbum As Double)
        If Not blnAnalysisLog Then Exit Sub
        Try
            File.AppendAllText(strAnalysisLog, Now.ToString() & vbTab & strFile & vbTab & "AlbumdB: " &
                               Str(dblAlbum) & vbCrLf)
        Catch
            MsgBox(Replace(GetLocalString("frmLogs.LCL_ANALYSIS_LOG", "Can't open or modify Analysis log file %%filename%%"), "%%filename%%", strAnalysisLog))
            ShowLogsDialog()
        End Try
    End Sub

    Private Sub ShowLogsDialog()
        Try
            ShowModal(frmLogs)
        Catch ex As Exception
            HandleError("mnuLogs_Click", ex)
        End Try
    End Sub

    Private Sub ShowBulkErrors()
        Dim strMsg As String = ""

        If glErrCount = 1 Then
            strMsg = Replace(GetLocalString("frmMain.LCL_SHOW_ONE_ERROR_COUNT", "%%COUNT%% error during processing."),
                             "%%COUNT%%", CStr(glErrCount))
        ElseIf glErrCount > 1 Then
            strMsg = Replace(GetLocalString("frmMain.LCL_SHOW_MANY_ERROR_COUNT", "%%COUNT%% errors during processing."),
                             "%%COUNT%%", CStr(glErrCount))
        End If

        If glErrCount > 0 Then
            If MsgBox(strMsg & vbCrLf & GetLocalString("frmMain.LCL_VIEW_LOG", "View Error Log?"),
                      MsgBoxStyle.Exclamation Or MsgBoxStyle.YesNo Or MsgBoxStyle.DefaultButton2) = MsgBoxResult.Yes Then
                If Not HyperJump(strErrLog) Then
                    MsgBox(Replace(GetLocalString("frmMain.LCL_CANT_VIEW_LOG", "Error trying to auto-open the log file %%filename%%. You will need to open the file from Windows Explorer instead."),
                                   "%%filename%%", strErrLog), MsgBoxStyle.Exclamation)
                End If
            End If
        End If
    End Sub

    ' ------------------------------------------------------------------ column layout
    Public Sub ResetColumnWidths()
        Dim sngV, sngC, sngRC, sngRG, sngMC, sngAV, sngAG, sngAC As Single
        Dim sngP, sngF, sngPF, sngTot, sngWidth, sngSqueeze As Single
        Dim sngFmt, sngBr, sngSr, sngPrg, sngNum As Single

        If lstvMain.Columns.Count <= lsNumber Then Exit Sub

        With lstvMain.Columns
            Select Case intPathFileStat
                Case PATHFILE
                    sngPF = TextWidth(.Item(0).Text) + FiveMM
                    sngP = 0
                    sngF = 0
                Case PATHSEPFILE
                    sngPF = 0
                    sngP = TextWidth(.Item("chPath").Text) + FiveMM
                    sngF = TextWidth(.Item("chFile").Text) + FiveMM
                Case FILEONLY
                    sngPF = 0
                    sngP = 0
                    sngF = TextWidth(.Item("chFile").Text) + FiveMM
            End Select

            sngV = TextWidth(.Item(lsVolume).Text) + FiveMM
            sngC = TextWidth(.Item(lsClip).Text) + FiveMM
            sngRG = TextWidth(.Item(lsRadioGain).Text) + FiveMM
            sngRC = TextWidth(.Item(lsRadioClip).Text) + FiveMM
            If mnuMaxAmp.Available Then
                sngMC = TextWidth(.Item(lsMaxNoClip).Text) + FiveMM
            Else
                sngMC = 0
            End If
            sngAV = TextWidth(.Item(lsAlbumVolume).Text) + FiveMM
            sngAG = TextWidth(.Item(lsAlbumGain).Text) + FiveMM
            sngAC = TextWidth(.Item(lsAlbumClip).Text) + FiveMM
            sngFmt = Math.Max(TextWidth(.Item(lsFormat).Text), TextWidth("FLAC 24-bit")) + FiveMM
            sngBr = Math.Max(TextWidth(.Item(lsBitrate).Text), TextWidth("320 kbps")) + FiveMM
            sngSr = Math.Max(TextWidth(.Item(lsSampleRate).Text), TextWidth(SampleRateText(192000))) + FiveMM
            sngPrg = Math.Max(TextWidth(.Item(lsProgress).Text), TextWidth("100%")) + 4 * FiveMM
            sngNum = Math.Max(TextWidth(.Item(lsNumber).Text), TextWidth(CStr(Math.Max(9999, lstvMain.Items.Count)))) + FiveMM

            sngTot = sngV + sngC + sngRG + sngRC + sngMC + sngAV + sngAG + sngAC + sngFmt + sngBr + sngSr + sngPrg + sngNum
            sngWidth = lstvMain.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2
            If sngWidth - sngTot < (sngPF + sngP + sngF) Then ' Need full "Path/File" showing...
                sngSqueeze = (sngWidth - (sngPF + sngP + sngF)) / sngTot ' This is how much we need to squeeze each column
                If sngSqueeze < 0 Then sngSqueeze = 0
                sngV *= sngSqueeze
                sngC *= sngSqueeze
                sngRG *= sngSqueeze
                sngRC *= sngSqueeze
                sngMC *= sngSqueeze
                sngAV *= sngSqueeze
                sngAG *= sngSqueeze
                sngAC *= sngSqueeze
                sngFmt *= sngSqueeze
                sngBr *= sngSqueeze
                sngSr *= sngSqueeze
                sngPrg *= sngSqueeze
                sngNum *= sngSqueeze
            Else ' expand Path/File to take up available space
                If sngPF > 0 Then
                    sngPF = sngWidth - sngTot
                ElseIf sngP > 0 Then
                    sngSqueeze = sngWidth - sngTot - sngP - sngF ' this is the extra space
                    If sngP > sngF Then
                        If sngSqueeze > sngP - sngF Then
                            sngSqueeze -= (sngP - sngF)
                            sngF = sngP + (sngSqueeze / 2.0F)
                            sngP += (sngSqueeze / 2.0F)
                        Else
                            sngF += sngSqueeze
                        End If
                    Else
                        If sngSqueeze > sngF - sngP Then
                            sngSqueeze -= (sngF - sngP)
                            sngP = sngF + (sngSqueeze / 2.0F)
                            sngF += (sngSqueeze / 2.0F)
                        Else
                            sngP += sngSqueeze
                        End If
                    End If
                Else
                    sngF = sngWidth - sngTot
                End If
            End If

            .Item(0).Width = CInt(sngPF)
            .Item("chPath").Width = CInt(sngP)
            .Item("chFile").Width = CInt(sngF)

            .Item(lsVolume).Width = CInt(sngV)
            .Item(lsClip).Width = CInt(sngC)
            .Item(lsRadioGain).Width = CInt(sngRG)
            .Item(lsRadioClip).Width = CInt(sngRC)
            .Item(lsMaxNoClip).Width = CInt(sngMC)
            .Item(lsAlbumVolume).Width = CInt(sngAV)
            .Item(lsAlbumGain).Width = CInt(sngAG)
            .Item(lsAlbumClip).Width = CInt(sngAC)

            .Item(lsMaxAmp).Width = 0
            .Item(lsFormat).Width = CInt(sngFmt)
            .Item(lsBitrate).Width = CInt(sngBr)
            .Item(lsSampleRate).Width = CInt(sngSr)
            .Item(lsProgress).Width = CInt(sngPrg)
            .Item(lsNumber).Width = CInt(sngNum)
        End With
    End Sub

    ''' <summary>Switches between "Path\File", "File only" and "Path &amp; File" columns.</summary>
    Private Function PathFileDisplay(intNewOrder As Integer) As Boolean
        Try
            If intNewOrder = intPathFileStat Then Return False

            Dim colPathFile As ColumnHeader = lstvMain.Columns("chPathFile")
            Dim colPath As ColumnHeader = lstvMain.Columns("chPath")
            Dim colFile As ColumnHeader = lstvMain.Columns("chFile")
            ' the width of the name columns shown now goes to the ones shown next
            Dim intWidth As Integer = colPathFile.Width + colPath.Width + colFile.Width
            colPathFile.Width = 0
            colPath.Width = 0
            colFile.Width = 0
            Select Case intNewOrder
                Case PATHFILE
                    colPathFile.Width = intWidth
                Case FILEONLY
                    colFile.Width = intWidth
                Case PATHSEPFILE
                    colFile.Width = intWidth \ 2
                    colPath.Width = intWidth - intWidth \ 2
            End Select

            intPathFileStat = intNewOrder
            ApplyColumnOrder()
            lstvMain.Refresh()
            Return True

        Catch ex As Exception
            HandleError("PathFileDisplay", ex)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Left-to-right order of the columns: #, Progress, the file name, its folder (as the
    ''' file display option says: "Path\File" is one column), Format, Bitrate, Sample Rate,
    ''' then the VB6 columns. The name columns not shown (width 0) go to the end.
    ''' </summary>
    Private Sub ApplyColumnOrder()
        Dim intPathFile As Integer = lstvMain.Columns("chPathFile").Index
        Dim intPath As Integer = lstvMain.Columns("chPath").Index
        Dim intFile As Integer = lstvMain.Columns("chFile").Index
        Dim order As New List(Of Integer) From {lsNumber, lsProgress}
        Select Case intPathFileStat
            Case PATHSEPFILE
                order.AddRange({intFile, intPath})
            Case FILEONLY
                order.Add(intFile)
            Case Else
                order.Add(intPathFile)
        End Select
        order.AddRange({lsFormat, lsBitrate, lsSampleRate, lsVolume, lsClip, lsRadioGain, lsRadioClip,
                        lsMaxNoClip, lsAlbumVolume, lsAlbumGain, lsAlbumClip, lsMaxAmp})
        ' then every column not placed yet (the hidden name columns)
        For Each ch As ColumnHeader In lstvMain.Columns
            If Not order.Contains(ch.Index) Then order.Add(ch.Index)
        Next
        For i As Integer = 0 To order.Count - 1
            lstvMain.Columns(order(i)).DisplayIndex = i
        Next i
    End Sub

    ' ------------------------------------------------------------------ localized layout
    ''' <summary>
    ''' Re-arranges the controls whose captions change size with the language
    ''' (the VB6 code did this with diff2/diff3/diffProg in Form_Load and mnuLanguage_Click).
    ''' </summary>
    Private Sub ApplyLocalizedLayout()
        Dim gap As Integer = LogicalToDeviceUnits(3)

        ' "Target Normal Volume: [89.0] dB (default 89.0)"
        txtTarget.Left = Label2.Right + gap
        Label3.Left = txtTarget.Right + gap

        ' "Files at the same time: [n] (max n)" next to the volume
        lblParallel.Left = Label3.Right + LogicalToDeviceUnits(16)
        nudParallel.Left = lblParallel.Right + gap
        nudParallel.Top = txtTarget.Top + (txtTarget.Height - nudParallel.Height) \ 2
        lblParallelMax.Left = nudParallel.Right + gap

        ' "[x] Auto-scroll  [x] Remove completed from list  [x] Clean up names" after "(max n)"
        Dim gapBig As Integer = LogicalToDeviceUnits(12)
        Dim ctlLast As Control = lblParallelMax
        For Each chk As CheckBox In New CheckBox() {chkAutoScroll, chkRemoveDone, chkCleanNames}
            If chk Is Nothing Then Continue For
            chk.Left = ctlLast.Right + gapBig
            chk.Top = txtTarget.Top + (txtTarget.Height - chk.Height) \ 2
            ctlLast = chk
        Next
        Frame2.Width = ctlLast.Right + LogicalToDeviceUnits(12)

        ' "Conversion: [format] [quality] [x] New folder: [folder] [...] [ffmpeg...]" under the volume
        cboFormat.Left = lblConvert.Right + gap
        cboQuality.Left = cboFormat.Right + gap
        cboSampleRate.Left = cboQuality.Right + gap
        chkNewFolder.Left = cboSampleRate.Right + gapBig
        txtFolder.Left = chkNewFolder.Right + gap
        cmdFolderBrowse.Left = txtFolder.Right + gap
        cmdFfmpeg.Left = cmdFolderBrowse.Right + gapBig
        For Each c As Control In New Control() {cboFormat, cboQuality, cboSampleRate, txtFolder, cmdFolderBrowse, cmdFfmpeg}
            c.Top = txtTarget.Top + (txtTarget.Height - c.Height) \ 2
        Next
        chkNewFolder.Top = txtTarget.Top + (txtTarget.Height - chkNewFolder.Height) \ 2
        Frame3.Width = cmdFfmpeg.Right + LogicalToDeviceUnits(12)

        ' total progress bar and its label (the file progress is drawn in the list rows)
        Dim margin As Integer = LogicalToDeviceUnits(8)
        Dim intBarLeft As Integer = margin + lblTotProg.Width + LogicalToDeviceUnits(6)
        Dim intBarRight As Integer = lstvMain.Right
        prgTot.Left = intBarLeft
        prgTot.Width = Math.Max(10, intBarRight - intBarLeft)
        lblTotProg.Left = intBarLeft - LogicalToDeviceUnits(4) - lblTotProg.Width

        PositionNoUndo()
    End Sub

    Private Sub PositionNoUndo()
        lblNoUndo.Left = lstvMain.Right - lblNoUndo.Width
        lblNoUndo.Top = lstvMain.Top - lblNoUndo.Height - LogicalToDeviceUnits(4)
    End Sub

    Private Sub CopyPopupCaptions()
        mPopExit.Text = mnuExit.Text
        mnuPopupRadio.Text = mnuRadio.Text
        mnuPopupAlbum.Text = mnuAlbum.Text
        mnuPopupMaxAmp.Text = mnuMaxAmp.Text
        mnuPopupClearAnalysis.Text = mnuClearAnalysis.Text
        mnuPopupRadioGain.Text = mnuRadioGain.Text
        mnuPopupAlbumGain.Text = mnuAlbumGain.Text
        mnuPopupConstantGain.Text = mnuConstantGain.Text
        mnuPopupMaxNoclipGain.Text = mnuMaxNoClipGain.Text
        mnuPopupGroupNoclip.Text = mnuGroupNoClip.Text
        mnuPopupRemoveTags.Text = mnuDeleteTags.Text
        mnuPopupUndoGain.Text = mnuUndoGain.Text
    End Sub

    Private Sub LocalizeToolbarTexts(blnUseOriginals As Boolean)
        If Not blnUseOriginals Then
            strOrgButtonTip(1) = tbAnalysis.ToolTipText
            strOrgButtonTip(2) = tbGain.ToolTipText
            strOrgButtonTip(4) = tbAddFiles.ToolTipText
            strOrgButtonTip(5) = tbAddFolder.ToolTipText
            strOrgButtonTip(7) = tbClearFiles.ToolTipText
            strOrgButtonTip(8) = tbClearAll.ToolTipText
            strOrgButtonMenu(1) = tbmRadioAnalysis.Text
            strOrgButtonMenu(2) = tbmAlbumAnalysis.Text
            strOrgButtonMenu(3) = tbmClearAnalysis.Text
            strOrgButtonMenu(4) = tbmRadioGain.Text
            strOrgButtonMenu(5) = tbmAlbumGain.Text
            strOrgButtonMenu(6) = tbmConstantGain.Text
        End If

        tbAnalysis.ToolTipText = GetLocalString("frmMain.Button1.ToolTipText", strOrgButtonTip(1))
        tbmRadioAnalysis.Text = GetLocalString("frmMain.Button1Menu1.Text", strOrgButtonMenu(1))
        tbmAlbumAnalysis.Text = GetLocalString("frmMain.Button1Menu2.Text", strOrgButtonMenu(2))
        tbmClearAnalysis.Text = GetLocalString("frmMain.Button1Menu4.Text", strOrgButtonMenu(3))

        ' the Gain button only chooses the gain; Start applies it
        tbGain.ToolTipText = GetLocalString("frmMain.LCL_TIP_GAIN_MODE", "Choose the gain that Start applies: Track, Album or Constant")
        tbmRadioGain.Text = GetLocalString("frmMain.Button2Menu1.Text", strOrgButtonMenu(4))
        tbmAlbumGain.Text = GetLocalString("frmMain.Button2Menu2.Text", strOrgButtonMenu(5))
        tbmConstantGain.Text = GetLocalString("frmMain.Button2Menu3.Text", strOrgButtonMenu(6))

        tbAddFiles.ToolTipText = GetLocalString("frmMain.Button4.ToolTipText", strOrgButtonTip(4))
        tbAddFolder.ToolTipText = GetLocalString("frmMain.Button5.ToolTipText", strOrgButtonTip(5))
        tbClearFiles.ToolTipText = GetLocalString("frmMain.Button7.ToolTipText", strOrgButtonTip(7))
        tbClearAll.ToolTipText = GetLocalString("frmMain.Button8.ToolTipText", strOrgButtonTip(8))
    End Sub

    Private Sub SetColumnHeaderTexts()
        lstvMain.Columns(0).Text = GetLocalString("frmMain.LCL_COLUMN_PATH_FILE", "Path\File")
        lstvMain.Columns(1).Text = GetLocalString("frmMain.LCL_COLUMN_VOLUME", "Volume")
        lstvMain.Columns(2).Text = GetLocalString("frmMain.LCL_COLUMN_CLIPPING", "clipping")
        lstvMain.Columns(3).Text = GetLocalString("frmMain.LCL_COLUMN_RADIO_GAIN", "Track Gain")
        lstvMain.Columns(4).Text = GetLocalString("frmMain.LCL_COLUMN_RADIO_CLIP", "clip(Track)")
        lstvMain.Columns(5).Text = GetLocalString("frmMain.LCL_COLUMN_MAXIMUM_NOCLIP", "Max Noclip Gain")
        lstvMain.Columns(6).Text = GetLocalString("frmMain.LCL_COLUMN_ALBUM_VOLUME", "Album Volume")
        lstvMain.Columns(7).Text = GetLocalString("frmMain.LCL_COLUMN_ALBUM_GAIN", "Album Gain")
        lstvMain.Columns(8).Text = GetLocalString("frmMain.LCL_COLUMN_ALBUM_CLIP", "clip(Album)")
        lstvMain.Columns(9).Text = GetLocalString("frmMain.LCL_COLUMN_PATH", "Path")
        lstvMain.Columns(10).Text = GetLocalString("frmMain.LCL_COLUMN_FILE", "File")
        lstvMain.Columns(11).Text = GetLocalString("frmMain.LCL_COLUMN_MAXIMUM_AMPLITUDE", "Curr Max Amp")
        lstvMain.Columns(lsFormat).Text = GetLocalString("frmMain.LCL_COLUMN_FORMAT", "Format")
        lstvMain.Columns(lsBitrate).Text = GetLocalString("frmMain.LCL_COLUMN_BITRATE", "Bitrate")
        lstvMain.Columns(lsSampleRate).Text = GetLocalString("frmMain.LCL_COLUMN_SAMPLE_RATE", "Sample Rate")
        lstvMain.Columns(lsProgress).Text = GetLocalString("frmMain.LCL_COLUMN_PROGRESS", "Progress")
        lstvMain.Columns(lsNumber).Text = GetLocalString("frmMain.LCL_COLUMN_NUMBER", "#")
    End Sub

    ''' <summary>Shows/hides the "Maximizing" menu items (also used by frmOptions).</summary>
    Public Sub SetMaximizingFeatures(blnVisible As Boolean)
        mnuMaxAmp.Available = blnVisible
        mnuSep2.Available = blnVisible
        mnuMaxNoClipGain.Available = blnVisible
        mnuGroupNoClip.Available = blnVisible
        mnuSep11.Available = blnVisible
        For Each kv As KeyValuePair(Of ToolStripMenuItem, Keys) In maximizingShortcuts
            kv.Key.ShortcutKeys = If(blnVisible, kv.Value, Keys.None)
        Next
    End Sub

    Public ReadOnly Property MaximizingFeatures As Boolean
        Get
            Return mnuMaxAmp.Available
        End Get
    End Property

    ''' <summary>Used by frmOptions ("Do not show file progress").</summary>
    Public Sub SetShowFileStatus(blnShow As Boolean)
        blnShowFileStatus = blnShow
    End Sub

    ' ------------------------------------------------------------------ language menu
    ''' <summary>Adds an entry to the Language menu (VB6: Load frmMain.mnuLanguage(i)).</summary>
    Public Sub AddLanguageMenuItem(strCaption As String, strFileName As String)
        Dim idx As Integer = mnuLanguages.Count
        Dim item As New ToolStripMenuItem(strCaption)
        item.Name = LanguageItemName
        item.Tag = strFileName
        AddHandler item.Click, Sub(s As Object, e As EventArgs) LanguageClicked(idx)
        mnuLanguageList.DropDownItems.Add(item)
        mnuLanguages.Add(item)
    End Sub

    Private Sub mnuLanguage_Click(sender As Object, e As EventArgs) Handles mnuLanguage.Click
        LanguageClicked(0)
    End Sub

    Private Sub LanguageClicked(Index As Integer)
        Try
            If Index = intCurLanguage Then Exit Sub

            If Not ReloadLocalization(Me, Index, strAppPath & CStr(mnuLanguages(Index).Tag)) Then Index = 0

            mnuLanguages(intCurLanguage).Checked = False
            mnuLanguages(Index).Checked = True
            intCurLanguage = Index

            strCurLanguageFileName = UCase(CStr(mnuLanguages(Index).Tag))

            ' re-create the dialogs that are kept loaded, so they get the new captions
            For Each f As Form In New Form() {frmLogs, frmReadOnly, frmOptions, frmGetGain}
                f.Dispose()
            Next
            PreloadDialogs()

            ' First, reset to English in case there are captions which were translated
            ' in previous language, but not in this one
            For Each o As Object In CaptionObjects(Me, New ToolStrip() {mnuPopup, mPopupSys})
                Dim strName As String = CaptionName(o)
                Dim strOrig As String = Nothing
                If strName <> LanguageItemName AndAlso mcollOriginalCaptions.TryGetValue(strName, strOrig) Then
                    SetCaption(o, strOrig)
                End If
            Next

            fillCaptions(Me, mnuPopup, mPopupSys)
            CopyPopupCaptions()

            strClipYes = GetLocalString("frmMain.LCL_CLIP_YES", "Y")
            strClipMaybe = GetLocalString("frmMain.LCL_CLIP_MAYBE", "???")

            LocalizeToolbarTexts(True)
            LocalizeThemeTexts()
            ToolBarResize()
            RelocalizeStatusLine()
            LocalizeUpdateTexts()

            Label3.Text = "dB  " & Replace(GetLocalString("frmMain.LCL_TARGET_DB", "(default %%defaultTarget%%)"), "%%defaultTarget%%", Format(DEFAULTTARGET, "0.0"))
            lblParallelMax.Text = ParallelMaxText()
            ApplyLocalizedLayout()

            SetColumnHeaderTexts()
            ResetColumnWidths()

            SetTarget(DEFAULTTARGET + dblGainAdjust) ' The simplest way to refresh the analysis results in the file list

        Catch ex As Exception
            HandleError("mnuLanguage_Click", ex)
        End Try
    End Sub

    ''' <summary>
    ''' VB6 "Load frmGetGain / frmOptions / frmReadOnly / frmLogs": creates the
    ''' default instances now, so they are localized before first use.
    ''' </summary>
    Private Sub PreloadDialogs()
        Dim forms() As Form = {frmGetGain, frmOptions, frmReadOnly, frmLogs}
        For Each f As Form In forms
            f.Owner = Nothing
        Next
    End Sub

    ' ------------------------------------------------------------------ start-up
    Private Sub frmMain_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            Dim lngRetVal As Integer
            Dim intVer As Integer
            Dim intVerLen As Integer
            Dim sBlah As String = ""
            Dim blnBackEndOK As Boolean
            Dim dblTarget As Double

            blnHaveUnicode = True
            blnAddingUndoSpace = False

            FiveMM = CSng(4.0 / 25.4 * Me.DeviceDpi)

            strAppPath = AppContext.BaseDirectory
            If Strings.Right(strAppPath, 1) <> "\" Then strAppPath &= "\"
            strAppDrive = GetDrivePartThing(strAppPath)

            strHelpFile = strAppPath & "MP3Gain.chm"

            Dim ico As Icon = LoadAppIcon()
            If ico IsNot Nothing Then
                Me.Icon = ico
                NotifyIcon1.Icon = ico
            End If

            ' remember the English captions (needed when switching languages)
            For Each o As Object In CaptionObjects(Me, New ToolStrip() {mnuPopup, mPopupSys})
                Dim strName As String = CaptionName(o)
                If Not String.IsNullOrEmpty(strName) AndAlso Not mcollOriginalCaptions.ContainsKey(strName) Then
                    mcollOriginalCaptions.Add(strName, GetCaption(o))
                End If
            Next

            ' nothing saved yet (first start): English, the original language of the program
            strCurLanguageFileName = RegGet("LanguageFile", "ORIGINAL")
            If strCurLanguageFileName = "" Then strCurLanguageFileName = "ORIGINAL"
            LoadLocalization(Me, strCurLanguageFileName)

            strCurLanguageFileName = UCase(CStr(mnuLanguages(intCurLanguage).Tag))

            blnBackEndOK = False
            blnHaveAACGain = False

            lngRetVal = GetCommandOutput(sBlah, BackEnd & " /v", strAppPath, False, True, False)

            If LCase(Strings.Left(sBlah, 7)) = "aacgain" Then
                blnHaveAACGain = True
            End If

            intVer = InStr(LCase(sBlah), "version")
            If intVer > 0 Then
                intVerLen = Len(Mid(sBlah, intVer + 8)) - 2
                If intVerLen > 0 Then
                    blnBackEndOK = True
                End If
            End If
            If Not blnBackEndOK Then
                MsgBox(Replace(GetLocalString("frmMain.LCL_NO_BACK_END_1", "%%BACKENDFILE%% NOT FOUND. You will not be able to analyze or change your mp3 files."), "%%BACKENDFILE%%", strAppPath & "mp3gain.exe") &
                       vbCrLf & vbCrLf &
                       GetLocalString("frmMain.LCL_NO_BACK_END_2", "If you copied or moved MP3GainConvert.exe to this new folder, then either re-copy MP3GainConvert.exe into this new folder as a shortcut to the old folder, or move mp3gain.exe into this new folder."))
            End If

            fillCaptions(Me, mnuPopup, mPopupSys)
            CopyPopupCaptions()

            strClipYes = GetLocalString("frmMain.LCL_CLIP_YES", "Y")
            strClipMaybe = GetLocalString("frmMain.LCL_CLIP_MAYBE", "???")

            LocalizeToolbarTexts(False)

            blnRecklessWarning = True
            blnMaxAmpOnly = False
            blnTargetIsChanging = False

            lsVolume = 1
            lsClip = 2
            lsRadioGain = 3
            lsRadioClip = 4
            lsMaxNoClip = 5
            lsAlbumVolume = 6
            lsAlbumGain = 7
            lsAlbumClip = 8
            glPath = 9
            glFile = 10
            lsMaxAmp = 11

            blnTargetIsChanging = True
            txtTarget.Text = FormatTarget(DEFAULTTARGET)
            blnTargetIsChanging = False
            Label3.Text = "dB  " & Replace(GetLocalString("frmMain.LCL_TARGET_DB", "(default %%defaultTarget%%)"), "%%defaultTarget%%", Format(DEFAULTTARGET, "0.0"))
            lblParallelMax.Text = ParallelMaxText()

            ' ---- settings (same registry location as the VB6 version)
            blnResetWarn = RegBool("ResetWarn", True)
            blnUseTempFiles = RegBool("UseTempFiles", True)
            blnReencode = RegBool("Reencode", False)
            blnApplyGain = RegBool("ApplyGain", True)
            blnAutoScroll = RegBool("AutoScroll", True)
            blnRemoveDone = RegBool("RemoveProcessedFiles", False)
            blnCleanNames = RegBool("CleanFileNames", False)
            strFfmpegPath = RegGet("FfmpegPath", "")
            blnReencodeVBR = RegBool("ReencodeVBR", False)
            intReencodeBitrate = CInt(RegNum("ReencodeBitrate", 192))
            If Array.IndexOf(ReencodeBitrates, intReencodeBitrate) < 0 Then intReencodeBitrate = 192
            intReencodeVbrQuality = Math.Max(0, Math.Min(9, CInt(RegNum("ReencodeVbrQuality", 2))))
            intReencodeFormat = Math.Max(0, Math.Min(OutputFormats.Length - 1, CInt(RegNum("ReencodeFormat", FMT_MP3))))
            intReencodeSampleRate = CInt(RegNum("ReencodeSampleRate", 0))
            If Array.IndexOf(AllSampleRates, intReencodeSampleRate) < 0 Then intReencodeSampleRate = 0
            For i As Integer = 1 To OutputFormats.Length - 1
                intFormatQuality(i) = CInt(RegNum("ReencodeQuality" & OutputFormats(i).Name, -1))
            Next
            blnReencodeToFolder = RegBool("ReencodeToFolder", False)
            strReencodeFolder = RegGet("ReencodeFolder", "")
            mnuReckless.Checked = RegBool("NoLayerCheck", False)
            blnRecklessWarning = RegBool("NoLayerCheckWarning", True)
            strSaveLogsPath = RegGet("SaveLogsPath", strAppPath)
            strSaveLogsFile = RegGet("SaveLogsFile", "")
            strAddFolderPath = RegGet("AddFolderPath", "")
            strAddFilesPath = RegGet("AddFilesPath", "")
            lngThreadPriority = CInt(RegNum("ThreadPriority", IDLE_PRIORITY_CLASS))
            intParallelJobs = ClampParallelJobs(CInt(RegNum("ParallelJobs", MaxParallelJobs)))
            InitParallelControls()
            InitConvertToolbar()
            InitUpdates()
            InitTheme()
            dblTarget = Val(RegGet("NormalTarget", CStr(DEFAULTTARGET)))
            If dblTarget < TargetMin OrElse dblTarget > TargetMax Then dblTarget = DEFAULTTARGET
            dblTarget = Math.Round(dblTarget, 1)
            blnTargetIsChanging = True
            txtTarget.Text = FormatTarget(dblTarget)
            blnTargetIsChanging = False
            dblGainAdjust = dblTarget - DEFAULTTARGET

            mnuAlwaysTop.Checked = RegBool("AlwaysOnTop", False)
            Me.TopMost = mnuAlwaysTop.Checked

            SetMaximizingFeatures(RegBool("MaximizingFeatures", False))

            mnuAddSubs.Checked = RegBool("AddSubFolders", True)
            mnuKeepTime.Checked = RegBool("PreserveFileDate", False)
            mnuSelectedFiles.Checked = RegBool("WorkOnSelectedFiles", False)
            mnuSysTray.Checked = RegBool("TrayMinimize", False)
            mnuBeep.Checked = RegBool("BeepWhenFinished", False)

            blnSkipTagsWarn = RegBool("SkipTagsWarning", True)
            mnuSkipTags.Checked = RegBool("IgnoreTags", False)
            WarnSkipTags(mnuSkipTags.Checked)

            mnuReCalcTags.Checked = RegBool("ReCalculateTags", False)
            mnuSkipTagsWhileAdding.Checked = RegBool("SkipTagsWhileAdding", False)

            mnuDontAddClipping.Checked = RegBool("TrackNoClip", False)

            intAnalysisMode = CInt(RegNum("AnalysisMode", 1))
            Select Case intAnalysisMode
                Case 2
                    tbmAlbumAnalysis.Available = False
                    tbmRadioAnalysis.Available = True
                Case Else
                    intAnalysisMode = 1
                    tbmAlbumAnalysis.Available = True
                    tbmRadioAnalysis.Available = False
            End Select

            intGainMode = CInt(RegNum("GainMode", 1))
            Select Case intGainMode
                Case 2
                    tbmRadioGain.Available = True
                    tbmAlbumGain.Available = False
                    tbmConstantGain.Available = True
                Case 3
                    tbmRadioGain.Available = True
                    tbmAlbumGain.Available = True
                    tbmConstantGain.Available = False
                Case Else
                    intGainMode = 1
                    tbmRadioGain.Available = False
                    tbmAlbumGain.Available = True
                    tbmConstantGain.Available = True
            End Select

            strErrLog = RegGet("ErrLog", strAppPath & AppExeName & "Errors.log")
            blnErrLog = (strErrLog <> "")
            strChangeLog = RegGet("ChangeLog", strAppPath & AppExeName & "Changes.log")
            blnChangeLog = (strChangeLog <> "")
            strAnalysisLog = RegGet("AnalysisLog", "")
            blnAnalysisLog = (strAnalysisLog <> "")

            intToolBarSize = CInt(RegNum("ToolbarSize", 3))
            If intToolBarSize < 0 OrElse intToolBarSize > 3 Then intToolBarSize = 3

            blnStereoWarning = RegBool("StereoWarning", True)

            SetShowFileStatus(RegBool("ShowFileProgress", True))

            ' ---- window size (stored in twips, like the VB6 version)
            Dim sngFormWidth As Double = RegNum("FormWidth", -1)
            Dim sngFormHeight As Double = RegNum("FormHeight", -1)
            If sngFormWidth > 0 Then Me.Width = Math.Max(Me.MinimumSize.Width, TwipsToPx(sngFormWidth))
            If sngFormHeight > 0 Then Me.Height = Math.Max(Me.MinimumSize.Height, TwipsToPx(sngFormHeight))
            If CInt(RegNum("WindowState", 0)) = FormWindowState.Maximized Then
                Me.WindowState = FormWindowState.Maximized
            End If

            intPathFileStat = PATHFILE

            blnExitWhenDone = False

            PreloadDialogs()


            ' ---- list columns
            lstvMain.Columns.Add("chPathFile", GetLocalString("frmMain.LCL_COLUMN_PATH_FILE", "Path\File"))
            lstvMain.Columns.Add("chVolume", GetLocalString("frmMain.LCL_COLUMN_VOLUME", "Volume")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chClip", GetLocalString("frmMain.LCL_COLUMN_CLIPPING", "clipping")).TextAlign = HorizontalAlignment.Center
            lstvMain.Columns.Add("chRadioGain", GetLocalString("frmMain.LCL_COLUMN_RADIO_GAIN", "Track Gain")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chRadioClip", GetLocalString("frmMain.LCL_COLUMN_RADIO_CLIP", "clip(Track)")).TextAlign = HorizontalAlignment.Center
            lstvMain.Columns.Add("chMaxNoClip", GetLocalString("frmMain.LCL_COLUMN_MAXIMUM_NOCLIP", "Max Noclip Gain")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chAlbumVolume", GetLocalString("frmMain.LCL_COLUMN_ALBUM_VOLUME", "Album Volume")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chAlbumGain", GetLocalString("frmMain.LCL_COLUMN_ALBUM_GAIN", "Album Gain")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chAlbumClip", GetLocalString("frmMain.LCL_COLUMN_ALBUM_CLIP", "clip(Album)")).TextAlign = HorizontalAlignment.Center
            lstvMain.Columns.Add("chPath", GetLocalString("frmMain.LCL_COLUMN_PATH", "Path"))
            lstvMain.Columns.Add("chFile", GetLocalString("frmMain.LCL_COLUMN_FILE", "File"))
            lstvMain.Columns.Add("chMaxAmp", GetLocalString("frmMain.LCL_COLUMN_MAXIMUM_AMPLITUDE", "Curr Max Amp")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chFormat", GetLocalString("frmMain.LCL_COLUMN_FORMAT", "Format"))
            lstvMain.Columns.Add("chBitrate", GetLocalString("frmMain.LCL_COLUMN_BITRATE", "Bitrate")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chProgress", GetLocalString("frmMain.LCL_COLUMN_PROGRESS", "Progress")).TextAlign = HorizontalAlignment.Center
            lstvMain.Columns.Add("chSampleRate", GetLocalString("frmMain.LCL_COLUMN_SAMPLE_RATE", "Sample Rate")).TextAlign = HorizontalAlignment.Right
            lstvMain.Columns.Add("chNumber", GetLocalString("frmMain.LCL_COLUMN_NUMBER", "#")).TextAlign = HorizontalAlignment.Right
            lstvMain.NumberColumn = lsNumber
            ' the number each file got when it entered the list (it stays with the file when sorting)
            lstvMain.NumberOf = Function(it As ListViewItem) If(TypeOf it Is Mp3ListItem, DirectCast(it, Mp3ListItem).ListNumber, it.Index + 1)
            ' #, Progress, File, Path, Format, Bitrate, Sample Rate, then the VB6 columns
            ApplyColumnOrder()

            Select Case CInt(RegNum("PathFileDisplay", PATHFILE))
                Case PATHSEPFILE
                    If PathFileDisplay(PATHSEPFILE) Then
                        mnuPathWithFile.Checked = False
                        mnuFileOnly.Checked = False
                        mnuPathSepFile.Checked = True
                    End If
                Case FILEONLY
                    If PathFileDisplay(FILEONLY) Then
                        mnuPathWithFile.Checked = False
                        mnuPathSepFile.Checked = False
                        mnuFileOnly.Checked = True
                    End If
            End Select

            ToolBarResize()
            ApplyLocalizedLayout()

            ResetColumnWidths() ' For default

            ' widths saved before the Format/Bitrate/Progress columns existed would hide
            ' them on the right: then the default widths are kept
            ' widths that are all 0 (saved while the list was broken) would hide every column: defaults then
            Dim blnAnyWidth As Boolean = False
            For i As Integer = 1 To lstvMain.Columns.Count
                If RegNum("Column" & Format(i, "00"), -1) > 0 Then blnAnyWidth = True
            Next i
            If blnAnyWidth AndAlso RegNum("Column" & Format(lstvMain.Columns.Count, "00"), -1) >= 0 Then
                For i As Integer = 1 To lstvMain.Columns.Count
                    Dim strKey As String = "Column" & Format(i, "00")
                    Dim dblColWidth As Double = RegNum(strKey, -1)
                    If dblColWidth >= 0 Then
                        lstvMain.Columns(i - 1).Width = TwipsToPx(dblColWidth)
                    End If
                Next i
            End If

            stbPanel3.Width = CInt(TextWidth("99999") + FiveMM)
            stbPanel2.Width = CInt(TextWidth("00:00:00") + FiveMM)
            stbPanel2.Visible = False
            stbPercent.Width = CInt(TextWidth("100%") + FiveMM)

            sortColumn = 0
            sOrder = False
            blnAutoSort = True
            lstvMain.SortColumn = sortColumn
            lstvMain.SortDescending = sOrder

            blnFirstLoad = True
            sngShowAddedFilesTimer = CSng(DateAndTime.Timer)
            blnInitDone = True

        Catch ex As Exception
            HandleError("Form_Load", ex)
            blnForceClose = True
            BeginInvoke(New MethodInvoker(AddressOf Close))
        End Try
    End Sub

    ''' <summary>Keeps the window on the screen; done while it is still hidden, so it never jumps after appearing.</summary>
    Protected Overrides Sub OnBeforeReveal()
        If Me.WindowState = FormWindowState.Normal Then
            Dim wa As Rectangle = Screen.FromControl(Me).WorkingArea
            If Me.Right > wa.Right Then Me.Left = Math.Max(wa.Left, wa.Right - Me.Width)
            If Me.Bottom > wa.Bottom Then Me.Top = Math.Max(wa.Top, wa.Bottom - Me.Height)
        End If
    End Sub

    Private Sub frmMain_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        If Not blnFirstLoad Then Exit Sub
        blnFirstLoad = False

        Try
            Me.Text = AppTitle
            modTrayToolTip(Me.Text)

            ' files given on the command line (or dropped on the program icon)
            Dim args() As String = Environment.GetCommandLineArgs().Skip(1).ToArray()
            If args.Length > 0 Then
                StartupParseCommand(args)
            End If

            ' a new version on GitHub? (in the background; the user is asked only if there is one)
            CheckForUpdates(False)
        Catch ex As Exception
            HandleError("Form_Activate", ex)
        End Try
    End Sub

    Private Sub StartupParseCommand(arrFiles() As String)
        Try
            Dim strCurPath As String = Directory.GetCurrentDirectory()
            If Strings.Right(strCurPath, 1) <> "\" Then strCurPath &= "\"
            Dim strCurDrive As String = GetDrivePartThing(strCurPath)

            RunAdding(Sub() AddListOfFiles(arrFiles, strCurDrive, strCurPath), "StartupParseCommand")
        Catch
            ' (the VB6 version ignored errors here too)
        End Try
    End Sub

    ' ------------------------------------------------------------------ shut-down
    Private Sub frmMain_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        Try
            If e.CloseReason = CloseReason.UserClosing AndAlso Not blnForceClose Then
                If blnCurrentlyProcessing Then
                    blnCancel = True
                    blnExitWhenDone = True
                    e.Cancel = True
                    SetStatus(GetLocalString("frmMain.LCL_EXITING", "Exiting..."))
                End If
            End If
        Catch ex As Exception
            HandleError("Form_QueryUnload", ex)
        End Try
    End Sub

    Private Sub frmMain_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        Try
            NotifyIcon1.Visible = False

            RegSave("LanguageFile", strCurLanguageFileName)

            If Me.WindowState <> FormWindowState.Minimized Then
                Dim rc As Rectangle = If(Me.WindowState = FormWindowState.Normal, Me.Bounds, Me.RestoreBounds)
                RegSave("FormHeight", PxToTwips(rc.Height))
                RegSave("FormWidth", PxToTwips(rc.Width))
                RegSave("WindowState", CInt(Me.WindowState))
            End If
            RegSave("SaveLogsPath", strSaveLogsPath)
            RegSave("SaveLogsFile", strSaveLogsFile)
            RegSave("AddFolderPath", strAddFolderPath)
            RegSave("AddFilesPath", strAddFilesPath)
            RegSave("ThreadPriority", lngThreadPriority)
            RegSave("ParallelJobs", intParallelJobs)
            RegSave("NormalTarget", (DEFAULTTARGET + dblGainAdjust).ToString("0.0", Globalization.CultureInfo.InvariantCulture))
            RegSave("AlwaysOnTop", mnuAlwaysTop.Checked)
            RegSave("EachFolderIsAlbum", mnuEachAlbum.Checked)
            RegSave("AddSubFolders", mnuAddSubs.Checked)
            RegSave("PreserveFileDate", mnuKeepTime.Checked)
            RegSave("ToolbarSize", intToolBarSize)
            RegSave("AnalysisMode", intAnalysisMode)
            RegSave("GainMode", intGainMode)
            RegSave("WorkOnSelectedFiles", mnuSelectedFiles.Checked)
            RegSave("NoLayerCheck", mnuReckless.Checked)
            RegSave("NoLayerCheckWarning", blnRecklessWarning)
            RegSave("TrayMinimize", mnuSysTray.Checked)
            RegSave("BeepWhenFinished", mnuBeep.Checked)

            RegSave("MaximizingFeatures", mnuMaxAmp.Available)

            RegSave("ErrLog", strErrLog)
            RegSave("ChangeLog", strChangeLog)
            RegSave("AnalysisLog", strAnalysisLog)
            RegSave("PathFileDisplay", intPathFileStat)

            RegSave("StereoWarning", blnStereoWarning)
            RegSave("UseTempFiles", blnUseTempFiles)
            RegSave("Reencode", blnReencode)
            RegSave("ApplyGain", blnApplyGain)
            RegSave("AutoScroll", blnAutoScroll)
            RegSave("RemoveProcessedFiles", blnRemoveDone)
            RegSave("CleanFileNames", blnCleanNames)
            RegSave("FfmpegPath", strFfmpegPath)
            RegSave("ReencodeVBR", blnReencodeVBR)
            RegSave("ReencodeBitrate", intReencodeBitrate)
            RegSave("ReencodeVbrQuality", intReencodeVbrQuality)
            RegSave("ReencodeFormat", intReencodeFormat)
            RegSave("ReencodeSampleRate", intReencodeSampleRate)
            For i As Integer = 1 To OutputFormats.Length - 1
                RegSave("ReencodeQuality" & OutputFormats(i).Name, intFormatQuality(i))
            Next
            RegSave("ReencodeToFolder", blnReencodeToFolder)
            RegSave("ReencodeFolder", strReencodeFolder)
            RegSave("ShowFileProgress", blnShowFileStatus)
            RegSave("ResetWarn", blnResetWarn)

            RegSave("IgnoreTags", mnuSkipTags.Checked)
            RegSave("ReCalculateTags", mnuReCalcTags.Checked)
            RegSave("SkipTagsWhileAdding", mnuSkipTagsWhileAdding.Checked)

            RegSave("TrackNoClip", mnuDontAddClipping.Checked)

            RegSave("SkipTagsWarning", blnSkipTagsWarn)

            ' (never all 0: the list could not show anything the next time)
            If lstvMain.Columns.Cast(Of ColumnHeader)().Any(Function(c) c.Width > 0) Then
                For i As Integer = 1 To lstvMain.Columns.Count
                    RegSave("Column" & Format(i, "00"), PxToTwips(lstvMain.Columns(i - 1).Width))
                Next i
            End If

            For Each f As Form In New Form() {frmLogs, frmReadOnly, frmOptions, frmGetGain}
                f.Dispose()
            Next

        Catch ex As Exception
            HandleError("Form_Unload", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ resize / tray
    Private Sub frmMain_Resize(sender As Object, e As EventArgs) Handles MyBase.Resize
        If Not blnInitDone Then Exit Sub
        Try
            If Me.WindowState <> FormWindowState.Minimized Then
                NotifyIcon1.Visible = False
                If Not blnCurrentlyProcessing Then modTrayToolTip(AppTitle)
                UpdateWindowTitle()
                PositionNoUndo()
            Else
                If mnuSysTray.Checked Then
                    Me.Hide()
                    NotifyIcon1.Visible = True
                End If
                If (prgTot.Value > 0) OrElse blnCurrentlyProcessing Then
                    modTrayToolTip(AppTitle & " [" & PercentText() & "%]")
                End If
                UpdateWindowTitle()
            End If
        Catch ex As Exception
            HandleError("Form_Resize", ex)
        End Try
    End Sub

    Private Sub RestoreFromTray()
        Me.Show()
        Me.WindowState = FormWindowState.Normal
        Me.Activate()
    End Sub

    Private Sub NotifyIcon1_MouseClick(sender As Object, e As MouseEventArgs) Handles NotifyIcon1.MouseClick
        If e.Button = MouseButtons.Left Then RestoreFromTray()
    End Sub

    Private Sub NotifyIcon1_MouseDoubleClick(sender As Object, e As MouseEventArgs) Handles NotifyIcon1.MouseDoubleClick
        RestoreFromTray()
    End Sub

    Private Sub mnuPopRestore_Click(sender As Object, e As EventArgs) Handles mnuPopRestore.Click
        RestoreFromTray()
    End Sub

    Private Sub mPopExit_Click(sender As Object, e As EventArgs) Handles mPopExit.Click
        ExitOrCancel()
    End Sub

    ''' <summary>Exit button / File-Exit / tray Exit.</summary>
    Private Sub ExitOrCancel()
        Try
            If blnCurrentlyProcessing Then
                blnCancel = True
                blnExitWhenDone = True
                SetStatus(GetLocalString("frmMain.LCL_EXITING", "Exiting..."))
            Else
                blnForceClose = True
                Me.Close()
            End If
        Catch ex As Exception
            HandleError("cmdExit_Click", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ tool bar
    Private Sub SetButtonLook(btn As ToolStripItem, strCaption As String, intImage As Integer, blnTextOnly As Boolean, blnSmall As Boolean)
        btn.Text = strCaption
        If blnTextOnly Then
            btn.DisplayStyle = ToolStripItemDisplayStyle.Text
            btn.Image = Nothing
        Else
            btn.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
            btn.Image = If(blnSmall, imgSmall(intImage), imgBig(intImage))
        End If
    End Sub

    Private Sub ToolBarResize()
        Try
            mnuToolbarText.Checked = False
            mnuToolbarSmall.Checked = False
            mnuToolBarBig.Checked = False
            mnuToolbarNone.Checked = False

            Dim blnText As Boolean = (intToolBarSize = 1)
            Dim blnSmall As Boolean = (intToolBarSize = 2)

            Select Case intToolBarSize
                Case 0
                    mnuToolbarNone.Checked = True
                    Toolbar1.Visible = False
                    UpdateConvertToolbar()
                    Exit Sub
                Case 1
                    mnuToolbarText.Checked = True
                Case 2
                    mnuToolbarSmall.Checked = True
                    Toolbar1.ImageScalingSize = LogicalToDeviceUnits(New Size(ToolbarIconSmall, ToolbarIconSmall))
                Case Else
                    mnuToolBarBig.Checked = True
                    Toolbar1.ImageScalingSize = LogicalToDeviceUnits(New Size(ToolbarIconBig, ToolbarIconBig))
            End Select
            Toolbar1.Visible = True

            If blnSmall Then
                SetButtonLook(tbAddFiles, GetLocalString("frmMain.LCL_SMALL_FILES", "Files"), 6, blnText, blnSmall)
                SetButtonLook(tbAddFolder, GetLocalString("frmMain.LCL_SMALL_FOLDER", "Folder"), 7, blnText, blnSmall)
                SetButtonLook(tbClearFiles, GetLocalString("frmMain.LCL_SMALL_FIlES", "Files"), 8, blnText, blnSmall)
                SetButtonLook(tbClearAll, GetLocalString("frmMain.LCL_SMALL_ALL", "All"), 9, blnText, blnSmall)
            Else
                SetButtonLook(tbAddFiles, GetLocalString("frmMain.Button4.Caption", "Add File(s)"), 6, blnText, blnSmall)
                SetButtonLook(tbAddFolder, GetLocalString("frmMain.Button5.Caption", "Add Folder"), 7, blnText, blnSmall)
                SetButtonLook(tbClearFiles, GetLocalString("frmMain.Button7.Caption", "Clear File(s)"), 8, blnText, blnSmall)
                SetButtonLook(tbClearAll, GetLocalString("frmMain.Button8.Caption", "Clear All"), 9, blnText, blnSmall)
            End If
            UpdateAnalysisButton()
            UpdateGainButton()
            UpdateConvertToolbar()

            Toolbar1.PerformLayout()
            PositionNoUndo()

        Catch ex As Exception
            HandleError("ToolBarResize", ex)
        End Try
    End Sub

    Private Sub UpdateAnalysisButton()
        Dim blnText As Boolean = (intToolBarSize = 1)
        Dim blnSmall As Boolean = (intToolBarSize = 2)
        Select Case intAnalysisMode
            Case 1
                SetButtonLook(tbAnalysis, If(blnSmall, GetLocalString("frmMain.LCL_SMALL_RADIO", "Track"),
                                                       GetLocalString("frmMain.Button1Menu1.Text", "Track Analysis")), 1, blnText, blnSmall)
            Case 2
                SetButtonLook(tbAnalysis, If(blnSmall, GetLocalString("frmMain.LCL_SMALL_ALBUM", "Album"),
                                                       GetLocalString("frmMain.Button1Menu2.Text", "Album Analysis")), 2, blnText, blnSmall)
        End Select
    End Sub

    Private Sub UpdateGainButton()
        Dim blnText As Boolean = (intToolBarSize = 1)
        Dim blnSmall As Boolean = (intToolBarSize = 2)
        Select Case intGainMode
            Case 1
                SetButtonLook(tbGain, If(blnSmall, GetLocalString("frmMain.LCL_SMALL_RADIO", "Track"),
                                                   GetLocalString("frmMain.Button2Menu1.Text", "Track Gain")), 3, blnText, blnSmall)
            Case 2
                SetButtonLook(tbGain, If(blnSmall, GetLocalString("frmMain.LCL_SMALL_ALBUM", "Album"),
                                                   GetLocalString("frmMain.Button2Menu2.Text", "Album Gain")), 4, blnText, blnSmall)
            Case 3
                SetButtonLook(tbGain, If(blnSmall, GetLocalString("frmMain.LCL_SMALL_CONSTANT", "Const"),
                                                   GetLocalString("frmMain.Button2Menu3.Text", "Constant Gain")), 5, blnText, blnSmall)
        End Select
    End Sub

    ' Toolbar1_ButtonClick
    Private Sub tbAnalysis_ButtonClick(sender As Object, e As EventArgs) Handles tbAnalysis.ButtonClick
        Try
            Select Case intAnalysisMode
                Case 1 : Radio()
                Case 2 : Album()
            End Select
        Catch ex As Exception
            HandleError("Toolbar1_ButtonClick", ex)
        End Try
    End Sub

    ''' <summary>The Gain button only chooses what Start does: it opens its list (Track / Album / Constant).</summary>
    Private Sub tbGain_ButtonClick(sender As Object, e As EventArgs) Handles tbGain.ButtonClick
        tbGain.ShowDropDown()
    End Sub

    Private Sub tbAddFiles_Click(sender As Object, e As EventArgs) Handles tbAddFiles.Click
        mnuAddFile_Click(sender, e)
    End Sub

    Private Sub tbAddFolder_Click(sender As Object, e As EventArgs) Handles tbAddFolder.Click
        mnuAddFolder_Click(sender, e)
    End Sub

    Private Sub tbClearFiles_Click(sender As Object, e As EventArgs) Handles tbClearFiles.Click
        ClearFiles()
    End Sub

    Private Sub tbClearAll_Click(sender As Object, e As EventArgs) Handles tbClearAll.Click
        ClearAll()
    End Sub

    ' Toolbar1_ButtonMenuClick
    Private Sub tbmRadioAnalysis_Click(sender As Object, e As EventArgs) Handles tbmRadioAnalysis.Click
        intAnalysisMode = 1
        tbmAlbumAnalysis.Available = True
        tbmRadioAnalysis.Available = False
        UpdateAnalysisButton()
    End Sub

    Private Sub tbmAlbumAnalysis_Click(sender As Object, e As EventArgs) Handles tbmAlbumAnalysis.Click
        intAnalysisMode = 2
        tbmAlbumAnalysis.Available = False
        tbmRadioAnalysis.Available = True
        UpdateAnalysisButton()
    End Sub

    Private Sub tbmClearAnalysis_Click(sender As Object, e As EventArgs) Handles tbmClearAnalysis.Click
        Try
            ResetAnalysis()
        Catch ex As Exception
            HandleError("Toolbar1_ButtonMenuClick", ex)
        End Try
    End Sub

    Private Sub tbmRadioGain_Click(sender As Object, e As EventArgs) Handles tbmRadioGain.Click
        intGainMode = 1
        tbmRadioGain.Available = False
        tbmAlbumGain.Available = True
        tbmConstantGain.Available = True
        UpdateGainButton()
    End Sub

    Private Sub tbmAlbumGain_Click(sender As Object, e As EventArgs) Handles tbmAlbumGain.Click
        intGainMode = 2
        tbmRadioGain.Available = True
        tbmAlbumGain.Available = False
        tbmConstantGain.Available = True
        UpdateGainButton()
    End Sub

    Private Sub tbmConstantGain_Click(sender As Object, e As EventArgs) Handles tbmConstantGain.Click
        intGainMode = 3
        tbmRadioGain.Available = True
        tbmAlbumGain.Available = True
        tbmConstantGain.Available = False
        UpdateGainButton()
    End Sub

    ' ------------------------------------------------------------------ menus: File
    Private Sub mnuLoadAnalysis_Click(sender As Object, e As EventArgs) Handles mnuLoadAnalysis.Click
        Try
            Using dlg As New OpenFileDialog()
                dlg.Filter = GetLocalString("frmMain.LCL_COMMA_SEPARATED", "Comma-separated files") & " (*.m3g;*.csv)|*.m3g;*.csv|" &
                             GetLocalString("frmMain.LCL_OPEN_FILE_FILTER2", "All files") & " (*.*)|*.*"
                dlg.Multiselect = True
                dlg.CheckFileExists = True
                If Directory.Exists(strSaveLogsPath) Then dlg.InitialDirectory = strSaveLogsPath
                dlg.FileName = strSaveLogsFile
                If ShowModal(dlg) <> DialogResult.OK Then Exit Sub

                Dim arrFiles As New List(Of String)()
                arrFiles.Add(Path.GetDirectoryName(dlg.FileNames(0)).TrimEnd("\"c))
                For Each f As String In dlg.FileNames
                    arrFiles.Add(Path.GetFileName(f))
                Next
                strSaveLogsFile = If(dlg.FileNames.Length = 1, arrFiles(1), "")
                strSaveLogsPath = arrFiles(0)

                RunAdding(Sub() LoadGainAnalysis(arrFiles.ToArray(), lstvMain, flsMaster), "mnuLoadAnalysis_Click")
            End Using
        Catch ex As Exception
            HandleError("mnuLoadAnalysis_Click", ex)
        End Try
    End Sub

    Private Function ShowModal(dlg As CommonDialog) As DialogResult
        Dim blnWasTop As Boolean = Me.TopMost
        If blnWasTop Then Me.TopMost = False
        Try
            Return dlg.ShowDialog(Me)
        Finally
            If blnWasTop Then Me.TopMost = True
        End Try
    End Function

    Private Sub mnuSaveAnalysis_Click(sender As Object, e As EventArgs) Handles mnuSaveAnalysis.Click
        Try
            Using dlg As New SaveFileDialog()
                dlg.Filter = GetLocalString("frmMain.LCL_COMMA_SEPARATED", "Comma-separated files") & " (*.m3g;*.csv)|*.m3g;*.csv|" &
                             GetLocalString("frmMain.LCL_OPEN_FILE_FILTER2", "All files") & " (*.*)|*.*"
                dlg.OverwritePrompt = False ' SaveGainAnalysis asks itself
                dlg.CheckPathExists = True
                dlg.DefaultExt = "m3g"
                If Directory.Exists(strSaveLogsPath) Then dlg.InitialDirectory = strSaveLogsPath
                dlg.FileName = strSaveLogsFile
                If ShowModal(dlg) <> DialogResult.OK Then Exit Sub

                Dim strFileName As String = dlg.FileName
                strSaveLogsPath = Path.GetDirectoryName(strFileName).TrimEnd("\"c)
                strSaveLogsFile = Path.GetFileName(strFileName)

                SaveGainAnalysis(strFileName, lstvMain, flsMaster)
            End Using
        Catch ex As Exception
            HandleError("mnuSaveAnalysis_Click", ex)
        End Try
    End Sub

    Private Sub mnuAddFile_Click(sender As Object, e As EventArgs) Handles mnuAddFile.Click
        RunAdding(AddressOf AddFiles, "mnuAddFile_Click")
    End Sub

    Private Sub mnuAddFolder_Click(sender As Object, e As EventArgs) Handles mnuAddFolder.Click
        RunAdding(AddressOf AddFolder, "mnuAddFolder_Click")
    End Sub

    ''' <summary>
    ''' Runs an "add files" job: Cancel works, Exit waits for the job, and the
    ''' list is sorted afterwards (VB6 kept the list sorted while adding).
    ''' </summary>
    Private Sub RunAdding(job As Action, strSource As String)
        blnCancel = False
        blnCurrentlyProcessing = True
        BeginBusy()
        Try
            ' collect the files first (folders searched on several threads), then open them and
            ' read their properties and stored tags on several threads; the total progress bar follows
            ClearShortPathCache() ' (folders may have been renamed since the last time)
            blnDeferAddWork = True
            Try
                job()
                FinishPendingAdds()
            Finally
                blnDeferAddWork = False
            End Try
            FinishDeferredAdds()
        Catch ex As Exception
            HandleError(strSource, ex)
        Finally
            deferredFormatRows.Clear()
            pendingAddPaths.Clear()
            pendingAddEntries.Clear()
            ProgressUnknown(False)
            ClearQueuedJobs()
            SetStatus("")
            Me.AcceptButton = Nothing
            cmdCancel.Enabled = False
            Me.Cursor = Cursors.Default
            If lstvMain.Items.Count = 0 Then
                ResetAfterEmptyList()
            Else
                EnableJunk(True)
            End If
            blnCurrentlyProcessing = False
        End Try
        SortAfterAdd()
        If blnExitWhenDone Then UnloadMe()
    End Sub

    Private Sub mnuSelectAll_Click(sender As Object, e As EventArgs) Handles mnuSelectAll.Click
        lstvMain.BeginUpdate()
        For Each itmX As ListViewItem In lstvMain.Items
            itmX.Selected = True
        Next
        lstvMain.EndUpdate()
    End Sub

    Private Sub mnuSelectNone_Click(sender As Object, e As EventArgs) Handles mnuSelectNone.Click
        lstvMain.BeginUpdate()
        For Each itmX As ListViewItem In lstvMain.Items
            itmX.Selected = False
        Next
        lstvMain.EndUpdate()
    End Sub

    Private Sub mnuSelectReverse_Click(sender As Object, e As EventArgs) Handles mnuSelectReverse.Click
        lstvMain.BeginUpdate()
        For Each itmX As ListViewItem In lstvMain.Items
            itmX.Selected = Not itmX.Selected
        Next
        lstvMain.EndUpdate()
    End Sub

    Private Sub mnuClearFiles_Click(sender As Object, e As EventArgs) Handles mnuClearFiles.Click
        ClearFiles()
    End Sub

    Private Sub mnuClearAll_Click(sender As Object, e As EventArgs) Handles mnuClearAll.Click
        ClearAll()
    End Sub

    Private Sub mnuExit_Click(sender As Object, e As EventArgs) Handles mnuExit.Click
        ExitOrCancel()
    End Sub

    Private Sub cmdExit_Click(sender As Object, e As EventArgs) Handles cmdExit.Click
        ExitOrCancel()
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As EventArgs) Handles cmdCancel.Click
        Try
            blnCancel = True
            SetStatus(GetLocalString("frmMain.LCL_CANCELLING", "Cancelling..."))
        Catch ex As Exception
            HandleError("cmdCancel_Click", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ menus: Analysis / Gain
    Private Sub mnuRadio_Click(sender As Object, e As EventArgs) Handles mnuRadio.Click
        Try
            Radio()
        Catch ex As Exception
            HandleError("mnuRadio_Click", ex)
        End Try
    End Sub

    Private Sub mnuAlbum_Click(sender As Object, e As EventArgs) Handles mnuAlbum.Click
        Try
            Album()
        Catch ex As Exception
            HandleError("mnuAlbum_Click", ex)
        End Try
    End Sub

    Private Sub mnuMaxAmp_Click(sender As Object, e As EventArgs) Handles mnuMaxAmp.Click
        blnMaxAmpOnly = True
        Try
            Radio()
        Finally
            blnMaxAmpOnly = False
        End Try
    End Sub

    Private Sub mnuClearAnalysis_Click(sender As Object, e As EventArgs) Handles mnuClearAnalysis.Click
        Try
            ResetAnalysis()
        Catch ex As Exception
            HandleError("mnuClearAnalysis_Click", ex)
        End Try
    End Sub

    Private Sub mnuRadioGain_Click(sender As Object, e As EventArgs) Handles mnuRadioGain.Click
        Try
            RadioGain()
        Catch ex As Exception
            HandleError("mnuRadioGain_Click", ex)
        End Try
    End Sub

    Private Sub mnuAlbumGain_Click(sender As Object, e As EventArgs) Handles mnuAlbumGain.Click
        Try
            AlbumGain()
        Catch ex As Exception
            HandleError("mnuAlbumGain_Click", ex)
        End Try
    End Sub

    Private Sub mnuConstantGain_Click(sender As Object, e As EventArgs) Handles mnuConstantGain.Click
        Try
            ConstGain()
        Catch ex As Exception
            HandleError("mnuConstantGain_Click", ex)
        End Try
    End Sub

    Private Sub mnuMaxNoClipGain_Click(sender As Object, e As EventArgs) Handles mnuMaxNoClipGain.Click
        MaxNoClipGain()
    End Sub

    Private Sub mnuGroupNoClip_Click(sender As Object, e As EventArgs) Handles mnuGroupNoClip.Click
        GroupMaxNoClipGain()
    End Sub

    Private Sub mnuUndoGain_Click(sender As Object, e As EventArgs) Handles mnuUndoGain.Click
        DoFileAction(TagAction.taUndoGain)
    End Sub

    ' ------------------------------------------------------------------ menus: Options
    Private Sub mnuAlwaysTop_Click(sender As Object, e As EventArgs) Handles mnuAlwaysTop.Click
        mnuAlwaysTop.Checked = Not mnuAlwaysTop.Checked
        Me.TopMost = mnuAlwaysTop.Checked
    End Sub

    Private Sub mnuSelectedFiles_Click(sender As Object, e As EventArgs) Handles mnuSelectedFiles.Click
        mnuSelectedFiles.Checked = Not mnuSelectedFiles.Checked
    End Sub

    Private Sub mnuEachAlbum_Click(sender As Object, e As EventArgs) Handles mnuEachAlbum.Click
        mnuEachAlbum.Checked = Not mnuEachAlbum.Checked
    End Sub

    Private Sub mnuAddSubs_Click(sender As Object, e As EventArgs) Handles mnuAddSubs.Click
        mnuAddSubs.Checked = Not mnuAddSubs.Checked
    End Sub

    Private Sub mnuKeepTime_Click(sender As Object, e As EventArgs) Handles mnuKeepTime.Click
        mnuKeepTime.Checked = Not mnuKeepTime.Checked
    End Sub

    Private Sub mnuReckless_Click(sender As Object, e As EventArgs) Handles mnuReckless.Click
        mnuReckless.Checked = Not mnuReckless.Checked

        If mnuReckless.Checked AndAlso blnRecklessWarning Then
            Using f As New frmLayerCheckWarning()
                ShowModal(f)
            End Using
        End If
    End Sub

    Private Sub mnuDontAddClipping_Click(sender As Object, e As EventArgs) Handles mnuDontAddClipping.Click
        mnuDontAddClipping.Checked = Not mnuDontAddClipping.Checked
    End Sub

    Private Sub mnuSkipTags_Click(sender As Object, e As EventArgs) Handles mnuSkipTags.Click
        mnuSkipTags.Checked = Not mnuSkipTags.Checked
        If mnuSkipTags.Checked Then
            mnuReCalcTags.Checked = False
        End If
        WarnSkipTags(mnuSkipTags.Checked)
    End Sub

    Private Sub mnuReCalcTags_Click(sender As Object, e As EventArgs) Handles mnuReCalcTags.Click
        mnuReCalcTags.Checked = Not mnuReCalcTags.Checked
        If mnuReCalcTags.Checked Then
            mnuSkipTags.Checked = False
            WarnSkipTags(False)
        End If
    End Sub

    Private Sub mnuSkipTagsWhileAdding_Click(sender As Object, e As EventArgs) Handles mnuSkipTagsWhileAdding.Click
        mnuSkipTagsWhileAdding.Checked = Not mnuSkipTagsWhileAdding.Checked
    End Sub

    Private Sub mnuDeleteTags_Click(sender As Object, e As EventArgs) Handles mnuDeleteTags.Click
        DoFileAction(TagAction.taDeleteTags)
    End Sub

    Private Sub WarnSkipTags(blnChecked As Boolean)
        If blnChecked Then
            If blnSkipTagsWarn Then
                Using f As New frmSkipTagsWarn()
                    ShowModal(f)
                End Using
            End If
            lblNoUndo.Visible = True
        Else
            lblNoUndo.Visible = False
        End If
    End Sub

    Private Sub mnuLogs_Click(sender As Object, e As EventArgs) Handles mnuLogs.Click
        ShowLogsDialog()
    End Sub

    Private Sub mnuToolBarBig_Click(sender As Object, e As EventArgs) Handles mnuToolBarBig.Click
        If intToolBarSize <> 3 Then
            intToolBarSize = 3
            ToolBarResize()
        End If
    End Sub

    Private Sub mnuToolbarSmall_Click(sender As Object, e As EventArgs) Handles mnuToolbarSmall.Click
        If intToolBarSize <> 2 Then
            intToolBarSize = 2
            ToolBarResize()
        End If
    End Sub

    Private Sub mnuToolbarText_Click(sender As Object, e As EventArgs) Handles mnuToolbarText.Click
        If intToolBarSize <> 1 Then
            intToolBarSize = 1
            ToolBarResize()
        End If
    End Sub

    Private Sub mnuToolbarNone_Click(sender As Object, e As EventArgs) Handles mnuToolbarNone.Click
        If intToolBarSize <> 0 Then
            intToolBarSize = 0
            ToolBarResize()
        End If
    End Sub

    Private Sub mnuPathWithFile_Click(sender As Object, e As EventArgs) Handles mnuPathWithFile.Click
        If intPathFileStat <> PATHFILE Then
            If PathFileDisplay(PATHFILE) Then
                mnuPathSepFile.Checked = False
                mnuFileOnly.Checked = False
                mnuPathWithFile.Checked = True
            End If
        End If
    End Sub

    Private Sub mnuFileOnly_Click(sender As Object, e As EventArgs) Handles mnuFileOnly.Click
        If intPathFileStat <> FILEONLY Then
            If PathFileDisplay(FILEONLY) Then
                mnuPathWithFile.Checked = False
                mnuPathSepFile.Checked = False
                mnuFileOnly.Checked = True
            End If
        End If
    End Sub

    Private Sub mnuPathSepFile_Click(sender As Object, e As EventArgs) Handles mnuPathSepFile.Click
        If intPathFileStat <> PATHSEPFILE Then
            If PathFileDisplay(PATHSEPFILE) Then
                mnuPathWithFile.Checked = False
                mnuFileOnly.Checked = False
                mnuPathSepFile.Checked = True
            End If
        End If
    End Sub

    Private Sub mnuSysTray_Click(sender As Object, e As EventArgs) Handles mnuSysTray.Click
        mnuSysTray.Checked = Not mnuSysTray.Checked
    End Sub

    Private Sub mnuBeep_Click(sender As Object, e As EventArgs) Handles mnuBeep.Click
        mnuBeep.Checked = Not mnuBeep.Checked
    End Sub

    Private Sub mnuResetColumns_Click(sender As Object, e As EventArgs) Handles mnuResetColumns.Click
        ResetColumnWidths()
    End Sub

    Private Sub mnuResetWarnings_Click(sender As Object, e As EventArgs) Handles mnuResetWarnings.Click
        blnResetWarn = True
        blnStereoWarning = True
        blnRecklessWarning = True
        blnSkipTagsWarn = True
    End Sub

    Private Sub mnuAdvancedOptions_Click(sender As Object, e As EventArgs) Handles mnuAdvancedOptions.Click
        Try
            ShowModal(frmOptions)
        Catch ex As Exception
            HandleError("mnuAdvancedOptions_Click", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ menus: Help
    Private Sub mnuContents_Click(sender As Object, e As EventArgs) Handles mnuContents.Click
        Try
            ' strHelpFile is set in LoadLocalization or ReloadLocalization
            If File.Exists(strHelpFile) Then
                Help.ShowHelp(Me, strHelpFile)
            Else
                MsgBox(Replace(GetLocalString("frmMain.LCL_NO_HELP_FOUND", "%%HELPFILE%% NOT FOUND. If you copied or moved MP3GainConvert.exe to this folder after installation, then please move the .chm file to this folder also."), "%%HELPFILE%%", strHelpFile))
            End If
        Catch
        End Try
    End Sub

    Private Sub mnuDisclaimer_Click(sender As Object, e As EventArgs) Handles mnuDisclaimer.Click
        Using f As New frmDisclaimer()
            ShowModal(f)
        End Using
    End Sub

    Private Sub mnuAbout_Click(sender As Object, e As EventArgs) Handles mnuAbout.Click
        Try
            Using f As New frmAbout()
                ShowModal(f)
            End Using
        Catch ex As Exception
            HandleError("mnuAbout_Click", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ pop-up menu of the list
    ''' <summary>
    ''' The VB6 code set "Work on Selected files only" while the pop-up menu was
    ''' open, so the chosen action only touched the selected files.
    ''' </summary>
    Private Sub RunOnSelection(job As Action)
        Dim tmpSelected As Boolean = mnuSelectedFiles.Checked
        mnuSelectedFiles.Checked = True
        Try
            job()
        Finally
            mnuSelectedFiles.Checked = tmpSelected
        End Try
    End Sub

    Private Sub mnuPopupRadio_Click(sender As Object, e As EventArgs) Handles mnuPopupRadio.Click
        RunOnSelection(Sub() mnuRadio_Click(sender, e))
    End Sub

    Private Sub mnuPopupAlbum_Click(sender As Object, e As EventArgs) Handles mnuPopupAlbum.Click
        RunOnSelection(Sub() mnuAlbum_Click(sender, e))
    End Sub

    Private Sub mnuPopupMaxAmp_Click(sender As Object, e As EventArgs) Handles mnuPopupMaxAmp.Click
        RunOnSelection(Sub() mnuMaxAmp_Click(sender, e))
    End Sub

    Private Sub mnuPopupClearAnalysis_Click(sender As Object, e As EventArgs) Handles mnuPopupClearAnalysis.Click
        RunOnSelection(Sub() mnuClearAnalysis_Click(sender, e))
    End Sub

    Private Sub mnuPopupRadioGain_Click(sender As Object, e As EventArgs) Handles mnuPopupRadioGain.Click
        RunOnSelection(Sub() mnuRadioGain_Click(sender, e))
    End Sub

    Private Sub mnuPopupAlbumGain_Click(sender As Object, e As EventArgs) Handles mnuPopupAlbumGain.Click
        RunOnSelection(Sub() mnuAlbumGain_Click(sender, e))
    End Sub

    Private Sub mnuPopupConstantGain_Click(sender As Object, e As EventArgs) Handles mnuPopupConstantGain.Click
        RunOnSelection(Sub() mnuConstantGain_Click(sender, e))
    End Sub

    Private Sub mnuPopupMaxNoclipGain_Click(sender As Object, e As EventArgs) Handles mnuPopupMaxNoclipGain.Click
        RunOnSelection(Sub() MaxNoClipGain())
    End Sub

    Private Sub mnuPopupGroupNoclip_Click(sender As Object, e As EventArgs) Handles mnuPopupGroupNoclip.Click
        RunOnSelection(Sub() GroupMaxNoClipGain())
    End Sub

    Private Sub mnuPopupUndoGain_Click(sender As Object, e As EventArgs) Handles mnuPopupUndoGain.Click
        RunOnSelection(Sub() DoFileAction(TagAction.taUndoGain))
    End Sub

    Private Sub mnuPopupRemoveTags_Click(sender As Object, e As EventArgs) Handles mnuPopupRemoveTags.Click
        RunOnSelection(Sub() DoFileAction(TagAction.taDeleteTags))
    End Sub

    Private Sub mnuPopupPlayFile_Click(sender As Object, e As EventArgs) Handles mnuPopupPlayFile.Click
        PlaySelectedFiles()
    End Sub

    ' ------------------------------------------------------------------ list events
    Private Sub lstvMain_MouseUp(sender As Object, e As MouseEventArgs) Handles lstvMain.MouseUp
        Try
            If e.Button = MouseButtons.Right Then
                mnuPopupRadio.Enabled = mnuRadio.Enabled
                mnuPopupAlbum.Enabled = mnuAlbum.Enabled
                mnuPopupMaxAmp.Enabled = mnuMaxAmp.Enabled
                mnuPopupClearAnalysis.Enabled = mnuClearAnalysis.Enabled
                mnuPopupRadioGain.Enabled = mnuRadioGain.Enabled
                mnuPopupAlbumGain.Enabled = mnuAlbumGain.Enabled
                mnuPopupConstantGain.Enabled = mnuConstantGain.Enabled
                mnuPopupMaxNoclipGain.Enabled = mnuMaxNoClipGain.Enabled
                mnuPopupGroupNoclip.Enabled = mnuGroupNoClip.Enabled

                mnuPopupMaxAmp.Available = mnuMaxAmp.Available
                mnuPopupMaxNoclipGain.Available = mnuMaxNoClipGain.Available
                mnuPopupGroupNoclip.Available = mnuGroupNoClip.Available

                mnuPopupUndoGain.Enabled = mnuUndoGain.Enabled
                mnuPopupRemoveTags.Enabled = mnuDeleteTags.Enabled
                mnuPopupPlayFile.Enabled = (lstvMain.SelectedItems.Count > 0)

                mnuPopup.Show(lstvMain, e.Location)
            End If
        Catch ex As Exception
            HandleError("lstvMain_MouseUp", ex)
        End Try
    End Sub

    Private Sub lstvMain_ColumnClick(sender As Object, e As ColumnClickEventArgs) Handles lstvMain.ColumnClick
        Try
            If blnListChangeable Then
                ' a new column: ascending first; the same column again: the other way round
                If e.Column = sortColumn Then
                    sOrder = Not sOrder
                Else
                    sortColumn = e.Column
                    sOrder = False
                End If
                doSortColumn()
            End If
            lstvMain.Refresh()
        Catch ex As Exception
            HandleError("lstvMain_ColumnClick", ex)
        End Try
    End Sub

    Private Sub lstvMain_DoubleClick(sender As Object, e As EventArgs) Handles lstvMain.DoubleClick
        PlaySelectedFiles()
    End Sub

    Private Sub PlaySelectedFiles()
        For Each itmX As ListViewItem In lstvMain.SelectedItems
            HyperJump(itmX.Text)
        Next
    End Sub

    Private Sub lstvMain_KeyDown(sender As Object, e As KeyEventArgs) Handles lstvMain.KeyDown
        Try
            If blnListChangeable Then
                Select Case e.KeyCode
                    Case Keys.Delete
                        ClearFiles()
                        e.Handled = True
                    Case Keys.A
                        If e.Modifiers = Keys.Control Then
                            mnuSelectAll_Click(sender, EventArgs.Empty)
                            e.Handled = True
                        End If
                End Select
            End If
        Catch ex As Exception
            HandleError("lstvMain_KeyDown", ex)
        End Try
    End Sub

    Private Sub lstvMain_DragEnter(sender As Object, e As DragEventArgs) Handles lstvMain.DragEnter
        If lstvMain.AllowDrop AndAlso e.Data.GetDataPresent(DataFormats.FileDrop) Then
            e.Effect = DragDropEffects.Copy
        Else
            e.Effect = DragDropEffects.None
        End If
    End Sub

    Private Sub lstvMain_DragDrop(sender As Object, e As DragEventArgs) Handles lstvMain.DragDrop
        Try
            If Not e.Data.GetDataPresent(DataFormats.FileDrop) Then Exit Sub
            Dim arrFiles() As String = CType(e.Data.GetData(DataFormats.FileDrop), String())
            If arrFiles Is Nothing OrElse arrFiles.Length = 0 Then Exit Sub
            ' let Explorer go first, then add the files (lstvMain_OLEDragDrop)
            BeginInvoke(New Action(Of String())(AddressOf AddDroppedFiles), New Object() {arrFiles})
        Catch ex As Exception
            HandleError("lstvMain_OLEDragDrop", ex)
        End Try
    End Sub

    Private Sub AddDroppedFiles(arrFiles() As String)
        RunAdding(Sub() AddListOfFiles(arrFiles, strAppDrive, strAppPath), "lstvMain_OLEDragDrop")
    End Sub

    ' ------------------------------------------------------------------ "NO UNDO" label
    Private Sub lblNoUndo_TextChanged(sender As Object, e As EventArgs) Handles lblNoUndo.TextChanged
        If Not blnAddingUndoSpace Then
            blnAddingUndoSpace = True
            If Strings.Left(lblNoUndo.Text, 1) <> " " Then
                lblNoUndo.Text = " " & lblNoUndo.Text
            End If
            If Strings.Right(lblNoUndo.Text, 1) <> " " Then
                lblNoUndo.Text = lblNoUndo.Text & " "
            End If
            blnAddingUndoSpace = False
            If blnInitDone Then PositionNoUndo()
        End If
    End Sub

    ' ------------------------------------------------------------------ target volume
    ' One field with the whole value ("89,0" / "89.0"): both "," and "." are accepted as the decimal separator.
    Private Const TargetMin As Double = 75
    Private Const TargetMax As Double = 105

    Private Shared Function FormatTarget(v As Double) As String
        Return v.ToString("0.0", Globalization.CultureInfo.CurrentCulture)
    End Function

    Private Shared ReadOnly Property DecimalSeparator As Char
        Get
            Return Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator(0)
        End Get
    End Property

    ''' <summary>Reads the field; False when it is not a number.</summary>
    Private Shared Function TryParseTarget(s As String, ByRef v As Double) As Boolean
        s = If(s, "").Trim().Replace(","c, "."c)
        If s.Length = 0 OrElse s = "." Then Return False
        If Not Double.TryParse(s, Globalization.NumberStyles.AllowDecimalPoint, Globalization.CultureInfo.InvariantCulture, v) Then Return False
        v = Math.Round(v, 1)
        Return True
    End Function

    Private Sub SetTarget(v As Double, Optional rewrite As Boolean = True)
        v = Math.Max(TargetMin, Math.Min(TargetMax, Math.Round(v, 1)))
        If rewrite Then
            blnTargetIsChanging = True
            Try
                Dim s As String = FormatTarget(v)
                If txtTarget.Text <> s Then
                    txtTarget.Text = s
                    txtTarget.SelectionStart = s.Length
                End If
            Finally
                blnTargetIsChanging = False
            End Try
        End If
        dblGainAdjust = v - DEFAULTTARGET
        GainAdjust(dblGainAdjust)
    End Sub

    Private Sub txtTarget_TextChanged(sender As Object, e As EventArgs) Handles txtTarget.TextChanged
        If Not blnInitDone OrElse blnTargetIsChanging Then Exit Sub
        Dim v As Double
        If Not TryParseTarget(txtTarget.Text, v) Then Exit Sub
        If v > TargetMax Then
            SetTarget(TargetMax)
        ElseIf v >= TargetMin Then
            ' while typing: values below the minimum ("8" on the way to "89") are only fixed on leaving the field
            SetTarget(v, False)
        End If
    End Sub

    Private Sub txtTarget_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtTarget.KeyPress
        If Char.IsControl(e.KeyChar) Then Exit Sub
        Dim txt As String = txtTarget.Text
        Dim selStart As Integer = txtTarget.SelectionStart
        Dim rest As String = txt.Remove(selStart, txtTarget.SelectionLength)
        Dim sepPos As Integer = rest.IndexOfAny({","c, "."c})
        If e.KeyChar = ","c OrElse e.KeyChar = "."c Then
            e.Handled = True
            If sepPos < 0 Then
                ' always the separator of the language of Windows
                txtTarget.SelectedText = CStr(DecimalSeparator)
            ElseIf sepPos >= selStart Then
                ' already there: jump over it to the decimal digit
                txtTarget.SelectionLength = 0
                txtTarget.SelectionStart = sepPos + 1
            End If
        ElseIf Char.IsDigit(e.KeyChar) Then
            ' only one decimal digit
            If sepPos >= 0 AndAlso selStart > sepPos AndAlso rest.Length - sepPos - 1 >= 1 Then e.Handled = True
        Else
            e.Handled = True
        End If
    End Sub

    Private Sub txtTarget_KeyDown(sender As Object, e As KeyEventArgs) Handles txtTarget.KeyDown
        ' arrows: +/- 0.1 dB (with Shift: 1 dB)
        If e.KeyCode <> Keys.Up AndAlso e.KeyCode <> Keys.Down Then Exit Sub
        Dim v As Double
        If Not TryParseTarget(txtTarget.Text, v) Then v = DEFAULTTARGET + dblGainAdjust
        Dim stp As Double = If(e.Shift, 1.0, 0.1)
        SetTarget(v + If(e.KeyCode = Keys.Up, stp, -stp))
        txtTarget.SelectAll()
        e.Handled = True
        e.SuppressKeyPress = True
    End Sub

    Private Sub txtTarget_Enter(sender As Object, e As EventArgs) Handles txtTarget.Enter
        BeginInvoke(Sub() txtTarget.SelectAll())
    End Sub

    Private Sub txtTarget_Leave(sender As Object, e As EventArgs) Handles txtTarget.Leave
        Dim v As Double
        If Not TryParseTarget(txtTarget.Text, v) Then v = DEFAULTTARGET
        SetTarget(v)
    End Sub
End Class
