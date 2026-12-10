'
'  frmMain.Parallel.vb - Main form, part 4: runs several mp3gain.exe back ends at once
'
'  Every file operation (track analysis, gain changes, undo, tag removal and the
'  album analysis of each folder) is turned into a BackEndJob. RunQueuedJobs keeps
'  up to intParallelJobs back end processes running (one per processor core at
'  most) and calls each job's OnDone on the GUI thread when its process ends, so
'  the list, the logs and the progress bars are only touched by the GUI thread.
'  A job's OnDone may queue more jobs (e.g. "analyze, then apply the gain").
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.Collections.Concurrent
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Partial Public Class frmMain

    ''' <summary>One run of the back end.</summary>
    Private NotInheritable Class BackEndJob
        ''' <summary>Full command line (BackEnd &amp; " switches ""file""").</summary>
        Public CommandLine As String
        ''' <summary>Shown in the status bar when the job starts.</summary>
        Public StatusText As String = ""
        ''' <summary>The process may be killed when the user presses Cancel (analysis only).</summary>
        Public Cancelable As Boolean
        ''' <summary>STDERR is also part of the output handed to OnDone (gain changes).</summary>
        Public StdErrToOutput As Boolean
        ''' <summary>Receives the STDOUT chunks while the process runs (album analysis).</summary>
        Public StdOutWatch As Action(Of String)
        ''' <summary>Called on the GUI thread with the output and the exit code (-1: could not start).</summary>
        Public OnDone As Action(Of String, Integer)
        ''' <summary>The file whose row shows the progress of this job (Nothing: none).</summary>
        Public Item As Mp3ListItem
        ''' <summary>Encoding of the program's output (Nothing: ANSI code page, as mp3gain.exe writes).</summary>
        Public OutputEncoding As Encoding
        ''' <summary>
        ''' Receives every chunk (text, is STDERR) and returns the percentage done or -1.
        ''' Nothing: the "nn% of nnnn bytes" lines of mp3gain.exe are parsed.
        ''' </summary>
        Public ProgressWatch As Func(Of String, Boolean, Integer)

        ' ---- run-time state
        Public Proc As Process
        Public Pumps As Task()
        Public ReadOnly Queue As New ConcurrentQueue(Of OutputChunk)()
        Public ReadOnly Output As New StringBuilder()
        Public ProgBuffer As String = ""
        Public Percent As Integer
        Public Killed As Boolean
        ''' <summary>No progress bar in the row and no scrolling (reading the tags of files being added).</summary>
        Public Quiet As Boolean
        ''' <summary>
        ''' Work done inside the program instead of a back end process (reading a file,
        ''' copying, replacing...): runs on a pool thread, takes one of the
        ''' intParallelJobs places like a process, returns the "exit code".
        ''' Must not touch the GUI; OnDone runs on the GUI thread as usual.
        ''' </summary>
        Public Work As Func(Of Integer)
        Public WorkTask As Task(Of Integer)
        ''' <summary>Still started after Cancel (clean-up of a step that already ran, e.g. a temporary file).</summary>
        Public RunOnCancel As Boolean
    End Class

    ''' <summary>
    ''' Runs <paramref name="body"/> for 0 .. <paramref name="intCount"/> - 1 on
    ''' <paramref name="intThreads"/> threads, which take the indexes strictly in order
    ''' (Parallel.For would give each thread its own part of the range: on a hard disk the
    ''' threads would then read files far apart, and the first results would come last).
    ''' Stops taking new indexes after Cancel. Does not touch the GUI.
    ''' </summary>
    Friend Shared Function RunInOrder(intCount As Integer, intThreads As Integer, body As Action(Of Integer)) As Task
        Dim intLast As Integer = -1
        Dim intWorkers As Integer = Math.Max(1, Math.Min(intThreads, intCount))
        Return Task.Run(
            Sub()
                Dim po As New ParallelOptions()
                po.MaxDegreeOfParallelism = intWorkers
                Parallel.For(0, intWorkers, po,
                    Sub(w As Integer)
                        Do
                            If blnCancel Then Exit Do
                            Dim i As Integer = Interlocked.Increment(intLast)
                            If i >= intCount Then Exit Do
                            body(i)
                        Loop
                    End Sub)
            End Sub)
    End Function

    ''' <summary>
    ''' Runs <paramref name="body"/> for 0 .. <paramref name="intCount"/> - 1 on several
    ''' threads (at most "files at the same time"), while the GUI stays alive and the
    ''' total progress bar shows how many are done. <paramref name="body"/> must not touch the GUI.
    ''' Returns False if Cancel was pressed (then not every index was done).
    ''' </summary>
    Friend Function RunParallelWithProgress(intCount As Integer, body As Action(Of Integer), strStatus As String) As Boolean
        If intCount <= 0 Then Return True
        Dim intDone As Integer = 0
        Dim t As Task = RunInOrder(intCount, ClampParallelJobs(intParallelJobs),
                                   Sub(i As Integer)
                                       body(i)
                                       Interlocked.Increment(intDone)
                                   End Sub)

        Dim intOldMax As Integer = prgTot.Maximum
        Dim intOldValue As Integer = prgTot.Value
        Dim blnOldPercent As Boolean = blnPercentShown
        If strStatus <> "" Then SetStatus(strStatus)
        prgTot.Style = ProgressBarStyle.Blocks
        prgTot.Value = 0
        prgTot.Maximum = intCount
        Try
            While Not t.Wait(30)
                prgTot.Value = Math.Min(intCount, Volatile.Read(intDone))
                ShowPercent(PercentText())
                Application.DoEvents()
            End While
        Finally
            prgTot.Value = 0
            prgTot.Maximum = Math.Max(1, intOldMax)
            prgTot.Value = Math.Min(prgTot.Maximum, intOldValue)
            ' back to the percentage of the work around this one, if any
            If blnOldPercent Then ShowPercent(PercentText()) Else ClearProgressStatus()
        End Try
        Return Volatile.Read(intDone) = intCount
    End Function

    ''' <summary>Cancel: only the queued jobs that must still run (RunOnCancel) are kept.</summary>
    Private Sub DropCancelledJobs()
        For Each q As Queue(Of BackEndJob) In New Queue(Of BackEndJob)() {pendingJobs, followUpJobs}
            If q.Count = 0 Then Continue For
            Dim keep As New List(Of BackEndJob)()
            For Each j As BackEndJob In q
                If j.RunOnCancel Then keep.Add(j)
            Next
            q.Clear()
            For Each j As BackEndJob In keep
                q.Enqueue(j)
            Next
        Next
    End Sub

    ''' <summary>A job that runs <paramref name="work"/> on a pool thread (no process), then <paramref name="onDone"/> on the GUI thread.</summary>
    Private Function MakeWorkJob(itmX As Mp3ListItem, strStatus As String, blnQuiet As Boolean,
                                 work As Func(Of Integer), onDone As Action(Of Integer)) As BackEndJob
        Dim job As New BackEndJob()
        job.Item = itmX
        job.StatusText = strStatus
        job.Quiet = blnQuiet
        job.Work = work
        job.OnDone = Sub(strOut As String, lngRetVal As Integer) onDone(lngRetVal)
        Return job
    End Function

    Private ReadOnly pendingJobs As New Queue(Of BackEndJob)()
    ''' <summary>
    ''' Jobs queued by a finished job (the next step of the same file: conversion ->
    ''' analysis -> gain). They start before the jobs of the other files, so each
    ''' file is finished before new files are started.
    ''' </summary>
    Private ReadOnly followUpJobs As New Queue(Of BackEndJob)()
    Private intFollowUpDepth As Integer
    Private blnRunningJobs As Boolean

    ''' <summary>Highest sensible number of simultaneous back ends: one per processor core.</summary>
    Public Shared ReadOnly Property MaxParallelJobs As Integer
        Get
            Return Math.Max(1, Environment.ProcessorCount)
        End Get
    End Property

    ''' <summary>Keeps a requested number of simultaneous back ends inside 1..MaxParallelJobs.</summary>
    Public Shared Function ClampParallelJobs(n As Integer) As Integer
        Return Math.Max(1, Math.Min(MaxParallelJobs, n))
    End Function

    Private Sub QueueJob(job As BackEndJob)
        If intFollowUpDepth > 0 Then
            followUpJobs.Enqueue(job)
        Else
            pendingJobs.Enqueue(job)
        End If
    End Sub

    ''' <summary>Runs <paramref name="queueNextSteps"/> so that the jobs it queues are follow-ups (started first).</summary>
    Private Sub QueueFollowUps(queueNextSteps As Action)
        intFollowUpDepth += 1
        Try
            queueNextSteps()
        Finally
            intFollowUpDepth -= 1
        End Try
    End Sub

    Private ReadOnly Property QueuedJobCount As Integer
        Get
            Return pendingJobs.Count + followUpJobs.Count
        End Get
    End Property

    Private Function NextQueuedJob() As BackEndJob
        If followUpJobs.Count > 0 Then Return followUpJobs.Dequeue()
        Return pendingJobs.Dequeue()
    End Function

    Private Sub ClearQueuedJobs()
        pendingJobs.Clear()
        followUpJobs.Clear()
    End Sub

    ''' <summary>Files still to do: the rows of the running jobs and of the queued ones, each counted once.</summary>
    Private Function CountFilesLeft(running As List(Of BackEndJob)) As Integer
        Dim rows As New HashSet(Of Mp3ListItem)()
        For Each j As BackEndJob In running
            If j.Item IsNot Nothing Then rows.Add(j.Item)
        Next
        For Each j As BackEndJob In followUpJobs
            If j.Item IsNot Nothing Then rows.Add(j.Item)
        Next
        For Each j As BackEndJob In pendingJobs
            If j.Item IsNot Nothing Then rows.Add(j.Item)
        Next
        Return rows.Count
    End Function

    ''' <summary>
    ''' Runs every queued job (and the jobs they queue), at most intParallelJobs at a
    ''' time, and returns when all of them are done. On Cancel no new job is started
    ''' and the running cancelable ones are killed; the others are allowed to finish
    ''' (a gain change must never be interrupted halfway).
    ''' </summary>
    Private Sub RunQueuedJobs()
        If blnRunningJobs Then Exit Sub ' never nested: the outer call runs the new jobs too
        blnRunningJobs = True

        Dim running As New List(Of BackEndJob)()
        runningJobs = running
        Dim enc As Encoding = AnsiEncoding()
        Dim blnWorkedOnRows As Boolean = False

        Try
            Do
                ' start as many jobs as allowed (after Cancel only the clean-up ones)
                If blnCancel Then DropCancelledJobs()
                While (running.Count < ClampParallelJobs(intParallelJobs)) AndAlso (QueuedJobCount > 0)
                    Dim job As BackEndJob = NextQueuedJob()
                    If StartJob(job, enc) Then
                        running.Add(job)
                        If job.Item IsNot Nothing AndAlso Not job.Quiet Then blnWorkedOnRows = True
                        If job.StatusText <> "" Then SetStatus(job.StatusText)
                        If Not job.Quiet Then SetItemProgress(job.Item, 0)
                    Else
                        FinishJob(job, -1)
                    End If
                End While
                If blnCancel Then DropCancelledJobs()
                SetFilesLeft(CountFilesLeft(running))

                If running.Count = 0 Then
                    If QueuedJobCount = 0 Then Exit Do
                    Continue Do
                End If

                ' let the GUI breathe while the back ends work
                Application.DoEvents()

                For Each job As BackEndJob In running.ToArray()
                    If job.Work IsNot Nothing Then
                        ' work inside the program: done when its task is
                        If job.WorkTask.IsCompleted Then
                            Dim intRet As Integer = -1
                            If job.WorkTask.Status = TaskStatus.RanToCompletion Then intRet = job.WorkTask.Result
                            running.Remove(job)
                            If Not job.Quiet Then SetItemProgress(job.Item, -1)
                            FinishJob(job, intRet)
                        End If
                        Continue For
                    End If

                    If blnCancel AndAlso job.Cancelable AndAlso Not job.Killed Then
                        job.Killed = True
                        Try
                            job.Proc.Kill()
                        Catch
                        End Try
                    End If

                    DrainJob(job)

                    Dim blnExited As Boolean
                    Try
                        blnExited = job.Proc.HasExited
                    Catch
                        blnExited = True
                    End Try

                    If blnExited Then
                        ' get any final data from the pipes
                        Try
                            Task.WaitAll(job.Pumps, 5000)
                        Catch
                        End Try
                        DrainJob(job)

                        Dim lngRetVal As Integer
                        Try
                            lngRetVal = job.Proc.ExitCode
                        Catch
                            lngRetVal = -1
                        End Try
                        job.Proc.Dispose()

                        running.Remove(job)
                        SetItemProgress(job.Item, -1)
                        FinishJob(job, lngRetVal)
                    End If
                Next
                SetFilesLeft(CountFilesLeft(running))

                If running.Count >= ClampParallelJobs(intParallelJobs) OrElse QueuedJobCount = 0 Then
                    Thread.Sleep(20)
                End If
            Loop

        Catch ex As Exception
            HandleError("RunQueuedJobs", ex)
            For Each job As BackEndJob In running
                SetItemProgress(job.Item, -1)
                If job.Work IsNot Nothing Then Continue For
                Try
                    job.Proc.Kill()
                    job.Proc.Dispose()
                Catch
                End Try
            Next

        Finally
            ClearQueuedJobs()
            activeRows.Clear()
            runningJobs = Nothing
            blnRunningJobs = False
            SetFilesLeft(-1)
        End Try

        ' all done: back to the top of the list (only when the list was following the work)
        If blnAutoScroll AndAlso blnWorkedOnRows AndAlso lstvMain.Items.Count > 0 Then
            Try
                lstvMain.EnsureVisible(0)
            Catch
            End Try
        End If
    End Sub

    Private Function StartJob(job As BackEndJob, enc As Encoding) As Boolean
        If job.Work IsNot Nothing Then
            job.WorkTask = Task.Run(job.Work)
            Return True
        End If

        Dim strExe As String = Nothing
        Dim strArgs As String = Nothing
        SplitCommandLine(job.CommandLine, strExe, strArgs)

        Dim psi As New ProcessStartInfo(strExe, strArgs)
        psi.UseShellExecute = False
        psi.CreateNoWindow = True
        psi.WindowStyle = ProcessWindowStyle.Hidden
        psi.RedirectStandardOutput = True
        psi.RedirectStandardError = True
        psi.StandardOutputEncoding = If(job.OutputEncoding, enc)
        psi.StandardErrorEncoding = If(job.OutputEncoding, enc)
        If Not String.IsNullOrEmpty(strAppPath) Then psi.WorkingDirectory = strAppPath

        Dim p As New Process()
        p.StartInfo = psi
        Try
            If Not p.Start() Then
                p.Dispose()
                Return False
            End If
        Catch
            p.Dispose()
            Return False
        End Try

        Try
            p.PriorityClass = CType(lngThreadPriority, ProcessPriorityClass)
        Catch
            ' e.g. Realtime without the needed privilege - keep the default
        End Try

        job.Proc = p
        job.Pumps = New Task() {PumpAsync(p.StandardOutput, False, job.Queue),
                                PumpAsync(p.StandardError, True, job.Queue)}
        Return True
    End Function

    Private Sub FinishJob(job As BackEndJob, lngRetVal As Integer)
        If blnTrackResults AndAlso job.Item IsNot Nothing Then
            rowsWorked.Add(job.Item)
            If job.Killed OrElse lngRetVal <> 0 Then rowsFailed.Add(job.Item)
        End If
        itmFinishing = job.Item
        Try
            ' jobs queued here are the next steps of this file
            If job.OnDone IsNot Nothing Then QueueFollowUps(Sub() job.OnDone(job.Output.ToString(), lngRetVal))
        Catch ex As Exception
            If blnTrackResults AndAlso job.Item IsNot Nothing Then rowsFailed.Add(job.Item)
            HandleError("FinishJob", ex)
        Finally
            itmFinishing = Nothing
        End Try
        If blnRemoveAsDone AndAlso job.Item IsNot Nothing Then RemoveRowIfFinished(job.Item)
    End Sub

    ' ------------------------------------------------------------------ result of each file (for "Remove processed files")
    ''' <summary>On while Start runs with "Remove processed files" checked: FinishJob notes which rows were worked on and which failed.</summary>
    Private blnTrackResults As Boolean
    Private ReadOnly rowsWorked As New HashSet(Of Mp3ListItem)()
    Private ReadOnly rowsFailed As New HashSet(Of Mp3ListItem)()
    ''' <summary>Row whose finished job is being handled: an error logged meanwhile (LogErr) belongs to it.</summary>
    Private itmFinishing As Mp3ListItem

    ''' <summary>Called by LogErr: the file whose job is finishing did not go well.</summary>
    Private Sub NoteErrorForFinishingRow()
        If blnTrackResults AndAlso itmFinishing IsNot Nothing Then rowsFailed.Add(itmFinishing)
    End Sub

    ''' <summary>On while a conversion runs with "Remove completed from list": each file leaves the list as soon as all its steps are done with no error.</summary>
    Private blnRemoveAsDone As Boolean
    ''' <summary>The jobs RunQueuedJobs is running (Nothing when it is not running).</summary>
    Private runningJobs As List(Of BackEndJob)

    ''' <summary>Is a job (running or queued) still working on <paramref name="itmX"/>?</summary>
    Private Function HasJobsFor(itmX As Mp3ListItem) As Boolean
        If runningJobs IsNot Nothing Then
            For Each j As BackEndJob In runningJobs
                If j.Item Is itmX Then Return True
            Next
        End If
        For Each j As BackEndJob In followUpJobs
            If j.Item Is itmX Then Return True
        Next
        For Each j As BackEndJob In pendingJobs
            If j.Item Is itmX Then Return True
        Next
        Return False
    End Function

    ''' <summary>
    ''' "Remove completed from list" while converting: the row leaves the list once it has
    ''' no more steps to do and none of them failed. With album gain the rows of an album
    ''' are needed until the album is done, so they leave the list together.
    ''' </summary>
    Private Sub RemoveRowIfFinished(itmX As Mp3ListItem)
        Dim group As New List(Of Mp3ListItem)()
        Dim ap As AlbumPlan = Nothing
        If currentPlan.Albums.TryGetValue(itmX, ap) Then
            If ap.Remaining > 0 Then Exit Sub ' other files of the album are not done yet
            For Each kv As KeyValuePair(Of Mp3ListItem, AlbumPlan) In currentPlan.Albums
                If kv.Value Is ap Then group.Add(kv.Key)
            Next
        Else
            group.Add(itmX)
        End If
        For Each it As Mp3ListItem In group
            If HasJobsFor(it) Then Exit Sub
        Next

        Dim blnRemoved As Boolean = False
        For Each it As Mp3ListItem In group
            If Not rowsWorked.Contains(it) OrElse rowsFailed.Contains(it) Then Continue For
            If it.ListView IsNot lstvMain Then Continue For
            If mnuSelectedFiles.Checked AndAlso Not (it.Marked OrElse it.Selected) Then Continue For
            rowsWorked.Remove(it)
            activeRows.Remove(it)
            flsMaster.Remove(it.Name)
            itemsByKey.Remove(it.Name)
            lstvMain.Items.Remove(it)
            blnRemoved = True
        Next
        If blnRemoved Then stbPanel3.Text = CStr(lstvMain.Items.Count)
    End Sub

    ''' <summary>Removes from the list the rows that were worked on with no error (the ones not removed while the work ran).</summary>
    Private Sub RemoveProcessedRows()
        Dim done As New List(Of Mp3ListItem)()
        For Each itmX As Mp3ListItem In rowsWorked
            If itmX.ListView IsNot lstvMain OrElse rowsFailed.Contains(itmX) Then Continue For
            ' with "work on selected files only", rows only read for an album gain stay
            If mnuSelectedFiles.Checked AndAlso Not (itmX.Marked OrElse itmX.Selected) Then Continue For
            done.Add(itmX)
        Next
        rowsWorked.Clear()
        rowsFailed.Clear()
        If done.Count = 0 Then
            ' the rows may all have left during the work already
            If lstvMain.Items.Count = 0 Then ResetAfterEmptyList()
            Exit Sub
        End If

        lstvMain.BeginUpdate()
        Try
            For Each itmX As Mp3ListItem In done
                flsMaster.Remove(itmX.Name)
                itemsByKey.Remove(itmX.Name)
                lstvMain.Items.Remove(itmX)
            Next
        Finally
            lstvMain.EndUpdate()
        End Try
        If lstvMain.Items.Count = 0 Then ResetAfterEmptyList()
        stbPanel3.Text = CStr(lstvMain.Items.Count)
    End Sub

    Private Sub DrainJob(job As BackEndJob)
        Dim chunk As OutputChunk = Nothing
        While job.Queue.TryDequeue(chunk)
            Dim n As Integer = -1
            If job.ProgressWatch IsNot Nothing Then
                n = job.ProgressWatch(chunk.Text, chunk.IsStdErr)
            ElseIf chunk.IsStdErr AndAlso blnShowFileStatus Then
                n = ParseProgress(job.ProgBuffer, chunk.Text)
            End If
            If blnShowFileStatus AndAlso Not job.Quiet AndAlso n >= 0 AndAlso n <> job.Percent Then
                job.Percent = n
                SetItemProgress(job.Item, n)
            End If

            If chunk.IsStdErr Then
                If job.StdErrToOutput Then job.Output.Append(chunk.Text)
            Else
                job.Output.Append(chunk.Text)
                If job.StdOutWatch IsNot Nothing Then job.StdOutWatch(chunk.Text)
            End If
        End While
    End Sub

    ''' <summary>
    ''' Adds STDERR text to <paramref name="strBuffer"/> and parses the complete
    ''' "nn% of nnnn bytes analyzed" progress lines (CR terminated) of mp3gain.exe.
    ''' Returns the last percentage found, or -1.
    ''' </summary>
    Private Shared Function ParseProgress(ByRef strBuffer As String, strNew As String) As Integer
        Dim intResult As Integer = -1
        Dim intPos As Integer
        Dim strChunk As String
        Dim strSplit() As String

        strBuffer &= strNew
        intPos = InStr(strBuffer, vbCr)
        While intPos > 0
            strChunk = Strings.Left(strBuffer, intPos - 1)
            strSplit = SplitVB6(strChunk, " ")
            If UBound(strSplit) = 6 Then
                If strSplit(3) = "of" AndAlso strSplit(5) = "bytes" Then
                    Dim n As Integer
                    If Integer.TryParse(Strings.Left(strSplit(2), 1), n) Then intResult = n
                End If
            ElseIf UBound(strSplit) = 5 Then
                If strSplit(2) = "of" AndAlso strSplit(4) = "bytes" Then
                    Dim n As Integer
                    If Integer.TryParse(Strings.Left(strSplit(1), 2), n) Then intResult = n
                End If
            End If
            strBuffer = Mid(strBuffer, intPos + 1)
            intPos = InStr(strBuffer, vbCr)
        End While

        ' do not let unparsed text pile up
        If strBuffer.Length > 65536 Then strBuffer = Strings.Right(strBuffer, 4096)

        Return intResult
    End Function

    ' ------------------------------------------------------------------ progress in the list rows
    ''' <summary>The album analysis moved on to the next file of its command line.</summary>
    Private Sub MoveJobToItem(job As BackEndJob, itmNext As Mp3ListItem)
        SetItemProgress(job.Item, -1)
        job.Item = itmNext
        job.Percent = 0
        SetItemProgress(itmNext, 0)
    End Sub

    ''' <summary>Rows whose file is being worked on now.</summary>
    Private ReadOnly activeRows As New HashSet(Of Mp3ListItem)()

    ''' <summary>Shows <paramref name="intPercent"/> in the row of the file (-1 removes the bar).</summary>
    Private Sub SetItemProgress(itmX As Mp3ListItem, intPercent As Integer)
        If itmX Is Nothing Then Exit Sub
        intPercent = Math.Max(-1, Math.Min(100, intPercent))
        If itmX.Progress = intPercent Then Exit Sub
        Dim blnStarted As Boolean = (itmX.Progress < 0 AndAlso intPercent >= 0)
        itmX.Progress = intPercent
        If intPercent < 0 Then
            activeRows.Remove(itmX)
        ElseIf blnStarted Then
            activeRows.Add(itmX)
            FollowLowestActiveRow()
        End If
        If itmX.ListView Is lstvMain Then
            Try
                lstvMain.Invalidate(itmX.Bounds)
            Catch
            End Try
        End If
    End Sub

    ''' <summary>
    ''' The list scrolls with the work: when a file starts, the lowest row being
    ''' processed is scrolled into view (unless "Auto-scroll", next to the ffmpeg button, is off).
    ''' </summary>
    Private Sub FollowLowestActiveRow()
        If Not blnAutoScroll Then Exit Sub
        Dim intLowest As Integer = -1
        For Each it As Mp3ListItem In activeRows
            If it.ListView Is lstvMain AndAlso it.Index > intLowest Then intLowest = it.Index
        Next
        If intLowest < 0 Then Exit Sub
        Try
            lstvMain.EnsureVisible(intLowest)
        Catch
        End Try
    End Sub

    ''' <summary>Called once at start-up: the "files at the same time" box and the row progress drawing.</summary>
    Private Sub InitParallelControls()
        nudParallel.Minimum = 1
        nudParallel.Maximum = MaxParallelJobs
        nudParallel.Value = ClampParallelJobs(intParallelJobs)
        lblParallelMax.Text = ParallelMaxText()

        ' rows (with the progress bars of the files being processed) are drawn by M3ListView
        lstvMain.ProgressColumn = lsProgress
        lstvMain.ProgressOf = Function(it As ListViewItem) If(TypeOf it Is Mp3ListItem, DirectCast(it, Mp3ListItem).Progress, -1)
    End Sub

    ''' <summary>"(max n)" next to the "files at the same time" box, in the current language.</summary>
    Private Function ParallelMaxText() As String
        Return Replace(GetLocalString("frmMain.LCL_PARALLEL_MAX", "(max %%maxJobs%%)"), "%%maxJobs%%", CStr(MaxParallelJobs))
    End Function

    ''' <summary>May be changed while files are processed: the next back ends started follow the new value.</summary>
    Private Sub nudParallel_ValueChanged(sender As Object, e As EventArgs) Handles nudParallel.ValueChanged
        intParallelJobs = ClampParallelJobs(CInt(nudParallel.Value))
    End Sub

End Class
