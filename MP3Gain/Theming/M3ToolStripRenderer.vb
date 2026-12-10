'
'  M3ToolStripRenderer.vb - menus, tool bar and status bar drawn with Direct2D:
'  tonal backgrounds, rounded hover / pressed / checked pills that fade in and
'  out, ripples on the tool bar buttons, rounded pop-up menus (Windows 11).
'
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports Vortice.Direct2D1

Public Class M3ToolStripRenderer
    Inherits ToolStripRenderer

    Private NotInheritable Class ItemState
        Public Hover As M3Value
        Public Press As M3Value
        Public Ripples As M3Ripples
    End Class

    Private ReadOnly states As New ConditionalWeakTable(Of ToolStripItem, ItemState)()
    Private ReadOnly hooked As New ConditionalWeakTable(Of ToolStrip, Object)()

    Private Function StateOf(it As ToolStripItem) As ItemState
        Dim st As ItemState = Nothing
        If states.TryGetValue(it, st) Then Return st
        st = New ItemState()
        Dim item As ToolStripItem = it
        Dim inv As Action = Sub()
                                Try
                                    If item.Owner IsNot Nothing AndAlso Not item.Owner.IsDisposed Then item.Invalidate()
                                Catch
                                End Try
                            End Sub
        st.Hover = New M3Value(inv, 130)
        st.Press = New M3Value(inv, 100)
        states.Add(it, st)
        Return st
    End Function

    Protected Overrides Sub Initialize(toolStrip As ToolStrip)
        MyBase.Initialize(toolStrip)
        Dim dummy As Object = Nothing
        If hooked.TryGetValue(toolStrip, dummy) Then Exit Sub
        hooked.Add(toolStrip, New Object())
        Dim ts As ToolStrip = toolStrip
        If TypeOf ts Is ToolStripDropDown Then
            ' rounded pop-up with the skin border color
            If ts.IsHandleCreated Then M3Theme.ApplyPopupChrome(ts.Handle)
            AddHandler ts.HandleCreated, Sub(s, e) M3Theme.ApplyPopupChrome(ts.Handle)
            AddHandler DirectCast(ts, ToolStripDropDown).Opening,
                Sub(s, e)
                    ts.BackColor = M3Theme.C(M3Role.SurfaceContainer)
                    If ts.IsHandleCreated Then M3Theme.ApplyPopupChrome(ts.Handle)
                End Sub
        ElseIf Not TypeOf ts Is MenuStrip AndAlso Not TypeOf ts Is StatusStrip Then
            ' ripples on tool bar buttons
            AddHandler ts.MouseDown,
                Sub(s, e)
                    If e.Button <> MouseButtons.Left Then Exit Sub
                    Dim it As ToolStripItem = ts.GetItemAt(e.Location)
                    If it Is Nothing OrElse Not it.Enabled OrElse TypeOf it Is ToolStripControlHost Then Exit Sub
                    Dim st As ItemState = StateOf(it)
                    If st.Ripples Is Nothing Then
                        Dim item As ToolStripItem = it
                        st.Ripples = New M3Ripples(ts, Sub()
                                                           Try
                                                               If Not ts.IsDisposed Then ts.Invalidate(item.Bounds)
                                                           Catch
                                                           End Try
                                                       End Sub)
                    End If
                    Dim b As Rectangle = it.Bounds
                    st.Ripples.Press(e.X - b.X, e.Y - b.Y, New RectangleF(0, 0, b.Width, b.Height))
                End Sub
            AddHandler ts.MouseUp,
                Sub(s, e)
                    For Each it As ToolStripItem In ts.Items
                        Dim st As ItemState = Nothing
                        If states.TryGetValue(it, st) AndAlso st.Ripples IsNot Nothing Then st.Ripples.Release()
                    Next
                End Sub
            AddHandler ts.MouseLeave,
                Sub(s, e)
                    For Each it As ToolStripItem In ts.Items
                        Dim st As ItemState = Nothing
                        If states.TryGetValue(it, st) AndAlso st.Ripples IsNot Nothing Then st.Ripples.Release()
                    Next
                End Sub
        End If
    End Sub

    Protected Overrides Sub InitializeItem(item As ToolStripItem)
        MyBase.InitializeItem(item)
        ' roomier menu rows
        If TypeOf item Is ToolStripMenuItem AndAlso item.IsOnDropDown Then
            If item.Padding.Top < 3 Then item.Padding = New Padding(item.Padding.Left, 3, item.Padding.Right, 3)
        End If
    End Sub

    ' ------------------------------------------------------------------ helpers
    Private Shared Function BackOfStrip(ts As ToolStrip) As Color
        If TypeOf ts Is ToolStripDropDown Then Return M3Theme.C(M3Role.SurfaceContainer)
        If TypeOf ts Is StatusStrip Then Return M3Theme.C(M3Role.SurfaceContainer)
        Return M3Theme.C(M3Role.SurfaceContainerLow)
    End Function

    ''' <summary>Rounded hover / pressed / checked background of an item.</summary>
    Private Sub DrawItemPill(g As Graphics, it As ToolStripItem, bounds As Rectangle, checkedLook As Boolean, Optional pressedLook As Boolean = False)
        Dim ts As ToolStrip = it.Owner
        If ts Is Nothing Then Exit Sub
        Dim st As ItemState = StateOf(it)
        Dim hot As Boolean = it.Selected AndAlso it.Enabled
        st.Hover.MoveTo(If(hot, 1.0F, 0.0F))
        st.Press.MoveTo(If(it.Pressed OrElse pressedLook, 1.0F, 0.0F))

        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(g, bounds)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(ts)
            Dim bg As Color = BackOfStrip(ts)
            rt.Clear(M3Gfx.C4(bg))
            Dim r As RectangleF
            Dim rad As Single
            If it.IsOnDropDown Then
                r = New RectangleF(bounds.X + 4 * s, bounds.Y + 1, bounds.Width - 8 * s, bounds.Height - 2)
                rad = Math.Min(M3Theme.Current.ControlRadius, 8) * s
            ElseIf TypeOf ts Is MenuStrip Then
                r = New RectangleF(bounds.X + 1, bounds.Y + 2 * s, bounds.Width - 2, bounds.Height - 4 * s)
                rad = r.Height / 2
            Else
                r = New RectangleF(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2)
                rad = Math.Min(M3Theme.Current.CornerRadius * s, r.Height / 2)
            End If
            Dim onS As Color = M3Theme.C(M3Role.OnSurface)
            If checkedLook Then M3Gfx.FillRound(rt, r, rad, M3Theme.C(M3Role.SecondaryContainer))
            Dim a As Single = 0.08F * st.Hover.Value + 0.08F * st.Press.Value
            If TypeOf ts Is MenuStrip AndAlso DirectCast(it, ToolStripMenuItem).DropDown.Visible Then
                M3Gfx.FillRound(rt, r, rad, M3Theme.C(M3Role.SecondaryContainer))
                a = 0
            End If
            M3Gfx.FillRound(rt, r, rad, If(checkedLook, M3Theme.C(M3Role.OnSecondaryContainer), onS), a)
            If st.Ripples IsNot Nothing AndAlso st.Ripples.Active Then
                Dim old As Numerics.Matrix3x2 = rt.Transform
                rt.Transform = Numerics.Matrix3x2.CreateTranslation(bounds.X, bounds.Y) * old
                st.Ripples.Draw(rt, onS, 0.14F, New RectangleF(r.X - bounds.X, r.Y - bounds.Y, r.Width, r.Height), rad)
                rt.Transform = old
            End If
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    ' ------------------------------------------------------------------ backgrounds
    Protected Overrides Sub OnRenderToolStripBackground(e As ToolStripRenderEventArgs)
        Dim bg As Color = BackOfStrip(e.ToolStrip)
        Using br As New SolidBrush(bg)
            e.Graphics.FillRectangle(br, e.AffectedBounds)
        End Using
    End Sub

    Protected Overrides Sub OnRenderToolStripBorder(e As ToolStripRenderEventArgs)
        Dim ts As ToolStrip = e.ToolStrip
        If TypeOf ts Is ToolStripDropDown OrElse TypeOf ts Is MenuStrip Then Exit Sub
        ' hairline between the header (tool bar) and the content, or above the status bar
        Using p As New Pen(M3Theme.C(M3Role.OutlineVariant))
            If TypeOf ts Is StatusStrip Then
                e.Graphics.DrawLine(p, 0, 0, ts.Width, 0)
            Else
                e.Graphics.DrawLine(p, 0, ts.Height - 1, ts.Width, ts.Height - 1)
            End If
        End Using
    End Sub

    Protected Overrides Sub OnRenderImageMargin(e As ToolStripRenderEventArgs)
        ' no separate image column: same surface as the menu
    End Sub

    Protected Overrides Sub OnRenderMenuItemBackground(e As ToolStripItemRenderEventArgs)
        Dim it As ToolStripItem = e.Item
        Dim b As New Rectangle(Point.Empty, it.Size)
        DrawItemPill(e.Graphics, it, b, False)
    End Sub

    Protected Overrides Sub OnRenderButtonBackground(e As ToolStripItemRenderEventArgs)
        Dim btn As ToolStripButton = TryCast(e.Item, ToolStripButton)
        DrawItemPill(e.Graphics, e.Item, New Rectangle(Point.Empty, e.Item.Size), btn IsNot Nothing AndAlso btn.Checked)
    End Sub

    Protected Overrides Sub OnRenderDropDownButtonBackground(e As ToolStripItemRenderEventArgs)
        DrawItemPill(e.Graphics, e.Item, New Rectangle(Point.Empty, e.Item.Size), False)
    End Sub

    Protected Overrides Sub OnRenderSplitButtonBackground(e As ToolStripItemRenderEventArgs)
        Dim sb As ToolStripSplitButton = DirectCast(e.Item, ToolStripSplitButton)
        Dim b As New Rectangle(Point.Empty, sb.Size)
        DrawItemPill(e.Graphics, sb, b, False, sb.DropDownButtonPressed)
        ' divider and chevron of the drop-down part
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, sb.DropDownButtonBounds)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(sb.Owner)
            Dim db As Rectangle = sb.DropDownButtonBounds
            ' redraw the pill part under the arrow is already done; only the arrow on top
            Dim st As ItemState = StateOf(sb)
            Dim bg As Color = BackOfStrip(sb.Owner)

            If st.Hover.Value > 0 Then
                M3Gfx.FillRect(rt, New RectangleF(db.X, db.Y + db.Height * 0.2F, s, db.Height * 0.6F), M3Theme.C(M3Role.OutlineVariant), st.Hover.Value)
            End If
            Dim isz As Single = Math.Min(db.Width, 16 * s)
            M3Gfx.Icon(rt, "expand_more", db.X + (db.Width - isz) / 2, db.Y + (db.Height - isz) / 2, isz,
                       If(sb.Enabled, M3Theme.C(M3Role.OnSurfaceVariant), M3Gfx.Over(bg, M3Theme.C(M3Role.OnSurface), 0.38F)),
                       1, If(sb.DropDownButtonPressed, 180, 0))
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Protected Overrides Sub OnRenderSeparator(e As ToolStripSeparatorRenderEventArgs)
        Dim s As Single = M3Gfx.Scale(e.Item.Owner)
        Dim b As Rectangle = e.Item.ContentRectangle
        Using p As New Pen(M3Theme.C(M3Role.OutlineVariant))
            If e.Vertical Then
                Dim x As Integer = e.Item.Width \ 2
                Dim inset As Integer = CInt(e.Item.Height * 0.2)
                e.Graphics.DrawLine(p, x, inset, x, e.Item.Height - inset)
            Else
                Dim y As Integer = e.Item.Height \ 2
                e.Graphics.DrawLine(p, CInt(12 * s), y, e.Item.Width - CInt(12 * s), y)
            End If
        End Using
    End Sub

    Protected Overrides Sub OnRenderStatusStripSizingGrip(e As ToolStripRenderEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, e.AffectedBounds)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(e.ToolStrip)
            Dim b As Rectangle = e.AffectedBounds
            rt.Clear(M3Gfx.C4(BackOfStrip(e.ToolStrip)))
            Dim c As Color = M3Theme.C(M3Role.Outline)
            For i As Integer = 0 To 2
                For j As Integer = 0 To i
                    M3Gfx.FillCircle(rt, b.Right - (4 + 4 * j) * s, b.Bottom - (4 + 4 * (2 - i + j - j)) * s - 4 * s * (i - j), 1.1F * s, c, 0.8F)
                Next
            Next
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    ' ------------------------------------------------------------------ content
    Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
        Dim it As ToolStripItem = e.Item
        Dim bg As Color = BackOfStrip(If(it.Owner, New ToolStrip()))
        Dim onS As Color = M3Theme.C(M3Role.OnSurface)
        Dim btn As ToolStripButton = TryCast(it, ToolStripButton)
        If btn IsNot Nothing AndAlso btn.Checked Then onS = M3Theme.C(M3Role.OnSecondaryContainer)
        If TypeOf it.Owner Is StatusStrip Then onS = M3Theme.C(M3Role.OnSurfaceVariant)
        e.TextColor = If(it.Enabled, onS, M3Gfx.Over(bg, M3Theme.C(M3Role.OnSurface), 0.38F))
        If it.IsOnDropDown AndAlso TypeOf it Is ToolStripMenuItem Then
            ' shortcut keys in a softer color
            Dim mi As ToolStripMenuItem = DirectCast(it, ToolStripMenuItem)
            If Not String.IsNullOrEmpty(mi.ShortcutKeyDisplayString) OrElse mi.ShortcutKeys <> Keys.None Then
                If e.Text <> mi.Text Then e.TextColor = If(it.Enabled, M3Theme.C(M3Role.OnSurfaceVariant), e.TextColor)
            End If
        End If
        MyBase.OnRenderItemText(e)
    End Sub

    Protected Overrides Sub OnRenderItemImage(e As ToolStripItemImageRenderEventArgs)
        If e.Image Is Nothing Then Exit Sub
        Dim r As Rectangle = e.ImageRectangle
        If e.Item.Enabled Then
            e.Graphics.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            e.Graphics.DrawImage(e.Image, r)
        Else
            Using ia As New ImageAttributes()
                Dim cm As New ColorMatrix()
                cm.Matrix33 = 0.38F
                ia.SetColorMatrix(cm)
                e.Graphics.DrawImage(e.Image, r, 0, 0, e.Image.Width, e.Image.Height, GraphicsUnit.Pixel, ia)
            End Using
        End If
    End Sub

    Protected Overrides Sub OnRenderItemCheck(e As ToolStripItemImageRenderEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, e.ImageRectangle)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(e.Item.Owner)
            Dim r As Rectangle = e.ImageRectangle
            Dim st As ItemState = StateOf(e.Item)

            Dim sz As Single = Math.Min(r.Width, r.Height)
            Dim box As New RectangleF(r.X + (r.Width - sz) / 2, r.Y + (r.Height - sz) / 2, sz, sz)
            M3Gfx.FillRound(rt, box, 4 * s, M3Theme.C(M3Role.SecondaryContainer))
            M3CheckBox.DrawCheck(rt, box, 1, M3Theme.C(M3Role.OnSecondaryContainer), 1.6F * s)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

    Protected Overrides Sub OnRenderArrow(e As ToolStripArrowRenderEventArgs)
        Dim r As Rectangle = e.ArrowRectangle
        If r.Width <= 0 OrElse r.Height <= 0 Then Exit Sub
        Dim ts As ToolStrip = If(e.Item IsNot Nothing, e.Item.Owner, Nothing)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, r)
        If rt Is Nothing Then Exit Sub
        Try
            Dim s As Single = M3Gfx.Scale(ts)
            Dim bg As Color = BackOfStrip(ts)

            Dim isz As Single = Math.Min(16 * s, Math.Min(r.Width, r.Height) + 4 * s)
            Dim name As String = If(e.Direction = ArrowDirection.Right, "chevron_right", "expand_more")
            Dim rot As Single = If(e.Direction = ArrowDirection.Up, 180, If(e.Direction = ArrowDirection.Left, 180, 0))
            M3Gfx.Icon(rt, name, r.X + (r.Width - isz) / 2, r.Y + (r.Height - isz) / 2, isz,
                       If(e.Item Is Nothing OrElse e.Item.Enabled, M3Theme.C(M3Role.OnSurfaceVariant), M3Theme.C(M3Role.Outline)), 1, rot)
        Finally
            M3Gfx.EndDraw()
        End Try
    End Sub

End Class
