'
'  frmMain.Processing.vb - Main form, part 3: analysis and gain changes
'  (everything that runs the mp3gain.exe back end)
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of frmMain.frm
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
'  Work flags used on the list items (VB6 ListItem.Tag / .Checked):
'     Marked     = "Work on selected files only" is on and the item was selected
'     StatusTag  "U" unprocessed, "Y" part of the current job, "N" not part of it,
'                "X" back end error, "C" album results cleared, "F" finished
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Partial Public Class frmMain

    ' ------------------------------------------------------------------ command line pieces
    ''' <summary>Switches used when the gain of a file is changed.</summary>
    Private Function GainSwitches() As String
        Dim s As String = ""
        If blnUseTempFiles Then s &= "/t "
        If Not blnShowFileStatus Then s &= "/q "
        If mnuKeepTime.Checked Then s &= "/p "
        If mnuReckless.Checked Then s &= "/f "
        If mnuSkipTags.Checked Then s &= "/s s "
        Return s
    End Function

    ''' <summary>Switches used for album analysis.</summary>
    Private Function AnalysisSwitches() As String
        Dim s As String = ""
        If mnuKeepTime.Checked Then s &= "/p "
        If Not blnShowFileStatus Then s &= "/q "
        If mnuSkipTags.Checked Then s &= "/s s "
        If mnuReCalcTags.Checked Then s &= "/s r "
        If mnuReckless.Checked Then s &= "/f "
        Return s
    End Function

    ''' <summary>The file as it is handed to mp3gain.exe (8.3 name, quoted).</summary>
    Private Shared Function Quoted(itmX As Mp3ListItem) As String
        Return """" & itmX.Name & """"
    End Function

    Private Function IsInJob(itmX As Mp3ListItem) As Boolean
        Return (Not mnuSelectedFiles.Checked) OrElse itmX.Marked
    End Function

    Private Sub LogBackendError(strBlah As String)
        If strBlah <> "" Then
            LogErr(GetLocalString("frmMain.LCL_BACKEND_ERROR", "Error running mp3gain.exe") & ":" & vbCrLf & strBlah)
        Else
            LogErr(GetLocalString("frmMain.LCL_BACKEND_ERROR", "Error running mp3gain.exe"))
        End If
    End Sub

    ''' <summary>
    ''' Checks the output of a "modify file" call of the back end; logs the error and
    ''' returns False if something went wrong.
    ''' </summary>
    Private Function CheckModifyResult(itmX As Mp3ListItem, strBlah As String, lngRetVal As Integer,
                                       blnCheckStereo As Boolean, blnTempSpaceHint As Boolean) As Boolean
        Dim strLow As String = LCase(strBlah)
        If InStr(strLow, "not enough temp space on disk") > 0 Then
            Dim strMsg As String = Replace(GetLocalString("frmMain.LCL_NO_TEMP_SPACE_1",
                "Not enough temp space on disk to modify %%filename%%"), "%%filename%%", itmX.Text)
            If blnTempSpaceHint Then
                strMsg &= vbCrLf & GetLocalString("frmMain.LCL_NO_TEMP_SPACE_2",
                    "Either clear space on disk, or go to ""Options->Advanced..."" and check the ""Do not use Temp files"" box.")
            End If
            LogErr(strMsg)
        ElseIf InStr(strLow, "can't open") > 0 Then
            LogErr(Replace(GetLocalString("frmMain.LCL_MODIFY_ERROR", "Can't modify file %%filename%%"), "%%filename%%", itmX.Text))
        ElseIf blnCheckStereo AndAlso InStr(strLow, "can't adjust single channel") > 0 Then
            LogErr(Replace(GetLocalString("frmMain.LCL_NOT_STEREO", "%%filename%% is not a stereo or dual-channel mp3"),
                           "%%filename%%", itmX.Text & vbCrLf))
        ElseIf lngRetVal <> 0 Then
            If Not blnCancel Then LogBackendError(strBlah)
        Else
            Return True
        End If
        Return False
    End Function

    Private Function ApplyGainText(dblGain As Double, strFile As String) As String
        Return Replace(Replace(GetLocalString("frmMain.LCL_APPLY_GAIN", "Applying gain of %%dbGain%% dB to %%filename%%"),
                               "%%dbGain%%", Format(dblGain, "0.0")),
                       "%%filename%%", strFile)
    End Function

    ' ------------------------------------------------------------------ jobs shared by several features
    ''' <summary>
    ''' A back end run that modifies a file (gain change, undo, tag removal). When it
    ''' ends the file name is checked, the result is checked and logged, onSuccess
    ''' runs if everything went well, and the total progress moves one step.
    ''' Never killed by Cancel: a file must not be left half modified.
    ''' </summary>
    Private Function MakeModifyJob(itmX As Mp3ListItem, strCmd As String, strStatus As String,
                                   blnCheckStereo As Boolean, blnTempSpaceHint As Boolean,
                                   onSuccess As Action(Of String)) As BackEndJob
        Dim job As New BackEndJob()
        job.Item = itmX
        job.CommandLine = strCmd
        job.StatusText = strStatus
        job.Cancelable = False
        job.StdErrToOutput = True
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                CheckFileNameOkay(itmX.Name, flsMaster(itmX.Name).mLongPathName)
                If CheckModifyResult(itmX, strBlah, lngRetVal, blnCheckStereo, blnTempSpaceHint) Then
                    If onSuccess IsNot Nothing Then onSuccess(strBlah)
                End If
                IncTot(1)
                UpdateProgressCaption()
            End Sub
        Return job
    End Function

    ''' <summary>Applies a gain change of <paramref name="intGainChange"/> (mp3 gain steps) to a file.</summary>
    Private Function MakeGainJob(itmX As Mp3ListItem, mp3Inf As Mp3Info, intGainChange As Integer) As BackEndJob
        Return MakeModifyJob(itmX,
            BackEnd & " /g " & intGainChange & " " & GainSwitches() & Quoted(itmX),
            ApplyGainText(CDbl(intGainChange) * 1.505, itmX.Text), False, True,
            Sub(strBlah As String)
                LogChange(itmX.Text, intGainChange)
                mp3Inf.AlterDb(-CDbl(intGainChange) * FIVELOG10TWO)
                DispJunk(itmX, mp3Inf)
            End Sub)
    End Function

    ' ------------------------------------------------------------------ album analysis
    ''' <summary>State of one album analysis (VB6: the hidden txtAlbumMonitor text box).</summary>
    Private NotInheritable Class AlbumParseState
        Public Items As List(Of Mp3ListItem)
        Public Buffer As String = ""
        Public StartAlbum As Boolean = True
        ''' <summary>The back end run; its Item is the file being analyzed now.</summary>
        Public Job As BackEndJob
        Public Index As Integer
    End Class

    ''' <summary>Receives the STDOUT of an album analysis while it runs.</summary>
    Private Sub AlbumOutputAppend(state As AlbumParseState, strNew As String)
        Try
            state.Buffer &= strNew
            Dim intLF As Integer = InStr(state.Buffer, vbCrLf)
            While intLF > 0
                Dim strLine As String = Strings.Left(state.Buffer, intLF - 1)
                state.Buffer = Mid(state.Buffer, intLF + 2)
                If state.StartAlbum Then
                    state.StartAlbum = False ' header line
                Else
                    AlbumOutputLine(state, strLine)
                End If
                intLF = InStr(state.Buffer, vbCrLf)
            End While
        Catch ex As Exception
            HandleError("txtAlbumMonitor_Change", ex)
        End Try
    End Sub

    Private Sub AlbumOutputLine(state As AlbumParseState, strLine As String)
        Dim arrStuff() As String = SplitVB6(strLine, vbTab)
        Dim itmX As Mp3ListItem
        Dim mp3Inf As Mp3Info

        If UBound(arrStuff) < 3 Then
            If (Not blnCancel) AndAlso (UBound(arrStuff) > -1) Then
                LogErr(GetLocalString("frmMain.LCL_ERROR_ANALYZING", "Error while analyzing") & ": " & arrStuff(0))
                itmX = GetListItem(arrStuff(0))
                If itmX IsNot Nothing Then itmX.StatusTag = "X"
            End If

        ElseIf arrStuff(0) = """Album""" Then
            For Each it As Mp3ListItem In state.Items
                If it.StatusTag = "Y" Then
                    mp3Inf = flsMaster(it.Name)
                    If mp3Inf.RadiodBGain <> NOREALNUM Then
                        LogAlbumAnalysis(it.Text, CDbl(Val(arrStuff(2))))
                        mp3Inf.AlbumdBGain = CDbl(Val(arrStuff(2)))
                    End If
                    DispJunk(it, mp3Inf)
                End If
            Next

        Else
            IncTot(1)
            UpdateProgressCaption()

            itmX = GetListItem(arrStuff(0))

            ' the back end analyzes the files in command line order: move the row progress on
            If state.Job IsNot Nothing Then
                Dim intDone As Integer = If(itmX Is Nothing, -1, state.Items.IndexOf(itmX))
                state.Index = If(intDone >= 0, intDone + 1, state.Index + 1)
                MoveJobToItem(state.Job, If(state.Index < state.Items.Count, state.Items(state.Index), Nothing))
            End If

            If itmX IsNot Nothing Then
                mp3Inf = flsMaster(itmX.Name)
                mp3Inf.ResetVals()
                mp3Inf.RadiodBGain = CDbl(Val(arrStuff(2)))
                mp3Inf.CurrMaxAmp = CDbl(Val(arrStuff(3)))
                LogRadioAnalysis(itmX.Text, Math.Round(CDbl(Val(arrStuff(3)))), CDbl(Val(arrStuff(2))))
                If UBound(arrStuff) >= 5 Then
                    mp3Inf.CurrMaxGain = CInt(Val(arrStuff(4)))
                    mp3Inf.CurrMinGain = CInt(Val(arrStuff(5)))
                End If
                mp3Inf.ModifydBGain = dblGainAdjust
                DispJunk(itmX, mp3Inf)
            End If
        End If
    End Sub

    ''' <summary>
    ''' One back end run that analyzes <paramref name="items"/> as one album.
    ''' <paramref name="onDone"/> (may be Nothing) runs when the analysis is over.
    ''' </summary>
    Private Function MakeAlbumJob(items As List(Of Mp3ListItem), onDone As Action) As BackEndJob
        Dim strCmd As String = BackEnd & " /o " & AnalysisSwitches()
        For Each it As Mp3ListItem In items
            If it.StatusTag <> "X" Then it.StatusTag = "Y"
            strCmd &= " " & Quoted(it)
        Next

        Dim state As New AlbumParseState()
        state.Items = items

        Dim job As New BackEndJob()
        state.Job = job
        If items.Count > 0 Then job.Item = items(0)
        job.CommandLine = strCmd
        job.StatusText = GetLocalString("frmMain.LCL_DOING_ALBUM", "Doing album analysis...")
        job.Cancelable = True
        job.StdOutWatch = Sub(strNew As String) AlbumOutputAppend(state, strNew)
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                If (lngRetVal <> 0) AndAlso (Not blnCancel) Then LogBackendError(strBlah)
                If onDone IsNot Nothing Then onDone()
            End Sub
        Return job
    End Function

    ''' <summary>
    ''' The files of the job grouped by folder ("each folder is an album"), in list
    ''' order, keeping only the folders where <paramref name="needsAnalysis"/> is True
    ''' for at least one file. Each folder is analyzed by its own back end, so
    ''' several albums can be analyzed at once.
    ''' </summary>
    Private Function AlbumGroups(needsAnalysis As Func(Of Mp3ListItem, Boolean)) As List(Of List(Of Mp3ListItem))
        Dim byFolder As New Dictionary(Of String, List(Of Mp3ListItem))(StringComparer.Ordinal)
        Dim order As New List(Of String)()
        Dim wanted As New HashSet(Of String)(StringComparer.Ordinal)

        For Each it As Mp3ListItem In GainItems()
            If IsInJob(it) Then
                Dim strFolder As String = it.SubItems(glPath).Text
                Dim lst As List(Of Mp3ListItem) = Nothing
                If Not byFolder.TryGetValue(strFolder, lst) Then
                    lst = New List(Of Mp3ListItem)()
                    byFolder.Add(strFolder, lst)
                    order.Add(strFolder)
                End If
                lst.Add(it)
                If needsAnalysis(it) Then wanted.Add(strFolder)
            End If
        Next

        Dim result As New List(Of List(Of Mp3ListItem))()
        For Each strFolder As String In order
            If wanted.Contains(strFolder) Then result.Add(byFolder(strFolder))
        Next
        Return result
    End Function

    Private Sub ClearAlbumResults(strAlbum As String)
        For Each subItmX As Mp3ListItem In GainItems()
            If IsInJob(subItmX) Then
                If subItmX.SubItems(glPath).Text = strAlbum Then
                    subItmX.StatusTag = "C" 'Checked
                    If subItmX.SubItems(lsAlbumVolume).Text <> "" Then
                        SetRowColor(subItmX, Color.Black)
                        flsMaster(subItmX.Name).ResetVals()
                        ClearResultCells(subItmX)
                    End If
                End If
            End If
        Next
    End Sub

    Private Sub Album(Optional blnFromGain As Boolean = False)
        Try
            Dim mp3Inf As Mp3Info

            blnCancel = False
            blnCurrentlyProcessing = True
            blnAllowProcessCancel = True

            BeginBusy()

            For Each itmX As Mp3ListItem In GainItems()
                itmX.StatusTag = "U" 'Unchecked
                itmX.Marked = itmX.Selected
            Next

            If Not blnFromGain Then
                glErrCount = 0
                prgTot.Value = 0
                UpdateCaptionPercentage("0")
                If Not mnuEachAlbum.Checked Then
                    If mnuSelectedFiles.Checked Then
                        prgTot.Maximum = 1
                        For Each itmX As Mp3ListItem In GainItems()
                            If itmX.Selected Then
                                prgTot.Maximum += 1
                                itmX.Marked = True
                            Else
                                itmX.Marked = False
                            End If
                        Next
                        If prgTot.Maximum > 1 Then prgTot.Maximum -= 1
                    Else
                        prgTot.Maximum = Math.Max(1, GainItems().Count)
                    End If
                End If
            End If

            If mnuEachAlbum.Checked Then
                For Each itmX As Mp3ListItem In GainItems()
                    If IsInJob(itmX) Then
                        If itmX.StatusTag = "U" Then
                            mp3Inf = flsMaster(itmX.Name)
                            If mp3Inf.AlbumdBGain = NOREALNUM Then
                                ClearAlbumResults(itmX.SubItems(glPath).Text)
                            End If
                        End If
                    End If
                Next

                If Not blnFromGain Then
                    prgTot.Maximum = 1
                    For Each itmX As Mp3ListItem In GainItems()
                        If IsInJob(itmX) Then
                            If itmX.SubItems(lsAlbumVolume).Text = "" Then
                                prgTot.Maximum += 1
                            End If
                        End If
                    Next
                    If prgTot.Maximum > 1 Then prgTot.Maximum -= 1
                End If

                ' one back end per folder, several folders at once
                For Each grp As List(Of Mp3ListItem) In AlbumGroups(
                        Function(it) it.SubItems(lsAlbumVolume).Text = "" AndAlso it.StatusTag <> "X")
                    QueueJob(MakeAlbumJob(grp, Nothing))
                Next
                RunQueuedJobs()
            Else
                ' the whole list (or the selection) is one album: a single back end
                For Each itmX As Mp3ListItem In GainItems()
                    If IsInJob(itmX) Then
                        mp3Inf = flsMaster(itmX.Name)
                        If mp3Inf.AlbumdBGain = NOREALNUM Then
                            For Each subItmX As Mp3ListItem In GainItems()
                                If IsInJob(subItmX) Then
                                    SetRowColor(subItmX, Color.Black)
                                    flsMaster(subItmX.Name).ResetVals()
                                    ClearResultCells(subItmX)
                                End If
                            Next
                            Exit For
                        End If
                    End If
                Next

                Dim firstSel As Mp3ListItem = Nothing
                If mnuSelectedFiles.Checked Then
                    firstSel = GainItems().FirstOrDefault(Function(it) it.Marked)
                ElseIf GainItems().Count > 0 Then
                    firstSel = GainItems()(0)
                End If

                If firstSel IsNot Nothing Then
                    If firstSel.SubItems(lsAlbumVolume).Text = "" Then
                        If blnFromGain Then
                            If mnuSelectedFiles.Checked Then
                                For Each itmX As Mp3ListItem In GainItems()
                                    If itmX.Marked Then prgTot.Maximum += 1
                                Next
                            Else
                                prgTot.Maximum += GainItems().Count
                            End If
                        End If

                        Dim items As New List(Of Mp3ListItem)()
                        For Each itmX As Mp3ListItem In GainItems()
                            If IsInJob(itmX) Then
                                items.Add(itmX)
                            ElseIf itmX.StatusTag <> "X" Then
                                itmX.StatusTag = "N"
                            End If
                        Next

                        QueueJob(MakeAlbumJob(items, Nothing))
                        RunQueuedJobs()
                    End If
                End If
            End If

            SetStatus("")
            EndBusy()

            If Not blnFromGain Then
                prgTot.Value = 0
                UpdateCaptionPercentage("")
                ShowBulkErrors()
            End If

            blnCurrentlyProcessing = False
            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("Album", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ''' <summary>Queues the album gain change of one file, if it needs one.</summary>
    Private Sub QueueAlbumGainChange(itmX As Mp3ListItem)
        Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)
        If (mp3Inf.AlbumMp3Gain <> 0) AndAlso Not blnCancel Then
            QueueJob(MakeGainJob(itmX, mp3Inf, mp3Inf.AlbumMp3Gain))
        End If
    End Sub

    ''' <summary>
    ''' "Each folder is an album": analyzes the folder (if needed) and then queues the
    ''' gain changes of its files.
    ''' </summary>
    Private Sub QueueAlbumWithGain(grp As List(Of Mp3ListItem))
        Dim needed As New List(Of Mp3ListItem)()
        For Each it As Mp3ListItem In grp
            If flsMaster(it.Name).AlbumdBGain = NOREALNUM Then needed.Add(it)
        Next

        If needed.Count = 0 Then
            For Each it As Mp3ListItem In grp
                QueueAlbumGainChange(it)
            Next
            Exit Sub
        End If

        QueueJob(MakeAlbumJob(grp,
            Sub()
                For Each it As Mp3ListItem In grp
                    If needed.Contains(it) AndAlso flsMaster(it.Name).AlbumMp3Gain = 0 Then IncTot(1)
                    QueueAlbumGainChange(it)
                Next
                UpdateProgressCaption()
            End Sub))
    End Sub

    Private Sub AlbumGain()
        Try
            Dim blnNeedAnalysis As Boolean
            Dim mp3Inf As Mp3Info

            glErrCount = 0

            If mnuSelectedFiles.Checked Then
                prgTot.Value = 0
                UpdateCaptionPercentage("0")
                prgTot.Maximum = 1
                For Each itmX As Mp3ListItem In GainItems()
                    itmX.StatusTag = "U"
                    If itmX.Selected Then
                        prgTot.Maximum += 1
                        itmX.Marked = True
                    Else
                        itmX.Marked = False
                    End If
                Next
                If prgTot.Maximum > 1 Then prgTot.Maximum -= 1
            Else
                For Each itmX As Mp3ListItem In GainItems()
                    itmX.StatusTag = "U"
                Next
                prgTot.Maximum = Math.Max(1, GainItems().Count)
            End If

            blnCancel = False

            blnNeedAnalysis = False

            For Each itmX As Mp3ListItem In GainItems()
                If itmX.StatusTag = "U" Then
                    If IsInJob(itmX) Then
                        mp3Inf = flsMaster(itmX.Name)
                        If mp3Inf.AlbumdBGain = NOREALNUM Then
                            If mnuEachAlbum.Checked Then
                                ClearAlbumResults(itmX.SubItems(glPath).Text)
                            End If
                            blnNeedAnalysis = True
                        End If
                    End If
                End If
            Next

            If mnuEachAlbum.Checked Then
                prgTot.Maximum = 1
                For Each itmX As Mp3ListItem In GainItems()
                    If IsInJob(itmX) Then
                        If itmX.SubItems(lsAlbumVolume).Text = "" Then
                            prgTot.Maximum += 2
                        Else
                            mp3Inf = flsMaster(itmX.Name)
                            If mp3Inf.AlbumMp3Gain <> 0 Then
                                prgTot.Maximum += 1
                            End If
                        End If
                    End If
                Next
                If prgTot.Maximum > 1 Then prgTot.Maximum -= 1
            End If

            If blnNeedAnalysis AndAlso Not mnuEachAlbum.Checked Then
                Album(True)
            End If

            blnCurrentlyProcessing = True
            blnAllowProcessCancel = False

            BeginBusy()

            If Not blnCancel Then
                If mnuEachAlbum.Checked Then
                    For Each grp As List(Of Mp3ListItem) In AlbumGroups(Function(it) True)
                        QueueAlbumWithGain(grp)
                    Next
                Else
                    For Each itmX As Mp3ListItem In GainItems()
                        If IsInJob(itmX) Then QueueAlbumGainChange(itmX)
                    Next
                End If
                RunQueuedJobs()
            End If

            SetStatus("")
            EndBusy()
            blnCurrentlyProcessing = False

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            ShowBulkErrors()

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("AlbumGain", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ' ------------------------------------------------------------------ constant gain
    Private Sub ConstGain()
        Try
            glErrCount = 0

            ShowModal(frmGetGain)

            If Not frmGetGain.blnGotGain Then Exit Sub
            If frmGetGain.intGainChange = 0 Then Exit Sub

            ConstGainRun(frmGetGain.intGainChange, frmGetGain.chkConstOneChannel.Checked, frmGetGain.optLeft.Checked)

        Catch ex As Exception
            HandleError("ConstGain", ex)
        End Try
    End Sub

    ''' <summary>Constant gain of <paramref name="intGainChange"/> mp3 gain steps on the files of the job.</summary>
    Private Sub ConstGainRun(intGainChange As Integer, blnOneChannel As Boolean, blnLeft As Boolean)
        Try
            glErrCount = 0
            blnCancel = False
            blnCurrentlyProcessing = True
            blnAllowProcessCancel = False
            BeginBusy()

            prgTot.Value = 0
            prgTot.Maximum = 1
            For Each itmX As Mp3ListItem In GainItems()
                itmX.StatusTag = "Y"
                If mnuSelectedFiles.Checked Then
                    If itmX.Selected Then
                        prgTot.Maximum += 1
                        itmX.Marked = True
                    Else
                        itmX.Marked = False
                    End If
                Else
                    prgTot.Maximum += 1
                End If
            Next
            If prgTot.Maximum > 1 Then prgTot.Maximum -= 1

            UpdateCaptionPercentage("0")

            ApplyConstGain(intGainChange, blnOneChannel, blnLeft)

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            For Each itmX As Mp3ListItem In GainItems()
                itmX.StatusTag = ""
            Next

            EndBusy()
            blnCurrentlyProcessing = False

            ShowBulkErrors()

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("ConstGain", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    Private Function MakeConstGainJob(itmX As Mp3ListItem, intGainChange As Integer,
                                      blnSingleChannel As Boolean, blnLeftChannel As Boolean) As BackEndJob
        Dim strCmd As String = BackEnd & " "
        Dim strStatus As String
        Dim strDBChange As String = Format(CDbl(intGainChange) * 1.505, "0.0")

        If blnSingleChannel Then
            If blnLeftChannel Then
                strStatus = Replace(Replace(GetLocalString("frmMain.LCL_CHANGING_LEFT",
                    "Changing gain of channel 1 (Left) by %%dbGain%%dB : %%filename%%"),
                    "%%dbGain%%", strDBChange), "%%filename%%", itmX.Text)
                strCmd &= "/l0 " & intGainChange & " "
            Else
                strStatus = Replace(Replace(GetLocalString("frmMain.LCL_CHANGING_RIGHT",
                    "Changing gain of channel 2 (Right) by %%dbGain%%dB : %%filename%%"),
                    "%%dbGain%%", strDBChange), "%%filename%%", itmX.Text)
                strCmd &= "/l1 " & intGainChange & " "
            End If
        Else
            strStatus = Replace(Replace(GetLocalString("frmMain.LCL_CHANGING_GAIN",
                "Changing gain by %%dbGain%%dB : %%filename%%"),
                "%%dbGain%%", strDBChange), "%%filename%%", itmX.Text)
            strCmd &= "/g " & intGainChange & " "
        End If

        strCmd &= GainSwitches() & Quoted(itmX)

        Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)
        Return MakeModifyJob(itmX, strCmd, strStatus, True, True,
            Sub(strBlah As String)
                LogChange(itmX.Text, intGainChange)
                If mp3Inf.CurrMaxAmp <> NOREALNUM Then
                    mp3Inf.AlterDb(-CDbl(intGainChange) * FIVELOG10TWO)
                    DispJunk(itmX, mp3Inf)
                End If
            End Sub)
    End Function

    Private Sub ApplyConstGain(intGainChange As Integer,
                               Optional blnSingleChannel As Boolean = False,
                               Optional blnLeftChannel As Boolean = True)
        Try
            If intGainChange = 0 Then Exit Sub

            For Each itmX As Mp3ListItem In GainItems()
                If IsInJob(itmX) AndAlso (itmX.StatusTag = "Y") Then
                    QueueJob(MakeConstGainJob(itmX, intGainChange, blnSingleChannel, blnLeftChannel))
                End If
            Next
            RunQueuedJobs()

            SetStatus("")

        Catch ex As Exception
            HandleError("ApplyConstGain", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ' ------------------------------------------------------------------ track ("radio") analysis
    ''' <summary>
    ''' Track analysis (or max amplitude only) of one file. <paramref name="onAnalyzed"/>
    ''' (may be Nothing) runs after the results were stored.
    ''' </summary>
    Private Function MakeRadioJob(itmX As Mp3ListItem, mp3Inf As Mp3Info, blnMaxOnly As Boolean,
                                  blnCancelable As Boolean, onAnalyzed As Action) As BackEndJob
        Dim strCmd As String = BackEnd & " /o "

        If mnuKeepTime.Checked Then strCmd &= "/p "
        If blnMaxOnly Then strCmd &= "/x "
        If mnuReckless.Checked Then strCmd &= "/f "
        If mnuSkipTags.Checked Then strCmd &= "/s s "
        If mnuReCalcTags.Checked Then strCmd &= "/s r "
        If Not blnShowFileStatus Then strCmd &= "/q "
        strCmd &= Quoted(itmX)

        Dim job As New BackEndJob()
        job.Item = itmX
        job.CommandLine = strCmd
        job.StatusText = Replace(GetLocalString("frmMain.LCL_ANALYZING", "Analyzing %%filename%%"), "%%filename%%", itmX.Text)
        job.Cancelable = blnCancelable
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                CheckFileNameOkay(itmX.Name, mp3Inf.mLongPathName)
                RadioResult(itmX, mp3Inf, strBlah, blnMaxOnly)
                If onAnalyzed IsNot Nothing Then onAnalyzed()
            End Sub
        Return job
    End Function

    ''' <summary>Stores the result of a track analysis (second half of the VB6 RadioSingleFile).</summary>
    Private Sub RadioResult(itmX As Mp3ListItem, mp3Inf As Mp3Info, strBlah As String, blnMaxOnly As Boolean)
        Try
            Dim arrTokens() As String

            strBlah = Replace(strBlah, vbCrLf, vbTab)
            arrTokens = SplitVB6(strBlah, vbTab)
            If UBound(arrTokens) < 18 Then
                If Not blnCancel Then
                    If UBound(arrTokens) >= 6 AndAlso InStr(arrTokens(6), itmX.Text) > 0 Then
                        LogErr(GetLocalString("frmMain.LCL_ERROR_ANALYZING", "Error while analyzing") & ": " & arrTokens(6))
                    Else
                        LogErr(Replace(GetLocalString("frmMain.LCL_FILE_ERROR_ANALYZING", "Error while analyzing %%filename%%"),
                                       "%%filename%%", itmX.Text))
                    End If
                End If
            Else
                mp3Inf.ResetVals()
                mp3Inf.CurrMaxAmp = CDbl(Val(arrTokens(9)))
                If Not blnMaxOnly Then
                    mp3Inf.RadiodBGain = CDbl(Val(arrTokens(8)))
                    LogRadioAnalysis(itmX.Text, Math.Round(CDbl(Val(arrTokens(9)))), CDbl(Val(arrTokens(8))))
                End If
                mp3Inf.CurrMaxGain = CInt(Val(arrTokens(10)))
                mp3Inf.CurrMinGain = CInt(Val(arrTokens(11)))
                mp3Inf.ModifydBGain = dblGainAdjust
                DispJunk(itmX, mp3Inf)
            End If

        Catch ex As Exception
            HandleError("RadioSingleFile", ex)
        End Try
    End Sub

    ''' <summary>Does this file still need the (track / max amplitude) analysis?</summary>
    Private Function NeedsRadioAnalysis(mp3Inf As Mp3Info) As Boolean
        If blnMaxAmpOnly Then Return mp3Inf.CurrMaxAmp = NOREALNUM
        Return mp3Inf.RadiodBGain = NOREALNUM
    End Function

    Private Sub Radio()
        Try
            Dim mp3Inf As Mp3Info

            blnCancel = False
            blnCurrentlyProcessing = True
            blnAllowProcessCancel = True

            BeginBusy()

            glErrCount = 0
            prgTot.Value = 0
            prgTot.Maximum = 1

            For Each itmX As Mp3ListItem In GainItems()
                If mnuSelectedFiles.Checked Then
                    If itmX.Selected Then
                        itmX.Marked = True
                        If NeedsRadioAnalysis(flsMaster(itmX.Name)) Then prgTot.Maximum += 1
                    Else
                        itmX.Marked = False
                    End If
                Else
                    If NeedsRadioAnalysis(flsMaster(itmX.Name)) Then prgTot.Maximum += 1
                End If
            Next

            If prgTot.Maximum > 1 Then prgTot.Maximum -= 1

            UpdateCaptionPercentage("0")

            For Each itmX As Mp3ListItem In GainItems()
                If IsInJob(itmX) Then
                    mp3Inf = flsMaster(itmX.Name)
                    If NeedsRadioAnalysis(mp3Inf) Then
                        QueueJob(MakeRadioJob(itmX, mp3Inf, blnMaxAmpOnly, True,
                                              Sub()
                                                  IncTot(1)
                                                  UpdateProgressCaption()
                                              End Sub))
                    End If
                End If
            Next
            RunQueuedJobs()

            SetStatus("")
            EndBusy()
            blnCurrentlyProcessing = False

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            ShowBulkErrors()

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("Radio", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ''' <summary>Queues the track gain change of one file, if it needs one.</summary>
    Private Sub QueueRadioGainChange(itmX As Mp3ListItem, mp3Inf As Mp3Info)
        If (mp3Inf.RadioMp3Gain <> 0 OrElse
                (mnuDontAddClipping.Checked AndAlso mp3Inf.MaxNoclipMp3Gain < 0)) _
            AndAlso Not blnCancel Then

            Dim intGainChange As Integer = mp3Inf.RadioMp3Gain

            If mnuDontAddClipping.Checked Then
                If mp3Inf.CurrMaxAmp <> NOREALNUM Then
                    If mp3Inf.MaxNoclipMp3Gain < mp3Inf.RadioMp3Gain Then
                        intGainChange = mp3Inf.MaxNoclipMp3Gain
                    End If
                End If
            End If

            QueueJob(MakeGainJob(itmX, mp3Inf, intGainChange))
        End If
    End Sub

    ''' <summary>Track gain of one file: analysis first if needed, then the gain change.</summary>
    Private Sub QueueRadioGain(itmX As Mp3ListItem)
        Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)
        If mp3Inf.RadiodBGain = NOREALNUM Then
            QueueJob(MakeRadioJob(itmX, mp3Inf, False, True,
                Sub()
                    If (mp3Inf.RadioMp3Gain = 0) AndAlso
                       ((Not mnuDontAddClipping.Checked) OrElse mp3Inf.MaxNoclipMp3Gain >= 0) Then
                        IncTot(2)
                    Else
                        IncTot(1)
                    End If
                    QueueRadioGainChange(itmX, mp3Inf)
                    UpdateProgressCaption()
                End Sub))
        Else
            QueueRadioGainChange(itmX, mp3Inf)
        End If
    End Sub

    Private Sub RadioGain()
        Try
            Dim mp3Inf As Mp3Info

            glErrCount = 0

            blnCancel = False

            prgTot.Value = 0
            UpdateCaptionPercentage("0")

            prgTot.Maximum = 1
            For Each itmX As Mp3ListItem In GainItems()
                Dim blnCount As Boolean = True
                If mnuSelectedFiles.Checked Then
                    itmX.Marked = itmX.Selected
                    blnCount = itmX.Selected
                End If
                If blnCount Then
                    mp3Inf = flsMaster(itmX.Name)
                    If mp3Inf.RadiodBGain = NOREALNUM Then
                        prgTot.Maximum += 2
                    ElseIf mp3Inf.RadioMp3Gain <> 0 Then
                        prgTot.Maximum += 1
                    ElseIf mnuDontAddClipping.Checked AndAlso mp3Inf.MaxNoclipMp3Gain < 0 Then
                        prgTot.Maximum += 1
                    End If
                End If
            Next
            If prgTot.Maximum > 1 Then prgTot.Maximum -= 1

            blnCurrentlyProcessing = True
            blnAllowProcessCancel = False

            BeginBusy()

            For Each itmX As Mp3ListItem In GainItems()
                If IsInJob(itmX) Then QueueRadioGain(itmX)
            Next
            RunQueuedJobs()

            SetStatus("")
            EndBusy()
            blnCurrentlyProcessing = False

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            ShowBulkErrors()

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("RadioGain", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ' ------------------------------------------------------------------ "maximizing" features
    Private Function SetNextAlbumGroupTags() As Boolean
        Dim blnHaveFolder As Boolean = False
        Dim strFolder As String = ""

        For Each itmX As Mp3ListItem In GainItems()
            If itmX.StatusTag = "Y" Then itmX.StatusTag = "F"
            If itmX.StatusTag = "U" Then
                If blnHaveFolder Then
                    If itmX.SubItems(glPath).Text = strFolder Then
                        itmX.StatusTag = "Y"
                    End If
                Else
                    strFolder = itmX.SubItems(glPath).Text
                    blnHaveFolder = True
                    itmX.StatusTag = "Y"
                End If
            End If
        Next

        Return blnHaveFolder
    End Function

    Private Sub GroupMaxNoClipGain()
        Try
            Dim intMaxNoClip As Integer
            Dim mp3Inf As Mp3Info
            Dim blnDoneLooping As Boolean

            blnCancel = False
            blnCurrentlyProcessing = True
            blnAllowProcessCancel = False
            BeginBusy()

            glErrCount = 0

            blnMaxAmpOnly = True

            prgTot.Value = 0
            prgTot.Maximum = 1
            For Each itmX As Mp3ListItem In GainItems()

                If mnuEachAlbum.Checked Then
                    itmX.StatusTag = "U" '"U"nprocessed
                Else
                    itmX.StatusTag = "Y"
                End If

                If mnuSelectedFiles.Checked Then
                    If itmX.Selected Then
                        If flsMaster(itmX.Name).CurrMaxAmp = NOREALNUM Then
                            prgTot.Maximum += 1
                        End If
                        prgTot.Maximum += 1
                        itmX.Marked = True
                    Else
                        itmX.Marked = False
                    End If
                Else
                    If flsMaster(itmX.Name).CurrMaxAmp = NOREALNUM Then
                        prgTot.Maximum += 1
                    End If
                    prgTot.Maximum += 1
                End If
            Next
            If prgTot.Maximum > 1 Then prgTot.Maximum -= 1

            blnDoneLooping = False

            UpdateCaptionPercentage("0")

            If mnuEachAlbum.Checked Then
                blnDoneLooping = Not SetNextAlbumGroupTags()
            End If

            While (Not blnDoneLooping) AndAlso (Not blnCancel)
                ' Scan through list and find maximum noclip gain

                ' Run Radio Analysis if necessary, just getting Max Amp (several files at once)
                For Each itmX As Mp3ListItem In GainItems()
                    If IsInJob(itmX) AndAlso (itmX.StatusTag = "Y") Then
                        mp3Inf = flsMaster(itmX.Name)
                        If mp3Inf.CurrMaxAmp = NOREALNUM Then
                            QueueJob(MakeRadioJob(itmX, mp3Inf, True, False,
                                                  Sub()
                                                      IncTot(1)
                                                      UpdateProgressCaption()
                                                  End Sub))
                        End If
                    End If
                Next
                RunQueuedJobs()

                ' Find Minimum Max Amp for all files
                intMaxNoClip = 1000

                For Each itmX As Mp3ListItem In GainItems()
                    If IsInJob(itmX) AndAlso (itmX.StatusTag = "Y") Then
                        mp3Inf = flsMaster(itmX.Name)
                        If mp3Inf.CurrMaxAmp <> NOREALNUM Then
                            If mp3Inf.MaxNoclipMp3Gain < intMaxNoClip Then
                                intMaxNoClip = mp3Inf.MaxNoclipMp3Gain
                            End If
                        End If
                    End If
                Next

                If intMaxNoClip = 0 Then
                    For Each itmX As Mp3ListItem In GainItems()
                        If IsInJob(itmX) AndAlso (itmX.StatusTag = "Y") Then
                            IncTot(1)
                        End If
                    Next
                End If

                ' Now that we have it, use it
                If (intMaxNoClip <> 1000) AndAlso (Not blnCancel) Then
                    ApplyConstGain(intMaxNoClip)
                End If

                If mnuEachAlbum.Checked Then
                    blnDoneLooping = Not SetNextAlbumGroupTags()
                Else
                    blnDoneLooping = True
                End If

            End While

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            blnMaxAmpOnly = False

            ShowBulkErrors()

            EndBusy()
            blnCurrentlyProcessing = False

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("GroupMaxNoClipGain", ex)
            blnMaxAmpOnly = False
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ''' <summary>Queues the "max no-clip" gain change of one file, if it needs one.</summary>
    Private Sub QueueMaxNoClipChange(itmX As Mp3ListItem, mp3Inf As Mp3Info)
        If mp3Inf.MaxNoclipMp3Gain <> 0 AndAlso Not blnCancel Then
            QueueJob(MakeGainJob(itmX, mp3Inf, mp3Inf.MaxNoclipMp3Gain))
        End If
    End Sub

    ''' <summary>Max no-clip gain of one file: max amplitude first if needed, then the gain change.</summary>
    Private Sub QueueMaxNoClip(itmX As Mp3ListItem)
        Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)
        If mp3Inf.CurrMaxAmp = NOREALNUM Then
            QueueJob(MakeRadioJob(itmX, mp3Inf, True, True,
                Sub()
                    If mp3Inf.MaxNoclipMp3Gain = 0 Then
                        IncTot(2)
                    Else
                        IncTot(1)
                    End If
                    QueueMaxNoClipChange(itmX, mp3Inf)
                    UpdateProgressCaption()
                End Sub))
        Else
            QueueMaxNoClipChange(itmX, mp3Inf)
        End If
    End Sub

    Private Sub MaxNoClipGain()
        Try
            Dim mp3Inf As Mp3Info

            glErrCount = 0

            blnCancel = False

            prgTot.Value = 0

            UpdateCaptionPercentage("0")

            prgTot.Maximum = 1
            For Each itmX As Mp3ListItem In GainItems()
                Dim blnCount As Boolean = True
                If mnuSelectedFiles.Checked Then
                    itmX.Marked = itmX.Selected
                    blnCount = itmX.Selected
                End If
                If blnCount Then
                    mp3Inf = flsMaster(itmX.Name)
                    If mp3Inf.CurrMaxAmp = NOREALNUM Then
                        prgTot.Maximum += 2
                    ElseIf mp3Inf.MaxNoclipMp3Gain <> 0 Then
                        prgTot.Maximum += 1
                    End If
                End If
            Next
            If prgTot.Maximum > 1 Then prgTot.Maximum -= 1

            blnCurrentlyProcessing = True
            blnAllowProcessCancel = False

            BeginBusy()

            For Each itmX As Mp3ListItem In GainItems()
                If IsInJob(itmX) Then QueueMaxNoClip(itmX)
            Next
            RunQueuedJobs()

            SetStatus("")
            EndBusy()
            blnCurrentlyProcessing = False

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            ShowBulkErrors()

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("MaxNoClipGain", ex)
            blnMaxAmpOnly = False
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ' ------------------------------------------------------------------ undo / remove tags
    Private Sub DeleteFileTags()
        Try
            For Each itmX As Mp3ListItem In GainItems()
                If IsInJob(itmX) AndAlso (itmX.StatusTag = "Y") Then
                    Dim strCmd As String = BackEnd & " /o /s d "
                    If Not blnShowFileStatus Then strCmd &= "/q "
                    If mnuKeepTime.Checked Then strCmd &= "/p "
                    strCmd &= Quoted(itmX)

                    QueueJob(MakeModifyJob(itmX, strCmd,
                        Replace(GetLocalString("frmMain.LCL_REMOVING_TAGS", "Removing MP3Gain tags from %%filename%%"),
                                "%%filename%%", itmX.Text),
                        False, False, Nothing))
                End If
            Next
            RunQueuedJobs()

            SetStatus("")

        Catch ex As Exception
            HandleError("DeleteFileTags", ex)
        End Try
    End Sub

    Private Function MakeUndoJob(itmX As Mp3ListItem) As BackEndJob
        Dim strCmd As String = BackEnd & " /o /u "
        If blnUseTempFiles Then strCmd &= "/t "
        If Not blnShowFileStatus Then strCmd &= "/q "
        If mnuKeepTime.Checked Then strCmd &= "/p "
        If mnuReckless.Checked Then strCmd &= "/f "
        strCmd &= Quoted(itmX)

        Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)
        Return MakeModifyJob(itmX, strCmd,
            Replace(GetLocalString("frmMain.LCL_UNDOING_CHANGES", "Un-doing MP3Gain changes to %%filename%%"),
                    "%%filename%%", itmX.Text),
            True, True,
            Sub(strBlah As String)
                Dim arrRows() As String = Split(strBlah, vbCrLf)
                If UBound(arrRows) >= 1 Then
                    Dim arrValues() As String = Split(arrRows(1), vbTab)
                    If UBound(arrValues) >= 1 Then
                        Dim intGainChange As Integer = CInt(Val(arrValues(1)))
                        LogChange(itmX.Text, intGainChange)
                        mp3Inf.AlterDb(-CDbl(intGainChange) * FIVELOG10TWO)
                        DispJunk(itmX, mp3Inf)
                    End If
                End If
            End Sub)
    End Function

    Private Sub UndoFileGain()
        Try
            For Each itmX As Mp3ListItem In GainItems()
                If IsInJob(itmX) AndAlso (itmX.StatusTag = "Y") Then
                    QueueJob(MakeUndoJob(itmX))
                End If
            Next
            RunQueuedJobs()

            SetStatus("")

        Catch ex As Exception
            HandleError("UndoFileGain", ex)
        End Try
    End Sub

    Private Sub DoFileAction(doWhat As TagAction)
        Try
            glErrCount = 0

            blnCancel = False
            blnCurrentlyProcessing = True
            blnAllowProcessCancel = False
            BeginBusy()

            prgTot.Value = 0
            prgTot.Maximum = 1
            For Each itmX As Mp3ListItem In GainItems()
                itmX.StatusTag = "Y"
                If mnuSelectedFiles.Checked Then
                    If itmX.Selected Then
                        prgTot.Maximum += 1
                        itmX.Marked = True
                    Else
                        itmX.Marked = False
                    End If
                Else
                    prgTot.Maximum += 1
                End If
            Next
            If prgTot.Maximum > 1 Then prgTot.Maximum -= 1

            UpdateCaptionPercentage("0")

            Select Case doWhat
                Case TagAction.taUndoGain
                    UndoFileGain()
                Case TagAction.taDeleteTags
                    DeleteFileTags()
            End Select

            prgTot.Value = 0
            UpdateCaptionPercentage("")

            For Each itmX As Mp3ListItem In GainItems()
                itmX.StatusTag = ""
            Next

            EndBusy()
            blnCurrentlyProcessing = False

            ShowBulkErrors()

            If blnExitWhenDone Then UnloadMe()

        Catch ex As Exception
            HandleError("UndoGain", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

End Class
