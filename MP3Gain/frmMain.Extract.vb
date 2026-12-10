'
'  frmMain.Extract.vb - Main form: the audio of the videos, extracted before the conversion
'
'  When Start converts, every video of the job first has each of its audio tracks
'  taken out into an audio file ("name.m4a"; with several tracks "name - track 1
'  (eng).m4a", "name - track 2 (por).m4a"...), added to the list right under its video. The
'  conversion then works on that file like on any other one of the list (already in
'  the chosen quality: kept as it is; otherwise converted to the chosen format, and the
'  extracted file is deleted). The video itself is never changed.
'    1. ffmpeg reads the video: its audio tracks, with their codec and language
'    2. each track is copied as it is (no quality lost) into a file of the format that
'       holds it: AAC / ALAC -> .m4a, MP3 -> .mp3, Opus -> .opus, Vorbis -> .ogg,
'       FLAC -> .flac, WMA -> .wma, PCM -> .wav; other codecs (AC-3, DTS...) and a
'       copy that fails are decoded into FLAC (lossless)
'  The file goes next to the video, or in the "New folder" when one is used.
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports Microsoft.VisualBasic

Partial Public Class frmMain

    ''' <summary>How the audio track of a video is written to its audio file.</summary>
    Private NotInheritable Class AudioExtraction
        ''' <summary>extension of the audio file (one the list takes)</summary>
        Public Extension As String
        ''' <summary>ffmpeg muxer (-f)</summary>
        Public Muxer As String
        ''' <summary>ffmpeg codec options</summary>
        Public CodecArgs As String
        ''' <summary>True: the track is copied as it is</summary>
        Public Copy As Boolean
        ''' <summary>the track: index among the audio streams of the video (ffmpeg "0:a:N")</summary>
        Public Track As Integer
        ''' <summary>added to the name of the video ("" with one track, " - track 2 (eng)" with several)</summary>
        Public Suffix As String = ""

        Public Sub New(strExt As String, strMuxer As String, strArgs As String, blnCopy As Boolean)
            Extension = strExt
            Muxer = strMuxer
            CodecArgs = strArgs
            Copy = blnCopy
        End Sub
    End Class

    ''' <summary>Audio files already given to a video of the current run (two videos with the same name).</summary>
    Private ReadOnly extractTargets As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    ''' <summary>Videos of the current run with an extraction error logged (a track that only failed its copy is tried again).</summary>
    Private ReadOnly extractErrors As New HashSet(Of Mp3ListItem)()
    ''' <summary>Rows extracted by the current run: their video and track (to keep the tracks in order under the video).</summary>
    Private ReadOnly extractedTrackOf As New Dictionary(Of Mp3ListItem, KeyValuePair(Of Mp3ListItem, Integer))()

    ''' <summary>
    ''' Extracts the audio of the videos of the job and adds it to the list (busy state,
    ''' Cancel). Returns False if it was cancelled: the conversion does not start then.
    ''' </summary>
    Private Function ExtractVideosBeforeConversion() As Boolean
        Dim videos As New List(Of Mp3ListItem)()
        For Each itmX As Mp3ListItem In ListItems()
            itmX.ExtractedFromVideo = False ' (left by a run cancelled before its conversion)
            If IsVideoRow(itmX) AndAlso ((Not mnuSelectedFiles.Checked) OrElse itmX.Selected) Then videos.Add(itmX)
        Next
        If videos.Count = 0 Then Return True

        blnCancel = False
        extractTargets.Clear()
        extractErrors.Clear()
        extractedTrackOf.Clear()
        blnCurrentlyProcessing = True
        blnAllowProcessCancel = True
        BeginBusy()
        Try
            prgTot.Value = 0
            prgTot.Maximum = videos.Count
            For Each itmX As Mp3ListItem In videos
                QueueJob(MakeProbeJob(itmX))
            Next
            RunQueuedJobs()
        Catch ex As Exception
            HandleError("ExtractVideosBeforeConversion", ex)
        Finally
            prgTot.Value = 0
            SetStatus("")
            ClearProgressStatus()
            EndBusy()
            blnCurrentlyProcessing = False
            extractedTrackOf.Clear()
        End Try
        Return Not blnCancel
    End Function

    Private Function ExtractingText(itmX As Mp3ListItem) As String
        Return Replace(GetLocalString("frmMain.LCL_EXTRACTING", "Extracting the audio of %%filename%%"), "%%filename%%", itmX.Text)
    End Function

    ''' <summary>ffmpeg reads the video (no output): its audio tracks, codec and language, are in what it writes.</summary>
    Private Function MakeProbeJob(itmX As Mp3ListItem) As BackEndJob
        Dim job As New BackEndJob()
        job.Item = itmX
        job.CommandLine = """" & FfmpegExe() & """ -hide_banner -nostdin -i """ & ReencodeSource(itmX) & """ -map 0:a:0 -t 0 -f null -"
        job.StatusText = ExtractingText(itmX)
        job.Cancelable = True
        job.Quiet = True
        job.StdErrToOutput = True
        job.OutputEncoding = Encoding.UTF8
        job.ProgressWatch = Function(strText As String, blnStdErr As Boolean) -1
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                If blnCancel Then
                    IncTot(1)
                    Exit Sub
                End If
                ' "Stream #0:1[0x2](eng): Audio: aac (LC) ...", in the input part (before "Output #0")
                Dim strInput As String = strBlah
                Dim intOut As Integer = strInput.IndexOf("Output #", StringComparison.Ordinal)
                If intOut >= 0 Then strInput = strInput.Substring(0, intOut)
                Dim tracks As MatchCollection = Regex.Matches(strInput, "Stream #\d+:\d+(?:\[[^\]]*\])?(?:\(([^)]*)\))?: Audio: ([A-Za-z0-9_]+)")
                If lngRetVal <> 0 OrElse tracks.Count = 0 Then
                    extractErrors.Add(itmX)
                    LogExtractError(itmX, strBlah)
                    IncTot(1)
                    Exit Sub
                End If
                ' one step of the progress bar for each track
                prgTot.Maximum += tracks.Count - 1
                For i As Integer = 0 To tracks.Count - 1
                    Dim ext As AudioExtraction = ExtractionFor(tracks(i).Groups(2).Value)
                    ext.Track = i
                    If tracks.Count > 1 Then ext.Suffix = TrackSuffix(i, tracks(i).Groups(1).Value)
                    QueueJob(MakeExtractJob(itmX, ext))
                Next
            End Sub
        Return job
    End Function

    ''' <summary>The audio file that holds a track of this codec as it is; FLAC for the others.</summary>
    Private Shared Function ExtractionFor(strCodec As String) As AudioExtraction
        Select Case LCase(strCodec)
            Case "aac", "alac"
                Return New AudioExtraction(".m4a", "ipod", "-c:a copy", True)
            Case "mp3"
                Return New AudioExtraction(".mp3", "mp3", "-c:a copy", True)
            Case "opus"
                Return New AudioExtraction(".opus", "opus", "-c:a copy", True)
            Case "vorbis"
                Return New AudioExtraction(".ogg", "ogg", "-c:a copy", True)
            Case "flac"
                Return New AudioExtraction(".flac", "flac", "-c:a copy", True)
            Case "wmav1", "wmav2"
                Return New AudioExtraction(".wma", "asf", "-c:a copy", True)
            Case "pcm_u8", "pcm_s16le", "pcm_s24le", "pcm_s32le", "pcm_f32le"
                Return New AudioExtraction(".wav", "wav", "-c:a copy", True)
        End Select
        Return FlacExtraction()
    End Function

    ''' <summary>" - track 2 (eng)": the number of the track and its language (if the video says it).</summary>
    Private Shared Function TrackSuffix(intTrack As Integer, strLanguage As String) As String
        Dim s As String = " - track " & (intTrack + 1)
        Dim strLang As String = Trim(strLanguage)
        ' (only a plain language code: anything else could not be part of a file name)
        If Regex.IsMatch(strLang, "^[A-Za-z]{2,3}$") AndAlso Not String.Equals(strLang, "und", StringComparison.OrdinalIgnoreCase) Then
            s &= " (" & strLang & ")"
        End If
        Return s
    End Function

    ''' <summary>The track decoded into FLAC, 24 bits (lossless for any source).</summary>
    Private Shared Function FlacExtraction() As AudioExtraction
        Return New AudioExtraction(".flac", "flac", "-c:a flac -sample_fmt s32 -bits_per_raw_sample 24", False)
    End Function

    ''' <summary>The ffmpeg run that writes the audio of a video to a temporary file (after making its folder).</summary>
    Private Function MakeExtractJob(itmX As Mp3ListItem, ext As AudioExtraction) As BackEndJob
        Dim strSource As String = ReencodeSource(itmX)
        Dim strDir As String = If(blnReencodeToFolder, Path.GetFullPath(strReencodeFolder), Path.GetDirectoryName(strSource))
        Dim strBase As String = Path.GetFileNameWithoutExtension(strSource) & ext.Suffix
        ' (the free name is never the video itself: it exists)
        Dim strFinal As String = FreePath(Path.Combine(strDir, strBase & ext.Extension), Function(s As String) extractTargets.Contains(s))
        extractTargets.Add(strFinal)
        Dim strTemp As String = Path.Combine(strDir, strBase & "." & Guid.NewGuid().ToString("N").Substring(0, 8) & ".mp3gain-tmp")

        Dim progress As New FfmpegProgress()
        Dim job As New BackEndJob()
        job.Item = itmX
        job.CommandLine = """" & FfmpegExe() & """ -hide_banner -nostdin -y -threads 1 -i """ & strSource & """" &
                          " -map 0:a:" & ext.Track & " -vn -sn -dn -map_metadata 0 " & ext.CodecArgs &
                          " -progress pipe:1 -nostats -f " & ext.Muxer & " """ & strTemp & """"
        job.StatusText = ExtractingText(itmX)
        job.Cancelable = True
        job.StdErrToOutput = True
        job.OutputEncoding = Encoding.UTF8
        job.ProgressWatch = Function(strText As String, blnStdErr As Boolean) progress.Feed(strText, blnStdErr)
        job.OnDone =
            Sub(strBlah As String, lngRetVal As Integer)
                QueueFinishExtract(itmX, ext, strSource, strFinal, strTemp, strBlah, lngRetVal)
            End Sub

        ' the folder must exist before ffmpeg starts: made on a pool thread first
        Return MakeWorkJob(itmX, "", True,
            Function() As Integer
                Try
                    Directory.CreateDirectory(strDir)
                Catch
                    ' ffmpeg will fail and the error is logged
                End Try
                Return 0
            End Function,
            Sub(intRet As Integer)
                If blnCancel Then
                    IncTot(1)
                Else
                    QueueJob(job)
                End If
            End Sub)
    End Function

    ''' <summary>
    ''' After ffmpeg: the temporary file gets its name (or is deleted) on a pool thread;
    ''' then the new file is added to the list. Runs even after Cancel, so no temporary
    ''' file is left behind.
    ''' </summary>
    Private Sub QueueFinishExtract(itmX As Mp3ListItem, ext As AudioExtraction, strSource As String, strFinal As String,
                                   strTemp As String, strBlah As String, lngRetVal As Integer)
        Dim blnKeepTime As Boolean = mnuKeepTime.Checked
        Dim strSaveError As String = Nothing
        Dim strSaved As String = strFinal
        Dim job As BackEndJob = MakeWorkJob(itmX, "", True,
            Function() As Integer
                Dim blnOk As Boolean = False
                Try
                    If lngRetVal = 0 AndAlso File.Exists(strTemp) AndAlso New FileInfo(strTemp).Length > 0 Then
                        Try
                            ' never over another file: the next "(n)" if the name was taken meanwhile
                            strSaved = MoveFileToFreeName(strTemp, strFinal)
                            If blnKeepTime Then File.SetLastWriteTime(strSaved, File.GetLastWriteTime(strSource))
                            blnOk = True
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
                If intRet = 0 Then
                    LogExtract(strSource, strSaved)
                    AddExtractedRow(itmX, ext.Track, strSaved)
                    IncTot(1)
                ElseIf ext.Copy AndAlso strSaveError Is Nothing AndAlso Not blnCancel Then
                    ' the track could not be copied into that format: decoded into FLAC instead
                    ' (the outcome of this track is the one of the second try)
                    extractTargets.Remove(strFinal)
                    If Not extractErrors.Contains(itmX) Then rowsFailed.Remove(itmX)
                    Dim flac As AudioExtraction = FlacExtraction()
                    flac.Track = ext.Track
                    flac.Suffix = ext.Suffix
                    QueueJob(MakeExtractJob(itmX, flac))
                Else
                    extractErrors.Add(itmX)
                    If strSaveError IsNot Nothing Then
                        LogErr(Replace(GetLocalString("frmMain.LCL_REENCODE_SAVE_ERROR", "Can't save the converted file %%filename%%"),
                                       "%%filename%%", strFinal) & ":" & vbCrLf & strSaveError)
                    ElseIf Not blnCancel Then
                        LogExtractError(itmX, strBlah)
                    End If
                    IncTot(1)
                End If
            End Sub)
        job.RunOnCancel = True
        QueueJob(job)
    End Sub

    Private Sub LogExtractError(itmX As Mp3ListItem, strBlah As String)
        Dim strMsg As String = Replace(GetLocalString("frmMain.LCL_EXTRACT_ERROR", "Can't extract the audio of %%filename%%"),
                                       "%%filename%%", itmX.Text)
        Dim strDetail As String = FfmpegErrorText(strBlah)
        If strDetail <> "" Then strMsg &= ":" & vbCrLf & strDetail
        LogErr(strMsg)
    End Sub

    ''' <summary>
    ''' The extracted audio enters the list, right under its video (the tracks in their
    ''' order, whichever was done first), and is converted with the other files.
    ''' </summary>
    Private Sub AddExtractedRow(itmVideo As Mp3ListItem, intTrack As Integer, strFile As String)
        Dim strKey As String = AddSingleFile(strFile)
        Dim it As Mp3ListItem = Nothing
        If strKey = "" OrElse Not itemsByKey.TryGetValue(strKey, it) Then Exit Sub
        it.ExtractedFromVideo = True
        extractedTrackOf(it) = New KeyValuePair(Of Mp3ListItem, Integer)(itmVideo, intTrack)
        If itmVideo.ListView Is lstvMain AndAlso it.ListView Is lstvMain AndAlso lstvMain.ListViewItemSorter Is Nothing Then
            lstvMain.Items.Remove(it)
            ' after the tracks of the same video with a lower number
            Dim intAt As Integer = itmVideo.Index + 1
            While intAt < lstvMain.Items.Count
                Dim other As KeyValuePair(Of Mp3ListItem, Integer) = Nothing
                If Not extractedTrackOf.TryGetValue(DirectCast(lstvMain.Items(intAt), Mp3ListItem), other) OrElse
                   other.Key IsNot itmVideo OrElse other.Value > intTrack Then Exit While
                intAt += 1
            End While
            lstvMain.Items.Insert(intAt, it)
        End If
        it.Selected = mnuSelectedFiles.Checked
    End Sub

    ''' <summary>Change log line: date, video, "audio extracted -> file".</summary>
    Private Sub LogExtract(strFile As String, strNewFile As String)
        If Not blnChangeLog Then Exit Sub
        Try
            File.AppendAllText(strChangeLog, Now.ToString() & vbTab & strFile & vbTab & "audio extracted -> " & strNewFile & vbCrLf)
        Catch
        End Try
    End Sub

End Class
