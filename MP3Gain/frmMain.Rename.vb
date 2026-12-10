'
'  frmMain.Rename.vb - Main form: "Clean up names" before the conversion
'
'  When Start converts with "Clean up names" checked, the files of the job and the
'  folders they are in are renamed first, by the rule of basFileNames (special
'  characters removed; names in other languages than English, Portuguese, Spanish and
'  French translated into English), so ffmpeg only gets clean paths:
'    1. the clean names are found on several threads (the translation waits for the network)
'    2. the files are renamed in their folders
'    3. the folders are renamed, the deepest first, and every list row inside them follows
'  Folders that belong to Windows or to the user profile (the drive root, C:\Users\name,
'  Music, Documents, Desktop, Downloads, OneDrive, Program Files...), the folder of the
'  program, of ffmpeg and the output folder are never renamed, nor the folders above them.
'  A file or folder that can't be renamed (in use, no rights) is logged and converted
'  with its name as it is.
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
Imports System.Linq
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Partial Public Class frmMain

    ''' <summary>
    ''' "Clean up names" before the conversion (busy state, Cancel). Returns False if it
    ''' was cancelled: the conversion does not start then.
    ''' </summary>
    Private Function CleanNamesBeforeConversion() As Boolean
        blnCancel = False
        ResetNameTranslation()
        blnCurrentlyProcessing = True
        blnAllowProcessCancel = True
        BeginBusy()
        Try
            Return RenameJobFiles()
        Catch ex As Exception
            HandleError("CleanNamesBeforeConversion", ex)
            Return True ' the files are converted with the names they have
        Finally
            SetStatus("")
            EndBusy()
            blnCurrentlyProcessing = False
        End Try
    End Function

    Private Function RenameJobFiles() As Boolean
        ' ---- the rows of the job (all, or the selected ones)
        Dim rows As New List(Of Mp3ListItem)()
        For Each itmX As Mp3ListItem In ListItems()
            ' a video is left as it is (and its folder too): only the converted audio gets a clean name
            If IsVideoRow(itmX) Then Continue For
            If (Not mnuSelectedFiles.Checked) OrElse itmX.Selected Then rows.Add(itmX)
        Next
        If rows.Count = 0 Then Return True

        ' ---- the folder of each file and the ones above it, up to a folder that is never renamed
        Dim keep As List(Of String) = FoldersNeverRenamed()
        Dim folders As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each itmX As Mp3ListItem In rows
            Dim strDir As String = Path.GetDirectoryName(ReencodeSource(itmX))
            While Not String.IsNullOrEmpty(strDir) AndAlso Not IsFolderKept(strDir, keep)
                If Not folders.Add(strDir) Then Exit While ' this one and the ones above are in already
                strDir = Path.GetDirectoryName(strDir)
            End While
        Next

        ' ---- 1. the clean names (several at once: the translation waits for the network)
        Dim names As New List(Of String)()
        For Each itmX As Mp3ListItem In rows
            names.Add(Path.GetFileNameWithoutExtension(ReencodeSource(itmX)))
        Next
        For Each strDir As String In folders
            names.Add(Path.GetFileName(strDir))
        Next
        Dim distinct() As String = names.Distinct(StringComparer.Ordinal).ToArray()
        Dim cleaned(distinct.Length - 1) As String
        If Not RunParallelWithProgress(distinct.Length,
                Sub(i As Integer) cleaned(i) = CleanFileBaseName(distinct(i)),
                GetLocalString("frmMain.LCL_CLEANING_NAMES", "Cleaning up the names of the files and folders...")) Then
            Return False
        End If
        Dim cleanOf As New Dictionary(Of String, String)(StringComparer.Ordinal)
        For i As Integer = 0 To distinct.Length - 1
            cleanOf(distinct(i)) = If(String.IsNullOrEmpty(cleaned(i)), distinct(i), cleaned(i))
        Next

        ' ---- 2. the files, in their folders
        For Each itmX As Mp3ListItem In rows
            If blnCancel Then Return False
            Dim strSource As String = ReencodeSource(itmX)
            Dim strBase As String = Path.GetFileNameWithoutExtension(strSource)
            Dim strWanted As String = Path.Combine(Path.GetDirectoryName(strSource), cleanOf(strBase) & Path.GetExtension(strSource))
            If String.Equals(strWanted, strSource, StringComparison.OrdinalIgnoreCase) Then Continue For
            Try
                ' never over another file: "name (2).ext", "name (3).ext"... when the name is taken
                Dim strTarget As String = MoveFileToFreeName(strSource, strWanted)
                MoveRowToFile(itmX, strTarget)
                LogRename(strSource, strTarget)
            Catch ex As Exception
                LogErr(Replace(GetLocalString("frmMain.LCL_RENAME_ERROR", "Can't rename %%filename%%"),
                               "%%filename%%", strSource) & ":" & vbCrLf & ex.Message)
            End Try
            Application.DoEvents()
        Next

        ' ---- 3. the folders, the deepest first (a folder is renamed after the ones inside it)
        For Each strDir As String In folders.OrderByDescending(Function(d) d.Length)
            If blnCancel Then Return False
            Dim strName As String = Path.GetFileName(strDir)
            Dim strWanted As String = Path.Combine(Path.GetDirectoryName(strDir), cleanOf(strName))
            If String.Equals(strWanted, strDir, StringComparison.OrdinalIgnoreCase) Then Continue For
            Try
                ' never over another folder: "name (2)", "name (3)"... when the name is taken
                Dim strTarget As String = MoveFolderToFreeName(strDir, strWanted)
                ' every row inside the folder (in the job or not) now has another path
                Dim strPrefix As String = strDir & "\"
                For Each it As Mp3ListItem In ListItems()
                    Dim strFile As String = ReencodeSource(it)
                    If strFile.StartsWith(strPrefix, StringComparison.OrdinalIgnoreCase) Then
                        MoveRowToFile(it, strTarget & strFile.Substring(strDir.Length))
                    End If
                Next
                LogRename(strDir, strTarget)
            Catch ex As Exception
                LogErr(Replace(GetLocalString("frmMain.LCL_RENAME_ERROR", "Can't rename %%filename%%"),
                               "%%filename%%", strDir) & ":" & vbCrLf & ex.Message)
            End Try
            Application.DoEvents()
        Next
        Return True
    End Function

    ''' <summary>Folders never renamed (nor the folders above them): Windows, the user profile and its main folders, the program, ffmpeg, the output folder.</summary>
    Private Function FoldersNeverRenamed() As List(Of String)
        Dim list As New List(Of String)()
        For Each sf As Environment.SpecialFolder In {
                Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.Desktop,
                Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyMusic,
                Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyPictures,
                Environment.SpecialFolder.CommonMusic, Environment.SpecialFolder.CommonDocuments,
                Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.CommonApplicationData,
                Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86,
                Environment.SpecialFolder.Windows}
            AddKeptFolder(list, Environment.GetFolderPath(sf))
        Next
        AddKeptFolder(list, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"))
        For Each strVar As String In {"OneDrive", "OneDriveConsumer", "OneDriveCommercial", "PUBLIC"}
            AddKeptFolder(list, Environment.GetEnvironmentVariable(strVar))
        Next
        AddKeptFolder(list, Path.GetTempPath())
        AddKeptFolder(list, strAppPath)
        Dim strFfmpeg As String = FfmpegExe()
        If strFfmpeg <> "" Then AddKeptFolder(list, Path.GetDirectoryName(strFfmpeg))
        If Trim(strReencodeFolder) <> "" Then AddKeptFolder(list, strReencodeFolder)
        Return list
    End Function

    Private Shared Sub AddKeptFolder(list As List(Of String), strDir As String)
        If String.IsNullOrWhiteSpace(strDir) Then Exit Sub
        Try
            list.Add(Path.GetFullPath(strDir).TrimEnd("\"c))
        Catch
        End Try
    End Sub

    ''' <summary>A drive root, a folder never renamed, or a folder above one of them.</summary>
    Private Shared Function IsFolderKept(strDir As String, keep As List(Of String)) As Boolean
        Dim d As String = strDir.TrimEnd("\"c)
        Dim strRoot As String = Path.GetPathRoot(strDir)
        If String.IsNullOrEmpty(strRoot) OrElse String.Equals(d, strRoot.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then Return True
        For Each k As String In keep
            If String.Equals(k, d, StringComparison.OrdinalIgnoreCase) Then Return True
            If k.StartsWith(d & "\", StringComparison.OrdinalIgnoreCase) Then Return True
        Next
        Return False
    End Function

End Class
