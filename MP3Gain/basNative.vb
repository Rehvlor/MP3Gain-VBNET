'
'  basNative.vb - Windows helpers
'
'  Replaces basFixUnicodeFileName.bas, basUnicodeFileFind.bas, the ShellExecute
'  "HyperJump" routines and LoadResPicture of the VB6 project.
'
Option Explicit On

Imports System
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Collections.Concurrent
Imports System.Collections.Generic
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Windows.Forms

Public Module basNative

    Private Declare Unicode Function GetShortPathNameW Lib "kernel32" (
        ByVal lpszLongPath As String, ByVal lpszShortPath As StringBuilder, ByVal cchBuffer As Integer) As Integer

    Private Declare Unicode Function GetLongPathNameW Lib "kernel32" (
        ByVal lpszShortPath As String, ByVal lpszLongPath As StringBuilder, ByVal cchBuffer As Integer) As Integer

    ' ------------------------------------------------------------------ fast listing: 8.3 names and attributes in one call
    <StructLayout(LayoutKind.Sequential)>
    Private Structure FILETIME32
        Public Low As UInteger
        Public High As UInteger
    End Structure

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure WIN32_FIND_DATAW
        Public dwFileAttributes As UInteger
        Public ftCreationTime As FILETIME32
        Public ftLastAccessTime As FILETIME32
        Public ftLastWriteTime As FILETIME32
        Public nFileSizeHigh As UInteger
        Public nFileSizeLow As UInteger
        Public dwReserved0 As UInteger
        Public dwReserved1 As UInteger
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=260)> Public cFileName As String
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=14)> Public cAlternateFileName As String
    End Structure

    Private Const FindExInfoStandard As Integer = 0
    Private Const FindExSearchNameMatch As Integer = 0
    Private Const FIND_FIRST_EX_LARGE_FETCH As Integer = 2
    Private ReadOnly INVALID_HANDLE_VALUE As New IntPtr(-1)

    Private Declare Unicode Function FindFirstFileExW Lib "kernel32" (
        ByVal lpFileName As String, ByVal fInfoLevelId As Integer, ByRef lpFindFileData As WIN32_FIND_DATAW,
        ByVal fSearchOp As Integer, ByVal lpSearchFilter As IntPtr, ByVal dwAdditionalFlags As Integer) As IntPtr
    Private Declare Unicode Function FindNextFileW Lib "kernel32" (
        ByVal hFindFile As IntPtr, ByRef lpFindFileData As WIN32_FIND_DATAW) As Boolean
    Private Declare Function FindClose Lib "kernel32" (ByVal hFindFile As IntPtr) As Boolean

    ''' <summary>A file or folder found on disk: its long and 8.3 path and its attributes.</summary>
    Public NotInheritable Class DiskEntry
        Public FullPath As String
        Public ShortPath As String
        Public Attributes As FileAttributes
    End Class

    ''' <summary>
    ''' 8.3 path of each folder already asked for (cleared by every "add files"). Exact
    ''' spelling as key: GetShortPathName keeps the case of the parts that have no 8.3 name.
    ''' </summary>
    Private ReadOnly shortDirs As New ConcurrentDictionary(Of String, String)(StringComparer.Ordinal)

    Public Sub ClearShortPathCache()
        shortDirs.Clear()
    End Sub

    Private Function ShortDirPath(strDir As String) As String
        Return shortDirs.GetOrAdd(strDir, Function(d As String) GetShortPath(d))
    End Function

    ''' <param name="strName">The name as asked for (GetShortPathName keeps it when there is no 8.3 name).</param>
    Private Function MakeEntry(strDir As String, strDirShort As String, strName As String, ByRef fd As WIN32_FIND_DATAW) As DiskEntry
        Dim e As New DiskEntry()
        e.FullPath = Path.Combine(strDir, strName)
        e.ShortPath = Path.Combine(strDirShort, If(String.IsNullOrEmpty(fd.cAlternateFileName), strName, fd.cAlternateFileName))
        e.Attributes = CType(CInt(fd.dwFileAttributes), FileAttributes)
        Return e
    End Function

    ''' <summary>
    ''' Everything in a folder, with the 8.3 name and the attributes of each entry, read
    ''' in one listing of the folder (instead of one GetShortPathName and one
    ''' GetAttributes per file). Returns False if the folder can't be listed this way.
    ''' </summary>
    Public Function ListFolder(strDir As String, entries As List(Of DiskEntry)) As Boolean
        Dim fd As New WIN32_FIND_DATAW()
        Dim h As IntPtr = FindFirstFileExW(Path.Combine(strDir, "*"), FindExInfoStandard, fd, FindExSearchNameMatch,
                                           IntPtr.Zero, FIND_FIRST_EX_LARGE_FETCH)
        If h = INVALID_HANDLE_VALUE OrElse h = IntPtr.Zero Then Return False
        Try
            Dim strDirShort As String = ShortDirPath(strDir)
            Do
                If fd.cFileName <> "." AndAlso fd.cFileName <> ".." Then entries.Add(MakeEntry(strDir, strDirShort, fd.cFileName, fd))
            Loop While FindNextFileW(h, fd)
        Finally
            FindClose(h)
        End Try
        Return True
    End Function

    ''' <summary>
    ''' 8.3 path and attributes of one file, with one call for the file (the 8.3 path of
    ''' its folder is remembered). Same result as GetShortPath + File.GetAttributes.
    ''' </summary>
    Public Function GetDiskEntry(strFile As String) As DiskEntry
        Dim strDir As String = Nothing
        Try
            strDir = Path.GetDirectoryName(strFile)
        Catch
        End Try
        If Not String.IsNullOrEmpty(strDir) AndAlso strFile.IndexOfAny(New Char() {"*"c, "?"c}) < 0 Then
            Dim fd As New WIN32_FIND_DATAW()
            Dim h As IntPtr = FindFirstFileExW(strFile, FindExInfoStandard, fd, FindExSearchNameMatch, IntPtr.Zero, 0)
            If h <> INVALID_HANDLE_VALUE AndAlso h <> IntPtr.Zero Then
                FindClose(h)
                Return MakeEntry(strDir, ShortDirPath(strDir), Path.GetFileName(strFile), fd)
            End If
        End If
        ' (very long paths and the like) the slow way
        Dim e As New DiskEntry()
        e.FullPath = strFile
        e.ShortPath = GetShortPath(strFile)
        e.Attributes = File.GetAttributes(e.ShortPath)
        Return e
    End Function

    ''' <summary>
    ''' 8.3 name of a file. mp3gain.exe is an ANSI program, so the GUI hands it the
    ''' short name to make file names with any Unicode characters work (same trick
    ''' as the VB6 version). Returns the long name if no short name is available.
    ''' </summary>
    Public Function GetShortPath(strLongPath As String) As String
        Try
            Dim sb As New StringBuilder(Math.Max(300, strLongPath.Length + 16))
            Dim n As Integer = GetShortPathNameW(strLongPath, sb, sb.Capacity)
            If n >= sb.Capacity AndAlso n < 32768 Then
                sb = New StringBuilder(n + 1)
                n = GetShortPathNameW(strLongPath, sb, sb.Capacity)
            End If
            If n > 0 AndAlso n < sb.Capacity Then
                Return sb.ToString()
            End If
        Catch
        End Try
        Return strLongPath
    End Function

    ''' <summary>
    ''' mp3gain.exe re-creates the file it modifies; because it is called with the
    ''' short name, the new file may end up with the short name as its real name.
    ''' If so, rename it back to its original long name.
    ''' </summary>
    Public Sub CheckFileNameOkay(strOrigShortPath As String, strOrigLongPath As String)
        Try
            If String.IsNullOrEmpty(strOrigLongPath) Then Exit Sub
            Dim sb As New StringBuilder(32768)
            Dim n As Integer = GetLongPathNameW(strOrigShortPath, sb, sb.Capacity)
            If n <= 0 OrElse n >= sb.Capacity Then Exit Sub

            Dim checkPathLong As String = sb.ToString()
            If Not String.Equals(checkPathLong, strOrigLongPath, StringComparison.Ordinal) Then
                ' Processing accidentally truncated name. Fix it.
                File.Move(checkPathLong, strOrigLongPath)
            End If
        Catch
        End Try
    End Sub

    ''' <summary>Opens a URL, mail address or document with its associated program (VB6 ShellExecute).</summary>
    Public Function HyperJump(ByVal url As String) As Boolean
        Try
            Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
            Return True
        Catch
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Gives a word-wrapping label the height its text needs at its current width
    ''' (the VB6 labels were AutoSize + WordWrap). Returns the change in height.
    ''' </summary>
    Public Function FitLabelHeight(lbl As Label) As Integer
        Dim oldHeight As Integer = lbl.Height
        Dim newHeight As Integer
        If String.IsNullOrEmpty(lbl.Text) Then
            newHeight = 0
        Else
            newHeight = lbl.GetPreferredSize(New Size(lbl.Width, 0)).Height
        End If
        lbl.Height = newHeight
        Return newHeight - oldHeight
    End Function

    ''' <summary>Loads an image embedded in the executable (Resources folder).</summary>
    Public Function LoadResImage(name As String) As Image
        Try
            Using st As Stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
                If st Is Nothing Then Return Nothing
                Using img As Image = Image.FromStream(st)
                    Return New Bitmap(img)
                End Using
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    ''' <summary>The application icon (VB6: LoadResPicture("APPICON", vbResIcon)).</summary>
    Public Function LoadAppIcon() As Icon
        Try
            Using st As Stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("main.ico")
                If st Is Nothing Then Return Nothing
                Return New Icon(st)
            End Using
        Catch
            Return Nothing
        End Try
    End Function

End Module
