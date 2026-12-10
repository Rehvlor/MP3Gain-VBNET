'
'  M3Fields.vb - M3 outlined text fields: TextBox and NumericUpDown keep their
'  designed size; the rounded outline (and the inner padding) live in the
'  control's own frame, so neighbouring labels never cover it.
'
Option Explicit On
Option Strict On

Imports System
Imports System.ComponentModel
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports Vortice.Direct2D1

Friend Module M3FieldNative
    <StructLayout(LayoutKind.Sequential)>
    Friend Structure NCCALCSIZE_PARAMS
        Public rgrc0 As RECT
        Public rgrc1 As RECT
        Public rgrc2 As RECT
        Public lppos As IntPtr
    End Structure

    <DllImport("user32.dll")>
    Friend Function GetWindowDC(hWnd As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function ReleaseDC(hWnd As IntPtr, hDC As IntPtr) As Integer
    End Function

    <DllImport("gdi32.dll")>
    Friend Function ExcludeClipRect(hdc As IntPtr, l As Integer, t As Integer, r As Integer, b As Integer) As Integer
    End Function

    <DllImport("user32.dll")>
    Friend Function SetWindowPos(hWnd As IntPtr, after As IntPtr, x As Integer, y As Integer, cx As Integer, cy As Integer, flags As Integer) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function RedrawWindow(hWnd As IntPtr, rc As IntPtr, rgn As IntPtr, flags As Integer) As Boolean
    End Function

    Friend Const WM_NCCALCSIZE As Integer = &H83
    Friend Const WM_NCPAINT As Integer = &H85
    Friend Const SWP_FRAMECHANGED As Integer = &H20
    Friend Const SWP_NOSIZE_MOVE_Z As Integer = &H1 Or &H2 Or &H4 Or &H10   ' NOSIZE|NOMOVE|NOZORDER|NOACTIVATE
    Friend Const RDW_FRAME_INVALIDATE As Integer = &H400 Or &H1 Or &H100     ' FRAME|INVALIDATE|UPDATENOW

    ''' <summary>Draws the outlined field shape (used by text boxes and number boxes).</summary>
    Friend Sub DrawField(rt As ID2D1RenderTarget, c As Control, r As RectangleF, hover As Single, focus As Single, fill As Color)
        Dim s As Single = M3Gfx.Scale(c)
        Dim bg As Color = M3Theme.BackOf(c)
        Dim onS As Color = M3Theme.C(M3Role.OnSurface)
        Dim rad As Single = Math.Min(M3Theme.Current.ControlRadius * s, r.Height / 2)
        Dim col As Color = M3Gfx.Blend(M3Gfx.Blend(M3Theme.C(M3Role.Outline), onS, hover), M3Theme.C(M3Role.Primary), focus)
        Dim w As Single = (1 + focus) * s
        If Not c.Enabled Then
            col = M3Gfx.Over(bg, onS, 0.12F)
            w = s
        End If
        M3Gfx.FillRound(rt, r, rad, fill)
        M3Gfx.StrokeRound(rt, r, rad, col, w)
    End Sub
End Module

' ======================================================================= TextBox
''' <summary>M3 outlined text field; the outline is drawn in the non-client frame.</summary>
Public Class M3TextBox
    Inherits TextBox

    Private ReadOnly hover As M3Value
    Private ReadOnly focusV As M3Value

    Public Sub New()
        hover = New M3Value(Sub() RedrawFrame(), 120)
        focusV = New M3Value(Sub() RedrawFrame(), 150)
        BorderStyle = BorderStyle.None
        AutoSize = False
    End Sub

    ''' <summary>The text box keeps the height the layout gave it.</summary>
    <Browsable(False), EditorBrowsable(EditorBrowsableState.Never),
     DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Overrides Property AutoSize As Boolean
        Get
            Return MyBase.AutoSize
        End Get
        Set(value As Boolean)
            MyBase.AutoSize = False
        End Set
    End Property

    Private Function PadX() As Integer
        ' narrow boxes (a single digit) get less padding
        Return CInt(Math.Round(Math.Max(2.0F, Math.Min(6 * M3Gfx.Scale(Me), Width * 0.14F))))
    End Function

    Private Function PadY(windowHeight As Integer) As Integer
        If Multiline Then Return CInt(Math.Round(5 * M3Gfx.Scale(Me)))
        Return Math.Max(2, (windowHeight - Font.Height) \ 2)
    End Function

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE_MOVE_Z Or SWP_FRAMECHANGED)
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        If IsHandleCreated Then SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE_MOVE_Z Or SWP_FRAMECHANGED)
    End Sub

    Protected Overrides Sub OnFontChanged(e As EventArgs)
        MyBase.OnFontChanged(e)
        If IsHandleCreated Then SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE_MOVE_Z Or SWP_FRAMECHANGED)
    End Sub

    Friend Sub RedrawFrame()
        If IsHandleCreated AndAlso Not IsDisposed Then RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME_INVALIDATE)
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        Select Case m.Msg
            Case WM_NCCALCSIZE
                If m.WParam <> IntPtr.Zero Then
                    Dim p As NCCALCSIZE_PARAMS = Marshal.PtrToStructure(Of NCCALCSIZE_PARAMS)(m.LParam)
                    Dim h As Integer = p.rgrc0.Bottom - p.rgrc0.Top
                    Dim px As Integer = PadX(), py As Integer = PadY(h)
                    p.rgrc0.Left += px
                    p.rgrc0.Right -= px
                    p.rgrc0.Top += py
                    p.rgrc0.Bottom -= py
                    If p.rgrc0.Bottom < p.rgrc0.Top Then p.rgrc0.Bottom = p.rgrc0.Top
                    If p.rgrc0.Right < p.rgrc0.Left Then p.rgrc0.Right = p.rgrc0.Left
                    Marshal.StructureToPtr(p, m.LParam, False)
                    m.Result = IntPtr.Zero
                    Exit Sub
                End If
            Case WM_NCPAINT
                PaintFrame()
                m.Result = IntPtr.Zero
                Exit Sub
        End Select
        MyBase.WndProc(m)
    End Sub

    Private Sub PaintFrame()
        Dim hdc As IntPtr = GetWindowDC(Handle)
        If hdc = IntPtr.Zero Then Exit Sub
        Try
            Dim w As Integer = Width, h As Integer = Height
            Dim px As Integer = PadX(), py As Integer = PadY(h)
            ExcludeClipRect(hdc, px, py, w - px, h - py)
            Using g As Graphics = Graphics.FromHdc(hdc)
                Using buf As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(g, New Rectangle(0, 0, w, h))
                    Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(buf.Graphics, New Rectangle(0, 0, w, h))
                    If rt IsNot Nothing Then
                        Try
                            rt.Clear(M3Gfx.C4(M3Theme.BackOf(Me)))
                            DrawField(rt, Me, New RectangleF(0, 0, w, h), hover.Value, focusV.Value, BackColor)
                        Finally
                            M3Gfx.EndDraw()
                        End Try
                    End If
                    buf.Render(g)
                End Using
            End Using
        Finally
            ReleaseDC(Handle, hdc)
        End Try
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

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        MyBase.OnEnabledChanged(e)
        RedrawFrame()
    End Sub

    Protected Overrides Sub OnBackColorChanged(e As EventArgs)
        MyBase.OnBackColorChanged(e)
        RedrawFrame()
    End Sub

    Protected Overrides Sub OnReadOnlyChanged(e As EventArgs)
        MyBase.OnReadOnlyChanged(e)
        RedrawFrame()
    End Sub

End Class

' ======================================================================= NumericUpDown
''' <summary>M3 outlined number field with themed up / down arrows.</summary>
Public Class M3NumericUpDown
    Inherits NumericUpDown

    Private ReadOnly hover As M3Value
    Private ReadOnly focusV As M3Value
    Private arrows As ArrowsPainter

    Public Sub New()
        SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.ResizeRedraw, True)
        hover = New M3Value(Sub() RedrawFrame(), 120)
        focusV = New M3Value(Sub() RedrawFrame(), 150)
        BorderStyle = BorderStyle.FixedSingle
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE_MOVE_Z Or SWP_FRAMECHANGED)
        For Each ch As Control In Controls
            If ch.GetType().Name.Contains("UpDownButtons") Then
                arrows = New ArrowsPainter(Me, ch)
            Else
                AddHandler ch.MouseEnter, Sub(s, ev) hover.MoveTo(1)
                AddHandler ch.MouseLeave, Sub(s, ev) UpdateHover()
            End If
        Next
    End Sub

    Private Sub UpdateHover()
        If IsDisposed Then Exit Sub
        hover.MoveTo(If(ClientRectangle.Contains(PointToClient(MousePosition)), 1.0F, 0.0F))
    End Sub

    Private Function PadL() As Integer
        Return CInt(Math.Round(7 * M3Gfx.Scale(Me)))
    End Function

    Private Function PadR() As Integer
        Return CInt(Math.Round(Math.Max(3.0F, Math.Min(Height / 2.0F - 2, 6 * M3Gfx.Scale(Me)))))
    End Function

    Private Function PadY() As Integer
        Return CInt(Math.Round(2 * M3Gfx.Scale(Me)))
    End Function

    Protected Overrides Sub WndProc(ByRef m As Message)
        Select Case m.Msg
            Case WM_NCCALCSIZE
                If m.WParam <> IntPtr.Zero Then
                    Dim p As NCCALCSIZE_PARAMS = Marshal.PtrToStructure(Of NCCALCSIZE_PARAMS)(m.LParam)
                    p.rgrc0.Left += PadL()
                    p.rgrc0.Right -= PadR()
                    p.rgrc0.Top += PadY()
                    p.rgrc0.Bottom -= PadY()
                    If p.rgrc0.Bottom < p.rgrc0.Top Then p.rgrc0.Bottom = p.rgrc0.Top
                    If p.rgrc0.Right < p.rgrc0.Left Then p.rgrc0.Right = p.rgrc0.Left
                    Marshal.StructureToPtr(p, m.LParam, False)
                    m.Result = IntPtr.Zero
                    Exit Sub
                End If
            Case WM_NCPAINT
                PaintFrame()
                m.Result = IntPtr.Zero
                Exit Sub
        End Select
        MyBase.WndProc(m)
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        If IsHandleCreated Then SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE_MOVE_Z Or SWP_FRAMECHANGED)
    End Sub

    Friend Sub RedrawFrame()
        If IsHandleCreated AndAlso Not IsDisposed Then RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME_INVALIDATE)
    End Sub

    Private Sub PaintFrame()
        Dim hdc As IntPtr = GetWindowDC(Handle)
        If hdc = IntPtr.Zero Then Exit Sub
        Try
            Dim w As Integer = Width, h As Integer = Height
            ExcludeClipRect(hdc, PadL(), PadY(), w - PadR(), h - PadY())
            Using g As Graphics = Graphics.FromHdc(hdc)
                Using buf As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(g, New Rectangle(0, 0, w, h))
                    Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(buf.Graphics, New Rectangle(0, 0, w, h))
                    If rt IsNot Nothing Then
                        Try
                            rt.Clear(M3Gfx.C4(M3Theme.BackOf(Me)))
                            DrawField(rt, Me, New RectangleF(0, 0, w, h), hover.Value, focusV.Value, BackColor)
                        Finally
                            M3Gfx.EndDraw()
                        End Try
                    End If
                    buf.Render(g)
                End Using
            End Using
        Finally
            ReleaseDC(Handle, hdc)
        End Try
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        ' inside the frame: plain field color (the border is in the frame)
        Using br As New SolidBrush(BackColor)
            e.Graphics.FillRectangle(br, ClientRectangle)
        End Using
    End Sub
    Protected Overrides Sub OnEnter(e As EventArgs)
        MyBase.OnEnter(e)
        focusV.MoveTo(1)
    End Sub

    Protected Overrides Sub OnLeave(e As EventArgs)
        MyBase.OnLeave(e)
        focusV.MoveTo(0)
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        MyBase.OnMouseEnter(e)
        hover.MoveTo(1)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        UpdateHover()
    End Sub

    Protected Overrides Sub OnBackColorChanged(e As EventArgs)
        MyBase.OnBackColorChanged(e)
        Invalidate(True)
        RedrawFrame()
    End Sub

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        MyBase.OnEnabledChanged(e)
        RedrawFrame()
    End Sub

    ''' <summary>Paints the up / down buttons (the clicks stay with the control).</summary>
    Private NotInheritable Class ArrowsPainter
        Inherits NativeWindow

        Private ReadOnly owner As M3NumericUpDown
        Private ReadOnly btn As Control

        Public Sub New(owner As M3NumericUpDown, btn As Control)
            Me.owner = owner
            Me.btn = btn
            AssignHandle(btn.Handle)
            AddHandler btn.HandleDestroyed, Sub(s, e) ReleaseHandle()
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            Select Case m.Msg
                Case WM_PAINT
                    PaintNative(btn, AddressOf Paint)
                    Exit Sub
                Case WM_ERASEBKGND
                    m.Result = New IntPtr(1)
                    Exit Sub
            End Select
            MyBase.WndProc(m)
            ' hover / pressed look follows the mouse
            If m.Msg = &H200 OrElse m.Msg = &H2A3 OrElse m.Msg = &H201 OrElse m.Msg = &H202 Then btn.Invalidate()
        End Sub

        Private Sub Paint(g As Graphics)
            Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(g, btn.ClientRectangle)
            If rt Is Nothing Then Exit Sub
            Try
                Dim s As Single = M3Gfx.Scale(btn)
                Dim fill As Color = owner.BackColor
                rt.Clear(M3Gfx.C4(fill))
                Dim w As Single = btn.Width, h As Single = btn.Height
                Dim onS As Color = M3Theme.C(M3Role.OnSurface)
                Dim mp As Point = btn.PointToClient(Control.MousePosition)
                Dim inside As Boolean = btn.ClientRectangle.Contains(mp)
                Dim down As Boolean = (Control.MouseButtons And MouseButtons.Left) <> 0
                For half As Integer = 0 To 1
                    Dim r As New RectangleF(1 * s, If(half = 0, 1 * s, h / 2), w - 2 * s, h / 2 - 1 * s)
                    Dim hot As Boolean = inside AndAlso owner.Enabled AndAlso ((half = 0 AndAlso mp.Y < h / 2) OrElse (half = 1 AndAlso mp.Y >= h / 2))
                    If hot Then M3Gfx.FillRound(rt, r, 3 * s, onS, If(down, 0.16F, 0.08F))
                    Dim isz As Single = Math.Min(r.Width + 2 * s, r.Height + 4 * s)
                    M3Gfx.Icon(rt, "expand_more", r.X + (r.Width - isz) / 2, r.Y + (r.Height - isz) / 2, isz,
                               If(owner.Enabled, If(hot, M3Theme.C(M3Role.Primary), M3Theme.C(M3Role.OnSurfaceVariant)), M3Gfx.Over(fill, onS, 0.38F)),
                               1, If(half = 0, 180, 0))
                Next
            Finally
                M3Gfx.EndDraw()
            End Try
        End Sub
    End Class

End Class
