'
'  M3Form.vb - base of every window of the program: skin colors, Windows 11
'  title bar in the skin colors, fade-in when it opens, decorations of the
'  fields placed right on the form, and live skin changes.
'
Option Explicit On
Option Strict On

Imports System
Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports Vortice.Direct2D1

Public Class M3Form
    Inherits Form

    Private fade As M3Value
    Private ReadOnly skinHandler As EventHandler

    Public Sub New()
        SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.ResizeRedraw Or
                 ControlStyles.UserPaint, True)
        skinHandler = AddressOf OnSkinChanged
    End Sub

    ''' <summary>Called after the skin changed and was put on the window (refresh pictures and the like).</summary>
    Protected Overridable Sub OnSkinChanged(sender As Object, e As EventArgs)
        appliedVersion = M3Theme.Version
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        If Not DesignMode Then M3Theme.ApplyChrome(Me)
        ' hidden by the window manager (cloaked) until every control has drawn itself: the
        ' window does not appear while it is still being built
        If Not DesignMode AndAlso TopLevel AndAlso Not blnRevealed Then
            Dim intOn As Integer = 1
            Try
                blnCloaked = (DwmSetWindowAttribute(Handle, DWMWA_CLOAK, intOn, 4) = 0)
            Catch
                blnCloaked = False
            End Try
        End If
    End Sub

    ' ------------------------------------------------------------------ hidden until drawn
    Private Const DWMWA_CLOAK As Integer = 13
    Private Const RDW_INVALIDATE As Integer = &H1
    Private Const RDW_ERASE As Integer = &H4
    Private Const RDW_ALLCHILDREN As Integer = &H80
    Private Const RDW_UPDATENOW As Integer = &H100
    Private Const RDW_FRAME As Integer = &H400

    <System.Runtime.InteropServices.DllImport("dwmapi.dll")>
    Private Shared Function DwmSetWindowAttribute(hwnd As IntPtr, attr As Integer, ByRef value As Integer, size As Integer) As Integer
    End Function

    <System.Runtime.InteropServices.DllImport("user32.dll")>
    Private Shared Function RedrawWindow(hWnd As IntPtr, rc As IntPtr, rgn As IntPtr, flags As Integer) As Boolean
    End Function

    Private blnCloaked As Boolean
    Private blnRevealed As Boolean

    ''' <summary>Last changes of size or place, made while the window is still hidden (called once, just before it appears).</summary>
    Protected Overridable Sub OnBeforeReveal()
    End Sub

    ''' <summary>Draws the whole window (with every control) while it is still cloaked, then shows it.</summary>
    Private Sub RevealWhenDrawn()
        If blnRevealed Then Exit Sub
        blnRevealed = True
        Try
            OnBeforeReveal()
        Catch
        End Try
        If Not blnCloaked OrElse Not IsHandleCreated Then Exit Sub
        Try
            PerformLayout()
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE Or RDW_ERASE Or RDW_FRAME Or RDW_ALLCHILDREN Or RDW_UPDATENOW)
        Catch
        Finally
            Dim intOff As Integer = 0
            Try
                DwmSetWindowAttribute(Handle, DWMWA_CLOAK, intOff, 4)
            Catch
            End Try
            blnCloaked = False
        End Try
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If DesignMode Then Exit Sub
        M3Theme.Apply(Me)
        appliedVersion = M3Theme.Version
        AddHandler M3Theme.SkinChanged, skinHandler
        ' fade in
        If M3Anim.Enabled AndAlso Opacity >= 1.0 Then
            Opacity = 0
            fade = New M3Value(Sub()
                                   If IsDisposed Then Exit Sub
                                   Opacity = Math.Min(1.0, fade.Value)
                               End Sub, 200)
        End If
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        ' shown before the Shown handlers run: they may load files given on the command line
        RevealWhenDrawn()
        If fade IsNot Nothing Then fade.MoveTo(1)
        MyBase.OnShown(e)
    End Sub

    Private appliedVersion As Integer = -1

    Protected Overrides Sub OnVisibleChanged(e As EventArgs)
        MyBase.OnVisibleChanged(e)
        ' a hidden window shown again after a skin change
        If Visible AndAlso Not DesignMode AndAlso appliedVersion >= 0 AndAlso appliedVersion <> M3Theme.Version Then
            M3Theme.Apply(Me)
            appliedVersion = M3Theme.Version
        End If
        ' never stay invisible if the fade could not run
        If Visible AndAlso fade IsNot Nothing AndAlso fade.Target < 1 AndAlso Not M3Anim.Enabled Then Opacity = 1
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        RemoveHandler M3Theme.SkinChanged, skinHandler
        MyBase.OnFormClosed(e)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim rt As ID2D1RenderTarget = M3Gfx.BeginDraw(e.Graphics, ClientRectangle)
        If rt Is Nothing Then
            MyBase.OnPaint(e)
            Exit Sub
        End If
        Try
            rt.Clear(M3Gfx.C4(BackColor))
            M3Theme.PaintDecorations(rt, Me)
        Finally
            M3Gfx.EndDraw()
        End Try
        MyBase.OnPaint(e)
    End Sub

End Class
