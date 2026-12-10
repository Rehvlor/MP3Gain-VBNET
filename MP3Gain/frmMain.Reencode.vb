'
'  frmMain.Reencode.vb - Main form, part 5: conversion (re-encode with ffmpeg)
'
'  The Start button of the tool bar does what its two check boxes say:
'    Apply Gain on,  Convert off : the gain chosen on the Gain button
'                                  (Track / Album / Constant, mp3gain.exe;
'                                  only the files mp3gain.exe can change)
'    Apply Gain off, Convert on  : the files are only converted
'    both on, output MP3         : the files are converted, then the gain is
'                                  applied to the converted files (mp3gain.exe)
'    both on, other output       : each file is measured by ffmpeg (track / album
'                                  gain), then converted with the gain applied
'  The Gain button (and its list) only chooses the gain. The conversion settings
'  (format, quality, output folder, ffmpeg.exe) are in a frame under the volume
'  frame. Nothing is analyzed when files are added: only by Start.
'
'  ffmpeg writes to a temporary file; the original is only replaced (or the copy
'  only saved in the output folder) when the conversion succeeded. When the format
'  changes the extension (song.flac -> song.mp3) and no output folder is used, the
'  new file is saved next to the original, which goes to the Recycle Bin, and the
'  list row shows the new file.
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
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Partial Public Class frmMain

    ''' <summary>A converted file: the list row it came from and where the new file is.</summary>
    Private NotInheritable Class ConvertedFile
        Public Item As Mp3ListItem
        Public FilePath As String
        ''' <summary>True when the file of the list row itself was converted (not a copy in the output folder).</summary>
        Public InList As Boolean
    End Class

    ''' <summary>A file measured by ffmpeg before its conversion (gain applied while encoding).</summary>
    Private NotInheritable Class MeasuredFile
        Public Item As Mp3ListItem
        ''' <summary>ReplayGain track gain (dB to 89 dB)</summary>
        Public Gain As Double
        ''' <summary>peak, 1.0 = full scale</summary>
        Public Peak As Double
        Public Seconds As Double
        ''' <summary>album gain (dB to 89 dB), NOREALNUM if not an album</summary>
        Public AlbumGain As Double = NOREALNUM
    End Class

    ''' <summary>What follows the conversion of each file (set by Reencode for one run).</summary>
    Private NotInheritable Class GainPlan
        Public Mode As Integer            ' 0 = no gain, 1 = track, 2 = album, 3 = constant
        Public ConstGain As Integer
        Public OneChannel As Boolean
        Public Left As Boolean
        ''' <summary>True: the gain is applied by ffmpeg while encoding (output is not MP3)</summary>
        Public InEncoder As Boolean
        ''' <summary>album mode: the album of each row</summary>
        Public Albums As New Dictionary(Of Mp3ListItem, AlbumPlan)()
    End Class

    ''' <summary>An album waiting for the conversion (or the measuring) of all its files.</summary>
    Private NotInheritable Class AlbumPlan
        Public Remaining As Integer
        Public ReadOnly Done As New List(Of ConvertedFile)()
        Public ReadOnly Measured As New List(Of MeasuredFile)()
    End Class

    Private currentPlan As New GainPlan()

    ''' <summary>Output files already used by the current run (two sources with the same name).</summary>
    Private ReadOnly reencodeTargets As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly convertedFiles As New List(Of ConvertedFile)()
    ''' <summary>"Clean up names": source file -> clean name of its converted file (without extension), for the current run.</summary>
    Private ReadOnly cleanNames As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    ''' <summary>Files of the current run not converted because they already had the chosen quality.</summary>
    Private intReencodeSkipped As Integer

    ' ------------------------------------------------------------------ Start
    Private Sub tbStart_Click(sender As Object, e As EventArgs) Handles tbStart.Click
        Try
            StartProcessing()
        Catch ex As Exception
            HandleError("tbStart_Click", ex)
        End Try
    End Sub

    ''' <summary>Is the row part of a conversion ("work on selected files only")?</summary>
    Private Function IsInConvertJob(itmX As Mp3ListItem) As Boolean
        ' a video is not converted itself: its audio was extracted to a file of the list before
        If IsVideoRow(itmX) Then Return False
        Return (Not mnuSelectedFiles.Checked) OrElse itmX.Marked
    End Function

    ''' <summary>Gain (as chosen on the Gain button) and/or conversion, as the check boxes say.</summary>
    Private Sub StartProcessing()
        If Not blnApplyGain AndAlso Not blnReencode Then
            MsgBox(GetLocalString("frmMain.LCL_NOTHING_TO_DO",
                   "Nothing to do: check ""Apply Gain"" and/or ""Convert"" in the tool bar."),
                   MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        ' "Remove completed from list": the rows done with no error leave the list (a conversion:
        ' each one as soon as it is done; the rest at the end)
        rowsWorked.Clear()
        rowsFailed.Clear()
        blnTrackResults = blnRemoveDone
        Try
            StartGainOrConversion()
        Finally
            blnTrackResults = False
        End Try
        If blnRemoveDone Then RemoveProcessedRows()
    End Sub

    Private Sub StartGainOrConversion()
        If blnReencode Then
            Reencode(intGainMode)
        Else
            ' mp3gain.exe only changes MP3 files (and M4A with aacgain): the others are left alone
            Dim intOther As Integer = 0
            For Each itmX As Mp3ListItem In ListItems()
                If ((Not mnuSelectedFiles.Checked) OrElse itmX.Selected) AndAlso Not CanBackEnd(itmX) Then intOther += 1
            Next
            Select Case intGainMode
                Case 1 : RadioGain()
                Case 2 : AlbumGain()
                Case 3 : ConstGain()
            End Select
            If intOther > 0 Then
                Dim intSkipped As Integer = intOther
                SetStatus(Function() Replace(GetLocalString("frmMain.LCL_GAIN_ONLY_MP3",
                    "%%count%% file(s) skipped: mp3gain only changes MP3 files (check ""Convert"" to apply the gain to other formats)"),
                    "%%count%%", CStr(intSkipped)))
            End If
        End If
    End Sub

    ''' <summary>Checks that ffmpeg and the output folder are there; tells the user what is missing.</summary>
    Private Function ReencodeReady() As Boolean
        If FfmpegExe() = "" Then
            MsgBox(Replace(GetLocalString("frmMain.LCL_NO_FFMPEG",
                   "ffmpeg.exe was not found. ffmpeg is not included with the program: download it (https://ffmpeg.org/download.html, Windows builds) and put ffmpeg.exe in the program folder (%%folder%%), or its ""ffmpeg\bin"" folder - it is then found automatically. Or choose it with the ""ffmpeg..."" button of the tool bar."),
                   "%%folder%%", strAppPath.TrimEnd("\"c)),
                   MsgBoxStyle.Exclamation)
            Return False
        End If
        If blnReencodeToFolder AndAlso Trim(strReencodeFolder) = "" Then
            MsgBox(GetLocalString("frmMain.LCL_NO_REENCODE_FOLDER",
                   "Choose the folder for the converted files in the tool bar."),
                   MsgBoxStyle.Exclamation)
            Return False
        End If
        Return True
    End Function

    ''' <summary>Converts the files of the job; with "Apply Gain" each file also gets its gain.</summary>
    Private Sub Reencode(intMode As Integer)
        Try
            If Not ReencodeReady() Then Exit Sub

            ' constant gain: ask for the value before the (long) conversion
            Dim intConstGain As Integer = 0
            Dim blnOneChannel As Boolean = False
            Dim blnLeft As Boolean = True
            If blnApplyGain AndAlso intMode = 3 Then
                ShowModal(frmGetGain)
                If Not frmGetGain.blnGotGain Then Exit Sub
                intConstGain = frmGetGain.intGainChange
                blnOneChannel = frmGetGain.chkConstOneChannel.Checked
                blnLeft = frmGetGain.optLeft.Checked
            End If

            Dim plan As New GainPlan()
            If blnApplyGain AndAlso Not (intMode = 3 AndAlso intConstGain = 0) Then plan.Mode = intMode
            plan.ConstGain = intConstGain
            plan.OneChannel = blnOneChannel
            plan.Left = blnLeft
            ' mp3gain.exe only changes MP3: other outputs get the gain from ffmpeg while they are encoded
            plan.InEncoder = (plan.Mode <> 0) AndAlso Not ConvertsToMp3()

            ' (the errors of the renaming are counted with the ones of the conversion)
            glErrCount = 0
            ' "Clean up names": the files and their folders get clean names first (ffmpeg does not take every character)
            If blnCleanNames AndAlso Not CleanNamesBeforeConversion() Then
                ShowBulkErrors()
                Exit Sub
            End If
            ' the audio of the videos is extracted and added to the list first; the conversion then takes it
            If Not ExtractVideosBeforeConversion() Then
                ShowBulkErrors()
                Exit Sub
            End If
            ConvertFiles(plan)

        Catch ex As Exception
            HandleError("Reencode", ex)
            blnCurrentlyProcessing = False
            EndBusy()
        End Try
    End Sub

    ' ------------------------------------------------------------------ conversion
    ''' <summary>
    ''' Converts every file of the job (several at once), each with the steps of
    ''' <paramref name="plan"/> before or after it. Returns False if it was cancelled.
    ''' </summary>
    Private Function ConvertFiles(plan As GainPlan) As Boolean
        Dim intFiles As Integer = 0
        currentPlan = plan

        blnCancel = False
        reencodeTargets.Clear()
        convertedFiles.Clear()
        cleanNames.Clear()
        ResetNameTranslation()
        intReencodeSkipped = 0

        For Each itmX As Mp3ListItem In ListItems()
            If mnuSelectedFiles.Checked Then itmX.Marked = itmX.Selected
            If IsInConvertJob(itmX) Then intFiles += 1
        Next

        ' albums: the files of one folder ("each folder is an album") or all files
        If plan.Mode = 2 Then
            Dim byKey As New Dictionary(Of String, AlbumPlan)(StringComparer.Ordinal)
            For Each itmX As Mp3ListItem In ListItems()
                If Not IsInConvertJob(itmX) Then Continue For
                Dim strKey As String = If(mnuEachAlbum.Checked, itmX.SubItems(glPath).Text, "")
                Dim ap As AlbumPlan = Nothing
                If Not byKey.TryGetValue(strKey, ap) Then
                    ap = New AlbumPlan()
                    byKey.Add(strKey, ap)
                End If
                ap.Remaining += 1
                plan.Albums(itmX) = ap
            Next
        End If

        ' steps: the conversion, plus analysis and gain (one step for a file in the output
        ' folder); with the gain in the encoder: measuring, then the conversion
        Dim intSteps As Integer = 1
        If plan.InEncoder Then
            If plan.Mode = 1 OrElse plan.Mode = 2 Then intSteps += 1
        Else
            If plan.Mode = 1 OrElse plan.Mode = 2 Then intSteps += If(blnReencodeToFolder, 1, 2)
            If plan.Mode = 3 Then intSteps += 1
        End If
        ' audio extracted from a video into the "New folder" is converted where it is, as a file
        ' of the list: its analysis and gain are two steps, not the one of a copy in the folder
        Dim intExtra As Integer = 0
        If blnReencodeToFolder AndAlso Not plan.InEncoder AndAlso (plan.Mode = 1 OrElse plan.Mode = 2) Then
            For Each itmX As Mp3ListItem In ListItems()
                If itmX.ExtractedFromVideo AndAlso IsInConvertJob(itmX) Then intExtra += 1
            Next
        End If
        prgTot.Value = 0
        prgTot.Maximum = Math.Max(1, intFiles * intSteps + intExtra)
        UpdateCaptionPercentage("0")

        blnCurrentlyProcessing = True
        blnAllowProcessCancel = True
        BeginBusy()

        For Each itmX As Mp3ListItem In ListItems()
            If Not IsInConvertJob(itmX) Then Continue For
            Dim it As Mp3ListItem = itmX
            If blnCleanNames Then
                ' "Clean up names": the clean (translated) name is found on a pool thread first
                QueueWithCleanName(it, Sub() QueueConversion(it, plan))
            Else
                QueueConversion(it, plan)
            End If
        Next
        blnRemoveAsDone = blnTrackResults
        Try
            RunQueuedJobs()
        Finally
            blnRemoveAsDone = False
            ' (an extracted file not converted - an error - stays in the list as an audio file like any other)
            For Each itmX As Mp3ListItem In ListItems()
                itmX.ExtractedFromVideo = False
            Next
        End Try

        If intReencodeSkipped > 0 Then
            Dim intSkipped As Integer = intReencodeSkipped
            SetStatus(Function() Replace(GetLocalString("frmMain.LCL_ALREADY_CONVERTED",
                "%%count%% file(s) already in the chosen quality: not converted"), "%%count%%", CStr(intSkipped)))
        Else
            SetStatus("")
        End If
        EndBusy()
        blnCurrentlyProcessing = False

        Dim blnOk As Boolean = Not blnCancel
        prgTot.Value = 0
        UpdateCaptionPercentage("")
        currentPlan = New GainPlan()

        ShowBulkErrors()

        If blnExitWhenDone Then UnloadMe()
        Return blnOk
    End Function

    ''' <summary>Queues the steps of one file of the conversion, as <paramref name="plan"/> says.</summary>
    Private Sub QueueConversion(itmX As Mp3ListItem, plan As GainPlan)
        If plan.InEncoder AndAlso (plan.Mode = 1 OrElse plan.Mode = 2) Then
            ' measure first; the conversion is queued when the gain is known
            QueueJob(MakeMeasureJob(itmX))
        ElseIf plan.InEncoder AndAlso plan.Mode = 3 Then
            QueueWithFormat(itmX,
                Sub(fmt As AudioFormatInfo)
                    QueueJob(MakeReencodeJob(itmX, VolumeFilter(plan.ConstGain * FIVELOG10TWO, plan.OneChannel, plan.Left),
                                             Nothing, If(plan.OneChannel, 0, plan.ConstGain * FIVELOG10TWO), fmt))
                End Sub)
        Else
            ' the format is read on a pool thread; the file is then converted or skipped
            QueueWithFormat(itmX,
                Sub(fmt As AudioFormatInfo)
                    If AlreadyInReencodeQuality(fmt) Then
                        SkipReencode(itmX)
                    Else
                        QueueJob(MakeReencodeJob(itmX, "", Nothing, 0, fmt))
                    End If
                End Sub)
        End If
    End Sub

    ''' <summary>
    ''' "Clean up names": finds the clean name of the converted file of a row (special
    ''' characters removed, translated into English when needed; see basFileNames) on a
    ''' pool thread, then runs <paramref name="nextStep"/> on the GUI thread.
    ''' </summary>
    Private Sub QueueWithCleanName(itmX As Mp3ListItem, nextStep As Action)
        Dim strSource As String = ReencodeSource(itmX)
        Dim strOriginal As String = Path.GetFileNameWithoutExtension(strSource)
        Dim strClean As String = strOriginal
        QueueJob(MakeWorkJob(itmX, "", True,
            Function() As Integer
                strClean = CleanFileBaseName(strOriginal)
                Return 0
            End Function,
            Sub(intRet As Integer)
                cleanNames(strSource) = strClean
                If Not blnCancel Then nextStep()
            End Sub))
    End Sub

    ''' <summary>Name (without extension) of the converted file of <paramref name="strSource"/>: the clean name, if found.</summary>
    Private Function TargetBaseName(strSource As String) As String
        Dim strClean As String = Nothing
        If cleanNames.TryGetValue(strSource, strClean) AndAlso strClean <> "" Then Return strClean
        Return Path.GetFileNameWithoutExtension(strSource)
    End Function

    ''' <summary>
    ''' Unique output name: "name.mp3", or "name (2).mp3", "name (3).mp3"... when a file or
    ''' folder already has that name on disk, or another file of this run takes it (several
    ''' source folders may contain files with the same name). Another file is never replaced.
    ''' </summary>
    Private Function UniqueReencodeTarget(strWanted As String) As String
        Dim strResult As String = FreePath(strWanted, Function(s As String) reencodeTargets.Contains(s))
        reencodeTargets.Add(strResult)
        Return strResult
    End Function

    ''' <summary>Full long path of the file of a row.</summary>
    Private Function ReencodeSource(itmX As Mp3ListItem) As String
        Dim strSource As String = flsMaster(itmX.Name).mLongPathName
        If String.IsNullOrEmpty(strSource) Then strSource = itmX.Name
        Return Path.GetFullPath(strSource)
    End Function

    ''' <summary>
    ''' Where the converted file of a row goes:
    '''   "New folder"                 : the folder, with the extension of the format (blnReplace False)
    '''   same extension               : over the original (blnReplace True)
    '''   other extension (flac -> mp3)
    '''   or other name ("Clean up names"): next to the original, which is then recycled (blnReplace and blnRename True)
    '''   audio extracted from a video : as a file next to its original, even with a "New folder"
    '''                                  (it was extracted there)
    ''' </summary>
    Private Function ReencodeTarget(strSource As String, ByRef blnReplace As Boolean, ByRef blnRename As Boolean,
                                    Optional blnExtracted As Boolean = False) As String
        Dim strName As String = TargetBaseName(strSource) & CurrentFormat().Extension
        blnReplace = True
        blnRename = False
        If blnReencodeToFolder AndAlso Not blnExtracted Then
            Dim strCandidate As String = Path.Combine(Path.GetFullPath(strReencodeFolder), strName)
            If Not String.Equals(strCandidate, strSource, StringComparison.OrdinalIgnoreCase) Then
                blnReplace = False
                Return UniqueReencodeTarget(strCandidate)
            End If
        End If
        Dim strWanted As String = Path.Combine(Path.GetDirectoryName(strSource), strName)
        ' same file (a name that only changes in case is kept as it is)
        If String.Equals(strWanted, strSource, StringComparison.OrdinalIgnoreCase) Then
            Return strSource
        End If
        blnRename = True
        Return UniqueReencodeTarget(strWanted)
    End Function

    ''' <summary>
    ''' Reads the format of the file of a row on a pool thread (a place of the parallel
    ''' runner), then runs <paramref name="nextStep"/> with it on the GUI thread.
    ''' </summary>
    Private Sub QueueWithFormat(itmX As Mp3ListItem, nextStep As Action(Of AudioFormatInfo))
        Dim strSource As String = ReencodeSource(itmX)
        Dim fmt As AudioFormatInfo = Nothing
        QueueJob(MakeWorkJob(itmX, "", True,
            Function() As Integer
                fmt = ReadAudioFormat(strSource)
                Return 0
            End Function,
            Sub(intRet As Integer)
                If Not blnCancel Then nextStep(fmt)
            End Sub))
    End Sub

    ''' <summary>
    ''' A file that already has the chosen quality is not converted. With "New folder"
    ''' it is copied there as it is (on a pool thread), so the folder gets every file
    ''' (and the gain, if checked, is applied to the copy). With "Clean up names" the copy,
    ''' or else the file itself, gets the clean name.
    ''' </summary>
    Private Sub SkipReencode(itmX As Mp3ListItem)
        intReencodeSkipped += 1
        Dim strSource As String = ReencodeSource(itmX)
        Dim strFinal As String = strSource
        Dim strName As String = TargetBaseName(strSource) & Path.GetExtension(strSource)
        ' (audio extracted from a video is already where it goes, also with a "New folder")
        Dim blnToFolder As Boolean = blnReencodeToFolder AndAlso Not itmX.ExtractedFromVideo
        If Not blnToFolder Then
            Dim strWanted As String = Path.Combine(Path.GetDirectoryName(strSource), strName)
            If Not String.Equals(strWanted, strSource, StringComparison.OrdinalIgnoreCase) Then
                RenameSkippedFile(itmX, strSource, UniqueReencodeTarget(strWanted))
                Exit Sub
            End If
        End If
        If blnToFolder Then
            Dim strCandidate As String = Path.Combine(Path.GetFullPath(strReencodeFolder), strName)
            If Not String.Equals(strCandidate, strSource, StringComparison.OrdinalIgnoreCase) Then
                strFinal = UniqueReencodeTarget(strCandidate)
                Dim strTarget As String = strFinal
                Dim strError As String = ""
                QueueJob(MakeWorkJob(itmX,
                    Replace(GetLocalString("frmMain.LCL_COPYING", "Copying %%filename%%"), "%%filename%%", itmX.Text), False,
                    Function() As Integer
                        Try
                            Directory.CreateDirectory(Path.GetDirectoryName(strTarget))
                            ' never over another file: the next "(n)" if the name was taken meanwhile
                            strTarget = CopyFileToFreeName(strSource, strTarget)
                            Return 0
                        Catch ex As Exception
                            strError = ex.Message
                            Return 1
                        End Try
                    End Function,
                    Sub(intRet As Integer)
                        If intRet <> 0 Then
                            LogErr(Replace(GetLocalString("frmMain.LCL_REENCODE_SAVE_ERROR", "Can't save the converted file %%filename%%"),
                                           "%%filename%%", strTarget) & ":" & vbCrLf & strError)
                            IncTot(1)
                            If Not blnCancel Then QueueGainAfterConversion(itmX, Nothing)
                        Else
                            SkippedFileReady(itmX, strSource, strTarget)
                        End If
                    End Sub))
                Exit Sub
            End If
        End If
        SkippedFileReady(itmX, strSource, strFinal)
    End Sub

    ''' <summary>"Clean up names", file not converted: the file itself gets the clean name (on a pool thread).</summary>
    Private Sub RenameSkippedFile(itmX As Mp3ListItem, strSource As String, strTarget As String)
        Dim strError As String = ""
        QueueJob(MakeWorkJob(itmX, "", True,
            Function() As Integer
                Try
                    ' never over another file: the next "(n)" if the name was taken meanwhile
                    strTarget = MoveFileToFreeName(strSource, strTarget)
                    Return 0
                Catch ex As Exception
                    strError = ex.Message
                    Return 1
                End Try
            End Function,
            Sub(intRet As Integer)
                If intRet <> 0 Then
                    LogErr(Replace(GetLocalString("frmMain.LCL_RENAME_ERROR", "Can't rename %%filename%%"),
                                   "%%filename%%", strSource) & ":" & vbCrLf & strError)
                    SkippedFileReady(itmX, strSource, strSource)
                Else
                    MoveRowToFile(itmX, strTarget)
                    LogRename(strSource, strTarget)
                    SkippedFileReady(itmX, strTarget, strTarget)
                End If
            End Sub))
    End Sub

    Private Sub SkippedFileReady(itmX As Mp3ListItem, strSource As String, strFinal As String)
        Dim cf As New ConvertedFile()
        cf.Item = itmX
        cf.FilePath = strFinal
        cf.InList = String.Equals(strFinal, strSource, StringComparison.OrdinalIgnoreCase)
        convertedFiles.Add(cf)
        IncTot(1)
        If Not blnCancel Then QueueFollowUps(Sub() QueueGainAfterConversion(itmX, cf))
    End Sub

    ''' <summary>
    ''' The ffmpeg run that converts one file. <paramref name="strFilter"/>: audio filter
    ''' (the gain, when ffmpeg applies it), <paramref name="measured"/>: what the
    ''' measuring found (Nothing if not measured), <paramref name="dblApplied"/>: dB applied,
    ''' <paramref name="srcFmt"/>: the format of the source (read before, on a pool thread).
    ''' </summary>
    Private Function MakeReencodeJob(itmX As Mp3ListItem, strFilter As String, measured As MeasuredFile,
                                     dblApplied As Double, srcFmt As AudioFormatInfo) As BackEndJob
        Dim mp3Inf As Mp3Info = flsMaster(itmX.Name)

        ' ---- source, final file and temporary file
        Dim strSource As String = ReencodeSource(itmX)
        Dim blnReplace As Boolean
        Dim blnRename As Boolean
        Dim strFinal As String = ReencodeTarget(strSource, blnReplace, blnRename, itmX.ExtractedFromVideo)

        Dim strTemp As String = Path.Combine(Path.GetDirectoryName(strFinal),
            Path.GetFileNameWithoutExtension(strFinal) & "." & Guid.NewGuid().ToString("N").Substring(0, 8) & ".mp3gain-tmp")

        Dim progress As New FfmpegProgress()

        Dim job As New BackEndJob()
        job.Item = itmX
        job.CommandLine = ReencodeCommandLine(FfmpegExe(), strSource, strTemp, strFilter,
                                              If(srcFmt Is Nothing, 0, srcFmt.BitsPerSample))
        job.StatusText = Replace(GetLocalString("frmMain.LCL_CONVERTING", "Converting %%filename%%"), "%%filename%%", itmX.Text)
        job.Cancelable = True
        job.StdErrToOutput = True
        job.OutputEncoding = Encoding.UTF8
        job.ProgressWatch = Function(strText As String, blnStdErr As Boolean) progress.Feed(strText, blnStdErr)
        If Not blnReplace Then
            ' the output folder must exist before ffmpeg starts: made on the pool thread of a first step
            Dim strDir As String = Path.GetDirectoryName(strFinal)
            Dim mkdir As BackEndJob = MakeWorkJob(itmX, "", True,
                Function() As Integer
                    Try
                        Directory.CreateDirectory(strDir)
                    Catch
                        ' ffmpeg will fail and the error is logged
                    End Try
                    Return 0
                End Function,
                Sub(intRet As Integer)
                    If Not blnCancel Then QueueJob(job)
                End Sub)
            job.OnDone =
                Sub(strBlah As String, lngRetVal As Integer)
                    QueueFinishReencode(itmX, mp3Inf, strSource, strFinal, strTemp, blnReplace, blnRename, measured, dblApplied,
                                        strBlah, lngRetVal)
                End Sub
            Return mkdir
        End If
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                QueueFinishReencode(itmX, mp3Inf, strSource, strFinal, strTemp, blnReplace, blnRename, measured, dblApplied,
                                    strBlah, lngRetVal)
            End Sub
        Return job
    End Function

    ''' <summary>
    ''' After ffmpeg: the file work (replace / move the new file, keep the date, read the
    ''' new format, or delete the temporary file) on a pool thread; then FinishReencode on
    ''' the GUI thread. Runs even after Cancel, so no temporary file is left behind.
    ''' </summary>
    Private Sub QueueFinishReencode(itmX As Mp3ListItem, mp3Inf As Mp3Info, strSource As String, strFinal As String,
                                    strTemp As String, blnReplace As Boolean, blnRename As Boolean,
                                    measured As MeasuredFile, dblApplied As Double,
                                    strBlah As String, lngRetVal As Integer)
        Dim blnKeepTime As Boolean = mnuKeepTime.Checked
        Dim strSaveError As String = Nothing
        ' where the file was saved (the next "(n)" if the name was taken while converting)
        Dim strSaved As String = strFinal
        Dim newFmt As AudioFormatInfo = Nothing
        Dim job As BackEndJob = MakeWorkJob(itmX, "", True,
            Function() As Integer
                Dim blnOk As Boolean = False
                Try
                    If lngRetVal = 0 AndAlso File.Exists(strTemp) AndAlso New FileInfo(strTemp).Length > 0 Then
                        Dim dtOrig As DateTime = File.GetLastWriteTime(strSource)
                        Try
                            If blnRename OrElse Not blnReplace Then
                                ' next to the original or in the output folder: never over another file
                                strSaved = MoveFileToFreeName(strTemp, strFinal)
                            Else
                                ' the file itself, converted: ReplaceFile keeps the attributes and the 8.3 name the list uses as key
                                File.Replace(strTemp, strSource, Nothing, True)
                            End If
                            If blnKeepTime Then File.SetLastWriteTime(strSaved, dtOrig)
                            blnOk = True
                            If blnReplace Then newFmt = ReadAudioFormat(strSaved)
                        Catch ex As Exception
                            strSaveError = ex.Message
                        End Try
                    End If
                Finally
                    If Not blnOk Then
                        Try
                            If File.Exists(strTemp) Then File.Delete(strTemp)
                        Catch
                        End Try
                    End If
                End Try
                Return If(blnOk, 0, 1)
            End Function,
            Sub(intRet As Integer)
                FinishReencode(itmX, mp3Inf, strSource, strSaved, blnReplace, blnRename, measured, dblApplied,
                               strBlah, lngRetVal, intRet = 0, strSaveError, newFmt)
            End Sub)
        job.RunOnCancel = True
        QueueJob(job)
    End Sub

    Private Sub FinishReencode(itmX As Mp3ListItem, mp3Inf As Mp3Info, strSource As String, strFinal As String,
                               blnReplace As Boolean, blnRename As Boolean,
                               measured As MeasuredFile, dblApplied As Double,
                               strBlah As String, lngRetVal As Integer,
                               blnOk As Boolean, strSaveError As String, newFmt As AudioFormatInfo)
        If strSaveError IsNot Nothing Then
            LogErr(Replace(GetLocalString("frmMain.LCL_REENCODE_SAVE_ERROR", "Can't save the converted file %%filename%%"),
                           "%%filename%%", strFinal) & ":" & vbCrLf & strSaveError)
        ElseIf Not blnOk AndAlso Not blnCancel Then
            Dim strMsg As String = Replace(GetLocalString("frmMain.LCL_REENCODE_ERROR", "Error converting %%filename%%"),
                                           "%%filename%%", itmX.Text)
            Dim strDetail As String = FfmpegErrorText(strBlah)
            If strDetail <> "" Then strMsg &= ":" & vbCrLf & strDetail
            LogErr(strMsg)
        End If

        Dim cf As ConvertedFile = Nothing
        If blnOk Then
            ' other format next to the original: the original goes to the Recycle Bin, the row shows the new file
            ' (the shell's Recycle Bin needs the GUI thread). Audio extracted from a video by this run
            ' was never the user's file: it is just deleted.
            If blnRename Then
                If itmX.ExtractedFromVideo Then
                    Try
                        File.Delete(strSource)
                    Catch ex As Exception
                        LogErr(Replace(GetLocalString("frmMain.LCL_EXTRACTED_DELETE_ERROR", "Converted, but the extracted audio %%filename%% could not be deleted"),
                                       "%%filename%%", strSource) & ":" & vbCrLf & ex.Message)
                    End Try
                Else
                    Try
                        FileIO.FileSystem.DeleteFile(strSource, FileIO.UIOption.OnlyErrorDialogs, FileIO.RecycleOption.SendToRecycleBin)
                    Catch ex As Exception
                        LogErr(Replace(GetLocalString("frmMain.LCL_RECYCLE_ERROR", "Converted, but the original %%filename%% could not be moved to the Recycle Bin"),
                                       "%%filename%%", strSource) & ":" & vbCrLf & ex.Message)
                    End Try
                End If
                MoveRowToFile(itmX, strFinal)
            End If

            LogReencode(strSource, If(blnReplace AndAlso Not blnRename, "", strFinal))
            If Math.Abs(dblApplied) >= 0.005 Then LogReencodeGain(strFinal, True)
            cf = New ConvertedFile()
            cf.Item = itmX
            cf.FilePath = strFinal
            cf.InList = blnReplace
            convertedFiles.Add(cf)
            If blnReplace Then
                ' a new encode: the old analysis does not describe it any more. When ffmpeg
                ' applied the gain, the measured values moved by the gain are shown.
                mp3Inf.ResetVals()
                SetRowColor(itmX, Color.Black)
                ClearResultCells(itmX)
                If newFmt IsNot Nothing Then
                    itmX.SubItems(lsFormat).Text = newFmt.Format
                    itmX.SubItems(lsBitrate).Text = If(newFmt.Kbps > 0, CStr(newFmt.Kbps) & " kbps", "")
                    itmX.SubItems(lsSampleRate).Text = SampleRateText(newFmt.SampleRate)
                End If
                If measured IsNot Nothing Then
                    mp3Inf.ModifydBGain = dblGainAdjust
                    mp3Inf.RadiodBGain = measured.Gain - dblApplied
                    If measured.AlbumGain <> NOREALNUM Then mp3Inf.AlbumdBGain = measured.AlbumGain - dblApplied
                    If measured.Peak > 0 Then mp3Inf.CurrMaxAmp = measured.Peak * 32768.0 * Math.Pow(10.0, dblApplied / 20.0)
                    DispJunk(itmX, mp3Inf)
                End If
            End If
        End If

        IncTot(1)
        UpdateProgressCaption()
        If Not blnCancel Then QueueGainAfterConversion(itmX, cf)
    End Sub

    ''' <summary>The row now stands for another file (the converted one, with another extension).</summary>
    Private Sub MoveRowToFile(itmX As Mp3ListItem, strNewPath As String)
        Dim strOldKey As String = itmX.Name
        Dim strNewKey As String = GetShortPath(strNewPath)
        If String.Equals(strOldKey, strNewKey, StringComparison.Ordinal) Then Exit Sub
        If itemsByKey.ContainsKey(strNewKey) Then Exit Sub ' can't happen: the name was free

        Dim mp3Inf As Mp3Info = flsMaster(strOldKey)
        flsMaster.Remove(strOldKey)
        itemsByKey.Remove(strOldKey)

        mp3Inf.mLongPathName = strNewPath
        itmX.Name = strNewKey
        itmX.Text = strNewPath
        Dim intSplit As Integer = InStrRev(strNewPath, "\")
        itmX.SubItems(glPath).Text = Strings.Left(strNewPath, intSplit)
        itmX.SubItems(glFile).Text = Mid(strNewPath, intSplit + 1)

        flsMaster(strNewKey) = mp3Inf
        itemsByKey(strNewKey) = itmX
    End Sub

    ''' <summary>
    ''' The next steps of a file whose conversion is over (<paramref name="cf"/> is
    ''' Nothing if it failed: no gain then). Track and constant gain: at once. Album:
    ''' when the last file of the album is done. Nothing when ffmpeg applied the gain.
    ''' </summary>
    Private Sub QueueGainAfterConversion(itmX As Mp3ListItem, cf As ConvertedFile)
        If currentPlan.InEncoder Then Exit Sub
        Select Case currentPlan.Mode
            Case 1, 3
                If cf Is Nothing Then Exit Sub
                If Not cf.InList Then
                    QueueJob(MakeFileGainJob(New List(Of ConvertedFile) From {cf}, FolderGainSwitches(currentPlan)))
                ElseIf currentPlan.Mode = 1 Then
                    QueueRadioGain(itmX)
                Else
                    QueueJob(MakeConstGainJob(itmX, currentPlan.ConstGain, currentPlan.OneChannel, currentPlan.Left))
                End If

            Case 2
                Dim ap As AlbumPlan = Nothing
                If Not currentPlan.Albums.TryGetValue(itmX, ap) Then Exit Sub
                If cf IsNot Nothing Then ap.Done.Add(cf)
                ap.Remaining -= 1
                If ap.Remaining > 0 OrElse ap.Done.Count = 0 Then Exit Sub

                Dim inFolder As New List(Of ConvertedFile)()
                Dim inList As New List(Of Mp3ListItem)()
                For Each c As ConvertedFile In ap.Done
                    If c.InList Then inList.Add(c.Item) Else inFolder.Add(c)
                Next
                If inFolder.Count > 0 Then QueueJob(MakeFileGainJob(inFolder, FolderGainSwitches(currentPlan)))
                If inList.Count > 0 Then QueueAlbumWithGain(inList)
        End Select
    End Sub

    ''' <summary>Change log line: date, file, "converted to FORMAT" [-> new file].</summary>
    Private Sub LogReencode(strFile As String, strNewFile As String)
        If Not blnChangeLog Then Exit Sub
        Try
            Dim strLine As String = Now.ToString() & vbTab & strFile & vbTab & "converted to " & CurrentFormat().Name
            If strNewFile <> "" Then strLine &= " -> " & strNewFile
            File.AppendAllText(strChangeLog, strLine & vbCrLf)
        Catch
            MsgBox(Replace(GetLocalString("frmLogs.LCL_CHANGE_LOG", "Can't open or modify Change log file %%filename%%"), "%%filename%%", strChangeLog))
            ShowLogsDialog()
        End Try
    End Sub

    ''' <summary>Change log line: date, file, "renamed -> new file" ("Clean up names", file not converted).</summary>
    Private Sub LogRename(strFile As String, strNewFile As String)
        If Not blnChangeLog Then Exit Sub
        Try
            File.AppendAllText(strChangeLog, Now.ToString() & vbTab & strFile & vbTab & "renamed -> " & strNewFile & vbCrLf)
        Catch
            MsgBox(Replace(GetLocalString("frmLogs.LCL_CHANGE_LOG", "Can't open or modify Change log file %%filename%%"), "%%filename%%", strChangeLog))
            ShowLogsDialog()
        End Try
    End Sub

    ' ------------------------------------------------------------------ gain applied by ffmpeg (output other than MP3)
    ''' <summary>
    ''' Measures one file with ffmpeg (ReplayGain track gain and peak). Track gain:
    ''' the conversion with the gain follows at once. Album gain: when every file of
    ''' the album was measured.
    ''' </summary>
    Private Function MakeMeasureJob(itmX As Mp3ListItem) As BackEndJob
        Dim progress As New FfmpegProgress()
        Dim job As New BackEndJob()
        job.Item = itmX
        job.CommandLine = GainAnalysisCommandLine(FfmpegExe(), ReencodeSource(itmX))
        job.StatusText = Replace(GetLocalString("frmMain.LCL_ANALYZING", "Analyzing %%filename%%"), "%%filename%%", itmX.Text)
        job.Cancelable = True
        job.StdErrToOutput = True
        job.OutputEncoding = Encoding.UTF8
        job.ProgressWatch = Function(strText As String, blnStdErr As Boolean) progress.Feed(strText, blnStdErr)
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                Dim m As MeasuredFile = Nothing
                Dim dblGain, dblPeak As Double
                If lngRetVal = 0 AndAlso ParseReplayGain(strBlah, dblGain, dblPeak) Then
                    m = New MeasuredFile()
                    m.Item = itmX
                    m.Gain = dblGain
                    m.Peak = dblPeak
                    m.Seconds = progress.Duration
                ElseIf Not blnCancel Then
                    Dim strMsg As String = Replace(GetLocalString("frmMain.LCL_FILE_ERROR_ANALYZING", "Error while analyzing %%filename%%"),
                                                   "%%filename%%", itmX.Text)
                    Dim strDetail As String = FfmpegErrorText(strBlah)
                    If strDetail <> "" Then strMsg &= ":" & vbCrLf & strDetail
                    LogErr(strMsg)
                End If
                IncTot(1)
                UpdateProgressCaption()
                If blnCancel Then Exit Sub
                If currentPlan.Mode = 2 Then
                    AlbumMeasured(itmX, m)
                Else
                    TrackMeasured(itmX, m)
                End If
            End Sub
        Return job
    End Function

    ''' <summary>Stores what the measuring found, as the analysis of mp3gain.exe would.</summary>
    Private Sub StoreMeasured(m As MeasuredFile)
        Dim mp3Inf As Mp3Info = flsMaster(m.Item.Name)
        mp3Inf.ResetVals()
        mp3Inf.ModifydBGain = dblGainAdjust
        mp3Inf.RadiodBGain = m.Gain
        If m.Peak > 0 Then mp3Inf.CurrMaxAmp = m.Peak * 32768.0
        If m.AlbumGain <> NOREALNUM Then mp3Inf.AlbumdBGain = m.AlbumGain
        DispJunk(m.Item, mp3Inf)
    End Sub

    ''' <summary>Track gain: the gain to the target volume (lowered so it does not clip, if asked), then the conversion.</summary>
    Private Sub TrackMeasured(itmX As Mp3ListItem, m As MeasuredFile)
        If m Is Nothing Then
            IncTot(1) ' no conversion for this file
            Exit Sub
        End If
        StoreMeasured(m)
        LogRadioAnalysis(itmX.Text, Math.Round(m.Peak * 32768.0), m.Gain)

        Dim dblDb As Double = m.Gain + dblGainAdjust
        If mnuDontAddClipping.Checked AndAlso m.Peak > 0 Then
            dblDb = Math.Min(dblDb, -20.0 * Math.Log10(m.Peak))
        End If
        QueueEncodeWithGain(itmX, dblDb, m)
    End Sub

    ''' <summary>Album gain: when the last file of the album was measured, the album gain and the conversions.</summary>
    Private Sub AlbumMeasured(itmX As Mp3ListItem, m As MeasuredFile)
        Dim ap As AlbumPlan = Nothing
        If Not currentPlan.Albums.TryGetValue(itmX, ap) Then Exit Sub
        If m Is Nothing Then
            IncTot(1) ' no conversion for this file
        Else
            ap.Measured.Add(m)
        End If
        ap.Remaining -= 1
        If ap.Remaining > 0 OrElse ap.Measured.Count = 0 Then Exit Sub

        ' album loudness: the energy average of the tracks, weighted by their length
        Dim dblWeights As Double = 0
        Dim dblEnergy As Double = 0
        For Each t As MeasuredFile In ap.Measured
            Dim w As Double = If(t.Seconds > 0, t.Seconds, 1.0)
            dblWeights += w
            dblEnergy += w * Math.Pow(10.0, -t.Gain / 10.0)
        Next
        Dim dblAlbumGain As Double = Math.Round(-10.0 * Math.Log10(dblEnergy / dblWeights), 2)

        For Each t As MeasuredFile In ap.Measured
            t.AlbumGain = dblAlbumGain
            StoreMeasured(t)
            LogAlbumAnalysis(t.Item.Text, dblAlbumGain)
            QueueEncodeWithGain(t.Item, dblAlbumGain + dblGainAdjust, t)
        Next
    End Sub

    ''' <summary>Converts a measured file with <paramref name="dblDb"/> dB of gain (no gain needed and already in the quality: skipped).</summary>
    Private Sub QueueEncodeWithGain(itmX As Mp3ListItem, dblDb As Double, m As MeasuredFile)
        dblDb = Math.Round(dblDb, 2)
        QueueWithFormat(itmX,
            Sub(fmt As AudioFormatInfo)
                If Math.Abs(dblDb) < 0.05 AndAlso AlreadyInReencodeQuality(fmt) Then
                    SkipReencode(itmX)
                Else
                    QueueJob(MakeReencodeJob(itmX, VolumeFilter(dblDb), m, If(VolumeFilter(dblDb) = "", 0, dblDb), fmt))
                End If
            End Sub)
    End Sub

    ' ------------------------------------------------------------------ volume correction of files saved in the output folder
    ''' <summary>
    ''' mp3gain.exe switches for the files saved in the output folder (they are not in
    ''' the list): /r track, /a album, /g or /l constant gain, with the target volume.
    ''' </summary>
    Private Function FolderGainSwitches(plan As GainPlan) As String
        Dim strTarget As String = ""
        If Math.Abs(dblGainAdjust) >= 0.05 Then
            strTarget = "/d " & dblGainAdjust.ToString("0.0", CultureInfo.InvariantCulture) & " "
        End If
        Select Case plan.Mode
            Case 1
                Return "/r /c " & strTarget & If(mnuDontAddClipping.Checked, "/k ", "") & GainSwitches()
            Case 2
                Return "/a /c " & strTarget & GainSwitches()
            Case Else
                If plan.OneChannel Then
                    Return If(plan.Left, "/l0 ", "/l1 ") & plan.ConstGain & " " & GainSwitches()
                End If
                Return "/g " & plan.ConstGain & " " & GainSwitches()
        End Select
    End Function

    ''' <summary>One mp3gain.exe run on converted files (one file, or one album).</summary>
    Private Function MakeFileGainJob(files As List(Of ConvertedFile), strSwitches As String) As BackEndJob
        Dim strCmd As String = BackEnd & " " & strSwitches
        Dim shortNames As New List(Of String)()
        For Each cf As ConvertedFile In files
            ' mp3gain.exe is an ANSI program: hand it the 8.3 name, as for the list files
            Dim strShort As String = GetShortPath(cf.FilePath)
            shortNames.Add(strShort)
            strCmd &= " """ & strShort & """"
        Next

        Dim job As New BackEndJob()
        job.Item = files(0).Item
        job.CommandLine = strCmd
        job.StatusText = Replace(GetLocalString("frmMain.LCL_CORRECTING_VOLUME", "Applying the gain to %%filename%%"),
                                 "%%filename%%", Path.GetFileName(files(0).FilePath))
        job.Cancelable = False
        job.StdErrToOutput = True
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                For i As Integer = 0 To files.Count - 1
                    CheckFileNameOkay(shortNames(i), files(i).FilePath)
                Next
                If lngRetVal <> 0 AndAlso Not blnCancel Then LogBackendError(strBlah)
                For Each cf As ConvertedFile In files
                    LogReencodeGain(cf.FilePath, lngRetVal = 0)
                Next
                IncTot(1)
                UpdateProgressCaption()
            End Sub
        Return job
    End Function

    Private Sub LogReencodeGain(strFile As String, blnOk As Boolean)
        If Not blnChangeLog OrElse Not blnOk Then Exit Sub
        Try
            File.AppendAllText(strChangeLog, Now.ToString() & vbTab & strFile & vbTab & "volume corrected" & vbCrLf)
        Catch
        End Try
    End Sub

    ' ------------------------------------------------------------------ tool bar and conversion frame
    ' Main tool bar: the "Apply Gain" and "Convert" check boxes (one above the
    ' other) before the Start button, built here because a tool bar can only hold
    ' check boxes through a ToolStripControlHost. The conversion settings are the
    ' Frame3 controls of the designer (same style as the volume frame).
    Private WithEvents chkApplyGain As CheckBox
    Private WithEvents chkConvert As CheckBox
    Private pnlStartOptions As FlowLayoutPanel
    Private tbStartOptions As ToolStripControlHost
    Private ReadOnly tipStartOptions As New ToolTip()
    Private blnConvertToolbarFilling As Boolean

    ' "Auto-scroll" check box next to the ffmpeg button: while files are worked on, the list follows the rows being processed
    Private WithEvents chkAutoScroll As CheckBox
    Private blnAutoScroll As Boolean = True

    ' "Remove processed files" check box next to "Auto-scroll": after Start, the files done with no error leave the list
    Private WithEvents chkRemoveDone As CheckBox
    Private blnRemoveDone As Boolean

    ' "Clean up names" check box next to "Remove processed files": the converted files get a clean,
    ' English name (no special characters; other languages than English, Portuguese, Spanish and French translated)
    Private WithEvents chkCleanNames As CheckBox
    Private blnCleanNames As Boolean

    ''' <summary>Builds the check boxes of the tool bar (once, at start-up).</summary>
    Private Sub InitConvertToolbar()
        ' ---- "Apply Gain" / "Convert", just before Start
        chkApplyGain = New M3CheckBox()
        chkConvert = New M3CheckBox()
        pnlStartOptions = New FlowLayoutPanel()
        pnlStartOptions.AutoSize = True
        pnlStartOptions.AutoSizeMode = AutoSizeMode.GrowAndShrink
        pnlStartOptions.WrapContents = False
        pnlStartOptions.BackColor = Color.Transparent
        pnlStartOptions.Margin = Padding.Empty
        pnlStartOptions.Padding = Padding.Empty
        For Each chk As CheckBox In New CheckBox() {chkApplyGain, chkConvert}
            chk.AutoSize = True
            chk.BackColor = Color.Transparent
            chk.Margin = New Padding(0, 1, 6, 1)
            pnlStartOptions.Controls.Add(chk)
        Next
        tbStartOptions = New ToolStripControlHost(pnlStartOptions)
        tbStartOptions.Margin = New Padding(4, 1, 2, 1)
        Toolbar1.Items.Insert(Toolbar1.Items.IndexOf(tbStart), tbStartOptions)

        ' ---- "Auto-scroll", "Remove completed from list" and "Clean up names": in the volume
        ' frame, after "Files at the same time" (placed by ApplyLocalizedLayout)
        chkAutoScroll = New M3CheckBox()
        chkRemoveDone = New M3CheckBox()
        chkCleanNames = New M3CheckBox()
        Dim intTab As Integer = lblParallelMax.TabIndex
        For Each chk As CheckBox In New CheckBox() {chkAutoScroll, chkRemoveDone, chkCleanNames}
            chk.AutoSize = True
            chk.BackColor = Color.Transparent
            chk.Anchor = nudParallel.Anchor
            intTab += 1
            chk.TabIndex = intTab
            Frame2.Controls.Add(chk)
        Next
    End Sub

    ''' <summary>Texts, pictures and states of Start, the check boxes and the settings row (size and language changes).</summary>
    Private Sub UpdateConvertToolbar()
        If tbStartOptions Is Nothing Then Exit Sub
        blnConvertToolbarFilling = True
        Try
            Dim blnText As Boolean = (intToolBarSize = 1)
            Dim blnSmall As Boolean = (intToolBarSize = 2)

            ' ---- Start, with a picture like the other buttons
            SetButtonLook(tbStart, GetLocalString("frmMain.LCL_TB_START", "Start"), 10, blnText, blnSmall)
            tbStart.ToolTipText = GetLocalString("frmMain.LCL_TIP_START",
                "Process the files: the gain chosen on the Gain button and/or the conversion, as checked")

            ' ---- the check boxes: one above the other, side by side on the text-only tool bar
            pnlStartOptions.FlowDirection = If(blnText, FlowDirection.LeftToRight, FlowDirection.TopDown)
            chkApplyGain.Text = GetLocalString("frmMain.LCL_TB_APPLY_GAIN", "Apply Gain")
            chkConvert.Text = GetLocalString("frmMain.LCL_TB_CONVERT", "Convert")
            chkApplyGain.Font = Toolbar1.Font
            chkConvert.Font = Toolbar1.Font
            chkApplyGain.Checked = blnApplyGain
            chkConvert.Checked = blnReencode
            ' centered on the height of the picture buttons
            Dim intRow As Integer = tbStart.GetPreferredSize(Size.Empty).Height
            Dim intPanel As Integer = pnlStartOptions.GetPreferredSize(Size.Empty).Height
            Dim intTop As Integer = Math.Max(1, (intRow - intPanel) \ 2)
            tbStartOptions.Margin = New Padding(4, intTop, 2, 1)

            chkAutoScroll.Text = GetLocalString("frmMain.LCL_TB_AUTOSCROLL", "Auto-scroll")
            chkAutoScroll.Font = chkNewFolder.Font
            chkAutoScroll.Checked = blnAutoScroll
            tipStartOptions.SetToolTip(chkAutoScroll, GetLocalString("frmMain.LCL_TIP_AUTOSCROLL",
                "While the files are processed, the list scrolls to the files being worked on"))

            chkRemoveDone.Text = GetLocalString("frmMain.LCL_TB_REMOVE_DONE", "Remove completed from list")
            chkRemoveDone.Font = chkNewFolder.Font
            chkRemoveDone.Checked = blnRemoveDone
            tipStartOptions.SetToolTip(chkRemoveDone, GetLocalString("frmMain.LCL_TIP_REMOVE_DONE",
                "The files processed with no error are removed from the list: when converting, each one as soon as it is done; otherwise when Start ends (the files on disk are kept)"))

            chkCleanNames.Text = GetLocalString("frmMain.LCL_TB_CLEAN_NAMES", "Clean up names")
            chkCleanNames.Font = chkNewFolder.Font
            chkCleanNames.Checked = blnCleanNames
            tipStartOptions.SetToolTip(chkCleanNames, GetLocalString("frmMain.LCL_TIP_CLEAN_NAMES",
                "Before converting, the files and their folders are renamed: no special characters, only English letters (ç -> c, ã -> a), names in other languages than English, Portuguese, Spanish and French translated into English (the names are sent to Google Translate)"))
            tbStartOptions.ToolTipText = ""
            tipStartOptions.SetToolTip(chkApplyGain, GetLocalString("frmMain.LCL_TIP_APPLY_GAIN",
                "Start applies the gain chosen on the Gain button (mp3gain for MP3, lossless; ffmpeg while converting to other formats)"))
            tipStartOptions.SetToolTip(chkConvert, GetLocalString("frmMain.LCL_TIP_CONVERT",
                "Start converts the files to the chosen format (re-encode with ffmpeg)"))

            ' ---- the conversion frame (its captions come from fillCaptions, like the volume frame)
            cboFormat.Items.Clear()
            For Each f As OutputFormat In OutputFormats
                cboFormat.Items.Add(f.Name)
            Next
            cboFormat.SelectedIndex = Math.Max(0, Math.Min(cboFormat.Items.Count - 1, intReencodeFormat))
            FillQualityList()
            FillSampleRateList()
            chkNewFolder.Checked = blnReencodeToFolder
            txtFolder.Text = strReencodeFolder
            tipStartOptions.SetToolTip(cboFormat, GetLocalString("frmMain.LCL_TIP_FORMAT", "Format of the converted files"))
            tipStartOptions.SetToolTip(cboQuality, GetLocalString("frmMain.LCL_TIP_QUALITY", "Quality of the converted files"))
            tipStartOptions.SetToolTip(cboSampleRate, GetLocalString("frmMain.LCL_TIP_SAMPLE_RATE",
                "Sample rate of the converted files (Original: the same as each file)"))
            Dim strFolderTip As String = GetLocalString("frmMain.LCL_TIP_NEW_FOLDER",
                "Save the converted files in this folder (unchecked: the original files are replaced)")
            tipStartOptions.SetToolTip(chkNewFolder, strFolderTip)
            tipStartOptions.SetToolTip(txtFolder, strFolderTip)
            tipStartOptions.SetToolTip(cmdFolderBrowse, GetLocalString("frmMain.LCL_TIP_BROWSE_FOLDER", "Choose the folder"))
            tipStartOptions.SetToolTip(cmdFfmpeg, FfmpegToolTip())

            EnableConvertOptions(Not blnCurrentlyProcessing)
        Finally
            blnConvertToolbarFilling = False
        End Try
    End Sub

    ''' <summary>The qualities of the chosen format, the current one selected; the list is as wide as its longest text.</summary>
    Private Sub FillQualityList()
        Dim blnWasFilling As Boolean = blnConvertToolbarFilling
        blnConvertToolbarFilling = True
        Try
            Dim intQuality As Integer = QualityIndex()
            cboQuality.Items.Clear()
            For Each strItem As String In QualityChoices()
                cboQuality.Items.Add(strItem)
            Next
            cboQuality.SelectedIndex = Math.Max(0, Math.Min(cboQuality.Items.Count - 1, intQuality))
            Dim intDrop As Integer = cboQuality.Width
            For Each o As Object In cboQuality.Items
                intDrop = Math.Max(intDrop, TextRenderer.MeasureText(CStr(o), cboQuality.Font).Width + SystemInformation.VerticalScrollBarWidth + 8)
            Next
            cboQuality.DropDownWidth = intDrop
        Finally
            blnConvertToolbarFilling = blnWasFilling
        End Try
    End Sub

    ''' <summary>"Original" and the sample rates the chosen format takes, the current one selected.</summary>
    Private Sub FillSampleRateList()
        Dim blnWasFilling As Boolean = blnConvertToolbarFilling
        blnConvertToolbarFilling = True
        Try
            cboSampleRate.Items.Clear()
            cboSampleRate.Items.Add(GetLocalString("frmMain.LCL_SAMPLE_RATE_ORIGINAL", "Original"))
            Dim rates() As Integer = FormatSampleRates(intReencodeFormat)
            For Each r As Integer In rates
                cboSampleRate.Items.Add(SampleRateText(r))
            Next
            ' a rate the format does not take shows "Original" (and is used again with a format that takes it)
            cboSampleRate.SelectedIndex = Array.IndexOf(rates, CurrentSampleRate()) + 1
        Finally
            blnConvertToolbarFilling = blnWasFilling
        End Try
    End Sub

    Private Function FfmpegToolTip() As String
        Dim strExe As String = FfmpegExe()
        If strExe = "" Then
            Return GetLocalString("frmMain.LCL_FFMPEG_NOT_FOUND", "ffmpeg.exe not found - click to choose it")
        End If
        Return Replace(GetLocalString("frmMain.LCL_FFMPEG_USED", "Using: %%filename%%"), "%%filename%%", strExe)
    End Function

    ''' <summary>The check boxes and the conversion frame are usable when nothing is running; the folder only with "New folder".</summary>
    Private Sub EnableConvertOptions(blnEnable As Boolean)
        If tbStartOptions Is Nothing Then Exit Sub
        tbStartOptions.Enabled = blnEnable
        cboFormat.Enabled = blnEnable
        cboQuality.Enabled = blnEnable
        cboSampleRate.Enabled = blnEnable
        chkNewFolder.Enabled = blnEnable
        txtFolder.Enabled = blnEnable AndAlso blnReencodeToFolder
        cmdFolderBrowse.Enabled = blnEnable AndAlso blnReencodeToFolder
        cmdFfmpeg.Enabled = blnEnable
    End Sub

    Private Sub chkApplyGain_CheckedChanged(sender As Object, e As EventArgs) Handles chkApplyGain.CheckedChanged
        If blnConvertToolbarFilling Then Exit Sub
        blnApplyGain = chkApplyGain.Checked
        UpdateStartEnabled()
    End Sub

    Private Sub chkAutoScroll_CheckedChanged(sender As Object, e As EventArgs) Handles chkAutoScroll.CheckedChanged
        If blnConvertToolbarFilling Then Exit Sub
        blnAutoScroll = chkAutoScroll.Checked
        If blnAutoScroll Then FollowLowestActiveRow()
    End Sub

    Private Sub chkRemoveDone_CheckedChanged(sender As Object, e As EventArgs) Handles chkRemoveDone.CheckedChanged
        If blnConvertToolbarFilling Then Exit Sub
        blnRemoveDone = chkRemoveDone.Checked
    End Sub

    Private Sub chkCleanNames_CheckedChanged(sender As Object, e As EventArgs) Handles chkCleanNames.CheckedChanged
        If blnConvertToolbarFilling Then Exit Sub
        If chkCleanNames.Checked AndAlso Not ConfirmCleanNames() Then
            blnConvertToolbarFilling = True
            Try
                chkCleanNames.Checked = False
            Finally
                blnConvertToolbarFilling = False
            End Try
        End If
        blnCleanNames = chkCleanNames.Checked
    End Sub

    ''' <summary>Tells what "Clean up names" does (it renames files AND folders) and asks if it should really be turned on.</summary>
    Private Function ConfirmCleanNames() As Boolean
        Dim strMsg As String =
            GetLocalString("frmMain.LCL_CLEAN_NAMES_WARN1",
                """Clean up names"" renames the files and the folders they are in before converting them: special characters are removed, accented letters become plain English letters (ç -> c, ã -> a) and names in other languages than English, Portuguese, Spanish and French are translated into English (the names are sent to Google Translate).") &
            vbCrLf & vbCrLf &
            GetLocalString("frmMain.LCL_CLEAN_NAMES_WARN2",
                "Using it on system folders or on folders used by other programs (programs, games, libraries of other players) can cause problems: they may stop finding their files.") &
            vbCrLf & vbCrLf &
            GetLocalString("frmMain.LCL_CLEAN_NAMES_WARN3", "Do you really want to turn on ""Clean up names""?")
        Return MsgBox(strMsg, MsgBoxStyle.YesNo Or MsgBoxStyle.Exclamation Or MsgBoxStyle.DefaultButton2) = MsgBoxResult.Yes
    End Function

    Private Sub chkConvert_CheckedChanged(sender As Object, e As EventArgs) Handles chkConvert.CheckedChanged
        If blnConvertToolbarFilling Then Exit Sub
        blnReencode = chkConvert.Checked
        UpdateStartEnabled()
    End Sub

    Private Sub cboFormat_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboFormat.SelectedIndexChanged
        If blnConvertToolbarFilling OrElse cboFormat.SelectedIndex < 0 Then Exit Sub
        intReencodeFormat = cboFormat.SelectedIndex
        FillQualityList()
        FillSampleRateList()
    End Sub

    Private Sub cboSampleRate_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSampleRate.SelectedIndexChanged
        If blnConvertToolbarFilling OrElse cboSampleRate.SelectedIndex < 0 Then Exit Sub
        Dim rates() As Integer = FormatSampleRates(intReencodeFormat)
        intReencodeSampleRate = If(cboSampleRate.SelectedIndex = 0, 0, rates(cboSampleRate.SelectedIndex - 1))
    End Sub

    Private Sub cboQuality_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboQuality.SelectedIndexChanged
        If blnConvertToolbarFilling Then Exit Sub
        SetQualityIndex(cboQuality.SelectedIndex)
    End Sub

    Private Sub chkNewFolder_CheckedChanged(sender As Object, e As EventArgs) Handles chkNewFolder.CheckedChanged
        If blnConvertToolbarFilling Then Exit Sub
        blnReencodeToFolder = chkNewFolder.Checked
        EnableConvertOptions(Not blnCurrentlyProcessing)
        If blnReencodeToFolder AndAlso Trim(strReencodeFolder) = "" Then cmdFolderBrowse_Click(sender, e)
    End Sub

    Private Sub txtFolder_TextChanged(sender As Object, e As EventArgs) Handles txtFolder.TextChanged
        If blnConvertToolbarFilling Then Exit Sub
        strReencodeFolder = Trim(txtFolder.Text)
    End Sub

    Private Sub cmdFolderBrowse_Click(sender As Object, e As EventArgs) Handles cmdFolderBrowse.Click
        Try
            Using dlg As New FolderBrowserDialog()
                dlg.Description = GetLocalString("frmMain.LCL_CHOOSE_OUTPUT_FOLDER", "Folder for the converted files")
                dlg.UseDescriptionForTitle = True
                dlg.ShowNewFolderButton = True
                If strReencodeFolder <> "" AndAlso Directory.Exists(strReencodeFolder) Then dlg.SelectedPath = strReencodeFolder
                If dlg.ShowDialog(Me) = DialogResult.OK Then txtFolder.Text = dlg.SelectedPath
            End Using
        Catch ex As Exception
            HandleError("cmdFolderBrowse_Click", ex)
        End Try
    End Sub

    Private Sub cmdFfmpeg_Click(sender As Object, e As EventArgs) Handles cmdFfmpeg.Click
        Try
            Using dlg As New OpenFileDialog()
                dlg.Title = GetLocalString("frmMain.LCL_CHOOSE_FFMPEG", "Choose ffmpeg.exe")
                dlg.Filter = "ffmpeg.exe|ffmpeg.exe|" & GetLocalString("frmMain.LCL_PROGRAMS", "Programs") & " (*.exe)|*.exe"
                dlg.CheckFileExists = True
                Dim strCurrent As String = FfmpegExe()
                If strCurrent <> "" Then
                    Try
                        dlg.InitialDirectory = Path.GetDirectoryName(strCurrent)
                    Catch
                    End Try
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    strFfmpegPath = dlg.FileName
                    tipStartOptions.SetToolTip(cmdFfmpeg, FfmpegToolTip())
                End If
            End Using
        Catch ex As Exception
            HandleError("cmdFfmpeg_Click", ex)
        End Try
    End Sub

End Class
