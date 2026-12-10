'
'  basCommandOutput.vb - runs the mp3gain.exe back end and captures its output
'
'  VB.NET conversion of basCommandOutput.bas. The VB6 version used
'  CreatePipe/CreateProcess/PeekNamedPipe/ReadFile; this one uses
'  System.Diagnostics.Process, but keeps the same behaviour:
'    * the GUI keeps responding (DoEvents) while the back end runs
'    * output is delivered in raw chunks (including the CR-only progress lines)
'      to the "watch" callbacks, which replace the hidden VB6 text boxes
'      txtAlbumMonitor and txtProgWatch
'    * blnCancel + blnAllowProcessCancel kill the running process
'    * the return value is the exit code of the back end
'
Option Explicit On

Imports System
Imports System.Collections.Concurrent
Imports System.Diagnostics
Imports System.IO
Imports System.Text
Imports System.Threading.Tasks
Imports System.Windows.Forms

Public Module basCommandOutput

    Private Declare Function GetACP Lib "kernel32" () As Integer
    Private Declare Function GetOEMCP Lib "kernel32" () As Integer

    Friend Structure OutputChunk
        Public IsStdErr As Boolean
        Public Text As String
    End Structure

    ''' <summary>
    ''' Runs <paramref name="sCommandLine"/> and returns its exit code (-1 if it could not be started).
    ''' </summary>
    ''' <param name="sOutput">receives STDOUT and/or STDERR (appended)</param>
    ''' <param name="fStdOut">capture STDOUT into sOutput</param>
    ''' <param name="fStdErr">capture STDERR into sOutput</param>
    ''' <param name="fOEMConvert">True: output is in the OEM code page, False: ANSI code page</param>
    ''' <param name="MillisecondRefreshRate">polling interval while the process runs</param>
    ''' <param name="cStatusWatch">receives every chunk that goes into sOutput</param>
    ''' <param name="cErrWatch">receives STDERR (or everything, if STDERR is also captured into sOutput)</param>
    ''' <param name="blnAllowEvents">call Application.DoEvents while waiting</param>
    Public Function GetCommandOutput(ByRef sOutput As String, sCommandLine As String,
                                     Optional sStartingDirectory As String = Nothing,
                                     Optional fStdOut As Boolean = True,
                                     Optional fStdErr As Boolean = False,
                                     Optional fOEMConvert As Boolean = True,
                                     Optional MillisecondRefreshRate As Integer = 1000,
                                     Optional cStatusWatch As Action(Of String) = Nothing,
                                     Optional cErrWatch As Action(Of String) = Nothing,
                                     Optional blnAllowEvents As Boolean = True) As Integer

        ' At least one of them should be True, otherwise there's no point in calling the function
        If (Not fStdOut) AndAlso (Not fStdErr) Then
            Throw New ArgumentException("Either fStdOut or fStdErr must be True.")
        End If

        ' STDERR goes to its own watcher when it is not part of the captured output
        Dim blnSepErr As Boolean = (cErrWatch IsNot Nothing) AndAlso (Not fStdErr)
        Dim enc As Encoding = If(fOEMConvert, OemEncoding(), AnsiEncoding())

        Dim strExe As String = Nothing
        Dim strArgs As String = Nothing
        SplitCommandLine(sCommandLine, strExe, strArgs)

        Dim psi As New ProcessStartInfo(strExe, strArgs)
        psi.UseShellExecute = False
        psi.CreateNoWindow = True
        psi.WindowStyle = ProcessWindowStyle.Hidden
        psi.RedirectStandardOutput = True
        psi.RedirectStandardError = True
        psi.StandardOutputEncoding = enc
        psi.StandardErrorEncoding = enc
        If Not String.IsNullOrEmpty(sStartingDirectory) Then
            psi.WorkingDirectory = sStartingDirectory
        End If

        If sOutput Is Nothing Then sOutput = ""
        Dim sb As New StringBuilder(sOutput)
        Dim queue As New ConcurrentQueue(Of OutputChunk)()

        Using p As New Process()
            p.StartInfo = psi
            Try
                If Not p.Start() Then Return -1
            Catch
                Return -1
            End Try

            Try
                p.PriorityClass = CType(lngThreadPriority, ProcessPriorityClass)
            Catch
                ' e.g. Realtime without the needed privilege - keep the default
            End Try

            Dim tOut As Task = PumpAsync(p.StandardOutput, False, queue)
            Dim tErr As Task = PumpAsync(p.StandardError, True, queue)
            Dim blnKilled As Boolean = False

            Do
                If blnCancel AndAlso blnAllowProcessCancel AndAlso Not blnKilled Then
                    Try
                        p.Kill()
                    Catch
                    End Try
                    blnKilled = True
                End If

                ' Let the GUI breathe while the back end works
                If blnAllowEvents Then Application.DoEvents()

                Drain(queue, sb, fStdOut, fStdErr, blnSepErr, cStatusWatch, cErrWatch)
            Loop Until p.WaitForExit(Math.Max(1, MillisecondRefreshRate))

            ' Get any final data from the pipes
            Try
                Task.WaitAll(New Task() {tOut, tErr}, 5000)
            Catch
            End Try
            Drain(queue, sb, fStdOut, fStdErr, blnSepErr, cStatusWatch, cErrWatch)

            sOutput = sb.ToString()

            Try
                Return p.ExitCode
            Catch
                Return -1
            End Try
        End Using
    End Function

    Friend Function PumpAsync(reader As StreamReader, isErr As Boolean,
                               queue As ConcurrentQueue(Of OutputChunk)) As Task
        Return Task.Run(
            Sub()
                Dim buf(4095) As Char
                Try
                    Do
                        Dim n As Integer = reader.Read(buf, 0, buf.Length)
                        If n <= 0 Then Exit Do
                        Dim chunk As New OutputChunk()
                        chunk.IsStdErr = isErr
                        chunk.Text = New String(buf, 0, n)
                        queue.Enqueue(chunk)
                    Loop
                Catch
                    ' pipe closed
                End Try
            End Sub)
    End Function

    Private Sub Drain(queue As ConcurrentQueue(Of OutputChunk), sb As StringBuilder,
                      fStdOut As Boolean, fStdErr As Boolean, blnSepErr As Boolean,
                      cStatusWatch As Action(Of String), cErrWatch As Action(Of String))
        Dim chunk As OutputChunk = Nothing
        While queue.TryDequeue(chunk)
            Dim blnToMain As Boolean = If(chunk.IsStdErr, fStdErr, fStdOut)
            If blnToMain Then
                sb.Append(chunk.Text)
                If (Not blnSepErr) AndAlso (cErrWatch IsNot Nothing) Then
                    cErrWatch(chunk.Text)
                End If
                If cStatusWatch IsNot Nothing Then
                    cStatusWatch(chunk.Text)
                End If
            ElseIf chunk.IsStdErr AndAlso blnSepErr Then
                cErrWatch(chunk.Text)
            End If
        End While
    End Sub

    ''' <summary>
    ''' Splits "\"C:\path\prog\" /a /b" (or "prog /a /b") into the program and its arguments.
    ''' A missing ".exe" is added, as CreateProcess did in the VB6 version.
    ''' </summary>
    Public Sub SplitCommandLine(sCommandLine As String, ByRef strExe As String, ByRef strArgs As String)
        Dim cmd As String = sCommandLine.TrimStart()
        If cmd.StartsWith("""") Then
            Dim q As Integer = cmd.IndexOf(""""c, 1)
            If q < 0 Then
                strExe = cmd.Substring(1)
                strArgs = ""
            Else
                strExe = cmd.Substring(1, q - 1)
                strArgs = cmd.Substring(q + 1).TrimStart()
            End If
        Else
            Dim sp As Integer = cmd.IndexOf(" "c)
            If sp < 0 Then
                strExe = cmd
                strArgs = ""
            Else
                strExe = cmd.Substring(0, sp)
                strArgs = cmd.Substring(sp + 1).TrimStart()
            End If
        End If

        If Path.GetExtension(strExe) = "" AndAlso File.Exists(strExe & ".exe") Then
            strExe &= ".exe"
        End If
    End Sub

    ''' <summary>System ANSI code page (what mp3gain.exe uses for file names in its output).</summary>
    Public Function AnsiEncoding() As Encoding
        Try
            Return Encoding.GetEncoding(GetACP())
        Catch
            Return Encoding.Default
        End Try
    End Function

    Public Function OemEncoding() As Encoding
        Try
            Return Encoding.GetEncoding(GetOEMCP())
        Catch
            Return Encoding.Default
        End Try
    End Function

End Module
