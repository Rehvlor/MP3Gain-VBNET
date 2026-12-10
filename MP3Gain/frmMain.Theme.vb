'
'  frmMain.Theme.vb - the Material Design 3 look of the main window:
'  vector tool bar icons in the skin colors, "Appearance and Skins..." and
'  "Dark Mode" in the Options menu, list hint and chips.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

Partial Class frmMain

    ''' <summary>Tool bar picture sizes (logical pixels) for the small and big tool bar.</summary>
    Private Const ToolbarIconSmall As Integer = 20
    Private Const ToolbarIconBig As Integer = 32

    ' Material Symbols for the tool bar pictures, same indexes as imgNames
    Private ReadOnly toolbarIconNames() As String = {"", "graphic_eq", "album", "equalizer", "library_music", "volume_up",
                                                     "audio_file", "create_new_folder", "playlist_remove", "delete_sweep", "play_arrow"}

    Private WithEvents mnuSkins As ToolStripMenuItem
    Private WithEvents mnuDarkMode As ToolStripMenuItem
    Private mnuSepSkins As ToolStripSeparator

    ''' <summary>Tool bar pictures drawn from the vector icons in the colors of the skin.</summary>
    Private Sub BuildToolbarIcons()
        Dim intSmall As Integer = LogicalToDeviceUnits(ToolbarIconSmall)
        Dim intBig As Integer = LogicalToDeviceUnits(ToolbarIconBig)
        Dim col As Color = M3Theme.C(M3Role.OnSurfaceVariant)
        For i As Integer = 1 To 10
            ' Start is the main action: primary color
            Dim c As Color = If(i = 10, M3Theme.C(M3Role.Primary), col)
            imgSmall(i) = If(M3Gfx.IconBitmap(toolbarIconNames(i), intSmall, c), LoadResImage(imgNames(i) & "_small.gif"))
            imgBig(i) = If(M3Gfx.IconBitmap(toolbarIconNames(i), intBig, c), LoadResImage(imgNames(i) & "_big.gif"))
        Next
    End Sub

    Private Function MenuIcon(name As String) As Image
        Return M3Gfx.IconBitmap(name, LogicalToDeviceUnits(16), M3Theme.C(M3Role.OnSurfaceVariant))
    End Function

    ''' <summary>Called once from Form_Load.</summary>
    Private Sub InitTheme()
        M3Theme.SetDecoration(lblNoUndo, M3Decoration.WarningChip)
        cmdFolderBrowse.IconName = "folder_open"
        cmdCancel.IconName = "stop"
        cmdExit.IconName = "close"

        mnuSepSkins = New ToolStripSeparator() With {.Name = "mnuSepSkins"}
        mnuSkins = New ToolStripMenuItem() With {.Name = "mnuSkins"}
        mnuDarkMode = New ToolStripMenuItem() With {.Name = "mnuDarkMode"}
        mnuOptions.DropDownItems.AddRange(New ToolStripItem() {mnuSepSkins, mnuSkins, mnuDarkMode})
        SetMenuIcons()
        LocalizeThemeTexts()

        M3Theme.ApplyMenu(mnuPopup)
        M3Theme.ApplyMenu(mPopupSys)
    End Sub

    Private Sub SetMenuIcons()
        Dim old() As Image = {mnuSkins.Image, mnuDarkMode.Image}
        mnuSkins.Image = MenuIcon("palette")
        mnuDarkMode.Image = MenuIcon(If(M3Theme.Selected.IsDark, "light_mode", "dark_mode"))
        mnuDarkMode.Checked = M3Theme.Selected.IsDark
        For Each img As Image In old
            If img IsNot Nothing Then img.Dispose()
        Next
    End Sub

    ''' <summary>Texts of the theme items (start-up and language change).</summary>
    Private Sub LocalizeThemeTexts()
        If mnuSkins Is Nothing Then Exit Sub
        mnuSkins.Text = GetLocalString("frmMain.LCL_MNU_SKINS", "&Appearance and Skins...")
        mnuDarkMode.Text = GetLocalString("frmMain.LCL_MNU_DARK_MODE", "&Dark Mode")
        lstvMain.EmptyText = GetLocalString("frmMain.LCL_EMPTY_LIST",
            "Drag and drop MP3 files or folders here, or use ""Add File(s)"" and ""Add Folder"" on the tool bar")
        lstvMain.Invalidate()
    End Sub

    ''' <summary>New skin: pictures in the new colors.</summary>
    Protected Overrides Sub OnSkinChanged(sender As Object, e As EventArgs)
        MyBase.OnSkinChanged(sender, e)
        Try
            Dim old As New List(Of Image)()
            old.AddRange(imgSmall.Where(Function(i) i IsNot Nothing))
            old.AddRange(imgBig.Where(Function(i) i IsNot Nothing))
            BuildToolbarIcons()
            ToolBarResize()
            SetMenuIcons()
            For Each img As Image In old
                img.Dispose()
            Next
            lstvMain.Invalidate()
        Catch ex As Exception
            HandleError("OnSkinChanged", ex)
        End Try
    End Sub

    Private Sub mnuSkins_Click(sender As Object, e As EventArgs) Handles mnuSkins.Click
        Try
            Using f As New frmSkins()
                f.ShowDialog(Me)
            End Using
        Catch ex As Exception
            HandleError("mnuSkins_Click", ex)
        End Try
    End Sub

    Private Sub mnuDarkMode_Click(sender As Object, e As EventArgs) Handles mnuDarkMode.Click
        Try
            Dim other As M3Skin = M3Theme.OppositeSkin(M3Theme.Selected)
            If Not M3Theme.Skins.Contains(other) Then
                ' made from the seed color: keep it as a user skin so it is found next time
                Try
                    other.Save(M3Theme.SkinFilePath(other.Name))
                    M3Theme.Skins.Add(other)
                Catch
                End Try
            End If
            M3Theme.SetSkin(other)
        Catch ex As Exception
            HandleError("mnuDarkMode_Click", ex)
        End Try
    End Sub

End Class
