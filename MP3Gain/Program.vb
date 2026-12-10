'
'  Program.vb - entry point of MP3GainGUI (VB6: Startup="frmMain")
'
Option Explicit On

Imports System
Imports System.Drawing
Imports System.Text
Imports System.Windows.Forms

Public Module Program

    <STAThread()>
    Public Sub Main()
        ' ANSI/OEM code pages (mp3gain.exe output, old .ini/.m3u/.m3g files)
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)

        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        ' Material Design 3 skin (colors, font, shapes); the VB6 layout was made for
        ' 8 pt Tahoma / MS Sans Serif, the skin font has the same size by default
        M3Theme.Initialize()
        Application.SetDefaultFont(M3Theme.SkinFont())

        AddHandler Application.ThreadException,
            Sub(s As Object, e As System.Threading.ThreadExceptionEventArgs) HandleError("Application", e.Exception)

        Application.Run(frmMain)
    End Sub

End Module
