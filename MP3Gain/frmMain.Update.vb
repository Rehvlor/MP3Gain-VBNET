'
'  frmMain.Update.vb - checks GitHub for a new release, downloads and installs it
'
'  At start-up (and with Help -> Check for updates...) the latest release of the
'  GitHub repository is read. When it is newer than this program, the user is asked;
'  "Yes" downloads the .zip of the release, unpacks it in the temporary folder and
'  starts a small PowerShell script that waits for the program to close, copies the
'  new files over the program folder (the ffmpeg folder and the settings are kept),
'  and starts the program again.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.IO.Compression
Imports System.Net.Http
Imports System.Reflection
Imports System.Text
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms

Partial Class frmMain

    ''' <summary>GitHub repository ("owner/name") whose releases hold the new versions.</summary>
    Private Const UpdateRepository As String = "Rehvlor/MP3Gain-VBNET"

    Private WithEvents mnuCheckUpdates As ToolStripMenuItem
    Private blnCheckingUpdate As Boolean

    ''' <summary>A release of the repository: its version and the .zip with the program.</summary>
    Private NotInheritable Class ReleaseInfo
        Public Version As Version
        Public Tag As String = ""
        Public PageUrl As String = ""
        Public ZipUrl As String = ""
        Public ZipName As String = ""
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
            If rel.ZipUrl = "" Then
                ' no program file in the release: only its page can be opened
                strMsg &= vbCrLf & vbCrLf & GetLocalString("frmMain.LCL_UPDATE_OPEN_PAGE", "Open the download page?")
                If MsgBox(strMsg, MsgBoxStyle.YesNo Or MsgBoxStyle.Information) = MsgBoxResult.Yes Then OpenUrl(rel.PageUrl)
                Exit Sub
            End If
            strMsg &= vbCrLf & vbCrLf & GetLocalString("frmMain.LCL_UPDATE_ASK",
                "Update now? The new version is downloaded and installed, and the program starts again.")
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
                        If strName.StartsWith("MP3GainConvert", StringComparison.OrdinalIgnoreCase) AndAlso
                           strName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) Then
                            rel.ZipName = strName
                            rel.ZipUrl = a.GetProperty("browser_download_url").GetString()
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

    ''' <summary>Downloads the .zip, unpacks it and starts the installer script; then the program closes.</summary>
    Private Async Function DownloadAndInstall(rel As ReleaseInfo) As Task
        Dim strWork As String = Path.Combine(Path.GetTempPath(), "MP3GainConvert-update-" & Guid.NewGuid().ToString("N").Substring(0, 8))
        Dim strZip As String = Path.Combine(strWork, rel.ZipName)
        Dim strFiles As String = Path.Combine(strWork, "files")

        SetStatus(GetLocalString("frmMain.LCL_UPDATE_DOWNLOADING", "Downloading the update..."))
        Me.Cursor = Cursors.WaitCursor
        Dim strError As String = Nothing
        Try
            strError = Await Task.Run(
                Function() As String
                    Try
                        Directory.CreateDirectory(strWork)
                        Using http As HttpClient = NewGitHubClient()
                            http.DefaultRequestHeaders.Accept.Clear()
                            http.DefaultRequestHeaders.Accept.ParseAdd("application/octet-stream")
                            Using s As Stream = http.GetStreamAsync(rel.ZipUrl).GetAwaiter().GetResult()
                                Using f As New FileStream(strZip, FileMode.Create, FileAccess.Write)
                                    s.CopyTo(f)
                                End Using
                            End Using
                        End Using
                        ZipFile.ExtractToDirectory(strZip, strFiles, True)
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

        ' the program files: in the root of the .zip, or in its only folder
        Dim strSourceDir As String = strFiles
        If strError Is Nothing Then
            If Not File.Exists(Path.Combine(strSourceDir, "MP3GainConvert.exe")) Then
                Dim dirs() As String = Directory.GetDirectories(strFiles)
                If dirs.Length = 1 AndAlso File.Exists(Path.Combine(dirs(0), "MP3GainConvert.exe")) Then
                    strSourceDir = dirs(0)
                Else
                    strError = GetLocalString("frmMain.LCL_UPDATE_BAD_ZIP", "The downloaded file does not contain the program.")
                End If
            End If
        End If
        If strError IsNot Nothing Then
            MsgBox(GetLocalString("frmMain.LCL_UPDATE_FAILED", "The update could not be installed.") & vbCrLf & vbCrLf & strError,
                   MsgBoxStyle.Exclamation)
            Try
                Directory.Delete(strWork, True)
            Catch
            End Try
            Exit Function
        End If

        ' the script that copies the files once this program has closed
        Dim strAppDir As String = strAppPath.TrimEnd("\"c)
        Dim strExe As String = Path.Combine(strAppDir, "MP3GainConvert.exe")
        Dim strScript As String = Path.Combine(strWork, "install.ps1")
        Dim sb As New StringBuilder()
        sb.AppendLine("$ErrorActionPreference = 'Stop'")
        sb.AppendLine("$pidToWait = " & Process.GetCurrentProcess().Id.ToString())
        sb.AppendLine("$src = " & PsQuote(strSourceDir))
        sb.AppendLine("$dst = " & PsQuote(strAppDir))
        sb.AppendLine("$exe = " & PsQuote(strExe))
        sb.AppendLine("$work = " & PsQuote(strWork))
        sb.AppendLine("try { Wait-Process -Id $pidToWait -Timeout 120 -ErrorAction SilentlyContinue } catch {}")
        sb.AppendLine("Start-Sleep -Milliseconds 500")
        sb.AppendLine("$ok = $false")
        sb.AppendLine("for ($i = 0; $i -lt 20 -and -not $ok; $i++) {")
        sb.AppendLine("  try { Copy-Item -Path (Join-Path $src '*') -Destination $dst -Recurse -Force; $ok = $true }")
        sb.AppendLine("  catch { Start-Sleep -Milliseconds 500 }")
        sb.AppendLine("}")
        sb.AppendLine("if (-not $ok) {")
        sb.AppendLine("  Add-Type -AssemblyName PresentationFramework")
        sb.AppendLine("  [System.Windows.MessageBox]::Show(" & PsQuote(GetLocalString("frmMain.LCL_UPDATE_COPY_FAILED",
                      "The update could not copy the new files to the program folder.")) & ") | Out-Null")
        sb.AppendLine("}")
        sb.AppendLine("Start-Process -FilePath $exe")
        sb.AppendLine("Set-Location $env:TEMP")
        sb.AppendLine("Start-Sleep -Seconds 2")
        sb.AppendLine("Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue")
        File.WriteAllText(strScript, sb.ToString(), New UTF8Encoding(True))

        Dim psi As New ProcessStartInfo("powershell.exe",
            "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File """ & strScript & """")
        psi.UseShellExecute = True
        psi.WindowStyle = ProcessWindowStyle.Hidden
        ' a program folder the user can't write to (Program Files): the copy needs administrator rights
        If Not CanWriteTo(strAppDir) Then psi.Verb = "runas"
        Try
            Process.Start(psi)
        Catch ex As Exception
            ' (e.g. the administrator prompt was refused)
            MsgBox(GetLocalString("frmMain.LCL_UPDATE_FAILED", "The update could not be installed.") & vbCrLf & vbCrLf & ex.Message,
                   MsgBoxStyle.Exclamation)
            Exit Function
        End Try

        ' close (settings are saved as usual); the script waits for it
        blnForceClose = True
        Me.Close()
    End Function

    Private Shared Function PsQuote(s As String) As String
        Return "'" & s.Replace("'", "''") & "'"
    End Function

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
