'
'  frmMain.Update.vb - checks GitHub for a new release, downloads and installs it
'
'  At start-up (and with Help -> Check for updates...) the latest release of the public
'  GitHub repository of the releases is read. When it is newer than this program, the
'  user is asked; "Yes" downloads the installer of the release (MP3GainConvert-Setup-x.y.z.exe),
'  checks its digital signature, and runs it silently over the program folder: the setup
'  closes the program, installs the new files (the ffmpeg folder and the settings are kept)
'  and starts the program again.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Net.Http
Imports System.Reflection
Imports System.Text
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms

Partial Class frmMain

    ''' <summary>Public GitHub repository ("owner/name") whose releases hold the installers of the new versions.</summary>
    Private Const UpdateRepository As String = "Rehvlor/MP3GainConvert-releases"

    Private WithEvents mnuCheckUpdates As ToolStripMenuItem
    Private blnCheckingUpdate As Boolean

    ''' <summary>A release of the repository: its version and its installer.</summary>
    Private NotInheritable Class ReleaseInfo
        Public Version As Version
        Public Tag As String = ""
        Public PageUrl As String = ""
        Public SetupUrl As String = ""
        Public SetupName As String = ""
    End Class

    ''' <summary>Adds "Check for updates..." to the Help menu (once, at start-up).</summary>
    Private Sub InitUpdates()
        mnuCheckUpdates = New ToolStripMenuItem()
        mnuCheckUpdates.Name = "mnuCheckUpdates"
        mnuHelp.DropDownItems.Insert(mnuHelp.DropDownItems.IndexOf(mnuAbout), mnuCheckUpdates)
        LocalizeUpdateTexts()
    End Sub

    Private Sub LocalizeUpdateTexts()
        If mnuCheckUpdates Is Nothing Then Exit Sub
        mnuCheckUpdates.Text = GetLocalString("frmMain.LCL_MNU_CHECK_UPDATES", "Check for &updates...")
    End Sub

    ''' <summary>This program's version (Major.Minor.Build).</summary>
    Private Shared Function CurrentVersion() As Version
        Dim v As Version = Assembly.GetExecutingAssembly().GetName().Version
        Return New Version(v.Major, v.Minor, Math.Max(0, v.Build))
    End Function

    Private Sub mnuCheckUpdates_Click(sender As Object, e As EventArgs) Handles mnuCheckUpdates.Click
        CheckForUpdates(True)
    End Sub

    ''' <summary>
    ''' Reads the latest release and offers it when it is newer. <paramref name="blnManual"/>:
    ''' asked from the menu (then "no new version" and errors are told too).
    ''' </summary>
    Private Async Sub CheckForUpdates(blnManual As Boolean)
        If blnCheckingUpdate Then Exit Sub
        blnCheckingUpdate = True
        Try
            ' (the check never throws: an exception thrown on the pool thread would stop the debugger)
            Dim intStatus As Integer = 0
            Dim rel As ReleaseInfo = Await Task.Run(Function() GetLatestRelease(intStatus))
            Dim strError As String = If(intStatus = 0, Nothing, UpdateErrorText(intStatus))

            If rel Is Nothing Then
                If blnManual Then
                    MsgBox(GetLocalString("frmMain.LCL_UPDATE_CHECK_FAILED", "Could not check for updates.") &
                           If(strError Is Nothing, "", vbCrLf & vbCrLf & strError), MsgBoxStyle.Exclamation)
                End If
                Exit Sub
            End If

            If rel.Version <= CurrentVersion() Then
                If blnManual Then
                    MsgBox(Replace(GetLocalString("frmMain.LCL_UPDATE_NONE", "You have the latest version (%%version%%)."),
                                   "%%version%%", CurrentVersion().ToString()), MsgBoxStyle.Information)
                End If
                Exit Sub
            End If

            ' never in the middle of a job: the user is asked again at the next start (or from the menu)
            If blnCurrentlyProcessing Then
                If blnManual Then MsgBox(GetLocalString("frmMain.LCL_UPDATE_BUSY", "Wait until the current job is done."), MsgBoxStyle.Exclamation)
                Exit Sub
            End If

            Dim strMsg As String = Replace(Replace(GetLocalString("frmMain.LCL_UPDATE_AVAILABLE",
                "A new version of %%program%% is available: %%new%% (you have %%current%%)."),
                "%%new%%", rel.Version.ToString()), "%%current%%", CurrentVersion().ToString())
            strMsg = Replace(strMsg, "%%program%%", AppTitle)
            If rel.SetupUrl = "" Then
                ' no installer in the release: only its page can be opened
                strMsg &= vbCrLf & vbCrLf & GetLocalString("frmMain.LCL_UPDATE_OPEN_PAGE", "Open the download page?")
                If MsgBox(strMsg, MsgBoxStyle.YesNo Or MsgBoxStyle.Information) = MsgBoxResult.Yes Then OpenUrl(rel.PageUrl)
                Exit Sub
            End If
            strMsg &= vbCrLf & vbCrLf & GetLocalString("frmMain.LCL_UPDATE_ASK",
                "Update now? The installer of the new version is downloaded and run, and the program starts again.")
            If MsgBox(strMsg, MsgBoxStyle.YesNo Or MsgBoxStyle.Information) <> MsgBoxResult.Yes Then Exit Sub

            Await DownloadAndInstall(rel)
        Catch ex As Exception
            If blnManual Then HandleError("CheckForUpdates", ex)
        Finally
            blnCheckingUpdate = False
        End Try
    End Sub

    ''' <summary>Status of the update check when no connection could be made (no network, DNS, time-out, TLS...).</summary>
    Private Const UpdateNoConnection As Integer = -1
    ''' <summary>Status of the update check when the answer could not be read.</summary>
    Private Const UpdateBadAnswer As Integer = -2

    ''' <summary>What a failed update check means, in words the user understands.</summary>
    Private Function UpdateErrorText(intStatus As Integer) As String
        Select Case intStatus
            Case UpdateNoConnection
                Return GetLocalString("frmMain.LCL_UPDATE_NO_CONNECTION",
                    "Could not connect to GitHub. Check the internet connection and try again.")
            Case UpdateBadAnswer
                Return GetLocalString("frmMain.LCL_UPDATE_BAD_ANSWER", "The answer of GitHub could not be read.")
            Case 404
                ' (a private repository answers 404 too, when asked without signing in)
                Return GetLocalString("frmMain.LCL_UPDATE_NOT_FOUND",
                    "No published version was found on GitHub (the repository may be private or have no releases yet).")
            Case 403, 429
                Return GetLocalString("frmMain.LCL_UPDATE_RATE_LIMIT",
                    "GitHub is limiting the checks for now. Try again in a while.")
            Case Is >= 500
                Return GetLocalString("frmMain.LCL_UPDATE_SERVER_ERROR",
                    "GitHub is not answering properly right now. Try again later.")
            Case Else
                Return Replace(GetLocalString("frmMain.LCL_UPDATE_HTTP_ERROR", "GitHub answered with error %%code%%."),
                               "%%code%%", intStatus.ToString())
        End Select
    End Function

    Private Shared Function NewGitHubClient() As HttpClient
        Dim http As New HttpClient()
        http.Timeout = TimeSpan.FromMinutes(10)
        http.DefaultRequestHeaders.UserAgent.ParseAdd("MP3GainConvert-Updater")
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json")
        Return http
    End Function

    ''' <summary>
    ''' The latest release (GitHub API), Nothing if there is none or it can't be read; then
    ''' <paramref name="intStatus"/> tells why (HTTP status, UpdateNoConnection, UpdateBadAnswer).
    ''' </summary>
    Private Shared Function GetLatestRelease(ByRef intStatus As Integer) As ReleaseInfo
        intStatus = 0
        Dim strJson As String
        Try
            Using http As HttpClient = NewGitHubClient()
                Dim strUrl As String = "https://api.github.com/repos/" & UpdateRepository & "/releases/latest"
                Using resp As HttpResponseMessage = http.GetAsync(strUrl).GetAwaiter().GetResult()
                    If Not resp.IsSuccessStatusCode Then
                        intStatus = CInt(resp.StatusCode)
                        Return Nothing
                    End If
                    strJson = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                End Using
            End Using
        Catch
            intStatus = UpdateNoConnection
            Return Nothing
        End Try
        Try
            Using doc As JsonDocument = JsonDocument.Parse(strJson)
                Dim root As JsonElement = doc.RootElement
                Dim rel As New ReleaseInfo()
                rel.Tag = root.GetProperty("tag_name").GetString()
                Dim strVer As String = rel.Tag.TrimStart("v"c, "V"c)
                Dim v As Version = Nothing
                If Not System.Version.TryParse(strVer, v) Then
                    intStatus = UpdateBadAnswer
                    Return Nothing
                End If
                rel.Version = New Version(v.Major, v.Minor, Math.Max(0, v.Build))
                Dim pg As JsonElement
                If root.TryGetProperty("html_url", pg) Then rel.PageUrl = pg.GetString()
                Dim assets As JsonElement
                If root.TryGetProperty("assets", assets) Then
                    For Each a As JsonElement In assets.EnumerateArray()
                        Dim strName As String = a.GetProperty("name").GetString()
                        If strName.StartsWith("MP3GainConvert-Setup", StringComparison.OrdinalIgnoreCase) AndAlso
                           strName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) Then
                            rel.SetupName = strName
                            rel.SetupUrl = a.GetProperty("browser_download_url").GetString()
                            Exit For
                        End If
                    Next
                End If
                Return rel
            End Using
        Catch
            intStatus = UpdateBadAnswer
            Return Nothing
        End Try
    End Function

    ''' <summary>Downloads the installer, checks its signature and runs it silently; then the program closes.</summary>
    Private Async Function DownloadAndInstall(rel As ReleaseInfo) As Task
        Dim strWork As String = Path.Combine(Path.GetTempPath(), "MP3GainConvert-update-" & Guid.NewGuid().ToString("N").Substring(0, 8))
        Dim strSetup As String = Path.Combine(strWork, Path.GetFileName(rel.SetupName))

        SetStatus(GetLocalString("frmMain.LCL_UPDATE_DOWNLOADING", "Downloading the update..."))
        Me.Cursor = Cursors.WaitCursor
        Dim strError As String = Nothing
        Dim sig As SignatureCheck = SignatureCheck.NotSigned
        Try
            ' (no exception leaves the pool thread: it would stop the debugger)
            strError = Await Task.Run(
                Function() As String
                    Try
                        Directory.CreateDirectory(strWork)
                        Using http As HttpClient = NewGitHubClient()
                            http.DefaultRequestHeaders.Accept.Clear()
                            http.DefaultRequestHeaders.Accept.ParseAdd("application/octet-stream")
                            Using st As Stream = http.GetStreamAsync(rel.SetupUrl).GetAwaiter().GetResult()
                                Using f As New FileStream(strSetup, FileMode.Create, FileAccess.Write)
                                    st.CopyTo(f)
                                End Using
                            End Using
                        End Using
                        sig = CheckAuthenticode(strSetup)
                        Return Nothing
                    Catch ex As Exception
                        Return ex.Message
                    End Try
                End Function)
        Catch ex As Exception
            strError = ex.Message
        Finally
            Me.Cursor = Cursors.Default
            SetStatus("")
        End Try

        If strError IsNot Nothing Then
            MsgBox(GetLocalString("frmMain.LCL_UPDATE_FAILED", "The update could not be installed.") & vbCrLf & vbCrLf & strError,
                   MsgBoxStyle.Exclamation)
            DeleteFolderQuietly(strWork)
            Exit Function
        End If

        ' the digital signature of the installer
        If sig = SignatureCheck.Invalid Then
            ' signed, but the file was changed or the certificate is not trusted: never run it
            MsgBox(GetLocalString("frmMain.LCL_UPDATE_BAD_SIGNATURE",
                "The digital signature of the downloaded installer is not valid: it was not installed."),
                MsgBoxStyle.Critical)
            DeleteFolderQuietly(strWork)
            Exit Function
        ElseIf sig = SignatureCheck.NotSigned Then
            If MsgBox(GetLocalString("frmMain.LCL_UPDATE_NOT_SIGNED",
                    "The downloaded installer has no digital signature. Install it anyway?"),
                    MsgBoxStyle.YesNo Or MsgBoxStyle.Exclamation Or MsgBoxStyle.DefaultButton2) <> MsgBoxResult.Yes Then
                DeleteFolderQuietly(strWork)
                Exit Function
            End If
        End If

        ' silent install over this program's folder (also when it was unpacked from a .zip);
        ' a folder the user can't write to (Program Files) is an install for all users: administrator rights
        Dim strAppDir As String = strAppPath.TrimEnd("\"c)
        Dim blnAdmin As Boolean = Not CanWriteTo(strAppDir)
        Dim strLang As String = If(intCurLanguage > 0 AndAlso CStr(mnuLanguages(intCurLanguage).Tag).StartsWith("Portugues", StringComparison.OrdinalIgnoreCase), "ptbr", "en")
        Dim psi As New ProcessStartInfo(strSetup,
            "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1 /LANG=" & strLang &
            If(blnAdmin, " /ALLUSERS", " /CURRENTUSER") & " /DIR=" & ChrW(34) & strAppDir & ChrW(34))
        psi.UseShellExecute = True
        If blnAdmin Then psi.Verb = "runas"
        Try
            Process.Start(psi)
        Catch ex As Exception
            ' (e.g. the administrator prompt was refused)
            MsgBox(GetLocalString("frmMain.LCL_UPDATE_FAILED", "The update could not be installed.") & vbCrLf & vbCrLf & ex.Message,
                   MsgBoxStyle.Exclamation)
            DeleteFolderQuietly(strWork)
            Exit Function
        End Try

        ' close (settings are saved as usual); the setup installs and starts the program again
        ' (the installer stays in the temporary folder: Windows cleans it up)
        blnForceClose = True
        Me.Close()
    End Function

    Private Shared Sub DeleteFolderQuietly(strDir As String)
        Try
            If Directory.Exists(strDir) Then Directory.Delete(strDir, True)
        Catch
        End Try
    End Sub

    Private Shared Function CanWriteTo(strDir As String) As Boolean
        Try
            Dim strTest As String = Path.Combine(strDir, ".write-test-" & Guid.NewGuid().ToString("N"))
            File.WriteAllText(strTest, "")
            File.Delete(strTest)
            Return True
        Catch
            Return False
        End Try
    End Function

    Private Shared Sub OpenUrl(strUrl As String)
        Try
            Process.Start(New ProcessStartInfo(strUrl) With {.UseShellExecute = True})
        Catch
        End Try
    End Sub

End Class
