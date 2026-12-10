'
'  M3Anim.vb - small animation engine of the Material Design 3 look:
'  eased values (hover, press, focus, check...), ripples and per-frame tickers,
'  all driven by one UI timer that only runs while something moves.
'
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms
Imports Vortice.Direct2D1

Public NotInheritable Class M3Anim

    Private Shared ReadOnly clock As Stopwatch = Stopwatch.StartNew()
    Private Shared WithEvents tmr As Timer
    Private Shared ReadOnly running As New List(Of M3Value)()
    Private Shared ReadOnly tickers As New List(Of Func(Of Boolean))()

    Private Sub New()
    End Sub

    ''' <summary>Milliseconds since start-up.</summary>
    Public Shared ReadOnly Property Now As Double
        Get
            Return clock.Elapsed.TotalMilliseconds
        End Get
    End Property

    ''' <summary>False when the skin turns animations off (everything jumps to its end).</summary>
    Public Shared ReadOnly Property Enabled As Boolean
        Get
            Return M3Theme.Current Is Nothing OrElse M3Theme.Current.Animations
        End Get
    End Property

    ''' <summary>Duration multiplied by the skin's speed setting.</summary>
    Public Shared Function Duration(ms As Double) As Double
        Dim sp As Double = If(M3Theme.Current Is Nothing, 1.0, M3Theme.Current.AnimationSpeed)
        If sp <= 0.05 Then sp = 0.05
        Return ms / sp
    End Function

    Private Shared Sub EnsureTimer()
        If tmr Is Nothing Then
            tmr = New Timer()
            tmr.Interval = 15
        End If
        If Not tmr.Enabled Then tmr.Start()
    End Sub

    Friend Shared Sub Register(v As M3Value)
        If Not running.Contains(v) Then running.Add(v)
        EnsureTimer()
    End Sub

    ''' <summary>Calls <paramref name="tick"/> every frame while it returns True.</summary>
    Public Shared Sub AddTicker(tick As Func(Of Boolean))
        If tick Is Nothing OrElse tickers.Contains(tick) Then Exit Sub
        tickers.Add(tick)
        EnsureTimer()
    End Sub

    Private Shared Sub tmr_Tick(sender As Object, e As EventArgs) Handles tmr.Tick
        Dim t As Double = Now
        For i As Integer = running.Count - 1 To 0 Step -1
            If i >= running.Count Then Continue For
            Dim v As M3Value = running(i)
            Dim done As Boolean = True
            Try
                done = v.Step(t)
            Catch
            End Try
            If done Then running.Remove(v)
        Next
        For i As Integer = tickers.Count - 1 To 0 Step -1
            If i >= tickers.Count Then Continue For
            Dim f As Func(Of Boolean) = tickers(i)
            Dim keep As Boolean = False
            Try
                keep = f()
            Catch
            End Try
            If Not keep Then tickers.Remove(f)
        Next
        If running.Count = 0 AndAlso tickers.Count = 0 Then tmr.Stop()
    End Sub

    ' ------------------------------------------------------------------ easing
    ''' <summary>M3 "emphasized decelerate"-like curve.</summary>
    Public Shared Function EaseOut(p As Double) As Double
        p = Math.Max(0, Math.Min(1, p))
        Return 1 - Math.Pow(1 - p, 3)
    End Function

    ''' <summary>M3 "standard" curve.</summary>
    Public Shared Function EaseInOut(p As Double) As Double
        p = Math.Max(0, Math.Min(1, p))
        Return If(p < 0.5, 4 * p * p * p, 1 - Math.Pow(-2 * p + 2, 3) / 2)
    End Function

End Class

''' <summary>A number that moves smoothly to its target and calls back on every frame.</summary>
Public NotInheritable Class M3Value

    Private fromValue As Single
    Private toValue As Single
    Private startTime As Double
    Private durMs As Double
    Private ReadOnly onChange As Action

    Public Property Value As Single

    ''' <summary>Duration of a full 0 to 1 move, in milliseconds (before the skin speed).</summary>
    Public Property BaseDuration As Double

    Public Sub New(onChange As Action, Optional durationMs As Double = 160, Optional initial As Single = 0)
        Me.onChange = onChange
        BaseDuration = durationMs
        Value = initial
        toValue = initial
    End Sub

    Public ReadOnly Property Target As Single
        Get
            Return toValue
        End Get
    End Property

    ''' <summary>Starts moving to <paramref name="v"/> (no-op if already going there).</summary>
    Public Sub MoveTo(v As Single)
        If v = toValue AndAlso (Value = v OrElse durMs > 0) Then Exit Sub
        toValue = v
        If Not M3Anim.Enabled Then
            Value = v
            onChange?.Invoke()
            Exit Sub
        End If
        fromValue = Value
        startTime = M3Anim.Now
        durMs = M3Anim.Duration(BaseDuration * Math.Max(0.35, Math.Min(1.0, Math.Abs(v - fromValue))))
        M3Anim.Register(Me)
    End Sub

    ''' <summary>Sets the value at once.</summary>
    Public Sub Jump(v As Single)
        toValue = v
        Value = v
        durMs = 0
    End Sub

    Friend Function [Step](t As Double) As Boolean
        Dim p As Double = If(durMs <= 0, 1, (t - startTime) / durMs)
        If p >= 1 Then
            Value = toValue
            durMs = 0
            onChange?.Invoke()
            Return True
        End If
        Value = CSng(fromValue + (toValue - fromValue) * M3Anim.EaseOut(p))
        onChange?.Invoke()
        Return False
    End Function

End Class

''' <summary>
''' Material ripples of a control: a circle that grows from the click point and fades out.
''' </summary>
Public NotInheritable Class M3Ripples

    Private Class Wave
        Public X As Single
        Public Y As Single
        Public MaxR As Single
        Public Start As Double
        Public Released As Double = -1
    End Class

    Private ReadOnly waves As New List(Of Wave)()
    Private ReadOnly owner As Control
    Private ReadOnly invalidator As Action
    Private ReadOnly ticker As Func(Of Boolean)

    Private Const GrowMs As Double = 420
    Private Const FadeMs As Double = 300

    Public Sub New(owner As Control, Optional invalidator As Action = Nothing)
        Me.owner = owner
        Me.invalidator = If(invalidator, Sub() owner.Invalidate())
        ticker = AddressOf Tick
    End Sub

    Public ReadOnly Property Active As Boolean
        Get
            Return waves.Count > 0
        End Get
    End Property

    ''' <summary>Starts a ripple at (x, y) that covers <paramref name="area"/>.</summary>
    Public Sub Press(x As Single, y As Single, area As RectangleF)
        If Not M3Anim.Enabled Then Exit Sub
        Dim dx As Single = Math.Max(x - area.Left, area.Right - x)
        Dim dy As Single = Math.Max(y - area.Top, area.Bottom - y)
        Dim w As New Wave()
        w.X = x
        w.Y = y
        w.MaxR = CSng(Math.Sqrt(dx * dx + dy * dy)) + 2
        w.Start = M3Anim.Now
        waves.Add(w)
        M3Anim.AddTicker(ticker)
    End Sub

    ''' <summary>The mouse went up: the waves fade out.</summary>
    Public Sub Release()
        Dim t As Double = M3Anim.Now
        For Each w As Wave In waves
            If w.Released < 0 Then w.Released = Math.Max(t, w.Start + M3Anim.Duration(GrowMs) * 0.45)
        Next
    End Sub

    Private Function Tick() As Boolean
        Dim t As Double = M3Anim.Now
        waves.RemoveAll(Function(w) w.Released >= 0 AndAlso t - w.Released > M3Anim.Duration(FadeMs))
        If owner.IsDisposed Then
            waves.Clear()
            Return False
        End If
        invalidator()
        Return waves.Count > 0
    End Function

    ''' <summary>Draws the waves inside the rounded rectangle <paramref name="clip"/> with the color of the content.</summary>
    Public Sub Draw(rt As ID2D1RenderTarget, c As Color, maxAlpha As Single, clip As RectangleF, radius As Single)
        Dim t As Double = M3Anim.Now
        For Each w As Wave In waves
            Dim p As Double = (t - w.Start) / M3Anim.Duration(GrowMs)
            Dim r As Single = CSng(w.MaxR * (0.15 + 0.85 * M3Anim.EaseOut(p)))
            Dim a As Single = maxAlpha
            If w.Released >= 0 AndAlso t > w.Released Then
                a *= CSng(Math.Max(0, 1 - (t - w.Released) / M3Anim.Duration(FadeMs)))
            End If
            M3Gfx.FillCircleInRound(rt, w.X, w.Y, r, clip, radius, c, a)
        Next
    End Sub

End Class
