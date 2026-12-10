'
'  frmSkins.vb - "Appearance and Skins": choose, create, edit, save, import and
'  export skins. Every change is previewed live on all the open windows; Close
'  goes back to the skin in use unless Apply (or Save) was clicked.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports Vortice.Direct2D1
Imports FontWeight = Vortice.DirectWrite.FontWeight

Public Class frmSkins
    Inherits M3Form

    Private ReadOnly lblSkins As New M3Label()
    Private WithEvents lstSkins As New SkinListBox()
    Private WithEvents cmdNew As New M3Button()
    Private WithEvents cmdDuplicate As New M3Button()
    Private WithEvents cmdDelete As New M3Button()
    Private WithEvents cmdImport As New M3Button()
    Private WithEvents cmdExport As New M3Button()

    Private ReadOnly lblName As New M3Label()
    Private WithEvents txtName As New M3TextBox()
    Private WithEvents chkDark As New M3CheckBox()
    Private ReadOnly lblSeed As New M3Label()
    Private WithEvents swSeed As New M3Swatch()
    Private WithEvents cmdGenerate As New M3Button()

    Private ReadOnly grpColors As New M3GroupBox()
    Private ReadOnly pnlColors As New FlowLayoutPanel()
    Private ReadOnly swatches As New Dictionary(Of M3Role, M3Swatch)()

    Private ReadOnly grpShape As New M3GroupBox()
    Private ReadOnly lblCorner As New M3Label()
    Private WithEvents nudCorner As New M3NumericUpDown()
    Private ReadOnly lblControlCorner As New M3Label()
    Private WithEvents nudControlCorner As New M3NumericUpDown()
    Private WithEvents chkPill As New M3CheckBox()
    Private ReadOnly lblFont As New M3Label()
    Private WithEvents cboFont As New M3ComboBox()
    Private ReadOnly lblSize As New M3Label()
    Private WithEvents nudSize As New M3NumericUpDown()
    Private WithEvents chkAnim As New M3CheckBox()
    Private ReadOnly lblSpeed As New M3Label()
    Private WithEvents trkSpeed As New M3TrackBar()
    Private ReadOnly lblSpeedValue As New M3Label()

    Private ReadOnly lblHint As New M3Label()
    Private WithEvents cmdApply As New M3Button()
    Private WithEvents cmdSave As New M3Button()
    Private WithEvents cmdClose As New M3Button()
    Private ReadOnly tips As New ToolTip()

    ''' <summary>Skin being edited (a copy of the list entry).</summary>
    Private working As M3Skin
    ''' <summary>List entry the copy came from.</summary>
    Private source As M3Skin
    ''' <summary>Skin to go back to on Close (the one in use / last applied).</summary>
    Private applied As M3Skin
    Private modified As Boolean
    Private filling As Boolean

    Public Sub New()
        Me.Name = "frmSkins"
        Me.Text = "Appearance and Skins"
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = FormStartPosition.CenterParent
        Me.AutoScaleMode = AutoScaleMode.None
        Me.KeyPreview = True
        filling = True
        BuildLayout()
        filling = False
    End Sub

    Private Function S(v As Integer) As Integer
        Return LogicalToDeviceUnits(v)
    End Function

    Private Function L(key As String, english As String) As String
        Return GetLocalString("frmSkins." & key, english)
    End Function

    ' ------------------------------------------------------------------ layout
    Private Sub Place(c As Control, parent As Control, x As Integer, y As Integer, w As Integer, h As Integer)
        c.SetBounds(S(x), S(y), S(w), S(h))
        parent.Controls.Add(c)
    End Sub

    Private Sub BuildLayout()
        ClientSize = New Size(S(784), S(548))
        Dim x0 As Integer = 270

        ' ---- skins list
        lblSkins.Font = New Font(Font, FontStyle.Bold)
        Place(lblSkins, Me, 16, 12, 230, 18)
        Place(lstSkins, Me, 20, 40, 226, 410)
        Dim bx As Integer = 18
        For Each b As M3Button In {cmdNew, cmdDuplicate, cmdDelete, cmdImport, cmdExport}
            b.Style = M3ButtonStyle.Tonal
            Place(b, Me, bx, 464, 40, 34)
            bx += 46
        Next
        cmdNew.IconName = "add"
        cmdDuplicate.IconName = "content_copy"
        cmdDelete.IconName = "delete"
        cmdImport.IconName = "upload"
        cmdExport.IconName = "download"

        ' ---- name, dark, seed
        Place(lblName, Me, x0, 18, 100, 18)
        Place(txtName, Me, x0 + 104, 16, 200, 20)
        txtName.MaxLength = 60
        Place(chkDark, Me, x0 + 330, 15, 170, 22)
        Place(lblSeed, Me, x0, 54, 100, 18)
        Place(swSeed, Me, x0 + 100, 46, 150, 34)
        cmdGenerate.IconName = "colorize"
        cmdGenerate.Style = M3ButtonStyle.Tonal
        Place(cmdGenerate, Me, x0 + 262, 48, 236, 30)

        ' ---- colors
        Place(grpColors, Me, x0, 92, 498, 250)
        pnlColors.AutoScroll = True
        pnlColors.WrapContents = True
        pnlColors.FlowDirection = FlowDirection.LeftToRight
        pnlColors.Padding = New Padding(S(2))
        Place(pnlColors, grpColors, 8, 22, 482, 220)
        For Each r As M3Role In [Enum].GetValues(GetType(M3Role))
            Dim sw As New M3Swatch()
            sw.Size = New Size(S(146), S(36))
            sw.Margin = New Padding(S(2))
            sw.Tag = r
            AddHandler sw.Click, AddressOf Swatch_Click
            swatches(r) = sw
            pnlColors.Controls.Add(sw)
        Next

        ' ---- shape, font and motion
        Place(grpShape, Me, x0, 350, 498, 128)
        Place(lblCorner, grpShape, 12, 26, 116, 18)
        Place(nudCorner, grpShape, 130, 24, 56, 20)
        nudCorner.Minimum = 0 : nudCorner.Maximum = 32
        Place(lblControlCorner, grpShape, 202, 26, 110, 18)
        Place(nudControlCorner, grpShape, 314, 24, 56, 20)
        nudControlCorner.Minimum = 0 : nudControlCorner.Maximum = 24
        Place(chkPill, grpShape, 384, 23, 108, 22)
        Place(lblFont, grpShape, 12, 60, 116, 18)
        Place(cboFont, grpShape, 130, 56, 210, 24)
        cboFont.DropDownStyle = ComboBoxStyle.DropDownList
        cboFont.MaxDropDownItems = 14
        For Each ff As FontFamily In FontFamily.Families
            cboFont.Items.Add(ff.Name)
        Next
        Place(lblSize, grpShape, 352, 60, 56, 18)
        Place(nudSize, grpShape, 412, 58, 60, 20)
        nudSize.Minimum = 7 : nudSize.Maximum = 12 : nudSize.DecimalPlaces = 2 : nudSize.Increment = 0.25D
        Place(chkAnim, grpShape, 12, 92, 116, 22)
        Place(lblSpeed, grpShape, 130, 95, 60, 18)
        Place(trkSpeed, grpShape, 190, 86, 230, 34)
        trkSpeed.Minimum = 1 : trkSpeed.Maximum = 16 : trkSpeed.TickFrequency = 1 : trkSpeed.TickStyle = TickStyle.None
        trkSpeed.AutoSize = False
        Place(lblSpeedValue, grpShape, 426, 95, 60, 18)

        ' ---- bottom
        lblHint.AutoSize = False
        Place(lblHint, Me, 16, 508, 380, 32)
        cmdClose.Style = M3ButtonStyle.Outlined
        cmdSave.Style = M3ButtonStyle.Tonal
        cmdSave.IconName = "save"
        cmdApply.Style = M3ButtonStyle.Filled
        cmdApply.IconName = "check"
        Place(cmdSave, Me, 414, 500, 116, 36)
        Place(cmdApply, Me, 538, 500, 116, 36)
        Place(cmdClose, Me, 662, 500, 106, 36)
        CancelButton = cmdClose
        Me.Controls.Add(lblHint)
    End Sub

    Private Sub LocalizeTexts()
        Text = L("LCL_TITLE", "Appearance and Skins")
        lblSkins.Text = L("LCL_SKINS", "Skins")
        lblName.Text = L("LCL_NAME", "Name:")
        chkDark.Text = L("LCL_DARK", "Dark theme")
        lblSeed.Text = L("LCL_SEED", "Main color:")
        cmdGenerate.Text = L("LCL_GENERATE", "Generate palette from color")
        grpColors.Text = L("LCL_COLORS", "Colors (click to change)")
        grpShape.Text = L("LCL_SHAPE", "Shape, font and motion")
        lblCorner.Text = L("LCL_CORNER", "Card corners:")
        lblControlCorner.Text = L("LCL_CONTROL_CORNER", "Field corners:")
        chkPill.Text = L("LCL_PILL", "Pill buttons")
        lblFont.Text = L("LCL_FONT", "Font:")
        lblSize.Text = L("LCL_SIZE", "Size:")
        chkAnim.Text = L("LCL_ANIMATIONS", "Animations")
        lblSpeed.Text = L("LCL_SPEED", "Speed:")
        cmdSave.Text = L("LCL_SAVE", "&Save")
        cmdApply.Text = L("LCL_APPLY", "&Apply")
        cmdClose.Text = L("LCL_CLOSE", "&Close")
        lblHint.Text = L("LCL_HINT", "Changes are previewed on all windows. Built-in skins are kept: saving one makes a copy.")
        tips.SetToolTip(cmdNew, L("LCL_TIP_NEW", "New skin"))
        tips.SetToolTip(cmdDuplicate, L("LCL_TIP_DUPLICATE", "Duplicate"))
        tips.SetToolTip(cmdDelete, L("LCL_TIP_DELETE", "Delete"))
        tips.SetToolTip(cmdImport, L("LCL_TIP_IMPORT", "Import a skin file..."))
        tips.SetToolTip(cmdExport, L("LCL_TIP_EXPORT", "Export to a skin file..."))
        tips.SetToolTip(swSeed, L("LCL_TIP_SEED", "Click to choose the main color"))
        lstSkins.BuiltInText = L("LCL_BUILTIN", "Built-in")
        lstSkins.CustomText = L("LCL_CUSTOM", "Custom")
        lstSkins.LightText = L("LCL_LIGHT", "Light")
        lstSkins.DarkText = L("LCL_DARK_SHORT", "Dark")
        lstSkins.UnsavedText = L("LCL_UNSAVED", "not saved")
        swSeed.Caption = L("LCL_SEED_SHORT", "Seed")
        For Each kv As KeyValuePair(Of M3Role, M3Swatch) In swatches
            kv.Value.Caption = L("LCL_ROLE_" & kv.Key.ToString().ToUpperInvariant(), RoleTitle(kv.Key))
            tips.SetToolTip(kv.Value, kv.Value.Caption)
        Next
    End Sub

    ''' <summary>"SurfaceContainerHigh" -> "Surface Container High".</summary>
    Private Shared Function RoleTitle(r As M3Role) As String
        Dim n As String = r.ToString()
        Dim sb As New Text.StringBuilder()
        For i As Integer = 0 To n.Length - 1
            If i > 0 AndAlso Char.IsUpper(n(i)) Then sb.Append(" "c)
            sb.Append(n(i))
        Next
        Return sb.ToString()
    End Function

    ' ------------------------------------------------------------------ start
    Protected Overrides Sub OnLoad(e As EventArgs)
        Try
            fillCaptions(Me)
        Catch
        End Try
        LocalizeTexts()
        applied = M3Theme.Selected
        FillList(applied)
        MyBase.OnLoad(e)
    End Sub

    Private Sub FillList(selectSkin As M3Skin)
        filling = True
        lstSkins.BeginUpdate()
        lstSkins.Items.Clear()
        For Each sk As M3Skin In M3Theme.Skins
            lstSkins.Items.Add(sk)
        Next
        lstSkins.EndUpdate()
        filling = False
        Dim idx As Integer = If(selectSkin Is Nothing, -1, lstSkins.Items.IndexOf(selectSkin))
        If idx < 0 AndAlso selectSkin IsNot Nothing Then
            idx = M3Theme.Skins.FindIndex(Function(x) x.Name = selectSkin.Name)
        End If
        lstSkins.SelectedIndex = Math.Max(0, idx)
    End Sub

    Private Sub lstSkins_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstSkins.SelectedIndexChanged
        If filling Then Exit Sub
        Dim sk As M3Skin = TryCast(lstSkins.SelectedItem, M3Skin)
        If sk Is Nothing OrElse sk Is source Then Exit Sub
        If modified AndAlso source IsNot Nothing AndAlso Not ConfirmDiscard() Then
            filling = True
            lstSkins.SelectedItem = source
            filling = False
            Exit Sub
        End If
        Edit(sk)
        Preview(True)
    End Sub

    Private Function ConfirmDiscard() As Boolean
        Return MessageBox.Show(Me, L("LCL_DISCARD", "Discard the changes to this skin?"), Text,
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes
    End Function

    Private Sub Edit(sk As M3Skin)
        source = sk
        working = sk.Clone()
        modified = False
        ShowWorking()
    End Sub

    ''' <summary>Fills the editor from <see cref="working"/>.</summary>
    Private Sub ShowWorking()
        filling = True
        Try
            txtName.Text = working.Name
            chkDark.Checked = working.IsDark
            swSeed.Color = working.Seed
            For Each kv As KeyValuePair(Of M3Role, M3Swatch) In swatches
                kv.Value.Color = working(kv.Key)
            Next
            nudCorner.Value = CDec(Math.Max(0, Math.Min(32, working.CornerRadius)))
            nudControlCorner.Value = CDec(Math.Max(0, Math.Min(24, working.ControlRadius)))
            chkPill.Checked = working.PillButtons
            Dim fi As Integer = cboFont.Items.IndexOf(working.FontFamily)
            If fi < 0 Then fi = cboFont.Items.Add(working.FontFamily)
            cboFont.SelectedIndex = fi
            nudSize.Value = CDec(Math.Max(7, Math.Min(12, working.FontSize)))
            chkAnim.Checked = working.Animations
            trkSpeed.Value = CInt(Math.Max(1, Math.Min(16, Math.Round(working.AnimationSpeed * 4))))
            lblSpeedValue.Text = working.AnimationSpeed.ToString("0.00") & "x"
            trkSpeed.Enabled = working.Animations
            cmdDelete.Enabled = Not source.BuiltIn
        Finally
            filling = False
        End Try
    End Sub

    ''' <summary>Shows <see cref="working"/> on every window.</summary>
    Private Sub Preview(Optional animate As Boolean = False)
        M3Theme.SetSkin(working, persist:=False, animate:=animate)
    End Sub

    Private Sub Changed()
        If filling OrElse working Is Nothing Then Exit Sub
        modified = True
        lstSkins.Invalidate()
        Preview()
    End Sub

    ' ------------------------------------------------------------------ editing
    Private Function PickColor(c As Color) As Color
        Using dlg As New ColorDialog()
            dlg.FullOpen = True
            dlg.AnyColor = True
            dlg.Color = c
            If dlg.ShowDialog(Me) = DialogResult.OK Then Return Color.FromArgb(255, dlg.Color)
        End Using
        Return Color.Empty
    End Function

    Private Sub Swatch_Click(sender As Object, e As EventArgs)
        Dim sw As M3Swatch = DirectCast(sender, M3Swatch)
        Dim r As M3Role = DirectCast(sw.Tag, M3Role)
        Dim c As Color = PickColor(working(r))
        If c.IsEmpty Then Exit Sub
        working(r) = c
        sw.Color = c
        Changed()
    End Sub

    Private Sub swSeed_Click(sender As Object, e As EventArgs) Handles swSeed.Click
        Dim c As Color = PickColor(working.Seed)
        If c.IsEmpty Then Exit Sub
        working.Seed = c
        swSeed.Color = c
        Regenerate()
    End Sub

    Private Sub cmdGenerate_Click(sender As Object, e As EventArgs) Handles cmdGenerate.Click
        Regenerate()
    End Sub

    ''' <summary>New colors from the seed color (shape, font and motion are kept).</summary>
    Private Sub Regenerate()
        Dim g As M3Skin = M3Skin.FromSeed(working.Name, working.Seed, chkDark.Checked)
        For Each r As M3Role In [Enum].GetValues(GetType(M3Role))
            working(r) = g(r)
        Next
        working.IsDark = chkDark.Checked
        ShowWorking()
        modified = True
        lstSkins.Invalidate()
        Preview(True)
    End Sub

    Private Sub chkDark_CheckedChanged(sender As Object, e As EventArgs) Handles chkDark.CheckedChanged
        If filling OrElse working Is Nothing Then Exit Sub
        Regenerate()
    End Sub

    Private Sub txtName_TextChanged(sender As Object, e As EventArgs) Handles txtName.TextChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.Name = txtName.Text.Trim()
        modified = True
        lstSkins.Invalidate()
    End Sub

    Private Sub nudCorner_ValueChanged(sender As Object, e As EventArgs) Handles nudCorner.ValueChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.CornerRadius = CSng(nudCorner.Value)
        Changed()
    End Sub

    Private Sub nudControlCorner_ValueChanged(sender As Object, e As EventArgs) Handles nudControlCorner.ValueChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.ControlRadius = CSng(nudControlCorner.Value)
        Changed()
    End Sub

    Private Sub chkPill_CheckedChanged(sender As Object, e As EventArgs) Handles chkPill.CheckedChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.PillButtons = chkPill.Checked
        Changed()
    End Sub

    Private Sub cboFont_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboFont.SelectedIndexChanged
        If filling OrElse working Is Nothing OrElse cboFont.SelectedIndex < 0 Then Exit Sub
        working.FontFamily = CStr(cboFont.SelectedItem)
        Changed()
    End Sub

    Private Sub nudSize_ValueChanged(sender As Object, e As EventArgs) Handles nudSize.ValueChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.FontSize = CSng(nudSize.Value)
        Changed()
    End Sub

    Private Sub chkAnim_CheckedChanged(sender As Object, e As EventArgs) Handles chkAnim.CheckedChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.Animations = chkAnim.Checked
        trkSpeed.Enabled = chkAnim.Checked
        Changed()
    End Sub

    Private Sub trkSpeed_ValueChanged(sender As Object, e As EventArgs) Handles trkSpeed.ValueChanged
        If filling OrElse working Is Nothing Then Exit Sub
        working.AnimationSpeed = trkSpeed.Value / 4.0
        lblSpeedValue.Text = working.AnimationSpeed.ToString("0.00") & "x"
        Changed()
    End Sub

    ' ------------------------------------------------------------------ list commands
    Private Function UniqueName(baseName As String) As String
        Dim n As String = baseName
        Dim i As Integer = 2
        While M3Theme.Skins.Any(Function(x) String.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase))
            n = baseName & " " & i
            i += 1
        End While
        Return n
    End Function

    ''' <summary>Adds an unsaved user skin to the list and edits it.</summary>
    Private Sub AddAndEdit(sk As M3Skin)
        If modified AndAlso Not ConfirmDiscard() Then Exit Sub
        sk.BuiltIn = False
        sk.FilePath = ""
        M3Theme.Skins.Add(sk)
        modified = False
        source = Nothing
        FillList(sk)
        modified = True
        lstSkins.Invalidate()
    End Sub

    Private Sub cmdNew_Click(sender As Object, e As EventArgs) Handles cmdNew.Click
        Dim sk As M3Skin = M3Skin.FromSeed(UniqueName(L("LCL_NEW_NAME", "My skin")), working.Seed, working.IsDark)
        sk.Family = sk.Name
        AddAndEdit(sk)
    End Sub

    Private Sub cmdDuplicate_Click(sender As Object, e As EventArgs) Handles cmdDuplicate.Click
        Dim sk As M3Skin = working.Clone()
        sk.Name = UniqueName(working.Name & " " & L("LCL_COPY", "(copy)"))
        sk.Family = sk.Name
        AddAndEdit(sk)
    End Sub

    Private Sub cmdDelete_Click(sender As Object, e As EventArgs) Handles cmdDelete.Click
        If source Is Nothing OrElse source.BuiltIn Then Exit Sub
        If MessageBox.Show(Me, L("LCL_DELETE_ASK", "Delete the skin ""%%name%%""?").Replace("%%name%%", source.Name), Text,
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Exit Sub
        Try
            If source.FilePath <> "" AndAlso File.Exists(source.FilePath) Then File.Delete(source.FilePath)
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End Try
        Dim wasApplied As Boolean = applied Is source
        M3Theme.Skins.Remove(source)
        modified = False
        source = Nothing
        If wasApplied Then
            applied = M3Theme.Skins(0)
            M3Theme.SetSkin(applied)
        End If
        FillList(applied)
    End Sub

    Private Sub cmdImport_Click(sender As Object, e As EventArgs) Handles cmdImport.Click
        Using dlg As New OpenFileDialog()
            dlg.Filter = L("LCL_FILTER", "Skins") & " (*" & M3Skin.FileExtension & ")|*" & M3Skin.FileExtension & "|JSON (*.json)|*.json"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
            Try
                Dim sk As M3Skin = M3Skin.FromJson(File.ReadAllText(dlg.FileName))
                sk.Name = UniqueName(sk.Name)
                sk.BuiltIn = False
                sk.Save(M3Theme.SkinFilePath(sk.Name))
                M3Theme.Skins.Add(sk)
                If modified AndAlso Not ConfirmDiscard() Then
                    lstSkins.Items.Add(sk)
                    Exit Sub
                End If
                modified = False
                source = Nothing
                FillList(sk)
            Catch ex As Exception
                MessageBox.Show(Me, L("LCL_IMPORT_ERROR", "This file is not a valid skin.") & vbCrLf & ex.Message, Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    Private Sub cmdExport_Click(sender As Object, e As EventArgs) Handles cmdExport.Click
        Using dlg As New SaveFileDialog()
            dlg.Filter = L("LCL_FILTER", "Skins") & " (*" & M3Skin.FileExtension & ")|*" & M3Skin.FileExtension
            dlg.FileName = Path.GetFileName(M3Theme.SkinFilePath(working.Name))
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
            Try
                File.WriteAllText(dlg.FileName, working.ToJson(), New Text.UTF8Encoding(False))
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    ''' <summary>Writes the skin being edited to its file (a built-in one becomes a new user skin). Returns the saved skin.</summary>
    Private Function SaveWorking() As M3Skin
        If working.Name = "" Then working.Name = UniqueName(L("LCL_NEW_NAME", "My skin"))
        Dim target As M3Skin = source
        If source Is Nothing OrElse source.BuiltIn Then
            ' built-in skins are never overwritten
            Dim n As String = working.Name
            If M3Theme.Skins.Any(Function(x) x IsNot source AndAlso String.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)) OrElse
               (source IsNot Nothing AndAlso String.Equals(source.Name, n, StringComparison.OrdinalIgnoreCase)) Then
                working.Name = UniqueName(n & " " & L("LCL_CUSTOM_SUFFIX", "(custom)"))
            End If
            working.BuiltIn = False
            working.FilePath = ""
            target = Nothing
        ElseIf M3Theme.Skins.Any(Function(x) x IsNot source AndAlso String.Equals(x.Name, working.Name, StringComparison.OrdinalIgnoreCase)) Then
            working.Name = UniqueName(working.Name)
        End If
        If String.IsNullOrEmpty(working.Family) OrElse (source IsNot Nothing AndAlso source.BuiltIn) Then working.Family = working.Name

        Dim newPath As String = M3Theme.SkinFilePath(working.Name)
        ' renamed: the old file goes away
        If target IsNot Nothing AndAlso target.FilePath <> "" AndAlso
           Not String.Equals(target.FilePath, newPath, StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(target.FilePath) Then
            Try
                File.Delete(target.FilePath)
            Catch
            End Try
        End If
        Dim saved As M3Skin = working.Clone()
        saved.Save(newPath)
        Dim idx As Integer = If(target Is Nothing, -1, M3Theme.Skins.IndexOf(target))
        If idx >= 0 Then M3Theme.Skins(idx) = saved Else M3Theme.Skins.Add(saved)
        If source IsNot Nothing AndAlso Not source.BuiltIn AndAlso source.FilePath = "" Then M3Theme.Skins.Remove(source)
        modified = False
        source = Nothing
        FillList(saved)
        Return saved
    End Function

    Private Sub cmdSave_Click(sender As Object, e As EventArgs) Handles cmdSave.Click
        Try
            Dim wasApplied As Boolean = (applied Is source)
            Dim saved As M3Skin = SaveWorking()
            If wasApplied Then
                applied = saved
                M3Theme.SetSkin(saved, persist:=True, animate:=False)
            End If
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub cmdApply_Click(sender As Object, e As EventArgs) Handles cmdApply.Click
        Try
            Dim sk As M3Skin = source
            ' an edited or new skin is saved first, so it can be found next time
            If modified OrElse sk Is Nothing OrElse (Not sk.BuiltIn AndAlso sk.FilePath = "") Then sk = SaveWorking()
            applied = sk
            M3Theme.SetSkin(sk, persist:=True, animate:=False)
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub cmdClose_Click(sender As Object, e As EventArgs) Handles cmdClose.Click
        Close()
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If modified AndAlso source IsNot Nothing AndAlso Not ConfirmDiscard() Then
            e.Cancel = True
            Exit Sub
        End If
        ' unsaved new skins leave the list
        M3Theme.Skins.RemoveAll(Function(x) Not x.BuiltIn AndAlso x.FilePath = "")
        MyBase.OnFormClosing(e)
        If Not e.Cancel AndAlso M3Theme.Selected IsNot applied Then
            M3Theme.SetSkin(applied, persist:=False, animate:=True)
        End If
    End Sub

End Class

' ======================================================================= swatch
''' <summary>A color chip with its role name and hex value; click to change it.</summary>
Public Class M3Swatch
    Inherits Control

    Private _color As Color = Color.Gray
    Private _caption As String = ""
    Private ReadOnly hover As M3Value
    Private ReadOnly ripples As M3Ripples

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
        hover = New M3Value(Sub() Invalidate(), 140)
        ripples = New M3Ripples(Me)
        Cursor = Cursors.Hand
        TabStop = True
    End Sub

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Color As Color
        Get
            Return _color
        End Get
        Set(value As Color)
            _color = value
            Invalidate()
        End Set
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Caption As String
        Get
            Return _caption
        End Get
        Set(value As String)
            _caption = value
            Invalidate()
        End Set
    End Property

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        hover.MoveTo(0)
        ripples.Release()
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        Focus()
        ripples.Press(e.X, e.Y, ClientRectangle)
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        ripples.Release()
    End Sub

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)
        If e.KeyCode = Keys.Space OrElse e.KeyCode = Keys.Enter Then OnClick(EventArgs.Empty)
    End Sub

    Protected Overrides Sub OnGotFocus(e As EventArgs)
        MyBase.OnGotFocus(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim r As New RectangleF(0, 0, Width, Height)
            Dim rad As Single = Math.Min(10 * s, Height / 2.0F)
            Dim onS As Color = M3Theme.C(M3Role.OnSurface)
            M3Gfx.FillRound(rt, r, rad, onS, 0.06F * hover.Value)
            If ripples.Active Then
                ripples.Draw(rt, onS, 0.12F, r, rad)
            End If
            If Focused Then M3Gfx.StrokeRound(rt, r, rad, M3Theme.C(M3Role.Secondary), 1.5F * s)
            Dim sq As Single = Height - 10 * s
            Dim chip As New RectangleF(5 * s, 5 * s, sq, sq)
            M3Gfx.FillRound(rt, chip, 7 * s, _color)
            M3Gfx.StrokeRound(rt, chip, 7 * s, M3Theme.C(M3Role.Outline), s, 0.6F)
            Dim tx As Single = chip.Right + 7 * s
            Dim tw As Single = Width - tx - 4 * s
            Dim half As Single = Height / 2.0F
            M3Gfx.Text(rt, _caption, Font, Me, New RectangleF(tx, 2 * s, tw, half - 1 * s), onS, M3Align.Near, M3Align.Far,
                       False, FontWeight.SemiBold)
            M3Gfx.Text(rt, M3Skin.ToHex(_color), Font, Me, New RectangleF(tx, half, tw, half - 2 * s),
                       M3Theme.C(M3Role.OnSurfaceVariant), M3Align.Near, M3Align.Near)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class

' ======================================================================= skins list
''' <summary>List of skins with a preview of their colors.</summary>
Public Class SkinListBox
    Inherits ListBox

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property BuiltInText As String = "Built-in"
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property CustomText As String = "Custom"
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property LightText As String = "Light"
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property DarkText As String = "Dark"
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property UnsavedText As String = "not saved"

    Public Sub New()
        DrawMode = DrawMode.OwnerDrawFixed
        IntegralHeight = False
        BorderStyle = BorderStyle.None
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        ItemHeight = Math.Min(255, CInt(Math.Max(Font.Height * 2 + 10, 44 * M3Gfx.Scale(Me))))
    End Sub

    Protected Overrides Sub OnDrawItem(e As DrawItemEventArgs)
        If e.Index < 0 OrElse e.Index >= Items.Count Then Exit Sub
        Dim sk As M3Skin = TryCast(Items(e.Index), M3Skin)
        If sk Is Nothing Then Exit Sub
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, e.Bounds)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim b As Rectangle = e.Bounds
            rt.Clear(M3Gfx.C4(BackColor))
            Dim sel As Boolean = (e.State And DrawItemState.Selected) <> 0
            Dim pill As New RectangleF(b.X + 4 * s, b.Y + 2 * s, b.Width - 8 * s, b.Height - 4 * s)
            If sel Then M3Gfx.FillRound(rt, pill, 12 * s, M3Theme.C(M3Role.SecondaryContainer))
            ' colors of the skin: three overlapping dots on its surface
            Dim d As Single = Math.Min(22 * s, pill.Height - 10 * s)
            Dim cy As Single = pill.Y + pill.Height / 2
            Dim px As Single = pill.X + 10 * s
            M3Gfx.FillRound(rt, New RectangleF(px - 4 * s, cy - d / 2 - 4 * s, d * 2.2F + 8 * s, d + 8 * s), (d + 8 * s) / 2, sk(M3Role.Surface))
            M3Gfx.StrokeRound(rt, New RectangleF(px - 4 * s, cy - d / 2 - 4 * s, d * 2.2F + 8 * s, d + 8 * s), (d + 8 * s) / 2,
                              M3Theme.C(M3Role.OutlineVariant), s)
            M3Gfx.FillCircle(rt, px + d * 1.7F, cy, d / 2, sk(M3Role.TertiaryContainer))
            M3Gfx.FillCircle(rt, px + d * 1.1F, cy, d / 2, sk(M3Role.SecondaryContainer))
            M3Gfx.FillCircle(rt, px + d / 2, cy, d / 2, sk(M3Role.Primary))
            Dim tx As Single = px + d * 2.2F + 12 * s
            Dim onC As Color = If(sel, M3Theme.C(M3Role.OnSecondaryContainer), M3Theme.C(M3Role.OnSurface))
            Dim half As Single = pill.Height / 2
            M3Gfx.Text(rt, sk.Name, Font, Me, New RectangleF(tx, pill.Y, pill.Right - tx - 6 * s, half), onC,
                       M3Align.Near, M3Align.Far, False, FontWeight.SemiBold)
            Dim info As String = If(sk.BuiltIn, BuiltInText, CustomText) & " · " & If(sk.IsDark, DarkText, LightText)
            If Not sk.BuiltIn AndAlso sk.FilePath = "" Then info &= " · " & UnsavedText
            If sk Is M3Theme.Selected Then info = "● " & info
            M3Gfx.Text(rt, info, Font, Me, New RectangleF(tx, pill.Y + half + 1 * s, pill.Right - tx - 6 * s, half - 1 * s),
                       If(sel, onC, M3Theme.C(M3Role.OnSurfaceVariant)), M3Align.Near, M3Align.Near, False, CType(-1, FontWeight), 0.85F)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class
