'
'  M3Theme.vb - the current skin and how it is put on the windows:
'  colors of every control, the Windows 11 title bar (DWM), outlined text
'  fields and "chips" drawn by their container, dark scroll bars, the skin
'  cross-fade and the list of skins (built-in + saved in %APPDATA%).
'
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports Vortice.Direct2D1

''' <summary>How a control is decorated by the container that holds it.</summary>
Public Enum M3Decoration
    None
    ''' <summary>Outlined text field (TextBox, NumericUpDown...).</summary>
    Field
    ''' <summary>Rounded card around a list.</summary>
    ListCard
    ''' <summary>Pill behind a label (neutral).</summary>
    Chip
    ''' <summary>Pill behind a label (warning, error colors).</summary>
    WarningChip
    ''' <summary>Pill behind a label (accent, secondary container colors).</summary>
    InfoChip
End Enum

Public Module M3Theme

    Private _current As M3Skin
    Private _target As M3Skin
    Private ReadOnly _skins As New List(Of M3Skin)()

    ''' <summary>Raised after the skin changed (and was put on the open windows).</summary>
    Public Event SkinChanged As EventHandler

    Public ReadOnly Property Current As M3Skin
        Get
            Return _current
        End Get
    End Property

    ''' <summary>The skin chosen (Current may still be fading toward it).</summary>
    Public ReadOnly Property Selected As M3Skin
        Get
            Return If(_target, _current)
        End Get
    End Property

    Public Function C(role As M3Role) As Color
        If _current Is Nothing Then Initialize()
        Return _current(role)
    End Function

    ' ------------------------------------------------------------------ skins on disk
    Public ReadOnly Property SkinsFolder As String
        Get
            Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppExeName, "Skins")
        End Get
    End Property

    Public ReadOnly Property Skins As List(Of M3Skin)
        Get
            If _skins.Count = 0 Then ReloadSkins()
            Return _skins
        End Get
    End Property

    Public Sub ReloadSkins()
        _skins.Clear()
        _skins.AddRange(M3Skin.BuiltInSkins())
        Try
            If Directory.Exists(SkinsFolder) Then
                For Each f As String In Directory.GetFiles(SkinsFolder, "*" & M3Skin.FileExtension).OrderBy(Function(x) x, StringComparer.OrdinalIgnoreCase)
                    Try
                        _skins.Add(M3Skin.Load(f))
                    Catch
                        ' a damaged skin file is skipped
                    End Try
                Next
            End If
        Catch
        End Try
    End Sub

    Public Function FindSkin(name As String) As M3Skin
        If String.IsNullOrEmpty(name) Then Return Nothing
        ' user skins win over built-in ones with the same name
        Dim user As M3Skin = Skins.LastOrDefault(Function(s) String.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
        Return user
    End Function

    ''' <summary>File name for a user skin (no invalid characters).</summary>
    Public Function SkinFilePath(name As String) As String
        Dim n As String = name
        For Each ch As Char In Path.GetInvalidFileNameChars()
            n = n.Replace(ch, "_"c)
        Next
        If n.Trim() = "" Then n = "Skin"
        Return Path.Combine(SkinsFolder, n.Trim() & M3Skin.FileExtension)
    End Function

    ''' <summary>Loads the skin saved in the registry (called once before the first window).</summary>
    Public Sub Initialize()
        If _current IsNot Nothing Then Exit Sub
        Dim name As String = ""
        Try
            name = Microsoft.VisualBasic.Interaction.GetSetting(RegApp, RegSection, "Skin", "")
        Catch
        End Try
        _current = If(FindSkin(name), Skins(0))
        ToolStripManager.Renderer = New M3ToolStripRenderer()
    End Sub

    ''' <summary>The font of the windows, from the skin.</summary>
    Public Function SkinFont() As Font
        Dim s As M3Skin = Selected
        Try
            Using ff As New FontFamily(s.FontFamily)
            End Using
            Return New Font(s.FontFamily, s.FontSize)
        Catch
            Return New Font("Segoe UI", s.FontSize)
        End Try
    End Function

    ''' <summary>
    ''' Changes the skin of the whole program (with a short cross-fade of the colors).
    ''' <paramref name="persist"/> saves the choice in the registry.
    ''' </summary>
    Public Sub SetSkin(skin As M3Skin, Optional persist As Boolean = True, Optional animate As Boolean = True)
        If skin Is Nothing Then Exit Sub
        If _current Is Nothing Then Initialize()
        If persist Then
            Try
                Microsoft.VisualBasic.Interaction.SaveSetting(RegApp, RegSection, "Skin", skin.Name)
            Catch
            End Try
        End If

        Dim from As M3Skin = _current
        _target = skin
        If Not animate OrElse Not skin.Animations OrElse from Is Nothing Then
            _current = skin
            _target = Nothing
            ApplyAll()
            RaiseEvent SkinChanged(Nothing, EventArgs.Empty)
            Exit Sub
        End If

        Dim t0 As Double = M3Anim.Now
        Dim dur As Double = 260 / Math.Max(0.25, skin.AnimationSpeed)
        Dim tick As Func(Of Boolean) = Nothing
        tick = Function()
                   If _target IsNot skin Then Return False   ' another skin was chosen meanwhile
                   Dim p As Double = (M3Anim.Now - t0) / dur
                   If p >= 1 Then
                       _current = skin
                       _target = Nothing
                       ApplyAll()
                       RaiseEvent SkinChanged(Nothing, EventArgs.Empty)
                       Return False
                   End If
                   _current = M3Skin.Lerp(from, skin, CSng(M3Anim.EaseInOut(p)))
                   ApplyAll()
                   Return True
               End Function
        M3Anim.AddTicker(tick)
    End Sub

    ''' <summary>Light &lt;-&gt; dark version of the current skin (same family, or made from its seed).</summary>
    Public Function OppositeSkin(s As M3Skin) As M3Skin
        Dim other As M3Skin = Skins.FirstOrDefault(Function(x) x.IsDark <> s.IsDark AndAlso
                                                       String.Equals(x.Family, s.Family, StringComparison.OrdinalIgnoreCase))
        If other IsNot Nothing Then Return other
        Dim g As M3Skin = M3Skin.FromSeed(s.Family, s.Seed, Not s.IsDark)
        g.Name = If(String.IsNullOrEmpty(s.Family), s.Name, s.Family) & If(g.IsDark, " Dark", " Light")
        g.FontFamily = s.FontFamily
        g.FontSize = s.FontSize
        g.CornerRadius = s.CornerRadius
        g.ControlRadius = s.ControlRadius
        g.PillButtons = s.PillButtons
        g.Animations = s.Animations
        g.AnimationSpeed = s.AnimationSpeed
        Return g
    End Function

    Private Sub ApplyAll()
        _version += 1
        For Each f As Form In Application.OpenForms.Cast(Of Form)().ToList()
            Try
                If Not f.IsDisposed Then Apply(f)
            Catch
            End Try
        Next
    End Sub

    ' ------------------------------------------------------------------ decorations
    Friend NotInheritable Class DecorInfo
        Public Kind As M3Decoration
        Public Focus As M3Value
        Public Hover As M3Value
        Public Hooked As Boolean
        Public ScrollHooked As Boolean
        Public OriginalTop As Integer = Integer.MinValue
        Public OriginalHeight As Integer
    End Class

    Private ReadOnly decor As New ConditionalWeakTable(Of Control, DecorInfo)()

    ''' <summary>Gives a control a decoration (e.g. a label shown as a warning chip).</summary>
    Public Sub SetDecoration(c As Control, kind As M3Decoration)
        Dim d As DecorInfo = GetDecor(c)
        d.Kind = kind
        c.Parent?.Invalidate()
    End Sub

    Friend Function GetDecor(c As Control) As DecorInfo
        Dim d As DecorInfo = Nothing
        If decor.TryGetValue(c, d) Then Return d
        d = New DecorInfo()
        Dim cc As Control = c
        d.Focus = New M3Value(Sub() InvalidateDecor(cc), 150)
        d.Hover = New M3Value(Sub() InvalidateDecor(cc), 120)
        decor.Add(c, d)
        Return d
    End Function

    Friend Function DecorOf(c As Control) As DecorInfo
        Dim d As DecorInfo = Nothing
        decor.TryGetValue(c, d)
        Return d
    End Function

    Private Sub InvalidateDecor(c As Control)
        If c.IsDisposed OrElse c.Parent Is Nothing Then Exit Sub
        Dim r As Rectangle = DecorRect(c, DecorOf(c))
        r.Inflate(2, 2)
        c.Parent.Invalidate(r, False)
    End Sub

    Private Sub HookDecor(c As Control, d As DecorInfo)
        If d.Hooked Then Exit Sub
        d.Hooked = True
        Dim upd As EventHandler = Sub(s, e) UpdateDecorState(c)
        AddHandler c.GotFocus, upd
        AddHandler c.LostFocus, upd
        AddHandler c.Enter, upd
        AddHandler c.Leave, upd
        AddHandler c.MouseEnter, upd
        AddHandler c.MouseLeave, upd
        AddHandler c.EnabledChanged, Sub(s, e) InvalidateDecor(c)
        AddHandler c.VisibleChanged, Sub(s, e) c.Parent?.Invalidate()
        AddHandler c.LocationChanged, Sub(s, e) c.Parent?.Invalidate()
        AddHandler c.SizeChanged, Sub(s, e) c.Parent?.Invalidate()
        ' NumericUpDown: focus and mouse go to its inner edit box
        For Each child As Control In c.Controls
            AddHandler child.GotFocus, upd
            AddHandler child.LostFocus, upd
            AddHandler child.MouseEnter, upd
            AddHandler child.MouseLeave, upd
        Next
    End Sub

    Private Sub UpdateDecorState(c As Control)
        Dim d As DecorInfo = DecorOf(c)
        If d Is Nothing OrElse c.IsDisposed Then Exit Sub
        d.Focus.MoveTo(If(c.ContainsFocus, 1.0F, 0.0F))
        Dim inside As Boolean = c.ClientRectangle.Contains(c.PointToClient(Control.MousePosition))
        d.Hover.MoveTo(If(inside, 1.0F, 0.0F))
    End Sub

    ''' <summary>Area (in the parent) the decoration of a control covers.</summary>
    Friend Function DecorRect(c As Control, d As DecorInfo) As Rectangle
        Dim s As Single = M3Gfx.Scale(c)
        Dim r As Rectangle = c.Bounds
        If d Is Nothing Then Return r
        Select Case d.Kind
            Case M3Decoration.Field
                If TypeOf c Is TextBoxBase AndAlso DirectCast(c, TextBoxBase).Multiline Then
                    r.Inflate(CInt(6 * s), CInt(5 * s))
                Else
                    r.Inflate(CInt(6 * s), CInt(4 * s))
                End If
            Case M3Decoration.ListCard
                r.Inflate(CInt(4 * s), CInt(4 * s))
            Case M3Decoration.Chip, M3Decoration.WarningChip, M3Decoration.InfoChip
                r.Inflate(CInt(4 * s), CInt(2 * s))
        End Select
        Return r
    End Function

    ''' <summary>
    ''' Draws the decorations of the children of <paramref name="container"/> (outlined
    ''' fields, list cards, chips) under them. Called by the themed containers' paint.
    ''' </summary>
    Public Sub PaintDecorations(rt As ID2D1RenderTarget, container As Control)
        If _current Is Nothing Then Exit Sub
        Dim sc As Single = M3Gfx.Scale(container)
        For Each ch As Control In container.Controls
            If Not ch.Visible Then Continue For
            Dim d As DecorInfo = DecorOf(ch)
            If d Is Nothing OrElse d.Kind = M3Decoration.None Then Continue For
            Dim r As RectangleF = DecorRect(ch, d)
            Select Case d.Kind
                Case M3Decoration.Field
                    Dim rad As Single = Current.ControlRadius * sc
                    Dim col As Color = M3Gfx.Blend(C(M3Role.Outline), C(M3Role.OnSurface), d.Hover.Value)
                    col = M3Gfx.Blend(col, C(M3Role.Primary), d.Focus.Value)
                    Dim w As Single = (1.0F + d.Focus.Value) * sc
                    If Not ch.Enabled Then col = M3Gfx.Blend(ch.BackColor, C(M3Role.OnSurface), 0.12F) : w = sc
                    M3Gfx.FillRound(rt, r, rad, ch.BackColor)
                    M3Gfx.StrokeRound(rt, r, rad, col, w)
                Case M3Decoration.ListCard
                    Dim rad As Single = Math.Min(Current.CornerRadius, 12) * sc
                    M3Gfx.FillRound(rt, r, rad, ch.BackColor)
                    M3Gfx.StrokeRound(rt, r, rad, C(M3Role.OutlineVariant), sc)
                Case Else
                    M3Gfx.FillRound(rt, r, r.Height / 2, ch.BackColor)
            End Select
        Next
    End Sub

    ' ------------------------------------------------------------------ applying a skin
    Private ReadOnly appliedFonts As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"Tahoma", "Microsoft Sans Serif", "Segoe UI"}

    ''' <summary>Goes up each time colors are put on the windows (hidden windows compare it when shown again).</summary>
    Public ReadOnly Property Version As Integer
        Get
            Return _version
        End Get
    End Property
    Private _version As Integer

    ''' <summary>Puts the current skin on a window and everything in it.</summary>
    Public Sub Apply(root As Control)
        If _current Is Nothing Then Initialize()
        If root Is Nothing OrElse root.IsDisposed Then Exit Sub
        root.SuspendLayout()
        Try
            Dim f As Form = TryCast(root, Form)
            If f IsNot Nothing Then
                f.BackColor = C(M3Role.Surface)
                f.ForeColor = C(M3Role.OnSurface)
                Dim fnt As Font = SkinFont()
                ' only fonts the program set itself are replaced (not the CJK fonts of the localizer)
                Dim ours As Boolean = appliedFonts.Contains(f.Font.Name)
                appliedFonts.Add(fnt.Name)
                If ours AndAlso (f.Font.Name <> fnt.Name OrElse Math.Abs(f.Font.Size - fnt.Size) > 0.01) Then
                    f.Font = fnt
                Else
                    fnt.Dispose()
                End If
                ApplyChrome(f)
            End If
            For Each ch As Control In root.Controls
                ApplyControl(ch)
            Next
        Finally
            root.ResumeLayout(True)
        End Try
        root.Invalidate(True)
    End Sub

    Private Sub ApplyControl(ctl As Control)
        Dim bg As Color = If(ctl.Parent IsNot Nothing AndAlso ctl.Parent.BackColor.A = 255, ctl.Parent.BackColor, C(M3Role.Surface))
        Dim recurse As Boolean = True

        If TypeOf ctl Is GroupBox Then
            ctl.BackColor = C(M3Role.SurfaceContainerLow)
            ctl.ForeColor = C(M3Role.OnSurface)

        ElseIf TypeOf ctl Is ToolStrip Then
            Dim ts As ToolStrip = DirectCast(ctl, ToolStrip)
            ts.Renderer = ToolStripManager.Renderer
            ts.BackColor = If(TypeOf ctl Is StatusStrip, C(M3Role.SurfaceContainer), C(M3Role.SurfaceContainerLow))
            ts.ForeColor = C(M3Role.OnSurface)
            ApplyItems(ts.Items)
            ' hosted controls (tool bar check boxes)
            For Each it As ToolStripItem In ts.Items
                Dim host As ToolStripControlHost = TryCast(it, ToolStripControlHost)
                If host IsNot Nothing AndAlso host.Control IsNot Nothing Then
                    host.Control.BackColor = ts.BackColor
                    host.Control.ForeColor = C(M3Role.OnSurface)
                    For Each hc As Control In host.Control.Controls
                        hc.BackColor = ts.BackColor
                        hc.ForeColor = C(M3Role.OnSurface)
                        hc.Invalidate()
                    Next
                End If
            Next
            recurse = False

        ElseIf TypeOf ctl Is ListView Then
            Dim lv As ListView = DirectCast(ctl, ListView)
            lv.BackColor = C(M3Role.SurfaceContainerLowest)
            lv.ForeColor = C(M3Role.OnSurface)
            lv.BorderStyle = BorderStyle.None
            Dim d As DecorInfo = GetDecor(ctl)
            d.Kind = M3Decoration.ListCard
            HookDecor(ctl, d)
            DarkScrollBars(ctl)
            recurse = False

        ElseIf TypeOf ctl Is ComboBox Then
            ctl.BackColor = C(M3Role.SurfaceContainer)
            ctl.ForeColor = C(M3Role.OnSurface)
            recurse = False

        ElseIf TypeOf ctl Is M3TextBox Then
            ' outline drawn by the text box itself
            ctl.ForeColor = C(M3Role.OnSurface)
            ctl.BackColor = bg
            DirectCast(ctl, M3TextBox).RedrawFrame()
            If DirectCast(ctl, TextBoxBase).Multiline Then DarkScrollBars(ctl)
            recurse = False

        ElseIf TypeOf ctl Is M3NumericUpDown Then
            ctl.ForeColor = C(M3Role.OnSurface)
            ctl.BackColor = bg
            For Each inner As Control In ctl.Controls
                inner.BackColor = bg
                inner.ForeColor = C(M3Role.OnSurface)
                inner.Invalidate()
            Next
            recurse = False
        ElseIf TypeOf ctl Is TextBoxBase Then
            ctl.ForeColor = C(M3Role.OnSurface)
            ctl.BackColor = bg
            Dim d As DecorInfo = GetDecor(ctl)
            d.Kind = M3Decoration.Field
            Dim tb As TextBox = TryCast(ctl, TextBox)
            If tb IsNot Nothing AndAlso tb.BorderStyle <> BorderStyle.None Then
                Dim h0 As Integer = tb.Height
                tb.BorderStyle = BorderStyle.None
                If Not tb.Multiline AndAlso tb.Height < h0 Then tb.Top += (h0 - tb.Height) \ 2
            End If
            Dim rtb As RichTextBox = TryCast(ctl, RichTextBox)
            If rtb IsNot Nothing Then rtb.BorderStyle = BorderStyle.None
            HookDecor(ctl, d)
            If DirectCast(ctl, TextBoxBase).Multiline Then DarkScrollBars(ctl)
            recurse = False

        ElseIf TypeOf ctl Is NumericUpDown Then
            Dim nud As NumericUpDown = DirectCast(ctl, NumericUpDown)
            nud.ForeColor = C(M3Role.OnSurface)
            nud.BackColor = bg
            If nud.BorderStyle <> BorderStyle.None Then
                Dim h0 As Integer = nud.Height
                nud.BorderStyle = BorderStyle.None
                If nud.Height < h0 Then nud.Top += (h0 - nud.Height) \ 2
            End If
            For Each inner As Control In nud.Controls
                inner.BackColor = bg
                inner.ForeColor = C(M3Role.OnSurface)
            Next
            Dim d As DecorInfo = GetDecor(ctl)
            d.Kind = M3Decoration.Field
            HookDecor(ctl, d)
            DarkScrollBars(ctl)
            recurse = False

        ElseIf TypeOf ctl Is LinkLabel Then
            Dim ll As LinkLabel = DirectCast(ctl, LinkLabel)
            ll.BackColor = bg
            ll.ForeColor = C(M3Role.OnSurface)
            ll.LinkColor = C(M3Role.Primary)
            ll.ActiveLinkColor = C(M3Role.Tertiary)
            ll.VisitedLinkColor = C(M3Role.Primary)
            ll.LinkBehavior = LinkBehavior.HoverUnderline

        ElseIf TypeOf ctl Is Label Then
            Dim lbl As Label = DirectCast(ctl, Label)
            Dim d As DecorInfo = DecorOf(ctl)
            If lbl.BorderStyle <> BorderStyle.None Then
                lbl.BorderStyle = BorderStyle.None
                If d Is Nothing OrElse d.Kind = M3Decoration.None Then
                    d = GetDecor(ctl)
                    d.Kind = M3Decoration.Chip
                End If
            End If
            If d IsNot Nothing AndAlso d.Kind >= M3Decoration.Chip Then
                HookDecor(ctl, d)
                Select Case d.Kind
                    Case M3Decoration.WarningChip
                        lbl.BackColor = C(M3Role.ErrorContainer)
                        lbl.ForeColor = C(M3Role.OnErrorContainer)
                    Case M3Decoration.InfoChip
                        lbl.BackColor = C(M3Role.SecondaryContainer)
                        lbl.ForeColor = C(M3Role.OnSecondaryContainer)
                    Case Else
                        lbl.BackColor = C(M3Role.SurfaceContainerHighest)
                        lbl.ForeColor = C(M3Role.OnSurfaceVariant)
                End Select
            Else
                lbl.BackColor = bg
                lbl.ForeColor = C(M3Role.OnSurface)
            End If

        ElseIf TypeOf ctl Is ButtonBase OrElse TypeOf ctl Is ProgressBar OrElse TypeOf ctl Is TrackBar OrElse TypeOf ctl Is PictureBox Then
            ctl.BackColor = bg
            ctl.ForeColor = C(M3Role.OnSurface)
            ' plain WinForms buttons made in code: flat look in the skin colors
            Dim b As Button = TryCast(ctl, Button)
            If b IsNot Nothing AndAlso Not TypeOf ctl Is M3Button Then
                b.FlatStyle = FlatStyle.Flat
                b.BackColor = C(M3Role.SecondaryContainer)
                b.ForeColor = C(M3Role.OnSecondaryContainer)
                b.FlatAppearance.BorderColor = C(M3Role.Outline)
            End If

        ElseIf TypeOf ctl Is ListBox Then
            ctl.BackColor = C(M3Role.SurfaceContainerLowest)
            ctl.ForeColor = C(M3Role.OnSurface)
            DirectCast(ctl, ListBox).BorderStyle = BorderStyle.None
            Dim d As DecorInfo = GetDecor(ctl)
            d.Kind = M3Decoration.ListCard
            HookDecor(ctl, d)
            DarkScrollBars(ctl)
            recurse = False

        Else
            ' panels and other containers
            If ctl.BackColor.A = 255 OrElse Not (TypeOf ctl Is ScrollableControl) Then ctl.BackColor = bg
            ctl.ForeColor = C(M3Role.OnSurface)
        End If

        ctl.Invalidate()
        If recurse Then
            For Each ch As Control In ctl.Controls
                ApplyControl(ch)
            Next
        End If
    End Sub

    Private Sub ApplyItems(items As ToolStripItemCollection)
        For Each it As ToolStripItem In items
            it.ForeColor = C(M3Role.OnSurface)
            Dim mi As ToolStripDropDownItem = TryCast(it, ToolStripDropDownItem)
            If mi IsNot Nothing AndAlso mi.HasDropDownItems Then
                mi.DropDown.Renderer = ToolStripManager.Renderer
                mi.DropDown.BackColor = C(M3Role.SurfaceContainer)
                ApplyItems(mi.DropDownItems)
            End If
        Next
    End Sub

    ''' <summary>Theme of a context menu that is not in a window's control tree.</summary>
    Public Sub ApplyMenu(menu As ToolStripDropDown)
        If menu Is Nothing Then Exit Sub
        menu.Renderer = ToolStripManager.Renderer
        menu.BackColor = C(M3Role.SurfaceContainer)
        ApplyItems(menu.Items)
    End Sub

    ' ------------------------------------------------------------------ native look (DWM, scroll bars)
    <DllImport("dwmapi.dll")>
    Private Function DwmSetWindowAttribute(hwnd As IntPtr, attr As Integer, ByRef value As Integer, size As Integer) As Integer
    End Function

    <DllImport("uxtheme.dll", CharSet:=CharSet.Unicode)>
    Private Function SetWindowTheme(hwnd As IntPtr, appName As String, idList As String) As Integer
    End Function

    <DllImport("user32.dll")>
    Private Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    Private Const DWMWA_USE_IMMERSIVE_DARK_MODE As Integer = 20
    Private Const DWMWA_WINDOW_CORNER_PREFERENCE As Integer = 33
    Private Const DWMWA_BORDER_COLOR As Integer = 34
    Private Const DWMWA_CAPTION_COLOR As Integer = 35
    Private Const DWMWA_TEXT_COLOR As Integer = 36
    Private Const LVM_GETHEADER As Integer = &H101F

    Private Function ColorRef(c As Color) As Integer
        Return c.R Or (CInt(c.G) << 8) Or (CInt(c.B) << 16)
    End Function

    ''' <summary>Windows 11 title bar in the skin colors, rounded corners, dark mode.</summary>
    Public Sub ApplyChrome(f As Form)
        If f Is Nothing OrElse Not f.IsHandleCreated Then Exit Sub
        Try
            Dim h As IntPtr = f.Handle
            Dim dark As Integer = If(Current.IsDark, 1, 0)
            DwmSetWindowAttribute(h, DWMWA_USE_IMMERSIVE_DARK_MODE, dark, 4)
            Dim corner As Integer = If(Current.CornerRadius <= 2, 1, If(Current.CornerRadius <= 6, 3, 2))
            DwmSetWindowAttribute(h, DWMWA_WINDOW_CORNER_PREFERENCE, corner, 4)
            Dim cap As Integer = ColorRef(C(M3Role.SurfaceContainerLow))
            DwmSetWindowAttribute(h, DWMWA_CAPTION_COLOR, cap, 4)
            Dim txt As Integer = ColorRef(C(M3Role.OnSurface))
            DwmSetWindowAttribute(h, DWMWA_TEXT_COLOR, txt, 4)
            Dim brd As Integer = ColorRef(C(M3Role.OutlineVariant))
            DwmSetWindowAttribute(h, DWMWA_BORDER_COLOR, brd, 4)
        Catch
            ' older Windows: normal title bar
        End Try
    End Sub

    ''' <summary>Rounded corners and border color of a pop-up (menus, combo box lists).</summary>
    Public Sub ApplyPopupChrome(hwnd As IntPtr)
        If hwnd = IntPtr.Zero Then Exit Sub
        Try
            Dim corner As Integer = 3   ' DWMWCP_ROUNDSMALL
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, corner, 4)
            Dim brd As Integer = ColorRef(C(M3Role.OutlineVariant))
            DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, brd, 4)
        Catch
        End Try
    End Sub

    ''' <summary>Dark or light scroll bars (and list header) following the skin.</summary>
    Public Sub DarkScrollBars(ctl As Control)
        Dim apply As Action =
            Sub()
                Try
                    Dim dark As Boolean = Current.IsDark
                    SetWindowTheme(ctl.Handle, If(dark, "DarkMode_Explorer", "Explorer"), Nothing)
                    If TypeOf ctl Is ListView Then
                        Dim hdr As IntPtr = SendMessage(ctl.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero)
                        If hdr <> IntPtr.Zero Then SetWindowTheme(hdr, If(dark, "DarkMode_ItemsView", "ItemsView"), Nothing)
                    End If
                Catch
                End Try
            End Sub
        If ctl.IsHandleCreated Then apply()
        Dim d As DecorInfo = GetDecor(ctl)
        If Not d.ScrollHooked Then
            d.ScrollHooked = True
            ' (re)created handles get the theme again
            AddHandler ctl.HandleCreated, Sub(s, e) apply()
        End If
    End Sub

    ' ------------------------------------------------------------------ helpers for the controls
    ''' <summary>Background a themed control lays on (its parent's color).</summary>
    Public Function BackOf(ctl As Control) As Color
        Dim p As Control = ctl.Parent
        While p IsNot Nothing
            If p.BackColor.A = 255 Then Return p.BackColor
            p = p.Parent
        End While
        Return C(M3Role.Surface)
    End Function

    ''' <summary>Old fixed colors of the list (black / red / blue) as skin colors.</summary>
    Public Function MapTextColor(col As Color, selected As Boolean) As Color
        Dim normal As Color = If(selected, C(M3Role.OnSecondaryContainer), C(M3Role.OnSurface))
        If col.IsEmpty OrElse col.A = 0 Then Return normal
        Dim argb As Integer = col.ToArgb()
        If argb = Color.Black.ToArgb() OrElse argb = SystemColors.WindowText.ToArgb() OrElse argb = SystemColors.ControlText.ToArgb() Then Return normal
        If argb = Color.Red.ToArgb() Then Return C(M3Role.Error)
        If argb = Color.Blue.ToArgb() Then Return If(selected, C(M3Role.OnSecondaryContainer), C(M3Role.Tertiary))
        If col.GetSaturation() < 0.15 Then Return C(M3Role.OnSurfaceVariant)
        ' any other color: keep its hue, tone that reads on the surface
        Return If(Current.IsDark, M3Gfx.Blend(col, Color.White, 0.45F), M3Gfx.Blend(col, Color.Black, 0.15F))
    End Function

End Module
