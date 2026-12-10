'
'  basSaveAnalysis.vb - Save/Load analysis results for MP3GainGUI
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of basSaveAnalysis.bas
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
'  File format (unchanged, so .m3g files from the VB6 version still load):
'  one line per file, written like VB6 "Write #":
'     "path\","file.mp3",#2004-01-15 13:45:10#,1234567,23456.789,-3.21,"?"
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Public Module basSaveAnalysis

    ''' <summary>File time with the precision VB6 FileDateTime had (whole seconds).</summary>
    Public Function FileDateTimeSeconds(strFile As String) As Date
        Dim dt As Date = File.GetLastWriteTime(strFile)
        Return New Date(dt.Ticks - (dt.Ticks Mod TimeSpan.TicksPerSecond), dt.Kind)
    End Function

    ' ---------------------------------------------------------------- "Write #" format
    Private Function WriteField(value As Object) As String
        If value Is Nothing Then Return """"""
        If TypeOf value Is String Then Return """" & CStr(value) & """"
        If TypeOf value Is Date Then
            Return "#" & CDate(value).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) & "#"
        End If
        If TypeOf value Is Double Then Return CDbl(value).ToString("R", CultureInfo.InvariantCulture)
        Return Convert.ToString(value, CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Splits a line written by "Write #" into its fields (strings, #dates# and numbers).</summary>
    Private Function ReadFields(strLine As String) As List(Of String)
        Dim result As New List(Of String)()
        Dim i As Integer = 0
        Dim n As Integer = strLine.Length
        While i < n
            While i < n AndAlso (strLine(i) = " "c OrElse strLine(i) = ControlChars.Tab)
                i += 1
            End While
            If i >= n Then Exit While
            Dim c As Char = strLine(i)
            If c = """"c OrElse c = "#"c Then
                Dim j As Integer = strLine.IndexOf(c, i + 1)
                If j < 0 Then j = n
                If c = "#"c Then
                    result.Add("#" & strLine.Substring(i + 1, j - i - 1) & "#")
                Else
                    result.Add(strLine.Substring(i + 1, j - i - 1))
                End If
                i = j + 1
                ' skip to the next comma
                While i < n AndAlso strLine(i) <> ","c
                    i += 1
                End While
                i += 1
            Else
                Dim j As Integer = strLine.IndexOf(","c, i)
                If j < 0 Then j = n
                result.Add(strLine.Substring(i, j - i).Trim())
                i = j + 1
            End If
        End While
        Return result
    End Function

    Private Function ParseDate(s As String, ByRef value As Date) As Boolean
        Dim t As String = s.Trim("#"c).Trim()
        Dim formats() As String = {"yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "HH:mm:ss", "yyyy-M-d H:mm:ss"}
        If Date.TryParseExact(t, formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, value) Then
            Return True
        End If
        Return Date.TryParse(t, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, value)
    End Function

    Private Function ParseNumber(s As String, ByRef value As Double) As Boolean
        Return Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, value)
    End Function

    ' ---------------------------------------------------------------- save
    Public Sub SaveGainAnalysis(strSaveFileName As String, lstInfo As ListView, colMp3Info As Dictionary(Of String, Mp3Info))
        Try
            Dim frm As frmMain = frmMain

            If File.Exists(strSaveFileName) Then
                If MsgBox(GetLocalString("basSaveAnalysis.LCL_OVERWRITE_FILE", "Overwrite existing file?"),
                          MsgBoxStyle.YesNo) = MsgBoxResult.No Then
                    Exit Sub
                End If
            End If

            ' size and date of every file, read on several threads (total progress bar)
            blnCancel = False
            Dim items As ListViewItem() = lstInfo.Items.Cast(Of ListViewItem)().ToArray()
            Dim paths(items.Length - 1) As String
            For k As Integer = 0 To items.Length - 1
                paths(k) = items(k).Text
            Next
            Dim lens(items.Length - 1) As Long
            Dim dates(items.Length - 1) As Date
            Dim exists(items.Length - 1) As Boolean
            frm.RunParallelWithProgress(items.Length,
                Sub(k As Integer)
                    Try
                        If File.Exists(paths(k)) Then
                            lens(k) = New FileInfo(paths(k)).Length
                            dates(k) = FileDateTimeSeconds(paths(k))
                            exists(k) = True
                        End If
                    Catch
                    End Try
                End Sub, "")

            Using sw As New StreamWriter(strSaveFileName, False, New UTF8Encoding(True))
                For k As Integer = 0 To items.Length - 1
                    Dim liBlah As ListViewItem = items(k)
                    Dim strFile As String = liBlah.Text
                    If Not exists(k) Then Continue For

                    Dim strFileName As String = Path.GetFileName(strFile)
                    If Not String.Equals(strFileName, liBlah.SubItems(frm.glFile).Text, StringComparison.OrdinalIgnoreCase) Then Continue For

                    Dim strPath As String = liBlah.SubItems(frm.glPath).Text
                    Dim lngFileLen As Long = lens(k)
                    Dim dteFileDate As Date = dates(k)

                    Dim mp3Inf As Mp3Info = colMp3Info(liBlah.Name)

                    Dim dblMaxAmp As Double = mp3Inf.CurrMaxAmp
                    If dblMaxAmp <> NOREALNUM Then
                        dblMaxAmp = Math.Round(dblMaxAmp, 3)

                        Dim varRadio As Object
                        If mp3Inf.RawRadiodBGain = NOREALNUM Then
                            varRadio = "?"
                        Else
                            varRadio = Math.Round(mp3Inf.RawRadiodBGain, 3)
                        End If

                        Dim varAlbum As Object
                        If mp3Inf.RawAlbumdBGain = NOREALNUM Then
                            varAlbum = "?"
                        Else
                            varAlbum = Math.Round(mp3Inf.RawAlbumdBGain, 3)
                        End If

                        sw.WriteLine(String.Join(",", New String() {
                            WriteField(strPath), WriteField(strFileName), WriteField(dteFileDate),
                            WriteField(lngFileLen), WriteField(dblMaxAmp), WriteField(varRadio), WriteField(varAlbum)}))
                    End If
                Next
            End Using

        Catch ex As Exception
            HandleError("SaveGainAnalysis", ex)
        End Try
    End Sub

    Public Function GetDrivePartThing(strPath As String) As String
        Dim intDriveEnd As Integer

        If Mid(strPath, 2, 1) = ":" Then
            Return Strings.Left(strPath, 2)
        Else
            If Strings.Left(strPath, 2) = "\\" Then
                intDriveEnd = InStr(3, strPath, "\")
                If intDriveEnd > 0 Then intDriveEnd = InStr(intDriveEnd + 1, strPath, "\")
                If intDriveEnd > 0 Then
                    Return Strings.Left(strPath, intDriveEnd - 1)
                Else
                    Return strPath
                End If
            Else
                Return strPath
            End If
        End If
    End Function

    ' ---------------------------------------------------------------- load
    ''' <summary>
    ''' strLoadPathFileName(0) is the folder, the other elements are file names in it.
    ''' </summary>
    ''' <summary>One line of a saved analysis, and what the file says now.</summary>
    Private NotInheritable Class SavedRecord
        Public FilePath As String
        Public FileDate As Date
        Public FileLen As Long
        Public MaxAmp As Double
        Public HasRadio As Boolean
        Public Radio As Double
        Public HasAlbum As Boolean
        Public Album As Double
        ' read on a pool thread
        Public Exists As Boolean
        Public ActualDate As Date
        Public ActualLen As Long
        Public ShortPath As String
        Public IsReadOnly As Boolean
        Public Format As AudioFormatInfo
    End Class

    Public Sub LoadGainAnalysis(strLoadPathFileName() As String, lstInfo As ListView, colMp3Info As Dictionary(Of String, Mp3Info))
        Dim frm As frmMain = frmMain
        Dim blnCheckFileDate As Boolean = True
        Dim blnCheckFileLen As Boolean = True
        Dim blnNoAllLen As Boolean = False
        Dim blnNoAllDate As Boolean = False

        frm.Cursor = Cursors.WaitCursor
        Try
            Dim strRelativeBasePath As String = strLoadPathFileName(0)
            Dim strRelativeBaseDrive As String = GetDrivePartThing(strRelativeBasePath)

            ' ---- 1. the records of every analysis file (text only)
            Dim recs As New List(Of SavedRecord)()
            For i As Integer = 1 To UBound(strLoadPathFileName)
                Dim lines() As String = Nothing
                Try
                    Using sr As New StreamReader(strRelativeBasePath & "\" & strLoadPathFileName(i), AnsiEncoding(), True)
                        lines = sr.ReadToEnd().Replace(vbCrLf, vbLf).Split(ChrW(10))
                    End Using
                Catch
                    Continue For ' SkipLoadLoop
                End Try

                For Each strLine As String In lines
                    If strLine.Trim().Length = 0 Then Continue For

                    ' --- equivalent of: Input #f, strPath, strFileName, dteFileDate, lngFileLen, dblMaxAmp, varRadio, varAlbum
                    Dim fields As List(Of String) = ReadFields(strLine)
                    If fields.Count < 7 Then Exit For
                    Dim r As New SavedRecord()
                    Dim strPath As String = fields(0)
                    Dim strFileName As String = fields(1)
                    Dim dblLen As Double
                    If Not ParseDate(fields(2), r.FileDate) Then Exit For
                    If Not ParseNumber(fields(3), dblLen) Then Exit For
                    If Not ParseNumber(fields(4), r.MaxAmp) Then Exit For
                    r.FileLen = CLng(dblLen)
                    r.HasRadio = ParseNumber(fields(5), r.Radio)
                    r.HasAlbum = ParseNumber(fields(6), r.Album)

                    If (Mid(strPath, 2, 1) <> ":") AndAlso (Strings.Left(strPath, 2) <> "\\") Then
                        If Strings.Left(strPath, 1) = "\" Then
                            strPath = strRelativeBaseDrive & strPath
                        Else
                            strPath = strRelativeBasePath & "\" & strPath
                        End If
                    End If
                    If Strings.Right(strPath, 1) <> "\" Then strPath &= "\"
                    strPath = CleanOutRelativePathInfo(strPath)
                    r.FilePath = strPath & strFileName
                    recs.Add(r)
                Next strLine
            Next i

            ' ---- 2. every file opened on several threads (total progress bar): exists, date,
            '         size, 8.3 name, read-only flag, format and stored tags
            frm.RunParallelWithProgress(recs.Count,
                Sub(k As Integer)
                    Dim r As SavedRecord = recs(k)
                    Try
                        If Not File.Exists(r.FilePath) Then Exit Sub
                        r.ActualDate = FileDateTimeSeconds(r.FilePath)
                        r.ActualLen = New FileInfo(r.FilePath).Length
                        r.ShortPath = GetShortPath(r.FilePath)
                        r.IsReadOnly = (File.GetAttributes(r.ShortPath) And FileAttributes.ReadOnly) = FileAttributes.ReadOnly
                        r.Format = ReadAudioFormat(r.FilePath)
                        r.Exists = True
                    Catch
                    End Try
                End Sub, GetLocalString("frmMain.LCL_READING_FILES", "Reading the files..."))

            ' ---- 3. the rows and the saved values, in the order of the files (questions on the GUI thread)
            For Each r As SavedRecord In recs
                If blnCancel Then Exit For
                If Not r.Exists Then Continue For

                Dim strFile As String = r.FilePath
                Dim strMatch As String = frm.AddPreparedFile(strFile, r.ShortPath, r.IsReadOnly, r.Format)
                Dim blnDateLenOK As Boolean = (Len(strMatch) > 0)

                If blnCheckFileDate Then
                    If r.FileDate <> r.ActualDate Then
                        If blnNoAllDate Then
                            blnDateLenOK = False
                        Else
                            Select Case frm.YesNoAllFile(
                                    GetLocalString("basSaveAnalysis.LCL_MODIFICATION_CAPTION", "Modification Warning"),
                                    GetLocalString("basSaveAnalysis.LCL_MODIFICATION_WARNING", "Warning - File may have been modified after analysis was saved") & ":",
                                    strFile,
                                    GetLocalString("basSaveAnalysis.LCL_IGNORE_WARNING", "Load saved analysis results anyhow?"))
                                Case 0 'Yes
                                Case 1 'Yes to All
                                    blnCheckFileDate = False
                                Case 2 'No
                                    blnDateLenOK = False
                                Case 3 'No to All
                                    blnDateLenOK = False
                                    blnNoAllDate = True
                                Case Else 'Cancel
                                    Exit Sub
                            End Select
                        End If
                    End If
                End If

                If blnDateLenOK AndAlso blnCheckFileLen Then
                    If r.FileLen <> r.ActualLen Then
                        If blnNoAllLen Then
                            blnDateLenOK = False
                        Else
                            Select Case frm.YesNoAllFile(
                                    GetLocalString("basSaveAnalysis.LCL_SIZE_CAPTION", "Size Change Warning"),
                                    GetLocalString("basSaveAnalysis.LCL_SIZE_WARNING", "Warning - File size changed after analysis was saved") & ":",
                                    strFile,
                                    GetLocalString("basSaveAnalysis.LCL_IGNORE_WARNING", "Load saved analysis results anyhow?"))
                                Case 0 'Yes
                                Case 1 'Yes to All
                                    blnCheckFileLen = False
                                Case 2 'No
                                    blnDateLenOK = False
                                Case 3 'No to All
                                    blnDateLenOK = False
                                    blnNoAllLen = True
                                Case Else 'Cancel
                                    Exit Sub
                            End Select
                        End If
                    End If
                End If

                If blnDateLenOK Then
                    Dim mp3Inf As Mp3Info = colMp3Info(strMatch)
                    mp3Inf.ResetVals()
                    mp3Inf.CurrMaxAmp = r.MaxAmp
                    If r.HasRadio Then mp3Inf.RadiodBGain = r.Radio
                    If r.HasAlbum Then mp3Inf.AlbumdBGain = r.Album
                    frm.DispJunk(frm.GetListItem(strMatch), mp3Inf)
                End If
            Next r

        Catch ex As Exception
            HandleError("LoadGainAnalysis", ex)
            Try
                frm.doSortColumn()
            Catch
            End Try
        Finally
            frm.Cursor = Cursors.Default
        End Try
    End Sub

    Public Function CleanOutRelativePathInfo(strIn As String) As String
        Dim strOut As String
        Dim lngRelPos As Integer
        Dim lngRelBackOne As Integer

        strOut = strIn
        lngRelPos = InStr(strOut, "\.\")
        While lngRelPos > 0
            strOut = Strings.Left(strOut, lngRelPos) & Mid(strOut, lngRelPos + 3)
            lngRelPos = InStr(strOut, "\.\")
        End While

        lngRelPos = InStr(strOut, "\..\")
        While lngRelPos > 0
            If lngRelPos = 1 Then
                lngRelBackOne = 1
            Else
                lngRelBackOne = InStrRev(strOut, "\", lngRelPos - 1)
            End If

            If lngRelBackOne = 0 Then lngRelBackOne = lngRelPos
            strOut = Strings.Left(strOut, lngRelBackOne) & Mid(strOut, lngRelPos + 4)
            lngRelPos = InStr(lngRelBackOne, strOut, "\..\")
        End While
        Return strOut
    End Function

End Module
