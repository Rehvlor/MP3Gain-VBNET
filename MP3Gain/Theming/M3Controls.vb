'
'  M3Controls.vb - WinForms controls drawn with Direct2D in the Material Design 3 style.
'
'  Each one inherits the standard control (Button, CheckBox, ListView...), so the
'  program's code keeps working with them unchanged; only the drawing and the
'  little animations (hover, press ripple, focus, check, progress) are new.
'
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports Vortice.Direct2D1
Imports Vortice.DirectWrite

''' <summary>Look of an <see cref="M3Button"/>.</summary>
Public Enum M3ButtonStyle
    ''' <summary>Filled when it is the default (Accept) button, tonal otherwise.</summary>
    Auto
    Filled
    Tonal
    Outlined
    Text
End Enum

Friend Module M3Native
    <StructLayout(LayoutKind.Sequential)>
    Friend Structure RECT
        Public Left, Top, Right, Bottom As Integer
        Public Function ToRectangle() As Rectangle
            Return Rectangle.FromLTRB(Left, Top, Right, Bottom)
        End Function
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure PAINTSTRUCT
        Public hdc As IntPtr
        Public fErase As Integer
        Public rcPaint As RECT
        Public fRestore As Integer
        Public fIncUpdate As Integer
        <MarshalAs(UnmanagedType.ByValArray, SizeConst:=32)>
        Public rgbReserved As Byte()
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure COMBOBOXINFO
        Public cbSize As Integer
        Public rcItem As RECT
        Public rcButton As RECT
        Public stateButton As Integer
        Public hwndCombo As IntPtr
        Public hwndItem As IntPtr
        Public hwndList As IntPtr
    End Structure

    <DllImport("user32.dll")>
    Friend Function BeginPaint(hWnd As IntPtr, ByRef ps As PAINTSTRUCT) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function EndPaint(hWnd As IntPtr, ByRef ps As PAINTSTRUCT) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function GetComboBoxInfo(hWnd As IntPtr, ByRef info As COMBOBOXINFO) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, ByRef lParam As RECT) As IntPtr
    End Function

    <DllImport("user32.dll", EntryPoint:="SendMessage")>
    Friend Function SendMessagePtr(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function GetWindowRect(hWnd As IntPtr, ByRef r As RECT) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function InvalidateRect(hWnd As IntPtr, lpRect As IntPtr, bErase As Boolean) As Boolean
    End Function

    <DllImport("uxtheme.dll", CharSet:=CharSet.Unicode)>
    Friend Function SetWindowTheme(hwnd As IntPtr, appName As String, idList As String) As Integer
    End Function

    Friend Const WM_PAINT As Integer = &HF
    Friend Const WM_PRINTCLIENT As Integer = &H318
    Friend Const WM_ERASEBKGND As Integer = &H14

    ''' <summary>
    ''' Handles WM_PAINT of a native control completely: BeginPaint, double buffer, the
    ''' painter, EndPaint (the native drawing is skipped; input stays native).
    ''' </summary>
    Friend Sub PaintNative(c As Control, painter As Action(Of Graphics))
        Dim ps As New PAINTSTRUCT()
        Dim hdc As IntPtr = BeginPaint(c.Handle, ps)
        Try
            Using g As Graphics = Graphics.FromHdc(hdc)
                Dim rc As Rectangle = c.ClientRectangle
                If rc.Width > 0 AndAlso rc.Height > 0 Then
                    Using buf As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(g, rc)
                        painter(buf.Graphics)
                        buf.Render(g)
                    End Using
                End If
            End Using
        Finally
            EndPaint(c.Handle, ps)
        End Try
    End Sub
End Module

' ======================================================================= Button
''' <summary>M3 button: filled / tonal / outlined / text, pill shaped, with ripple.</summary>
Public Class M3Button
    Inherits Button

    Private ReadOnly hover As M3Value
    Private ReadOnly press As M3Value
    Private ReadOnly focusV As M3Value
    Private ReadOnly ripples As M3Ripples
    Private _style As M3ButtonStyle = M3ButtonStyle.Auto
    Private _icon As String = ""
    Private isDefaultButton As Boolean

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.SupportsTransparentBackColor, True)
        hover = New M3Value(Sub() Invalidate(), 150)
        press = New M3Value(Sub() Invalidate(), 110)
        focusV = New M3Value(Sub() Invalidate(), 150)
        ripples = New M3Ripples(Me)
    End Sub

    <DefaultValue(GetType(M3ButtonStyle), "Auto")>
    Public Property Style As M3ButtonStyle
        Get
            Return _style
        End Get
        Set(value As M3ButtonStyle)
            _style = value
            Invalidate()
        End Set
    End Property

    ''' <summary>Material Symbol shown before the text (see M3IconData), or "".</summary>
    <DefaultValue("")>
    Public Property IconName As String
        Get
            Return _icon
        End Get
        Set(value As String)
            _icon = If(value, "")
            Invalidate()
        End Set
    End Property

    Public Overrides Sub NotifyDefault(value As Boolean)
        MyBase.NotifyDefault(value)
        isDefaultButton = value
        Invalidate()
    End Sub

    Private Function ResolvedStyle() As M3ButtonStyle
        If _style <> M3ButtonStyle.Auto Then Return _style
        Dim f As Form = FindForm()
        If isDefaultButton OrElse (f IsNot Nothing AndAlso f.AcceptButton Is Me) Then Return M3ButtonStyle.Filled
        Return M3ButtonStyle.Tonal
    End Function

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        hover.MoveTo(0)
        press.MoveTo(0)
        ripples.Release()
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button = MouseButtons.Left Then
            press.MoveTo(1)
            ripples.Press(e.X, e.Y, ClientRectangle)
        End If
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        press.MoveTo(0)
        ripples.Release()
    End Sub

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)
        If e.KeyCode = Keys.Space Then
            press.MoveTo(1)
            ripples.Press(Width / 2.0F, Height / 2.0F, ClientRectangle)
        End If
    End Sub

    Protected Overrides Sub OnKeyUp(e As KeyEventArgs)
        MyBase.OnKeyUp(e)
        press.MoveTo(0)
        ripples.Release()
    End Sub

    Protected Overrides Sub OnGotFocus(e As EventArgs)
        MyBase.OnGotFocus(e)
        focusV.MoveTo(1)
    End Sub

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)
        focusV.MoveTo(0)
    End Sub

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        MyBase.OnEnabledChanged(e)
        If Not Enabled Then hover.Jump(0) : press.Jump(0)
        Invalidate()
    End Sub

    Protected Overrides Sub OnTextChanged(e As EventArgs)
        MyBase.OnTextChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim sk As M3Skin = M3Theme.Current
            Dim r As New RectangleF(1, 1, Width - 2, Height - 2)
            Dim radius As Single = If(sk.PillButtons AndAlso r.Height <= 48 * s, r.Height / 2, Math.Max(sk.ControlRadius, 8) * s * If(sk.PillButtons, 1.6F, 1.0F))

            Dim st As M3ButtonStyle = ResolvedStyle()
            Dim container As Color = Color.Empty
            Dim content As Color
            Dim border As Color = Color.Empty
            Select Case st
                Case M3ButtonStyle.Filled
                    container = M3Theme.C(M3Role.Primary)
                    content = M3Theme.C(M3Role.OnPrimary)
                Case M3ButtonStyle.Tonal
                    container = M3Theme.C(M3Role.SecondaryContainer)
                    content = M3Theme.C(M3Role.OnSecondaryContainer)
                Case M3ButtonStyle.Outlined
                    content = M3Theme.C(M3Role.Primary)
                    border = M3Theme.C(M3Role.Outline)
                Case Else
                    content = M3Theme.C(M3Role.Primary)
            End Select
            If Not Enabled Then
                Dim onS As Color = M3Theme.C(M3Role.OnSurface)
                If Not container.IsEmpty Then container = M3Gfx.Over(bg, onS, 0.12F)
                If Not border.IsEmpty Then border = M3Gfx.Over(bg, onS, 0.12F)
                content = M3Gfx.Over(If(container.IsEmpty, bg, container), onS, 0.38F)
            End If

            ' soft shadow of the filled button when hovered (elevation 1)
            If st = M3ButtonStyle.Filled AndAlso Enabled AndAlso hover.Value > 0 Then
                M3Gfx.FillRound(rt, New RectangleF(r.X, r.Y + 1.5F * s, r.Width, r.Height - 0.5F * s), radius, Color.Black, 0.1F * hover.Value)
            End If
            If Not container.IsEmpty Then M3Gfx.FillRound(rt, r, radius, container)
            If Not border.IsEmpty Then M3Gfx.StrokeRound(rt, r, radius, border, s)

            If Enabled Then
                ' state layer + ripple
                Dim layerA As Single = 0.08F * hover.Value + 0.1F * press.Value + 0.1F * focusV.Value
                M3Gfx.FillRound(rt, r, radius, content, layerA)
                If ripples.Active Then
                    ripples.Draw(rt, content, 0.16F, r, radius)
                End If
                ' keyboard focus ring
                If Focused AndAlso ShowFocusCues Then
                    M3Gfx.StrokeRound(rt, New RectangleF(0, 0, Width, Height), radius + 1, M3Theme.C(M3Role.Secondary), 1.5F * s, focusV.Value)
                End If
            End If

            ' content: icon and text
            Dim txt As String = M3Gfx.StripMnemonic(Text)
            Dim hasIcon As Boolean = M3Gfx.HasIcon(_icon)
            If hasIcon AndAlso (txt = "..." OrElse txt = "") Then txt = ""
            Dim iconSz As Single = Math.Min(18 * s, r.Height - 6 * s)
            Dim gap As Single = If(hasIcon AndAlso txt <> "", 6 * s, 0)
            Dim tw As Single = If(txt = "", 0, M3Gfx.Measure(txt, Font, Me, FontWeight.SemiBold).Width)
            Dim total As Single = If(hasIcon, iconSz, 0) + gap + tw
            Dim x As Single = r.X + Math.Max(4 * s, (r.Width - total) / 2)
            ' small "pressed" squeeze of the content
            Dim sq As Single = 1.0F - 0.03F * press.Value
            If hasIcon Then
                M3Gfx.Icon(rt, _icon, x, r.Y + (r.Height - iconSz) / 2, iconSz, content, 1, 0, sq)
                x += iconSz + gap
            End If
            If txt <> "" Then
                Dim tr As New RectangleF(x, r.Y, r.Right - x - 2 * s, r.Height)
                ' tall buttons with long texts: several lines
                Dim multi As Boolean = Not hasIcon AndAlso r.Height > M3Gfx.FontPx(Font, Me) * 2.6F AndAlso tw > r.Width - 16 * s
                If Not hasIcon Then tr = New RectangleF(r.X + If(multi, 10, 4) * s, r.Y + If(multi, 4, 0) * s, r.Width - If(multi, 20, 8) * s, r.Height - If(multi, 8, 0) * s)
                M3Gfx.Text(rt, txt, Font, Me, tr, content, If(hasIcon, M3Align.Near, M3Align.Center), M3Align.Center,
                           multi, FontWeight.SemiBold)
            End If
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class

' ======================================================================= CheckBox
''' <summary>M3 check box: rounded box that fills and draws its check mark.</summary>
Public Class M3CheckBox
    Inherits CheckBox

    Private ReadOnly hover As M3Value
    Private ReadOnly press As M3Value
    Private ReadOnly check As M3Value

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.SupportsTransparentBackColor, True)
        hover = New M3Value(Sub() Invalidate(), 140)
        press = New M3Value(Sub() Invalidate(), 100)
        check = New M3Value(Sub() Invalidate(), 220)
    End Sub

    Private Function BoxSize() As Single
        Dim s As Single = M3Gfx.Scale(Me)
        Return Math.Max(10 * s, Math.Min(16 * s, Height - 2 * s))
    End Function

    Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
        Dim s As Single = M3Gfx.Scale(Me)
        Dim t As SizeF = M3Gfx.Measure(M3Gfx.StripMnemonic(Text), Font, Me)
        Return New Size(CInt(Math.Ceiling(2 * s + 16 * s + 6 * s + t.Width + 2 * s)),
                        CInt(Math.Ceiling(Math.Max(17 * s, t.Height + 3 * s))))
    End Function

    Protected Overrides Sub OnCheckStateChanged(e As EventArgs)
        MyBase.OnCheckStateChanged(e)
        check.MoveTo(If(CheckState = CheckState.Unchecked, 0.0F, 1.0F))
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        check.Jump(If(CheckState = CheckState.Unchecked, 0.0F, 1.0F))
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        hover.MoveTo(0)
        press.MoveTo(0)
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button = MouseButtons.Left Then press.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        press.MoveTo(0)
    End Sub

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        MyBase.OnEnabledChanged(e)
        Invalidate()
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
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim box As Single = BoxSize()
            Dim right As Boolean = (CheckAlign = ContentAlignment.MiddleRight OrElse CheckAlign = ContentAlignment.TopRight OrElse
                                    CheckAlign = ContentAlignment.BottomRight)
            Dim bx As Single = If(right, Width - box - 2 * s, 2 * s)
            Dim by As Single = (Height - box) / 2
            Dim onS As Color = M3Theme.C(M3Role.OnSurface)
            Dim prim As Color = If(Enabled, M3Theme.C(M3Role.Primary), M3Gfx.Over(bg, onS, 0.38F))
            Dim p As Single = check.Value

            ' the box shrinks a little while pressed
            Dim k As Single = 1.0F - 0.12F * press.Value
            Dim bs As Single = box * k
            Dim br As New RectangleF(bx + (box - bs) / 2, by + (box - bs) / 2, bs, bs)
            Dim rad As Single = 3 * s

            Dim unchecked As Color = If(Enabled, M3Gfx.Blend(M3Theme.C(M3Role.OnSurfaceVariant), onS, hover.Value), M3Gfx.Over(bg, onS, 0.38F))
            If p < 1 Then
                M3Gfx.FillRound(rt, br, rad, onS, 0.08F * hover.Value * (1 - p))
                M3Gfx.StrokeRound(rt, br, rad, unchecked, 2 * s, 1 - p)
            End If
            If p > 0 Then
                M3Gfx.FillRound(rt, br, rad, prim, p)
                If Enabled Then M3Gfx.FillRound(rt, br, rad, M3Theme.C(M3Role.OnPrimary), 0.1F * hover.Value * p)
                Dim mark As Color = If(Enabled, M3Theme.C(M3Role.OnPrimary), bg)
                If CheckState = CheckState.Indeterminate Then
                    M3Gfx.Line(rt, br.X + bs * 0.25F, br.Y + bs / 2, br.X + bs * (0.25F + 0.5F * p), br.Y + bs / 2, mark, 2 * s)
                Else
                    DrawCheck(rt, br, p, mark, 2 * s)
                End If
            End If
            If Focused AndAlso ShowFocusCues Then
                M3Gfx.StrokeRound(rt, New RectangleF(bx - 1.5F * s, by - 1.5F * s, box + 3 * s, box + 3 * s), rad + 2 * s,
                                  M3Theme.C(M3Role.Secondary), 1.5F * s)
            End If

            ' text
            Dim tx As Single = If(right, 0, bx + box + 6 * s)
            Dim tr As New RectangleF(tx, 0, If(right, bx - 6 * s, Width - tx), Height)
            Dim lineH As Single = M3Gfx.FontPx(Font, Me) * 1.45F
            Dim col As Color = If(Enabled, onS, M3Gfx.Over(bg, onS, 0.38F))
            M3Gfx.Text(rt, M3Gfx.StripMnemonic(Text), Font, Me, tr, col, If(right, M3Align.Far, M3Align.Near), M3Align.Center,
                       Height > lineH * 1.5F)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    ''' <summary>Check mark drawn up to <paramref name="p"/> (0..1) of its length.</summary>
    Friend Shared Sub DrawCheck(rt As ID2D1RenderTarget, br As RectangleF, p As Single, c As Color, w As Single)
        Dim a As New PointF(br.X + br.Width * 0.24F, br.Y + br.Height * 0.52F)
        Dim b As New PointF(br.X + br.Width * 0.43F, br.Y + br.Height * 0.7F)
        Dim d As New PointF(br.X + br.Width * 0.77F, br.Y + br.Height * 0.32F)
        Dim l1 As Single = Dist(a, b), l2 As Single = Dist(b, d)
        Dim len As Single = (l1 + l2) * Math.Max(0, Math.Min(1, p))
        If len <= 0.01F Then Exit Sub
        If len <= l1 Then
            M3Gfx.Polyline(rt, {a, Lerp(a, b, len / l1)}, c, w)
        Else
            M3Gfx.Polyline(rt, {a, b, Lerp(b, d, (len - l1) / l2)}, c, w)
        End If
    End Sub

    Private Shared Function Dist(a As PointF, b As PointF) As Single
        Return CSng(Math.Sqrt((a.X - b.X) ^ 2 + (a.Y - b.Y) ^ 2))
    End Function

    Private Shared Function Lerp(a As PointF, b As PointF, t As Single) As PointF
        Return New PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)
    End Function

End Class

' ======================================================================= RadioButton
''' <summary>M3 radio button: ring with an inner dot that grows when selected.</summary>
Public Class M3RadioButton
    Inherits RadioButton

    Private ReadOnly hover As M3Value
    Private ReadOnly press As M3Value
    Private ReadOnly check As M3Value

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.SupportsTransparentBackColor, True)
        hover = New M3Value(Sub() Invalidate(), 140)
        press = New M3Value(Sub() Invalidate(), 100)
        check = New M3Value(Sub() Invalidate(), 220)
    End Sub

    Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
        Dim s As Single = M3Gfx.Scale(Me)
        Dim t As SizeF = M3Gfx.Measure(M3Gfx.StripMnemonic(Text), Font, Me)
        Return New Size(CInt(Math.Ceiling(2 * s + 16 * s + 6 * s + t.Width + 2 * s)),
                        CInt(Math.Ceiling(Math.Max(17 * s, t.Height + 3 * s))))
    End Function

    Protected Overrides Sub OnCheckedChanged(e As EventArgs)
        MyBase.OnCheckedChanged(e)
        check.MoveTo(If(Checked, 1.0F, 0.0F))
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        check.Jump(If(Checked, 1.0F, 0.0F))
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        hover.MoveTo(0)
        press.MoveTo(0)
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button = MouseButtons.Left Then press.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        press.MoveTo(0)
    End Sub

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        MyBase.OnEnabledChanged(e)
        Invalidate()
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
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim box As Single = Math.Max(10 * s, Math.Min(16 * s, Height - 2 * s))
            Dim cx As Single = 2 * s + box / 2
            Dim cy As Single = Height / 2.0F
            Dim onS As Color = M3Theme.C(M3Role.OnSurface)
            Dim p As Single = check.Value
            Dim ring As Color = M3Gfx.Blend(M3Gfx.Blend(M3Theme.C(M3Role.OnSurfaceVariant), onS, hover.Value), M3Theme.C(M3Role.Primary), p)
            If Not Enabled Then ring = M3Gfx.Over(bg, onS, 0.38F)
            Dim k As Single = 1.0F - 0.1F * press.Value
            Dim rOuter As Single = box / 2 * k

            M3Gfx.FillCircle(rt, cx, cy, rOuter, onS, 0.08F * hover.Value)
            M3Gfx.StrokeCircle(rt, cx, cy, rOuter - s, ring, 2 * s)
            If p > 0 Then M3Gfx.FillCircle(rt, cx, cy, (rOuter - 4 * s) * p, ring)
            If Focused AndAlso ShowFocusCues Then
                M3Gfx.StrokeCircle(rt, cx, cy, box / 2 + 1.5F * s, M3Theme.C(M3Role.Secondary), 1.5F * s)
            End If

            Dim tx As Single = 2 * s + box + 6 * s
            Dim lineH As Single = M3Gfx.FontPx(Font, Me) * 1.45F
            Dim col As Color = If(Enabled, onS, M3Gfx.Over(bg, onS, 0.38F))
            M3Gfx.Text(rt, M3Gfx.StripMnemonic(Text), Font, Me, New RectangleF(tx, 0, Width - tx, Height), col,
                       M3Align.Near, M3Align.Center, Height > lineH * 1.5F)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class

' ======================================================================= ProgressBar
''' <summary>Linear progress bar in the standard look: one rounded track with the filled part inside it, smooth value.</summary>
Public Class M3ProgressBar
    Inherits ProgressBar

    Private ReadOnly shown As M3Value
    Private tickerOn As Boolean
    Private ReadOnly ticker As Func(Of Boolean)

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.SupportsTransparentBackColor, True)
        shown = New M3Value(Sub() Invalidate(), 380)
        ticker = Function()
                     If IsDisposed OrElse Not Visible OrElse Not Running() OrElse Not M3Anim.Enabled Then
                         tickerOn = False
                         Invalidate()
                         Return False
                     End If
                     Invalidate()
                     Return True
                 End Function
    End Sub

    Private Function Fraction() As Single
        If Maximum <= Minimum Then Return 0
        Return CSng((Value - Minimum) / (Maximum - Minimum))
    End Function

    ''' <summary>Only the marquee needs a continuous repaint; value changes animate through <see cref="shown"/>.</summary>
    Private Function Running() As Boolean
        Return Style = ProgressBarStyle.Marquee
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim f As Single = Fraction()
        If Math.Abs(shown.Target - f) > 0.0001F Then
            If f < shown.Value - 0.2F Then shown.Jump(f) Else shown.MoveTo(f)
        End If
        If Running() AndAlso Not tickerOn AndAlso M3Anim.Enabled AndAlso Visible Then
            tickerOn = True
            M3Anim.AddTicker(ticker)
        End If

        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim th As Single = Math.Max(4 * s, Math.Min(Height - 2, 8 * s))
            Dim y As Single = (Height - th) / 2
            Dim w As Single = Width - 2
            Dim prim As Color = M3Theme.C(M3Role.Primary)
            Dim track As Color = M3Theme.C(M3Role.SecondaryContainer)
            Dim t As Double = M3Anim.Now

            If Style = ProgressBarStyle.Marquee Then
                M3Gfx.FillRound(rt, New RectangleF(1, y, w, th), th / 2, track)
                Dim ph As Double = (t Mod 1600) / 1600.0
                Dim segW As Single = w * 0.35F
                Dim x0 As Single = CSng(-segW + (w + segW) * M3Anim.EaseInOut(ph))
                M3Gfx.FillRectInRound(rt, New RectangleF(1 + x0, y, segW, th), New RectangleF(1, y, w, th), th / 2, prim)
                Exit Sub
            End If

            ' standard bar: one continuous rounded track, the filled part drawn inside it
            Dim tr As New RectangleF(1, y, w, th)
            M3Gfx.FillRound(rt, tr, th / 2, track)
            Dim aw As Single = w * Math.Max(0, Math.Min(1, shown.Value))
            If aw > 0.5F Then M3Gfx.FillRectInRound(rt, New RectangleF(1, y, aw, th), tr, th / 2, prim)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class

' ======================================================================= GroupBox
''' <summary>M3 card: rounded tonal surface, its title in a small pill on the top edge.</summary>
Public Class M3GroupBox
    Inherits GroupBox

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.SupportsTransparentBackColor, True)
    End Sub

    Protected Overrides Sub OnTextChanged(e As EventArgs)
        MyBase.OnTextChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            rt.Clear(M3Gfx.C4(M3Theme.BackOf(Me)))
            Dim title As String = M3Gfx.StripMnemonic(Text)
            Dim th As Single = 0
            Dim tw As Single = 0
            If title <> "" Then
                Dim sz As SizeF = M3Gfx.Measure(title, Font, Me, FontWeight.SemiBold)
                th = sz.Height + 2 * s
                tw = sz.Width
            End If
            Dim top As Single = If(title = "", 0.5F, CSng(Math.Floor(th / 2)))
            Dim card As New RectangleF(0.5F, top, Width - 1, Height - top - 0.5F)
            Dim rad As Single = M3Theme.Current.CornerRadius * s
            M3Gfx.FillRound(rt, card, rad, BackColor)
            M3Gfx.StrokeRound(rt, card, rad, M3Theme.C(M3Role.OutlineVariant), s)
            M3Theme.PaintDecorations(rt, Me)
            If title <> "" Then
                Dim chip As New RectangleF(Math.Max(8 * s, rad * 0.75F), 0, tw + 14 * s, th)
                If chip.Right > Width - 4 Then chip.Width = Math.Max(0, Width - 4 - chip.X)
                M3Gfx.FillRound(rt, chip, th / 2, M3Theme.C(M3Role.SecondaryContainer))
                M3Gfx.Text(rt, title, Font, Me, chip, M3Theme.C(M3Role.OnSecondaryContainer), M3Align.Center, M3Align.Center,
                           False, FontWeight.SemiBold, If(Enabled, 1.0F, 0.5F))
            End If
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class

' ======================================================================= Label
''' <summary>Label drawn with DirectWrite (ClearType, compact line spacing, ellipsis when it does not fit).</summary>
Public Class M3Label
    Inherits Label

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or ControlStyles.SupportsTransparentBackColor, True)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        If Image IsNot Nothing OrElse BackColor.A < 255 Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            rt.Clear(M3Gfx.C4(BackColor))
            Dim r As Rectangle = ClientRectangle
            r = New Rectangle(r.X + Padding.Left, r.Y + Padding.Top, r.Width - Padding.Horizontal, r.Height - Padding.Vertical)
            Dim h As M3Align = M3Align.Near, v As M3Align = M3Align.Near
            Select Case TextAlign
                Case ContentAlignment.TopCenter, ContentAlignment.MiddleCenter, ContentAlignment.BottomCenter : h = M3Align.Center
                Case ContentAlignment.TopRight, ContentAlignment.MiddleRight, ContentAlignment.BottomRight : h = M3Align.Far
            End Select
            Select Case TextAlign
                Case ContentAlignment.MiddleLeft, ContentAlignment.MiddleCenter, ContentAlignment.MiddleRight : v = M3Align.Center
                Case ContentAlignment.BottomLeft, ContentAlignment.BottomCenter, ContentAlignment.BottomRight : v = M3Align.Far
            End Select
            Dim txt As String = If(UseMnemonic, M3Gfx.StripMnemonic(Text), Text)
            Dim col As Color = If(Enabled, ForeColor, M3Gfx.Blend(BackColor, ForeColor, 0.38F))
            M3Gfx.Text(rt, txt, Font, Me, New RectangleF(r.X, r.Y, r.Width + 1, r.Height + 1), col, h, v, Not AutoSize)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class

' ======================================================================= Panel
''' <summary>Panel that paints the skin background and the decorations of its fields.</summary>
Public Class M3Panel
    Inherits Panel

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw, True)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            rt.Clear(M3Gfx.C4(If(BackColor.A = 255, BackColor, M3Theme.BackOf(Me))))
            M3Theme.PaintDecorations(rt, Me)
        Finally
            M3Gfx.EndDraw()
        End Try
        MyBase.OnPaint(e)
    End Sub

End Class

' ======================================================================= ComboBox
''' <summary>M3 outlined drop-down (DropDownList style) with an animated chevron and rounded list.</summary>
Public Class M3ComboBox
    Inherits ComboBox

    Private ReadOnly hover As M3Value
    Private ReadOnly focusV As M3Value
    Private ReadOnly openV As M3Value

    Public Sub New()
        hover = New M3Value(Sub() Invalidate(), 130)
        focusV = New M3Value(Sub() Invalidate(), 150)
        openV = New M3Value(Sub() Invalidate(), 200)
        DrawMode = DrawMode.OwnerDrawVariable
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        If m.Msg = WM_PAINT AndAlso DropDownStyle = ComboBoxStyle.DropDownList Then
            PaintNative(Me, AddressOf PaintField)
            Exit Sub
        End If
        MyBase.WndProc(m)
    End Sub

    Private Sub PaintField(g As Graphics)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(g, ClientRectangle)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim r As New RectangleF(0, 0, Width, Height)
            Dim rad As Single = M3Theme.Current.ControlRadius * s
            Dim onS As Color = M3Theme.C(M3Role.OnSurface)
            Dim f As Single = Math.Max(focusV.Value, openV.Value)
            Dim border As Color = M3Gfx.Blend(M3Gfx.Blend(M3Theme.C(M3Role.Outline), onS, hover.Value), M3Theme.C(M3Role.Primary), f)
            If Not Enabled Then border = M3Gfx.Over(bg, onS, 0.12F)
            M3Gfx.FillRound(rt, r, rad, onS, 0.04F * hover.Value)
            M3Gfx.StrokeRound(rt, r, rad, border, (1 + f) * s)

            Dim iconSz As Single = Math.Min(18 * s, Height - 4 * s)
            Dim ix As Single = Width - iconSz - 6 * s
            Dim col As Color = If(Enabled, onS, M3Gfx.Over(bg, onS, 0.38F))
            M3Gfx.Icon(rt, "expand_more", ix, (Height - iconSz) / 2, iconSz,
                       If(Enabled, M3Gfx.Blend(M3Theme.C(M3Role.OnSurfaceVariant), M3Theme.C(M3Role.Primary), f), col),
                       1, 180 * openV.Value)
            Dim txt As String = If(SelectedIndex >= 0, GetItemText(SelectedItem), Text)
            M3Gfx.Text(rt, txt, Font, Me, New RectangleF(8 * s, 0, ix - 10 * s, Height), col, M3Align.Near, M3Align.Center)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Protected Overrides Sub OnMeasureItem(e As MeasureItemEventArgs)
        MyBase.OnMeasureItem(e)
        e.ItemHeight = CInt(Math.Max(ItemHeight, Font.Height + 10 * M3Gfx.Scale(Me)))
    End Sub

    Protected Overrides Sub OnDrawItem(e As DrawItemEventArgs)
        If (e.State And DrawItemState.ComboBoxEdit) <> 0 Then
            Invalidate()
            Exit Sub
        End If
        If e.Index < 0 Then Exit Sub
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, e.Bounds)
        If rt Is Nothing Then
            e.DrawBackground()
            TextRenderer.DrawText(e.Graphics, GetItemText(Items(e.Index)), Font, e.Bounds, e.ForeColor, TextFormatFlags.VerticalCenter)
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.C(M3Role.SurfaceContainer)
            rt.Clear(M3Gfx.C4(bg))
            Dim sel As Boolean = (e.State And DrawItemState.Selected) <> 0
            Dim r As New RectangleF(e.Bounds.X + 3 * s, e.Bounds.Y + 1 * s, e.Bounds.Width - 6 * s, e.Bounds.Height - 2 * s)
            If sel Then M3Gfx.FillRound(rt, r, 6 * s, M3Theme.C(M3Role.SecondaryContainer))
            Dim col As Color = If(sel, M3Theme.C(M3Role.OnSecondaryContainer), M3Theme.C(M3Role.OnSurface))
            M3Gfx.Text(rt, GetItemText(Items(e.Index)), Font, Me,
                       New RectangleF(r.X + 8 * s, r.Y, r.Width - 10 * s, r.Height), col, M3Align.Near, M3Align.Center)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Protected Overrides Sub OnDropDown(e As EventArgs)
        MyBase.OnDropDown(e)
        openV.MoveTo(1)
        Try
            Dim info As New COMBOBOXINFO()
            info.cbSize = Marshal.SizeOf(GetType(COMBOBOXINFO))
            If GetComboBoxInfo(Handle, info) AndAlso info.hwndList <> IntPtr.Zero Then
                M3Theme.ApplyPopupChrome(info.hwndList)
                SetWindowTheme(info.hwndList, If(M3Theme.Current.IsDark, "DarkMode_Explorer", "Explorer"), Nothing)
            End If
        Catch
        End Try
    End Sub

    Protected Overrides Sub OnDropDownClosed(e As EventArgs)
        MyBase.OnDropDownClosed(e)
        openV.MoveTo(0)
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        hover.MoveTo(0)
    End Sub

    Protected Overrides Sub OnGotFocus(e As EventArgs)
        MyBase.OnGotFocus(e)
        focusV.MoveTo(1)
    End Sub

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)
        focusV.MoveTo(0)
    End Sub

    Protected Overrides Sub OnSelectedIndexChanged(e As EventArgs)
        MyBase.OnSelectedIndexChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        MyBase.OnEnabledChanged(e)
        Invalidate()
    End Sub

End Class

' ======================================================================= TrackBar
''' <summary>M3 slider: active / inactive track, tick dots and a round handle with a halo.</summary>
Public Class M3TrackBar
    Inherits TrackBar

    Private ReadOnly hover As M3Value
    Private ReadOnly press As M3Value
    Private Const TBM_GETTHUMBRECT As Integer = &H419
    Private Const TBM_GETCHANNELRECT As Integer = &H41A

    Public Sub New()
        hover = New M3Value(Sub() Invalidate(), 140)
        press = New M3Value(Sub() Invalidate(), 110)
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        If m.Msg = WM_PAINT Then
            PaintNative(Me, AddressOf PaintSlider)
            Exit Sub
        End If
        MyBase.WndProc(m)
    End Sub

    Private Sub PaintSlider(g As Graphics)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(g, ClientRectangle)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim bg As Color = M3Theme.BackOf(Me)
            rt.Clear(M3Gfx.C4(bg))
            Dim ch As New RECT(), th As New RECT()
            SendMessage(Handle, TBM_GETCHANNELRECT, IntPtr.Zero, ch)
            SendMessage(Handle, TBM_GETTHUMBRECT, IntPtr.Zero, th)
            Dim thumb As Rectangle = th.ToRectangle()
            Dim chan As Rectangle = ch.ToRectangle()
            Dim horiz As Boolean = (Me.Orientation = System.Windows.Forms.Orientation.Horizontal)
            ' for vertical bars the channel rect comes with x/y swapped
            If Not horiz Then chan = New Rectangle(chan.Top, chan.Left, chan.Height, chan.Width)

            Dim prim As Color = If(Enabled, M3Theme.C(M3Role.Primary), M3Gfx.Over(bg, M3Theme.C(M3Role.OnSurface), 0.38F))
            Dim track As Color = If(Enabled, M3Theme.C(M3Role.SecondaryContainer), M3Gfx.Over(bg, M3Theme.C(M3Role.OnSurface), 0.12F))
            Dim tk As Single = 4 * s
            Dim hr As Single = 8 * s * (1 + 0.1F * press.Value)
            Dim gap As Single = 3 * s
            Dim tcx As Single = thumb.Left + thumb.Width / 2.0F
            Dim tcy As Single = thumb.Top + thumb.Height / 2.0F

            If horiz Then
                Dim a As Single = chan.Left + thumb.Width / 2.0F, b As Single = chan.Right - thumb.Width / 2.0F
                If tcx - hr - gap > a Then M3Gfx.FillRound(rt, New RectangleF(a, tcy - tk / 2, tcx - hr - gap - a, tk), tk / 2, prim)
                If b > tcx + hr + gap Then M3Gfx.FillRound(rt, New RectangleF(tcx + hr + gap, tcy - tk / 2, b - tcx - hr - gap, tk), tk / 2, track)
                DrawTicks(rt, a, b, tcy, tcx, True, s)
            Else
                Dim a As Single = chan.Top + thumb.Height / 2.0F, b As Single = chan.Bottom - thumb.Height / 2.0F
                If tcy - hr - gap > a Then M3Gfx.FillRound(rt, New RectangleF(tcx - tk / 2, a, tk, tcy - hr - gap - a), tk / 2, track)
                If b > tcy + hr + gap Then M3Gfx.FillRound(rt, New RectangleF(tcx - tk / 2, tcy + hr + gap, tk, b - tcy - hr - gap), tk / 2, prim)
                DrawTicks(rt, a, b, tcx, tcy, False, s)
            End If

            Dim halo As Single = Math.Max(hover.Value * 0.08F, If(Focused, 0.12F, 0)) + press.Value * 0.06F
            M3Gfx.FillCircle(rt, tcx, tcy, hr * 1.9F, prim, halo)
            M3Gfx.FillCircle(rt, tcx, tcy, hr, prim)
            M3Gfx.FillCircle(rt, tcx, tcy, hr * 0.35F, M3Theme.C(M3Role.OnPrimary), 0.9F * press.Value)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Private Sub DrawTicks(rt As ID2D1RenderTarget, a As Single, b As Single, cross As Single, thumbPos As Single, horiz As Boolean, s As Single)
        If TickStyle = TickStyle.None OrElse TickFrequency <= 0 OrElse Maximum <= Minimum Then Exit Sub
        Dim n As Integer = (Maximum - Minimum) \ TickFrequency
        If n > 200 Then Exit Sub
        Dim offs As Single = 9 * s
        For i As Integer = 0 To n
            Dim v As Integer = Minimum + i * TickFrequency
            Dim p As Single = a + (b - a) * (v - Minimum) / CSng(Maximum - Minimum)
            Dim c As Color = M3Theme.C(M3Role.OnSurfaceVariant)
            For Each side As Integer In {If(TickStyle = TickStyle.TopLeft OrElse TickStyle = TickStyle.Both, -1, 0),
                                         If(TickStyle = TickStyle.BottomRight OrElse TickStyle = TickStyle.Both, 1, 0)}
                If side = 0 Then Continue For
                If horiz Then
                    M3Gfx.FillCircle(rt, p, cross + side * offs, 1.3F * s, c, 0.7F)
                Else
                    M3Gfx.FillCircle(rt, cross + side * offs, p, 1.3F * s, c, 0.7F)
                End If
            Next
        Next
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        hover.MoveTo(0)
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        press.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        press.MoveTo(0)
    End Sub

    Protected Overrides Sub OnGotFocus(e As EventArgs)
        MyBase.OnGotFocus(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)
        Invalidate()
    End Sub

End Class

' ======================================================================= ListView
''' <summary>
''' Details list drawn with Direct2D: tonal header, roomy rows, rounded hover and
''' selection pills, a ripple on click, progress bars in one column and a hint when empty.
''' </summary>
Public Class M3ListView
    Inherits ListView

    Private hotItem As ListViewItem
    Private prevItem As ListViewItem
    Private ReadOnly hotV As M3Value
    Private ReadOnly prevV As M3Value
    Private rippleItem As ListViewItem
    Private ReadOnly ripples As M3Ripples
    Private rowImages As ImageList

    ''' <summary>Column that shows a progress bar (-1 = none).</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property ProgressColumn As Integer = -1

    ''' <summary>Progress 0..100 of a row, or -1 when there is none.</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property ProgressOf As Func(Of ListViewItem, Integer)

    ''' <summary>Column that shows the number of each row (-1 = none).</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property NumberColumn As Integer = -1

    ''' <summary>Number shown in <see cref="NumberColumn"/> for a row (Nothing: its position, 1, 2, 3...).</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property NumberOf As Func(Of ListViewItem, Integer)

    Private Function RowNumber(it As ListViewItem) As Integer
        If NumberOf IsNot Nothing Then Return NumberOf(it)
        Return it.Index + 1
    End Function

    Private intSortColumn As Integer = -1
    Private blnSortDescending As Boolean

    ''' <summary>Column the list is sorted by: its header shows an arrow (-1 = none).</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property SortColumn As Integer
        Get
            Return intSortColumn
        End Get
        Set(value As Integer)
            If value = intSortColumn Then Exit Property
            intSortColumn = value
            InvalidateHeader()
        End Set
    End Property

    ''' <summary>True: the arrow points down (descending), False: up (ascending).</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property SortDescending As Boolean
        Get
            Return blnSortDescending
        End Get
        Set(value As Boolean)
            If value = blnSortDescending Then Exit Property
            blnSortDescending = value
            InvalidateHeader()
        End Set
    End Property

    Private Sub InvalidateHeader()
        If Not IsHandleCreated Then Exit Sub
        Dim hh As IntPtr = SendMessagePtr(Handle, &H101F, IntPtr.Zero, IntPtr.Zero) ' LVM_GETHEADER
        If hh <> IntPtr.Zero Then InvalidateRect(hh, IntPtr.Zero, True)
    End Sub

    ''' <summary>Text shown in the middle of the list while it is empty.</summary>
    <DefaultValue("")>
    Public Property EmptyText As String = ""

    <DefaultValue("library_music")>
    Public Property EmptyIcon As String = "library_music"

    Public Sub New()
        OwnerDraw = True
        DoubleBuffered = True
        hotV = New M3Value(Sub() InvalidateItem(hotItem), 140)
        prevV = New M3Value(Sub() InvalidateItem(prevItem), 200)
        ripples = New M3Ripples(Me, Sub() InvalidateItem(rippleItem))
    End Sub

    Private Sub InvalidateItem(it As ListViewItem)
        If it Is Nothing OrElse it.ListView IsNot Me OrElse IsDisposed Then Exit Sub
        Try
            Dim r As Rectangle = it.Bounds
            r.X = 0
            r.Width = ClientSize.Width
            Invalidate(r)
        Catch
        End Try
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        ApplyRowHeight()
    End Sub

    ''' <summary>Taller rows: an image list only for the row height (follows the font).</summary>
    Private Sub ApplyRowHeight()
        If SmallImageList Is Nothing OrElse SmallImageList Is rowImages Then
            Dim h As Integer = CInt(Math.Round(Math.Max(Font.Height + 8, 24 * M3Gfx.Scale(Me))))
            If rowImages Is Nothing OrElse rowImages.ImageSize.Height <> h Then
                rowImages = New ImageList()
                rowImages.ImageSize = New Size(1, Math.Min(256, h))
            End If
            SmallImageList = rowImages
        End If
    End Sub

    Protected Overrides Sub OnFontChanged(e As EventArgs)
        MyBase.OnFontChanged(e)
        ' (never OnHandleCreated again: the ListView would add its columns to the native control a second time)
        If IsHandleCreated AndAlso SmallImageList Is rowImages Then
            rowImages = Nothing
            SmallImageList = Nothing
            ApplyRowHeight()
        End If
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        Dim it As ListViewItem = GetItemAt(e.X, e.Y)
        If it IsNot hotItem Then SetHot(it)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        SetHot(Nothing)
    End Sub

    Private Sub SetHot(it As ListViewItem)
        If hotItem IsNot Nothing Then
            InvalidateItem(prevItem)
            prevItem = hotItem
            prevV.Jump(hotV.Value)
            prevV.MoveTo(0)
        End If
        hotItem = it
        hotV.Jump(0)
        If it IsNot Nothing Then hotV.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        Dim it As ListViewItem = GetItemAt(e.X, e.Y)
        If it IsNot Nothing AndAlso e.Button = MouseButtons.Left Then
            If rippleItem IsNot it Then
                InvalidateItem(rippleItem)
            End If
            rippleItem = it
            Dim r As Rectangle = it.Bounds
            ripples.Press(e.X, e.Y, New RectangleF(0, r.Top, ClientSize.Width, r.Height))
        End If
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        ripples.Release()
    End Sub

    Protected Overrides Sub OnItemSelectionChanged(e As ListViewItemSelectionChangedEventArgs)
        MyBase.OnItemSelectionChanged(e)
        ' the ripple outlives the mouse up when the list grabs the mouse (drag check)
        If Not ripples.Active Then rippleItem = Nothing
    End Sub

    Protected Overrides Sub OnDrawColumnHeader(e As DrawListViewColumnHeaderEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, e.Bounds)
        If rt Is Nothing Then
            e.DrawDefault = True
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            Dim b As Rectangle = e.Bounds
            rt.Clear(M3Gfx.C4(M3Theme.C(M3Role.SurfaceContainer)))
            Dim al As M3Align = M3Align.Near
            If e.Header IsNot Nothing Then
                If e.Header.TextAlign = HorizontalAlignment.Right Then al = M3Align.Far
                If e.Header.TextAlign = HorizontalAlignment.Center Then al = M3Align.Center
            End If
            Dim txt As String = If(e.Header IsNot Nothing, e.Header.Text, "")
            Dim textRc As New RectangleF(b.X + 8 * s, b.Y, b.Width - 14 * s, b.Height)
            If e.ColumnIndex = intSortColumn AndAlso intSortColumn >= 0 Then
                ' sorted by this column: an arrow on the right (up = ascending, down = descending)
                Dim isz As Single = 16 * s
                If textRc.Width > isz + 4 * s Then
                    textRc.Width -= isz + 2 * s
                    M3Gfx.Icon(rt, "expand_more", textRc.Right + 2 * s, b.Y + (b.Height - isz) / 2, isz,
                               M3Theme.C(M3Role.Primary), 1.0F, If(blnSortDescending, 0, 180))
                End If
            End If
            M3Gfx.Text(rt, txt, Font, Me, textRc,
                       M3Theme.C(M3Role.OnSurfaceVariant), al, M3Align.Center, False, FontWeight.SemiBold)
            Dim v As Color = M3Theme.C(M3Role.OutlineVariant)
            M3Gfx.FillRect(rt, New RectangleF(b.Right - s, b.Y + b.Height * 0.25F, s, b.Height * 0.5F), v)
            M3Gfx.FillRect(rt, New RectangleF(b.X, b.Bottom - s, b.Width, s), v)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Protected Overrides Sub OnDrawItem(e As DrawListViewItemEventArgs)
        If View <> View.Details Then
            e.DrawDefault = True
            Exit Sub
        End If
        Dim row As Rectangle = e.Bounds
        Dim vis As Rectangle = Rectangle.Intersect(row, ClientRectangle)
        If vis.Width <= 0 OrElse vis.Height <= 0 Then Exit Sub
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, vis)
        If rt Is Nothing Then
            e.DrawDefault = True
            Exit Sub
        End If
        Try
            Dim s As Single = M3Gfx.Scale(Me)
            rt.Clear(M3Gfx.C4(BackColor))
            Dim it As ListViewItem = e.Item
            Dim sel As Boolean = it.Selected
            ' selection, hover and click wave fill the whole row: a plain band, no rounded corners
            Dim pill As New RectangleF(vis.X, row.Y, vis.Width, row.Height)
            Dim rad As Single = 0
            Dim onS As Color = M3Theme.C(M3Role.OnSurface)

            If sel Then
                M3Gfx.FillRound(rt, pill, rad, If(Focused OrElse HideSelection, M3Theme.C(M3Role.SecondaryContainer),
                                                  M3Gfx.Blend(M3Theme.C(M3Role.SecondaryContainer), BackColor, 0.35F)))
            End If
            Dim h As Single = If(it Is hotItem, hotV.Value, 0) + If(it Is prevItem, prevV.Value, 0)
            If h > 0 Then M3Gfx.FillRound(rt, pill, rad, onS, 0.06F * Math.Min(1, h))
            If it Is rippleItem AndAlso ripples.Active Then
                ripples.Draw(rt, If(sel, M3Theme.C(M3Role.OnSecondaryContainer), onS), 0.12F, pill, rad)
            End If

            ' cells, in display order
            Dim cols As New List(Of ColumnHeader)()
            For Each ch As ColumnHeader In Columns
                cols.Add(ch)
            Next
            cols.Sort(Function(a, b) a.DisplayIndex.CompareTo(b.DisplayIndex))
            Dim x As Single = row.X
            Dim pad As Single = 8 * s
            For Each ch As ColumnHeader In cols
                Dim w As Single = ch.Width
                If w > 0 AndAlso x + w > vis.Left AndAlso x < vis.Right Then
                    Dim cell As New RectangleF(x, row.Y, w, row.Height)
                    Dim sub0 As ListViewItem.ListViewSubItem = If(ch.Index < it.SubItems.Count, it.SubItems(ch.Index), Nothing)
                    Dim prog As Integer = -1
                    If ch.Index = ProgressColumn AndAlso ProgressOf IsNot Nothing Then prog = ProgressOf(it)
                    If prog >= 0 Then
                        DrawProgressCell(rt, cell, prog, s)
                    ElseIf ch.Index = NumberColumn Then
                        M3Gfx.Text(rt, CStr(RowNumber(it)), Font, Me,
                                   New RectangleF(cell.X + pad, cell.Y, cell.Width - 2 * pad, cell.Height),
                                   If(sel, M3Theme.C(M3Role.OnSecondaryContainer), M3Theme.C(M3Role.OnSurfaceVariant)),
                                   M3Align.Far, M3Align.Center)
                    ElseIf sub0 IsNot Nothing Then
                        Dim fc As Color = If(it.UseItemStyleForSubItems, it.ForeColor, sub0.ForeColor)
                        Dim col As Color = M3Theme.MapTextColor(fc, sel)
                        Dim al As M3Align = M3Align.Near
                        If ch.TextAlign = HorizontalAlignment.Right Then al = M3Align.Far
                        If ch.TextAlign = HorizontalAlignment.Center Then al = M3Align.Center
                        M3Gfx.Text(rt, If(ch.Index = 0, it.Text, sub0.Text), Font, Me,
                                   New RectangleF(cell.X + pad, cell.Y, cell.Width - 2 * pad, cell.Height), col, al, M3Align.Center)
                    End If
                End If
                x += w
            Next
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Private Sub DrawProgressCell(rt As ID2D1RenderTarget, cell As RectangleF, prog As Integer, s As Single)
        Dim bh As Single = Math.Max(8 * s, Math.Min(cell.Height - 8 * s, 16 * s))
        Dim bar As New RectangleF(cell.X + 6 * s, cell.Y + (cell.Height - bh) / 2, cell.Width - 12 * s, bh)
        If bar.Width < 8 Then Exit Sub
        M3Gfx.FillRound(rt, bar, bh / 2, M3Theme.C(M3Role.PrimaryContainer))
        Dim fw As Single = bar.Width * Math.Max(0, Math.Min(100, prog)) / 100.0F
        Dim txt As String = CStr(prog) & "%"
        M3Gfx.Text(rt, txt, Font, Me, bar, M3Theme.C(M3Role.OnPrimaryContainer), M3Align.Center, M3Align.Center, False, FontWeight.SemiBold)
        If fw > 0.5F Then
            Dim done As New RectangleF(bar.X, bar.Y, Math.Max(fw, bh), bh)
            M3Gfx.FillRound(rt, done, bh / 2, M3Theme.C(M3Role.Primary))
            ' the text over the filled part in the "on primary" color
            M3Gfx.PushClip(rt, New RectangleF(bar.X, bar.Y, fw, bh))
            M3Gfx.Text(rt, txt, Font, Me, bar, M3Theme.C(M3Role.OnPrimary), M3Align.Center, M3Align.Center, False, FontWeight.SemiBold)
            M3Gfx.PopClipRect(rt)
        End If
    End Sub

    Protected Overrides Sub OnDrawSubItem(e As DrawListViewSubItemEventArgs)
        ' the whole row is drawn in OnDrawItem
        e.DrawDefault = False
    End Sub

    Protected Overrides Sub OnResize(e As EventArgs)
        MyBase.OnResize(e)
        If Items.Count = 0 Then Invalidate()
    End Sub

    ' ---- double click on a column divider: the column fits its widest text (as this list draws it)
    Private Const WM_NOTIFY As Integer = &H4E
    Private Const HDN_DIVIDERDBLCLICKA As Integer = -305
    Private Const HDN_DIVIDERDBLCLICKW As Integer = -325

    ''' <summary>Makes column <paramref name="index"/> as wide as its title and its widest cell, with the drawing margins.</summary>
    Public Sub AutoSizeColumn(index As Integer)
        If index < 0 OrElse index >= Columns.Count Then Exit Sub
        Dim s As Single = M3Gfx.Scale(Me)
        Dim pad As Single = 8 * s
        Dim ch As ColumnHeader = Columns(index)
        ' title: drawn semi-bold from 8 px, with 14 px kept on the right (separator)
        Dim w As Single = M3Gfx.Measure(ch.Text, Font, Me, FontWeight.SemiBold).Width + 8 * s + 14 * s
        If index = ProgressColumn AndAlso ProgressOf IsNot Nothing Then
            ' the bar of the progress column, with "100%" inside it
            w = Math.Max(w, M3Gfx.Measure("100%", Font, Me, FontWeight.SemiBold).Width + 12 * s + 24 * s)
        End If
        If index = NumberColumn Then
            ' the widest number: the highest one
            Dim intMax As Integer = Math.Max(1, Items.Count)
            For Each it As ListViewItem In Items
                intMax = Math.Max(intMax, RowNumber(it))
            Next
            ch.Width = CInt(Math.Ceiling(Math.Max(w, M3Gfx.Measure(CStr(intMax), Font, Me).Width + 2 * pad + 2 * s)))
            Exit Sub
        End If
        Dim seen As New HashSet(Of String)()
        For Each it As ListViewItem In Items
            Dim txt As String = If(index = 0, it.Text, If(index < it.SubItems.Count, it.SubItems(index).Text, ""))
            If String.IsNullOrEmpty(txt) OrElse Not seen.Add(txt) Then Continue For
            w = Math.Max(w, M3Gfx.Measure(txt, Font, Me).Width + 2 * pad + 2 * s)
        Next
        ch.Width = CInt(Math.Ceiling(w))
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        If m.Msg = WM_NOTIFY AndAlso m.LParam <> IntPtr.Zero Then
            ' NMHEADER: NMHDR (hwndFrom, idFrom, code) then iItem
            Dim code As Integer = Marshal.ReadInt32(m.LParam, IntPtr.Size * 2)
            If code = HDN_DIVIDERDBLCLICKW OrElse code = HDN_DIVIDERDBLCLICKA Then
                Try
                    AutoSizeColumn(Marshal.ReadInt32(m.LParam, IntPtr.Size * 3))
                Catch
                End Try
                m.Result = IntPtr.Zero
                Exit Sub
            End If
        End If
        MyBase.WndProc(m)
        If m.Msg = WM_PAINT AndAlso Items.Count = 0 AndAlso Not String.IsNullOrEmpty(EmptyText) AndAlso IsHandleCreated Then
            Try
                Using g As Graphics = CreateGraphics()
                    Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(g, ClientRectangle)
                    If rt IsNot Nothing Then
                        Try
                            Dim s As Single = M3Gfx.Scale(Me)
                            Dim hdr As Single = 0
                            Dim hh As IntPtr = SendMessagePtr(Handle, &H101F, IntPtr.Zero, IntPtr.Zero) ' LVM_GETHEADER
                            If hh <> IntPtr.Zero AndAlso HeaderStyle <> ColumnHeaderStyle.None Then
                                Dim hr As New RECT()
                                If GetWindowRect(hh, hr) Then hdr = hr.Bottom - hr.Top
                            End If
                            Dim area As New RectangleF(0, hdr, ClientSize.Width, ClientSize.Height - hdr)
                            M3Gfx.FillRect(rt, area, BackColor)
                            Dim isz As Single = Math.Min(40 * s, area.Height * 0.4F)
                            Dim tsz As SizeF = M3Gfx.Measure(EmptyText, Font, Me, CType(-1, FontWeight), area.Width - 40 * s, True)
                            Dim total As Single = isz + 8 * s + tsz.Height
                            Dim y As Single = area.Y + (area.Height - total) / 2
                            Dim col As Color = M3Theme.C(M3Role.OnSurfaceVariant)
                            If isz > 8 Then M3Gfx.Icon(rt, EmptyIcon, (area.Width - isz) / 2, y, isz, M3Theme.C(M3Role.Primary), 0.55F)
                            M3Gfx.Text(rt, EmptyText, Font, Me, New RectangleF(20 * s, y + isz + 8 * s, area.Width - 40 * s, tsz.Height + 4),
                                       col, M3Align.Center, M3Align.Near, True)
                        Finally
                            M3Gfx.EndDraw()
                        End Try
                    End If
                End Using
            Catch
            End Try
        End If
    End Sub

End Class
