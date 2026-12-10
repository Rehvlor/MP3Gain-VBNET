'
'  frmMain.Files.vb - Main form, part 2: the file list
'  (adding files, folders and play lists, showing the results, sorting)
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of frmMain.frm
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Partial Public Class frmMain

    ''' <summary>VB6 Split returned an empty array for an empty string; VB.NET returns {""}.</summary>
    Private Shared Function SplitVB6(strText As String, strDelimiter As String) As String()
        If String.IsNullOrEmpty(strText) Then Return New String() {}
        Return Split(strText, strDelimiter)
    End Function

    ' ------------------------------------------------------------------ clearing
    ''' <summary>"#" of the last file added; back to 0 when the list is empty (the next file is 1 again).</summary>
    Private intNextPosition As Integer

    Private Sub ResetAfterEmptyList()
        intNextPosition = 0
        EnableJunk(False)
        txtTarget.Enabled = True
        mnuAddFile.Enabled = True
        mnuAddFolder.Enabled = True
        lstvMain.AllowDrop = True
        mnuEachAlbum.Enabled = True
        mnuLogs.Enabled = True
        mnuSelectedFiles.Enabled = True
        tbAddFiles.Enabled = True
        tbAddFolder.Enabled = True
        cmdExit.Enabled = True
        mnuLoadAnalysis.Enabled = True
        blnListChangeable = True
    End Sub

    Private Sub ClearAll()
        Try
            lstvMain.Items.Clear()
            itemsByKey.Clear()
            flsMaster.Clear()
            stbPanel3.Text = "0"
            ResetAfterEmptyList()
        Catch ex As Exception
            HandleError("ClearAll", ex)
        End Try
    End Sub

    Private Sub ClearFiles()
        Try
            lstvMain.BeginUpdate()
            Try
                For Each itmX As Mp3ListItem In lstvMain.SelectedItems.Cast(Of Mp3ListItem)().ToList()
                    flsMaster.Remove(itmX.Name)
                    itemsByKey.Remove(itmX.Name)
                    lstvMain.Items.Remove(itmX)
                Next
            Finally
                lstvMain.EndUpdate()
            End Try

            If lstvMain.Items.Count = 0 Then
                ResetAfterEmptyList()
            End If

            stbPanel3.Text = CStr(lstvMain.Items.Count)
        Catch ex As Exception
            HandleError("ClearFiles", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ Yes / Yes to all / No / No to all / Cancel
    Public Function YesNoAllFile(strCaption As String, strError As String, strFile As String, strQuestion As String) As Integer
        Try
            Dim f As frmReadOnly = frmReadOnly
            Dim strSaveCaption As String = f.Text
            Dim strSaveError As String = f.lblTitle.Text
            Dim strSaveQuestion As String = f.Label1.Text

            f.Text = strCaption
            f.lblTitle.Text = strError
            f.lblFile.Text = Replace(strFile, "&", "&&")
            f.Label1.Text = strQuestion

            ShowModal(f)

            f.Text = strSaveCaption
            f.lblTitle.Text = strSaveError
            f.lblFile.Text = ""
            f.Label1.Text = strSaveQuestion

            Return f.intResponse
        Catch ex As Exception
            HandleError("YesNoAllFile", ex)
            Return 0
        End Try
    End Function

    ' ------------------------------------------------------------------ reading the files being added
    ''' <summary>
    ''' Set by RunAdding: the properties (format, bit rate) and the stored tags of each
    ''' new file are not read at once but afterwards, several files at a time. Adding
    ''' files never analyzes them and never runs mp3gain.exe: only what the file
    ''' already says is shown. The analysis is done by Start (or the Analysis button).
    ''' </summary>
    Private blnDeferAddWork As Boolean
    Private ReadOnly deferredFormatRows As New List(Of Mp3ListItem)()

    ''' <summary>Stored tags may be shown (not with "ignore tags", "re-calculate" or "skip tags while adding").</summary>
    Private Function UseStoredTags() As Boolean
        Return Not (mnuSkipTags.Checked OrElse mnuReCalcTags.Checked OrElse mnuSkipTagsWhileAdding.Checked)
    End Function

    ''' <summary>
    ''' The volume values already stored in the file's tags (what "mp3gain.exe /s c"
    ''' reports: REPLAYGAIN_TRACK_GAIN / _PEAK, REPLAYGAIN_ALBUM_GAIN, MP3GAIN_MINMAX)
    ''' into <paramref name="fileInfo"/>; True if there were any. In MP3 files only the
    ''' APEv2 tag counts, as for mp3gain.exe (ID3 ReplayGain frames may have been copied
    ''' from another file and the gain would then be applied from wrong values).
    ''' </summary>
    Private Function ApplyStoredGain(fmt As AudioFormatInfo, fileInfo As Mp3Info) As Boolean
        If fmt Is Nothing Then Return False
        Dim blnHaveTag As Boolean = False
        Dim strValue As String = Nothing
        Dim dbl As Double
        Dim tags As Dictionary(Of String, String) = If(fmt.Kind.StartsWith("mp"), fmt.ApeTags, fmt.Tags)

        If tags.TryGetValue("REPLAYGAIN_TRACK_GAIN", strValue) AndAlso TagNumber(strValue, dbl) Then
            fileInfo.RadiodBGain = dbl
            blnHaveTag = True
        End If
        If tags.TryGetValue("REPLAYGAIN_TRACK_PEAK", strValue) AndAlso TagNumber(strValue, dbl) AndAlso dbl >= 0 Then
            fileInfo.CurrMaxAmp = dbl * 32768.0
            blnHaveTag = True
        End If
        If tags.TryGetValue("MP3GAIN_MINMAX", strValue) Then
            Dim parts() As String = strValue.Split(","c)
            Dim intMin, intMax As Integer
            If parts.Length = 2 AndAlso Integer.TryParse(parts(0).Trim(), intMin) AndAlso Integer.TryParse(parts(1).Trim(), intMax) Then
                fileInfo.CurrMinGain = intMin
                fileInfo.CurrMaxGain = intMax
                blnHaveTag = True
            End If
        End If
        If tags.TryGetValue("REPLAYGAIN_ALBUM_GAIN", strValue) AndAlso TagNumber(strValue, dbl) Then
            fileInfo.AlbumdBGain = dbl
            blnHaveTag = True
        End If
        Return blnHaveTag
    End Function

    ''' <summary>Format, bit rate and stored volume of a new row, once its file was read.</summary>
    Private Sub ShowReadFile(itmX As Mp3ListItem, fmt As AudioFormatInfo)
        ' (a row being prepared is not in the list yet; a row removed in the meantime is skipped)
        If fmt Is Nothing OrElse (itmX.ListView IsNot Nothing AndAlso itmX.ListView IsNot lstvMain) Then Exit Sub
        If fmt.HasVideo OrElse IsVideoExtension(itmX.Text) Then
            ' a video: listed, only its audio is converted (to a new file)
            itmX.IsVideo = True
            Dim strKind As String = fmt.Format
            If strKind = "" Then strKind = UCase(Mid(Path.GetExtension(itmX.Text), 2))
            itmX.SubItems(lsFormat).Text = Replace(GetLocalString("frmMain.LCL_VIDEO_FORMAT", "Video (%%format%%)"), "%%format%%", strKind)
            itmX.SubItems(lsBitrate).Text = If(fmt.Kbps > 0, CStr(fmt.Kbps) & " kbps", "")
            itmX.SubItems(lsSampleRate).Text = SampleRateText(fmt.SampleRate)
            Exit Sub
        End If
        itmX.SubItems(lsFormat).Text = fmt.Format
        itmX.SubItems(lsBitrate).Text = If(fmt.Kbps > 0, CStr(fmt.Kbps) & " kbps", "")
        itmX.SubItems(lsSampleRate).Text = SampleRateText(fmt.SampleRate)

        Dim fileInfo As Mp3Info = Nothing
        If Not UseStoredTags() OrElse Not flsMaster.TryGetValue(itmX.Name, fileInfo) Then Exit Sub
        ' values loaded from a saved analysis in the meantime win (as when the tag was read first)
        If fileInfo.RadiodBGain <> NOREALNUM OrElse fileInfo.AlbumdBGain <> NOREALNUM OrElse
           fileInfo.CurrMaxAmp <> NOREALNUM Then Exit Sub
        If ApplyStoredGain(fmt, fileInfo) Then DispJunk(itmX, fileInfo)
    End Sub

    ''' <summary>After the files were listed: their properties and stored tags, read on several cores.</summary>
    Private Sub FinishDeferredAdds()
        Dim rows As Mp3ListItem() = deferredFormatRows.ToArray()
        deferredFormatRows.Clear()
        If rows.Length = 0 Then Exit Sub

        Dim paths(rows.Length - 1) As String
        For i As Integer = 0 To rows.Length - 1
            Dim inf As Mp3Info = Nothing
            If flsMaster.TryGetValue(rows(i).Name, inf) AndAlso Not String.IsNullOrEmpty(inf.mLongPathName) Then
                paths(i) = inf.mLongPathName
            Else
                paths(i) = rows(i).Text
            End If
        Next
        Dim results(rows.Length - 1) As AudioFormatInfo
        Dim readDone As New System.Collections.Concurrent.ConcurrentQueue(Of Integer)()
        Dim formats As Task = RunInOrder(rows.Length, OpenThreads(),
                                         Sub(i As Integer)
                                             results(i) = ReadAudioFormat(paths(i))
                                             readDone.Enqueue(i)
                                         End Sub)

        ' the total progress bar follows the reading; each row is filled in as soon as its file was read
        SetStatus(GetLocalString("frmMain.LCL_READING_FILES", "Reading the files..."))
        prgTot.Value = 0
        prgTot.Maximum = Math.Max(1, rows.Length)
        UpdateCaptionPercentage("0")
        Dim intShown As Integer = 0
        Dim swStep As New Diagnostics.Stopwatch()
        Dim paint As New ListPaintGate(lstvMain)
        Try
            Do
                Dim blnFinished As Boolean = formats.Wait(If(readDone.IsEmpty, 10, 0))
                If Not readDone.IsEmpty Then
                    swStep.Restart()
                    paint.Freeze()
                    Dim i As Integer
                    While swStep.ElapsedMilliseconds < StepMilliseconds AndAlso readDone.TryDequeue(i)
                        ShowReadFile(rows(i), results(i))
                        intShown += 1
                    End While
                    paint.AllowPaint()
                    prgTot.Value = Math.Min(prgTot.Maximum, intShown)
                    UpdateProgressCaption()
                End If
                If blnFinished AndAlso readDone.IsEmpty Then Exit Do
                Application.DoEvents()
            Loop
        Finally
            paint.Release()
            prgTot.Value = 0
            ClearProgressStatus() ' (UpdateCaptionPercentage("") would beep: reading files is not a job)
        End Try
    End Sub

    ' ------------------------------------------------------------------ adding one file
    ''' <summary>
    ''' Adds a file to the list (if it is not there yet) and returns its key,
    ''' or "" if it was not added.
    ''' </summary>
    Public Function AddSingleFile(strName As String) As String
        If blnCancel Then Return ""
        Dim e As DiskEntry
        Try
            e = GetDiskEntry(strName)
        Catch
            Return "" ' Can't check file
        End Try
        Return AddPreparedFile(strName, e.ShortPath, (e.Attributes And FileAttributes.ReadOnly) = FileAttributes.ReadOnly, Nothing)
    End Function

    ''' <summary>
    ''' Adds a file whose 8.3 name and read-only flag are known (and, if
    ''' <paramref name="fmt"/> is not Nothing, its properties and tags were read).
    ''' Returns its key, or "" if it was not added.
    ''' </summary>
    ''' <param name="batch">
    ''' If given, the new row is filled in completely but put in this list instead of the
    ''' ListView; the caller adds the whole batch at once (AddRowBatch), which is much faster.
    ''' </param>
    Friend Function AddPreparedFile(strName As String, strNameShort As String, blnReadOnly As Boolean,
                                     fmt As AudioFormatInfo, Optional batch As List(Of Mp3ListItem) = Nothing) As String
        Dim strResult As String = ""
        Try
            Dim gitmX As Mp3ListItem
            Dim fileInfo As Mp3Info
            Dim lngPathSplit As Integer
            Dim blnOkayAddIt As Boolean = False
            Dim strNewKeyVal As String

            If blnCancel Then Return ""
            ' only audio and video files (whatever way they come: dialog, folder, drag and drop, list, command line)
            If Not IsSupportedAudio(strName) Then Return ""

            If blnReadOnly Then
                If (Not blnIgnoreAllReadOnly) AndAlso (Not blnAddAllReadOnly) Then
                    frmReadOnly.lblFile.Text = Replace(strName, "&", "&&")

                    ShowModal(frmReadOnly)

                    Select Case frmReadOnly.intResponse
                        Case 0 'Yes
                            blnOkayAddIt = True
                        Case 1 'Yes to all
                            blnOkayAddIt = True
                            blnAddAllReadOnly = True
                        Case 2 'No
                        Case 3 'No to all
                            blnIgnoreAllReadOnly = True
                        Case Else 'Cancel
                            blnCancel = True
                            Return ""
                    End Select
                ElseIf blnAddAllReadOnly Then
                    blnOkayAddIt = True
                End If
            Else
                blnOkayAddIt = True
            End If

            If Not blnOkayAddIt Then Return ""

            Dim dblElapsed As Double = DateAndTime.Timer - sngShowAddedFilesTimer
            If dblElapsed > 1.0 OrElse dblElapsed < 0 Then
                sngShowAddedFilesTimer = CSng(DateAndTime.Timer)
                Application.DoEvents()
            End If

            strNewKeyVal = strNameShort

            If itemsByKey.ContainsKey(strNewKeyVal) Then
                ' No problem-- we already have this file in the list
                strResult = strNewKeyVal
            Else
                gitmX = New Mp3ListItem(strName)
                gitmX.Name = strNewKeyVal
                ' "#": the next number, kept by the file while it is in the list
                intNextPosition += 1
                gitmX.ListNumber = intNextPosition
                For i As Integer = 1 To lsNumber
                    gitmX.SubItems.Add("")
                Next i

                lngPathSplit = InStrRev(strName, "\")

                gitmX.SubItems(lsVolume).Text = " "
                gitmX.SubItems(lsClip).Text = ""
                gitmX.SubItems(lsRadioGain).Text = " "
                gitmX.SubItems(lsRadioClip).Text = ""
                gitmX.SubItems(lsMaxNoClip).Text = " "
                gitmX.SubItems(lsAlbumVolume).Text = " "
                gitmX.SubItems(lsAlbumGain).Text = " "
                gitmX.SubItems(lsAlbumClip).Text = ""
                gitmX.SubItems(glPath).Text = Strings.Left(strName, lngPathSplit)
                gitmX.SubItems(glFile).Text = Mid(strName, lngPathSplit + 1)
                gitmX.SubItems(lsMaxAmp).Text = " "
                If batch Is Nothing Then
                    lstvMain.Items.Add(gitmX)
                    stbPanel3.Text = CStr(lstvMain.Items.Count)
                Else
                    batch.Add(gitmX)
                End If
                itemsByKey.Add(strNewKeyVal, gitmX)

                fileInfo = New Mp3Info()
                fileInfo.ModifydBGain = dblGainAdjust
                fileInfo.mLongPathName = strName
                flsMaster(strNewKeyVal) = fileInfo

                ' only the current state of the file (properties and stored tags) is read: no analysis
                If fmt IsNot Nothing Then
                    ShowReadFile(gitmX, fmt)
                ElseIf blnDeferAddWork Then
                    deferredFormatRows.Add(gitmX)
                Else
                    ShowReadFile(gitmX, ReadAudioFormat(strName))
                End If

                strResult = strNewKeyVal

                gitmX.Selected = mnuSelectedFiles.Checked
            End If

            If batch Is Nothing AndAlso (Not mnuAlbum.Enabled) AndAlso (Not blnCurrentlyProcessing) Then EnableJunk(True)

        Catch ex As Exception
            HandleError("AddPreparedFile", ex)
        End Try
        Return strResult
    End Function

    ''' <summary>Puts the rows prepared by AddPreparedFile(..., batch) into the list in one go.</summary>
    Private Sub AddRowBatch(batch As List(Of Mp3ListItem))
        If batch.Count = 0 Then Exit Sub
        lstvMain.Items.AddRange(batch.ToArray())
        batch.Clear()
        stbPanel3.Text = CStr(lstvMain.Items.Count)
        If (Not mnuAlbum.Enabled) AndAlso (Not blnCurrentlyProcessing) Then EnableJunk(True)
    End Sub

    ' ------------------------------------------------------------------ opening many files on several threads
    ''' <summary>Files collected by the add commands while blnDeferAddWork is set, opened by FinishPendingAdds.</summary>
    Private ReadOnly pendingAddPaths As New List(Of String)()
    ''' <summary>8.3 name and attributes of the files found by the folder search (no need to ask again).</summary>
    Private ReadOnly pendingAddEntries As New Dictionary(Of String, DiskEntry)(StringComparer.OrdinalIgnoreCase)

    ''' <summary>
    ''' Threads used to open and read the files being added: all the threads of the processor
    ''' (opening a file is short work that mostly waits for the disk, so as many as possible at once).
    ''' </summary>
    Private Shared Function OpenThreads() As Integer
        Return MaxParallelJobs
    End Function

    ''' <summary>Rows put in the list together (one ListView call).</summary>
    Private Const RowsPerGroup As Integer = 50
    ''' <summary>At most this long filling the list before the window handles its messages again.</summary>
    Private Const StepMilliseconds As Integer = 100
    ''' <summary>While files are added the list is drawn again at most this often.</summary>
    Private Const PaintMilliseconds As Integer = 1000

    ''' <summary>
    ''' Keeps a ListView from being drawn while many rows are added or changed: drawing the list
    ''' takes 50 ms and more, so drawing it after every small group of rows would take most of
    ''' the time. The first rows are shown at once, then the list is drawn every PaintMilliseconds.
    ''' </summary>
    Private NotInheritable Class ListPaintGate
        Private ReadOnly lv As ListView
        Private ReadOnly sw As New Diagnostics.Stopwatch()
        Private blnFrozen As Boolean

        Public Sub New(lvList As ListView)
            lv = lvList
        End Sub

        ''' <summary>Before rows are added or changed.</summary>
        Public Sub Freeze()
            If blnFrozen Then Exit Sub
            lv.BeginUpdate()
            blnFrozen = True
        End Sub

        ''' <summary>After rows were added or changed: the list may be drawn if it was not drawn for a while.</summary>
        Public Sub AllowPaint()
            If blnFrozen AndAlso (Not sw.IsRunning OrElse sw.ElapsedMilliseconds >= PaintMilliseconds) Then
                Release()
                sw.Restart()
            End If
        End Sub

        ''' <summary>At the end: the list is drawn normally again.</summary>
        Public Sub Release()
            If Not blnFrozen Then Exit Sub
            blnFrozen = False
            lv.EndUpdate()
        End Sub
    End Class

    ''' <summary>Adds a file: collected for the parallel opening (RunAdding), or at once.</summary>
    Private Sub AddFileQueued(strName As String)
        If blnDeferAddWork Then
            pendingAddPaths.Add(strName)
        Else
            AddSingleFile(strName)
        End If
    End Sub

    ''' <summary>Animated total progress bar while the amount of work is not known yet (searching folders).</summary>
    Private Sub ProgressUnknown(blnOn As Boolean)
        prgTot.Value = 0
        prgTot.Style = If(blnOn, ProgressBarStyle.Marquee, ProgressBarStyle.Blocks)
        prgTot.MarqueeAnimationSpeed = If(blnOn, 30, 0)
    End Sub

    ''' <summary>The audio files of one folder and (with <paramref name="blnSubs"/>) its sub folders; sub folders are searched in parallel.</summary>
    Private Sub ScanFolder(strDir As String, blnSubs As Boolean, found As System.Collections.Concurrent.ConcurrentBag(Of DiskEntry))
        If blnCancel Then Exit Sub
        ' (no attribute skipped: hidden/system files too, like the VB6 code)
        Dim subDirs As New List(Of String)()
        Dim entries As New List(Of DiskEntry)()
        If ListFolder(strDir, entries) Then
            ' one listing gives the names, the 8.3 names and the attributes
            For Each e As DiskEntry In entries
                If (e.Attributes And FileAttributes.Directory) = FileAttributes.Directory Then
                    If blnSubs Then subDirs.Add(e.FullPath)
                ElseIf IsSupportedAudio(e.FullPath) Then
                    found.Add(e)
                End If
            Next
        Else
            Dim opts As New EnumerationOptions()
            opts.AttributesToSkip = 0
            opts.IgnoreInaccessible = True
            Try
                For Each fsi As FileSystemInfo In New DirectoryInfo(strDir).EnumerateFileSystemInfos("*", opts)
                    If blnCancel Then Exit Sub
                    If (fsi.Attributes And FileAttributes.Directory) = FileAttributes.Directory Then
                        If blnSubs Then subDirs.Add(fsi.FullName)
                    ElseIf IsSupportedAudio(fsi.Name) Then
                        Dim e As New DiskEntry()
                        e.FullPath = fsi.FullName ' 8.3 name and attributes asked later
                        found.Add(e)
                    End If
                Next
            Catch
                Exit Sub ' in case the path doesn't exist / can't be read
            End Try
        End If
        If subDirs.Count > 0 Then
            Dim po As New ParallelOptions()
            po.MaxDegreeOfParallelism = OpenThreads()
            Parallel.ForEach(subDirs, po, Sub(d As String) ScanFolder(d, blnSubs, found))
        End If
    End Sub

    ''' <summary>Searches a folder on other threads (animated bar, count in the status bar) and collects its audio files.</summary>
    Private Sub AddFolderTree(strPath As String, blnSubs As Boolean)
        Dim found As New System.Collections.Concurrent.ConcurrentBag(Of DiskEntry)()
        Dim t As Task = Task.Run(Sub() ScanFolder(strPath, blnSubs, found))
        ProgressUnknown(True)
        Try
            Do
                SetStatus(Replace(GetLocalString("frmMain.LCL_OPENING_FILES", "Opening the files... %%count%% found"),
                                  "%%count%%", CStr(found.Count)))
                If t.Wait(30) Then Exit Do
                Application.DoEvents()
            Loop
        Finally
            ProgressUnknown(False)
        End Try
        Dim lst As List(Of DiskEntry) = found.ToList()
        lst.Sort(Function(a As DiskEntry, b As DiskEntry) StringComparer.CurrentCultureIgnoreCase.Compare(a.FullPath, b.FullPath))
        For Each e As DiskEntry In lst
            If e.ShortPath IsNot Nothing Then pendingAddEntries(e.FullPath) = e
            AddFileQueued(e.FullPath)
        Next
    End Sub

    ''' <summary>
    ''' Opens the collected files on several threads: 8.3 name, attributes, format and
    ''' stored tags of each file. The rows are added in the order of the files as soon
    ''' as they are ready, and the total progress bar follows.
    ''' </summary>
    Private Sub FinishPendingAdds()
        Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim paths As New List(Of String)()
        For Each s As String In pendingAddPaths
            If seen.Add(s) Then paths.Add(s)
        Next
        pendingAddPaths.Clear()
        Dim n As Integer = paths.Count
        If n = 0 Then Exit Sub

        Dim shorts(n - 1) As String
        Dim states(n - 1) As Integer   ' 0 = being opened, 1 = ok, 2 = read-only, 3 = can't be opened
        Dim fmts(n - 1) As AudioFormatInfo
        Dim known As New Dictionary(Of String, DiskEntry)(pendingAddEntries, StringComparer.OrdinalIgnoreCase)
        pendingAddEntries.Clear()
        ' the files are taken in order: neighbouring files are read together and the rows come in order
        Dim t As Task = RunInOrder(n, OpenThreads(),
                    Sub(i As Integer)
                        Dim intState As Integer = 3
                        Try
                            ' 8.3 name and attributes: from the folder search, or one call for the file
                            Dim e As DiskEntry = Nothing
                            If Not known.TryGetValue(paths(i), e) Then e = GetDiskEntry(paths(i))
                            shorts(i) = e.ShortPath
                            Dim blnRO As Boolean = (e.Attributes And FileAttributes.ReadOnly) = FileAttributes.ReadOnly
                            fmts(i) = ReadAudioFormat(paths(i))
                            intState = If(blnRO, 2, 1)
                        Catch
                        End Try
                        Threading.Volatile.Write(states(i), intState)
                    End Sub)

        SetStatus(GetLocalString("frmMain.LCL_READING_FILES", "Reading the files..."))
        prgTot.Style = ProgressBarStyle.Blocks
        prgTot.Value = 0
        prgTot.Maximum = n
        UpdateCaptionPercentage("0")
        Dim intNext As Integer = 0
        Dim batch As New List(Of Mp3ListItem)()
        Dim swStep As New Diagnostics.Stopwatch()
        Dim paint As New ListPaintGate(lstvMain)
        Try
            Do
                Dim blnReady As Boolean = intNext < n AndAlso Threading.Volatile.Read(states(intNext)) <> 0
                Dim blnFinished As Boolean = t.Wait(If(blnReady, 0, 10))
                If blnReady Then
                    ' the rows that are ready (in the order of the files) are filled in off the list and
                    ' added in groups, for at most StepMilliseconds: the window stays alive and the list
                    ' grows while the files are being read
                    swStep.Restart()
                    paint.Freeze()
                    Do
                        Dim intGroupEnd As Integer = Math.Min(n, intNext + RowsPerGroup)
                        While intNext < intGroupEnd AndAlso Not blnCancel AndAlso Threading.Volatile.Read(states(intNext)) <> 0
                            If states(intNext) <> 3 Then
                                AddPreparedFile(paths(intNext), shorts(intNext), states(intNext) = 2, fmts(intNext), batch)
                            End If
                            intNext += 1
                        End While
                        AddRowBatch(batch)
                    Loop While intNext < n AndAlso Not blnCancel AndAlso swStep.ElapsedMilliseconds < StepMilliseconds AndAlso
                               Threading.Volatile.Read(states(intNext)) <> 0
                    paint.AllowPaint()
                    prgTot.Value = intNext
                    UpdateProgressCaption()
                End If
                If blnFinished AndAlso (intNext >= n OrElse blnCancel OrElse Threading.Volatile.Read(states(intNext)) = 0) Then Exit Do
                Application.DoEvents()
            Loop
        Finally
            AddRowBatch(batch) ' (rows prepared before a Cancel or an error)
            paint.Release()
            prgTot.Value = 0
            ClearProgressStatus() ' (UpdateCaptionPercentage("") would beep: opening files is not a job)
        End Try
    End Sub

    ''' <summary>Is the row a video? (Its audio is only extracted to a new file; the video is never changed.)</summary>
    Private Function IsVideoRow(itmX As Mp3ListItem) As Boolean
        Return itmX.IsVideo OrElse IsVideoExtension(itmX.Text)
    End Function

    ' ------------------------------------------------------------------ showing the results
    Private Sub SetRowColor(itmX As ListViewItem, c As Color)
        itmX.ForeColor = c
        itmX.SubItems(glPath).ForeColor = c
        itmX.SubItems(glFile).ForeColor = c
    End Sub

    Private Shared Function IsColor(c1 As Color, c2 As Color) As Boolean
        Return c1.ToArgb() = c2.ToArgb()
    End Function

    Public Sub DispJunk(itmX As Mp3ListItem, mp3Inf As Mp3Info)
        Try
            If itmX Is Nothing OrElse mp3Inf Is Nothing Then Exit Sub

            SetRowColor(itmX, Color.Black)

            If mp3Inf.RadiodBGain <> NOREALNUM Then
                itmX.SubItems(lsVolume).Text = Format(DEFAULTTARGET + mp3Inf.ModifydBGain - mp3Inf.RadiodBGain, "0.0")
                itmX.SubItems(lsRadioGain).Text = Format(CDbl(mp3Inf.RadioMp3Gain) * 1.505, "0.0")
            Else
                itmX.SubItems(lsVolume).Text = " "
                itmX.SubItems(lsRadioGain).Text = " "
            End If

            If mp3Inf.CurrMaxAmp <> NOREALNUM Then
                itmX.SubItems(lsMaxAmp).Text = CStr(Math.Round(mp3Inf.CurrMaxAmp))
                If mp3Inf.CurrMaxAmp < 1000000 Then
                    itmX.SubItems(lsMaxNoClip).Text = Format(CDbl(mp3Inf.MaxNoclipMp3Gain) * 1.505, "0.0")
                    If mp3Inf.MaxNoclipMp3Gain < 0 Then
                        itmX.SubItems(lsClip).Text = strClipYes
                        itmX.SubItems(lsClip).ForeColor = Color.Red
                        itmX.SubItems(lsMaxNoClip).ForeColor = Color.Red
                        SetRowColor(itmX, Color.Red)
                    Else
                        itmX.SubItems(lsMaxNoClip).ForeColor = Color.Black
                        itmX.SubItems(lsClip).Text = ""
                        itmX.SubItems(lsClip).ForeColor = Color.Black
                    End If
                Else
                    itmX.SubItems(lsMaxNoClip).Text = strClipMaybe
                    itmX.SubItems(lsMaxNoClip).ForeColor = Color.Blue
                    itmX.SubItems(lsClip).Text = strClipMaybe
                    itmX.SubItems(lsClip).ForeColor = Color.Blue
                    SetRowColor(itmX, Color.Blue)
                End If

                If mp3Inf.RadiodBGain <> NOREALNUM Then
                    If mp3Inf.CurrMaxAmp * 2.0 ^ (CDbl(mp3Inf.RadioMp3Gain) / 4.0) > 32767.0 Then
                        If mp3Inf.CurrMaxAmp * 2.0 ^ ((83.0 - (DEFAULTTARGET + mp3Inf.ModifydBGain - mp3Inf.RadiodBGain)) / 6.0206) > 32767.0 Then
                            itmX.SubItems(lsRadioClip).Text = strClipMaybe
                            itmX.SubItems(lsRadioClip).ForeColor = Color.Blue
                            SetRowColor(itmX, Color.Blue)
                        Else
                            itmX.SubItems(lsRadioClip).Text = strClipYes
                            itmX.SubItems(lsRadioClip).ForeColor = Color.Red
                            SetRowColor(itmX, Color.Red)
                        End If
                    Else
                        itmX.SubItems(lsRadioClip).Text = ""
                        itmX.SubItems(lsRadioClip).ForeColor = Color.Black
                    End If
                End If

                If mp3Inf.AlbumdBGain <> NOREALNUM Then
                    If mp3Inf.CurrMaxAmp * 2.0 ^ (CDbl(mp3Inf.AlbumMp3Gain) / 4.0) > 32767.0 Then
                        If mp3Inf.CurrMaxAmp * 2.0 ^ ((83.0 - (DEFAULTTARGET + mp3Inf.ModifydBGain - mp3Inf.AlbumdBGain)) / 6.0206) > 32767.0 Then
                            itmX.SubItems(lsAlbumClip).Text = strClipMaybe
                            itmX.SubItems(lsAlbumClip).ForeColor = Color.Blue
                            If IsColor(itmX.ForeColor, Color.Black) Then ' Don't change to blue if already red
                                SetRowColor(itmX, Color.Blue)
                            End If
                        Else
                            itmX.SubItems(lsAlbumClip).Text = strClipYes
                            itmX.SubItems(lsAlbumClip).ForeColor = Color.Red
                            SetRowColor(itmX, Color.Red)
                        End If
                    Else
                        itmX.SubItems(lsAlbumClip).Text = ""
                        itmX.SubItems(lsAlbumClip).ForeColor = Color.Black
                    End If
                End If
            Else
                itmX.SubItems(lsRadioClip).Text = ""
                itmX.SubItems(lsRadioClip).ForeColor = Color.Black
                itmX.SubItems(lsMaxNoClip).Text = " "
                itmX.SubItems(lsMaxNoClip).ForeColor = Color.Black
                itmX.SubItems(lsClip).Text = ""
                itmX.SubItems(lsClip).ForeColor = Color.Black
                itmX.SubItems(lsMaxAmp).Text = " "
                itmX.SubItems(lsAlbumClip).Text = ""
                itmX.SubItems(lsAlbumClip).ForeColor = Color.Black
            End If

            If mp3Inf.AlbumdBGain <> NOREALNUM Then
                itmX.SubItems(lsAlbumVolume).Text = Format(DEFAULTTARGET + mp3Inf.ModifydBGain - mp3Inf.AlbumdBGain, "0.0")
                itmX.SubItems(lsAlbumGain).Text = Format(CDbl(mp3Inf.AlbumMp3Gain) * 1.505, "0.0")
            Else
                itmX.SubItems(lsAlbumVolume).Text = " "
                itmX.SubItems(lsAlbumGain).Text = " "
            End If

        Catch ex As Exception
            HandleError("DispJunk", ex)
        End Try
    End Sub

    ''' <summary>Empties the result cells of a row (used before an album analysis).</summary>
    Private Sub ClearResultCells(itmX As Mp3ListItem)
        itmX.SubItems(lsVolume).Text = ""
        itmX.SubItems(lsRadioGain).Text = ""
        itmX.SubItems(lsRadioClip).Text = ""
        itmX.SubItems(lsMaxNoClip).Text = ""
        itmX.SubItems(lsAlbumVolume).Text = ""
        itmX.SubItems(lsAlbumGain).Text = ""
        itmX.SubItems(lsAlbumClip).Text = ""
        itmX.SubItems(lsMaxAmp).Text = ""
    End Sub

    ''' <summary>"Format" and "Bitrate" cells of a row, read from the file.</summary>
    Private Sub FillFormatCells(itmX As Mp3ListItem, strFile As String)
        Dim fmt As AudioFormatInfo = ReadAudioFormat(strFile)
        itmX.SubItems(lsFormat).Text = fmt.Format
        itmX.SubItems(lsBitrate).Text = If(fmt.Kbps > 0, CStr(fmt.Kbps) & " kbps", "")
        itmX.SubItems(lsSampleRate).Text = SampleRateText(fmt.SampleRate)
    End Sub

    ''' <summary>Start works when the list can be processed and "Apply Gain" and/or "Convert" is checked.</summary>

    Private Sub UpdateStartEnabled()
        tbStart.Enabled = tbGain.Enabled AndAlso (blnApplyGain OrElse blnReencode)
    End Sub

    ''' <summary>Enables/disables everything that must not be used while a job runs.</summary>
    Private Sub EnableJunk(blnEnableVal As Boolean)
        Try
            mnuLoadAnalysis.Enabled = blnEnableVal
            mnuSaveAnalysis.Enabled = blnEnableVal
            txtTarget.Enabled = blnEnableVal
            mnuLogs.Enabled = blnEnableVal
            tbAnalysis.Enabled = blnEnableVal
            tbGain.Enabled = blnEnableVal
            tbAddFiles.Enabled = blnEnableVal
            tbAddFolder.Enabled = blnEnableVal
            tbClearFiles.Enabled = blnEnableVal
            tbClearAll.Enabled = blnEnableVal
            mnuEachAlbum.Enabled = blnEnableVal
            mnuAddFile.Enabled = blnEnableVal
            mnuAddFolder.Enabled = blnEnableVal
            lstvMain.AllowDrop = blnEnableVal
            mnuClearAnalysis.Enabled = blnEnableVal
            cmdExit.Enabled = blnEnableVal
            mnuAlbum.Enabled = blnEnableVal
            mnuRadio.Enabled = blnEnableVal
            mnuMaxAmp.Enabled = blnEnableVal
            mnuMaxNoClipGain.Enabled = blnEnableVal
            mnuGroupNoClip.Enabled = blnEnableVal
            mnuAlbumGain.Enabled = blnEnableVal
            mnuRadioGain.Enabled = blnEnableVal
            mnuConstantGain.Enabled = blnEnableVal
            mnuUndoGain.Enabled = blnEnableVal
            mnuSelectAll.Enabled = blnEnableVal
            mnuSelectNone.Enabled = blnEnableVal
            mnuSelectReverse.Enabled = blnEnableVal
            mnuSelectedFiles.Enabled = blnEnableVal
            mnuClearAll.Enabled = blnEnableVal
            mnuClearFiles.Enabled = blnEnableVal
            mnuDeleteTags.Enabled = blnEnableVal
            UpdateStartEnabled()
            EnableConvertOptions(blnEnableVal)

            blnListChangeable = blnEnableVal
        Catch ex As Exception
            HandleError("EnableJunk", ex)
        End Try
    End Sub

    ''' <summary>The target volume changed: refresh every row.</summary>
    Private Sub GainAdjust(dbldB As Double)
        Try
            lstvMain.BeginUpdate()
            Try
                For Each itmX As Mp3ListItem In ListItems()
                    Dim mp3Inf As Mp3Info = Nothing
                    If flsMaster.TryGetValue(itmX.Name, mp3Inf) Then
                        mp3Inf.ModifydBGain = dbldB
                        DispJunk(itmX, mp3Inf)
                    End If
                Next
            Finally
                lstvMain.EndUpdate()
            End Try
        Catch ex As Exception
            HandleError("GainAdjust", ex)
        End Try
    End Sub

    Private Sub ResetAnalysis()
        Try
            blnResetWarnResult = True

            If blnResetWarn Then
                Using f As New frmResetWarn()
                    ShowModal(f)
                End Using
            End If

            If blnResetWarnResult Then
                lstvMain.BeginUpdate()
                Try
                    For Each itmX As Mp3ListItem In ListItems()
                        If (Not mnuSelectedFiles.Checked) OrElse itmX.Selected Then
                            Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)
                            mp3Inf.ResetVals()
                            DispJunk(itmX, mp3Inf)
                        End If
                    Next
                Finally
                    lstvMain.EndUpdate()
                End Try
            End If
        Catch ex As Exception
            HandleError("ResetAnalysis", ex)
        End Try
    End Sub

    ' ------------------------------------------------------------------ sorting
    Private Function IsNumericColumn(intColumn As Integer) As Boolean
        If intColumn <= 0 Then Return False
        Return intColumn = lsMaxAmp OrElse intColumn = lsVolume OrElse intColumn = lsRadioGain OrElse
               intColumn = lsMaxNoClip OrElse intColumn = lsAlbumVolume OrElse intColumn = lsAlbumGain OrElse
               intColumn = lsBitrate OrElse intColumn = lsSampleRate
    End Function

    ''' <summary>
    ''' Sorts the list by sortColumn / sOrder. Numeric columns are compared as numbers
    ''' (the VB6 version padded the texts with zeros to get the same effect).
    ''' </summary>
    Public Sub doSortColumn()
        Dim blnNumeric As Boolean = IsNumericColumn(sortColumn)
        Dim cmp As Mp3ListComparer
        If sortColumn = lsNumber Then
            ' "#": the number each file got when it was added (descending: the last added first)
            cmp = New Mp3ListComparer(Function(it As ListViewItem) If(TypeOf it Is Mp3ListItem, CDbl(DirectCast(it, Mp3ListItem).ListNumber), 0.0), sOrder)
        ElseIf sortColumn = lsProgress Then
            ' "Progress": by the percentage of the files being processed
            cmp = New Mp3ListComparer(Function(it As ListViewItem) If(TypeOf it Is Mp3ListItem, CDbl(DirectCast(it, Mp3ListItem).Progress), -1.0), sOrder)
        Else
            cmp = New Mp3ListComparer(sortColumn, sOrder, blnNumeric)
        End If
        ' assigning a comparer sorts the list once; it is removed again so adding
        ' thousands of files does not re-sort the list for every single file
        lstvMain.ListViewItemSorter = cmp
        lstvMain.ListViewItemSorter = Nothing
        ' new files go to their place: text columns and "#" (numbers change while working: not those)
        blnAutoSort = sortColumn = lsNumber OrElse (Not blnNumeric AndAlso sortColumn <> lsProgress)
        ' the arrow in the header of the column
        lstvMain.SortColumn = sortColumn
        lstvMain.SortDescending = sOrder
    End Sub

    ''' <summary>VB6 kept text-sorted lists sorted while files were added.</summary>
    Private Sub SortAfterAdd()
        Try
            If blnAutoSort Then doSortColumn()
        Catch
        End Try
    End Sub

    ' ------------------------------------------------------------------ adding files
    ''' <summary>Extensions of the audio files the list takes (all can be converted; mp3gain.exe only changes MP3 - and M4A with aacgain).</summary>
    ''' (video files - VideoExtensions - are listed too: only their audio is converted, to a new file)
    Private Shared ReadOnly AudioExtensions() As String = {".mp3", ".m4a", ".aac", ".opus", ".ogg", ".oga", ".wma", ".flac", ".wav"}

    ''' <summary>Does the list take this file? Audio files and video files.</summary>
    Private Function IsSupportedAudio(strFile As String) As Boolean
        Dim strExt As String
        Try
            strExt = LCase(Path.GetExtension(strFile))
        Catch
            Return False
        End Try
        Return Array.IndexOf(AudioExtensions, strExt) >= 0 OrElse Array.IndexOf(VideoExtensions, strExt) >= 0
    End Function

    ''' <summary>Filter of the open dialog: "*.mp3;*.m4a;...;*.mp4;*.mkv;...".</summary>
    Private Function AudioFilePattern() As String
        Dim parts As New List(Of String)()
        For Each strExt As String In AudioExtensions.Concat(VideoExtensions)
            parts.Add("*" & strExt)
        Next
        Return String.Join(";", parts)
    End Function

    ''' <summary>Can mp3gain.exe (the back end) analyze and change this file? MP3 always; M4A/MP4 with aacgain.</summary>
    Private Function CanBackEnd(itmX As Mp3ListItem) As Boolean
        Dim strExt As String = ""
        Try
            strExt = LCase(Path.GetExtension(itmX.Text))
        Catch
        End Try
        If IsVideoRow(itmX) Then Return False ' a video is only converted (its audio, to a new file)
        Return strExt = ".mp3" OrElse (blnHaveAACGain AndAlso strExt = ".m4a")
    End Function

    ''' <summary>The rows mp3gain.exe can work on (the analysis and gain features only see these).</summary>
    Private Function GainItems() As List(Of Mp3ListItem)
        Return ListItems().Where(Function(it) CanBackEnd(it)).ToList()
    End Function

    Private Sub AddFiles()
        Try
            blnIgnoreAllReadOnly = False
            blnAddAllReadOnly = False
            blnCancel = False

            Using dlg As New OpenFileDialog()
                Dim strPattern As String = AudioFilePattern() & ";*.m3u"
                dlg.Filter = GetLocalString("frmMain.LCL_OPEN_AUDIO_FILTER", "Audio and video files/lists") &
                    " (" & strPattern & ")|" & strPattern & "|" &
                    GetLocalString("frmMain.LCL_OPEN_FILE_FILTER2", "All files") & " (*.*)|*.*"
                dlg.Multiselect = True
                dlg.CheckFileExists = True
                If strAddFilesPath <> "" AndAlso Directory.Exists(strAddFilesPath) Then
                    dlg.InitialDirectory = strAddFilesPath
                End If

                If ShowModal(dlg) <> DialogResult.OK Then Exit Sub

                Dim arrFiles() As String = dlg.FileNames
                If arrFiles.Length = 0 Then Exit Sub
                strAddFilesPath = Strings.Left(arrFiles(0), InStrRev(arrFiles(0), "\"))

                For Each strCurFile As String In arrFiles
                    If blnCancel Then Exit For
                    If LCase(Strings.Right(strCurFile, 4)) = ".m3u" Then
                        AddM3U(strCurFile)
                    Else
                        AddFileQueued(strCurFile)
                    End If
                Next
            End Using

        Catch ex As Exception
            HandleError("AddFiles", ex)
            Try
                doSortColumn()
            Catch
            End Try
        End Try
    End Sub

    Private Sub AddFolder()
        ' (called through RunAdding, which handles the busy state)
        Try
            Dim strPath As String = ""

            Using dlg As New FolderBrowserDialog()
                dlg.Description = GetLocalString("frmMain.LCL_CHOOSE_FOLDER", "Choose Folder")
                dlg.UseDescriptionForTitle = True
                dlg.ShowNewFolderButton = False
                If strAddFolderPath <> "" AndAlso Directory.Exists(strAddFolderPath) Then
                    dlg.SelectedPath = strAddFolderPath
                End If
                If ShowModal(dlg) = DialogResult.OK Then
                    strPath = dlg.SelectedPath
                End If
            End Using

            If Len(strPath) > 0 Then
                strAddFolderPath = strPath
                blnIgnoreAllReadOnly = False
                blnAddAllReadOnly = False

                AddFolderTree(strPath, mnuAddSubs.Checked)
            End If

        Catch ex As Exception
            HandleError("AddFolder", ex)
        End Try
    End Sub

    ''' <summary>Adds the files of an .m3u play list.</summary>
    Private Sub AddM3U(strM3UFile As String)
        Try
            Dim strM3UPath As String = Strings.Left(strM3UFile, InStrRev(strM3UFile, "\"))
            Dim strM3UDrive As String = GetDrivePartThing(strM3UPath)
            Dim lines() As String = Nothing

            Using sr As New StreamReader(strM3UFile, AnsiEncoding(), True)
                lines = sr.ReadToEnd().Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split(ChrW(10))
            End Using

            For Each strRaw As String In lines
                If blnCancel Then Exit For
                Dim strLine As String = strRaw.Trim()
                If strLine.Length = 0 OrElse Strings.Left(strLine, 1) = "#" Then Continue For
                If Not IsSupportedAudio(strLine) Then Continue For

                strLine = CleanOutRelativePathInfo(strLine)
                If (Mid(strLine, 2, 1) = ":") OrElse (Strings.Left(strLine, 2) = "\\") Then
                    AddFileQueued(strLine)
                ElseIf Strings.Left(strLine, 1) = "\" Then
                    AddFileQueued(strM3UDrive & strLine)
                Else
                    AddFileQueued(strM3UPath & strLine)
                End If
            Next

        Catch ex As Exception
            HandleError("AddM3U", ex)
            Try
                doSortColumn()
            Catch
            End Try
        End Try
    End Sub

    ''' <summary>
    ''' Adds files, folders, play lists and saved analysis files
    ''' (from the command line or dropped on the list).
    ''' </summary>
    Public Sub AddListOfFiles(arrInputFiles() As String, strListDrive As String, strListPath As String)
        Try
            Dim analysisFiles As New List(Of String)() ' (0) = folder, then file names

            For Each fl As String In arrInputFiles
                If blnCancel Then Exit For

                Dim flFormat As String = fl
                If Mid(flFormat, 2, 1) <> ":" AndAlso Strings.Left(flFormat, 2) <> "\\" Then
                    If Strings.Left(flFormat, 1) = "\" Then
                        flFormat = strListDrive & flFormat
                    Else
                        flFormat = strListPath & flFormat
                    End If
                End If

                Dim strKind As String = LCase(Strings.Right(flFormat, 4))
                If IsSupportedAudio(flFormat) AndAlso Not Directory.Exists(flFormat) Then strKind = "audio"
                Select Case strKind
                    Case "audio"
                        AddFileQueued(CleanOutRelativePathInfo(flFormat))
                    Case ".m3u"
                        AddM3U(CleanOutRelativePathInfo(flFormat))
                    Case ".m3g", ".csv"
                        flFormat = CleanOutRelativePathInfo(flFormat)
                        Dim intDivider As Integer = InStrRev(flFormat, "\")
                        Dim strPath As String = Strings.Left(flFormat, intDivider - 1)
                        Dim strFile As String = Mid(flFormat, intDivider + 1)
                        If analysisFiles.Count > 0 AndAlso
                           Not String.Equals(analysisFiles(0), strPath, StringComparison.OrdinalIgnoreCase) Then
                            LoadGainAnalysis(analysisFiles.ToArray(), lstvMain, flsMaster)
                            analysisFiles.Clear()
                        End If
                        If analysisFiles.Count = 0 Then analysisFiles.Add(strPath)
                        analysisFiles.Add(strFile)
                    Case Else
                        If Strings.Right(flFormat, 1) <> "\" Then
                            flFormat &= "\"
                        End If
                        flFormat = CleanOutRelativePathInfo(flFormat)
                        If Directory.Exists(flFormat) Then
                            AddFolderTree(flFormat, mnuAddSubs.Checked)
                        End If
                End Select
            Next fl

            If analysisFiles.Count > 1 Then LoadGainAnalysis(analysisFiles.ToArray(), lstvMain, flsMaster)

        Catch ex As Exception
            HandleError("AddListOfFiles", ex)
            Try
                doSortColumn()
            Catch
            End Try
        End Try
    End Sub

End Class
