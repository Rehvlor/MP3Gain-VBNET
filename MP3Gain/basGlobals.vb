'
'  basGlobals.vb - global constants and variables of MP3GainGUI
'
'  In the VB6 project these lived in basCommandOutput.bas, basSaveAnalysis.bas
'  and in the App object (App.Title, App.EXEName, App.HelpFile...).
'
Option Explicit On

Imports System
Imports System.Reflection

Public Module basGlobals

    ''' <summary>VB6 App.Title</summary>
    Public Const AppTitle As String = "MP3 Gain & Convert"
    ''' <summary>VB6 App.EXEName</summary>
    Public Const AppExeName As String = "MP3GainConvert"
    ''' <summary>Registry key used by GetSetting/SaveSetting (same as the VB6 version, so old settings are kept).</summary>
    Public Const RegApp As String = "MP3GainAnalysis"
    Public Const RegSection As String = "StartUp"

    ''' <summary>"No value" marker used by the analysis results.</summary>
    Public Const NOREALNUM As Double = -666.24601

    ' Process priority classes (same numeric values as System.Diagnostics.ProcessPriorityClass)
    Public Const HIGH_PRIORITY_CLASS As Integer = &H80
    Public Const IDLE_PRIORITY_CLASS As Integer = &H40
    Public Const NORMAL_PRIORITY_CLASS As Integer = &H20
    Public Const REALTIME_PRIORITY_CLASS As Integer = &H100

    Public blnCancel As Boolean
    Public blnAllowProcessCancel As Boolean
    Public lngThreadPriority As Integer = IDLE_PRIORITY_CLASS
    ''' <summary>How many files (mp3gain.exe back ends) are processed at once: 1 .. number of processor cores.</summary>
    Public intParallelJobs As Integer = 1

    ''' <summary>Folder of the GUI executable, always ending with "\" (VB6 App.Path &amp; "\").</summary>
    Public strAppPath As String = ""
    Public strAppDrive As String = ""

    ''' <summary>VB6 App.HelpFile</summary>
    Public strHelpFile As String = ""

    ''' <summary>Version shown in the About box (VB6 App.Major.App.Minor.App.Revision).</summary>
    Public ReadOnly Property AppVersionText As String
        Get
            Dim v As Version = Assembly.GetExecutingAssembly().GetName().Version
            Return v.Major & "." & v.Minor & "." & v.Build
        End Get
    End Property

    ''' <summary>Path of the mp3gain.exe back end, quoted, ready to be the start of a command line.</summary>
    Public ReadOnly Property BackEnd As String
        Get
            Return """" & strAppPath & "mp3gain.exe"""
        End Get
    End Property

End Module
