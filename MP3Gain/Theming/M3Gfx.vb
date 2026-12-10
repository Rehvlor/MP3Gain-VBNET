'
'  M3Gfx.vb - Direct2D / DirectWrite drawing layer of the Material Design 3 look
'
'  All the themed controls draw through one shared ID2D1DCRenderTarget that is
'  bound to the HDC of the WinForms paint (double buffered), so they mix freely
'  with the normal controls. Coordinates are device pixels (the render target
'  runs at 96 DPI, so 1 DIP = 1 pixel); the controls scale their sizes with
'  M3Gfx.Scale(control).
'
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.Numerics
Imports System.Windows.Forms
Imports Vortice
Imports Vortice.DCommon
Imports Vortice.Direct2D1
Imports Vortice.DirectWrite
Imports Vortice.DXGI
Imports Vortice.Mathematics
Imports D2DFactoryType = Vortice.Direct2D1.FactoryType
Imports DWFactoryType = Vortice.DirectWrite.FactoryType
Imports DColor = System.Drawing.Color
Imports DRectangle = System.Drawing.Rectangle
Imports DRectangleF = System.Drawing.RectangleF
Imports DFontStyle = System.Drawing.FontStyle

''' <summary>Horizontal / vertical text alignment for <see cref="M3Gfx.Text"/>.</summary>
Public Enum M3Align
    Near = 0
    Center = 1
    Far = 2
End Enum

Public NotInheritable Class M3Gfx

    Private Shared _factory As ID2D1Factory
    Private Shared _dw As IDWriteFactory
    Private Shared _rt As ID2D1DCRenderTarget
    Private Shared _brush As ID2D1SolidColorBrush
    Private Shared _brushRt As ID2D1RenderTarget
    Private Shared _round As ID2D1StrokeStyle
    Private Shared ReadOnly formats As New Dictionary(Of String, IDWriteTextFormat)()
    Private Shared ReadOnly geometries As New Dictionary(Of String, ID2D1PathGeometry)(StringComparer.OrdinalIgnoreCase)

    ' current drawing session
    Private Shared sessGraphics As Graphics
    Private Shared sessHdc As IntPtr
    Private Shared sessDepth As Integer

    Private Sub New()
    End Sub

    ' ------------------------------------------------------------------ factories
    Public Shared ReadOnly Property Factory As ID2D1Factory
        Get
            If _factory Is Nothing Then
                _factory = D2D1.D2D1CreateFactory(Of ID2D1Factory)(D2DFactoryType.SingleThreaded, DebugLevel.None)
            End If
            Return _factory
        End Get
    End Property

    Public Shared ReadOnly Property DWrite As IDWriteFactory
        Get
            If _dw Is Nothing Then _dw = Vortice.DirectWrite.DWrite.DWriteCreateFactory(Of IDWriteFactory)(DWFactoryType.Shared)
            Return _dw
        End Get
    End Property

    Private Shared ReadOnly Property RoundStroke As ID2D1StrokeStyle
        Get
            If _round Is Nothing Then
                Dim p As New StrokeStyleProperties()
                p.StartCap = CapStyle.Round
                p.EndCap = CapStyle.Round
                p.LineJoin = LineJoin.Round
                p.DashCap = CapStyle.Round
                p.DashStyle = DashStyle.Solid
                p.MiterLimit = 10
                _round = Factory.CreateStrokeStyle(p)
            End If
            Return _round
        End Get
    End Property

    Private Shared Function NewTarget() As ID2D1DCRenderTarget
        Dim props As New RenderTargetProperties(RenderTargetType.Default,
                                                New Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Ignore),
                                                96.0F, 96.0F, RenderTargetUsage.GdiCompatible, Vortice.Direct2D1.FeatureLevel.Default)
        Dim rt As ID2D1DCRenderTarget = Factory.CreateDCRenderTarget(props)
        rt.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Cleartype
        rt.AntialiasMode = AntialiasMode.PerPrimitive
        Return rt
    End Function

    ''' <summary>Device pixels per logical pixel of a control (1.0 at 96 DPI).</summary>
    Public Shared Function Scale(c As Control) As Single
        If c Is Nothing Then Return 1.0F
        Return c.DeviceDpi / 96.0F
    End Function

    ' ------------------------------------------------------------------ session
    ''' <summary>
    ''' Starts drawing on <paramref name="g"/> in the area <paramref name="rc"/> (device pixels
    ''' of the Graphics). The drawing coordinates are the same as the Graphics ones.
    ''' Always pair with <see cref="EndDraw"/>. Returns Nothing if Direct2D is not available.
    ''' </summary>
    Public Shared Function BeginDraw(g As Graphics, rc As DRectangle) As ID2D1RenderTarget
        If sessDepth > 0 OrElse rc.Width <= 0 OrElse rc.Height <= 0 Then Return Nothing
        Try
            If _rt Is Nothing Then _rt = NewTarget()
            sessGraphics = g
            sessHdc = g.GetHdc()
            _rt.BindDC(sessHdc, New RawRect(rc.Left, rc.Top, rc.Right, rc.Bottom))
            _rt.BeginDraw()
            _rt.Transform = Matrix3x2.CreateTranslation(-rc.Left, -rc.Top)
            sessDepth = 1
            Return _rt
        Catch
            ReleaseSession()
            Return Nothing
        End Try
    End Function

    Public Shared Sub EndDraw()
        If sessDepth = 0 Then Exit Sub
        Try
            _rt.Transform = Matrix3x2.Identity
            Dim r As SharpGen.Runtime.Result = _rt.EndDraw()
            If r.Failure Then DropTarget()
        Catch
            DropTarget()
        Finally
            ReleaseSession()
        End Try
    End Sub

    Private Shared Sub ReleaseSession()
        sessDepth = 0
        If sessGraphics IsNot Nothing AndAlso sessHdc <> IntPtr.Zero Then
            Try
                sessGraphics.ReleaseHdc(sessHdc)
            Catch
            End Try
        End If
        sessGraphics = Nothing
        sessHdc = IntPtr.Zero
    End Sub

    ''' <summary>The render target was lost (driver reset...): it and its brush are made again next time.</summary>
    Private Shared Sub DropTarget()
        Try
            If _brush IsNot Nothing Then _brush.Dispose()
        Catch
        End Try
        _brush = Nothing
        _brushRt = Nothing
        Try
            If _rt IsNot Nothing Then _rt.Dispose()
        Catch
        End Try
        _rt = Nothing
    End Sub

    ' ------------------------------------------------------------------ colors and brushes
    Public Shared Function C4(c As DColor) As Color4
        Return New Color4(c.R / 255.0F, c.G / 255.0F, c.B / 255.0F, c.A / 255.0F)
    End Function

    Public Shared Function C4(c As DColor, alpha As Single) As Color4
        Return New Color4(c.R / 255.0F, c.G / 255.0F, c.B / 255.0F, Math.Max(0.0F, Math.Min(1.0F, alpha * c.A / 255.0F)))
    End Function

    ''' <summary>Shared solid brush of the render target, set to the color.</summary>
    Public Shared Function Brush(rt As ID2D1RenderTarget, c As DColor, Optional alpha As Single = 1.0F) As ID2D1SolidColorBrush
        If _brush Is Nothing OrElse _brushRt IsNot rt Then
            If _brush IsNot Nothing Then _brush.Dispose()
            _brush = rt.CreateSolidColorBrush(C4(c, alpha))
            _brushRt = rt
        Else
            _brush.Color = C4(c, alpha)
        End If
        Return _brush
    End Function

    ' ------------------------------------------------------------------ shapes
    Public Shared Function RR(x As Single, y As Single, w As Single, h As Single, radius As Single) As RoundedRectangle
        Dim r As Single = Math.Max(0.0F, Math.Min(radius, Math.Min(w, h) / 2.0F))
        Dim v As New RoundedRectangle()
        v.Rect = New RawRectF(x, y, x + w, y + h)
        v.RadiusX = r
        v.RadiusY = r
        Return v
    End Function

    Public Shared Sub FillRound(rt As ID2D1RenderTarget, rc As DRectangleF, radius As Single, c As DColor, Optional alpha As Single = 1.0F)
        If rc.Width <= 0 OrElse rc.Height <= 0 OrElse alpha <= 0.0F Then Exit Sub
        Dim v As RoundedRectangle = RR(rc.X, rc.Y, rc.Width, rc.Height, radius)
        If v.RadiusX <= 0.01F Then
            rt.FillRectangle(v.Rect, Brush(rt, c, alpha))
            Exit Sub
        End If
        ' (FillRoundedRectangle has two overloads Visual Basic cannot tell apart)
        Using geo As ID2D1RoundedRectangleGeometry = Factory.CreateRoundedRectangleGeometry(v)
            rt.FillGeometry(geo, Brush(rt, c, alpha), Nothing)
        End Using
    End Sub

    ''' <summary>Rounded outline drawn inside <paramref name="rc"/> (the stroke does not go out of it).</summary>
    Public Shared Sub StrokeRound(rt As ID2D1RenderTarget, rc As DRectangleF, radius As Single, c As DColor, width As Single, Optional alpha As Single = 1.0F)
        If rc.Width <= width OrElse rc.Height <= width OrElse alpha <= 0.0F Then Exit Sub
        Dim h As Single = width / 2.0F
        Dim v As RoundedRectangle = RR(rc.X + h, rc.Y + h, rc.Width - width, rc.Height - width, radius - h)
        rt.DrawRoundedRectangle(v, Brush(rt, c, alpha), width)
    End Sub

    Public Shared Sub FillRect(rt As ID2D1RenderTarget, rc As DRectangleF, c As DColor, Optional alpha As Single = 1.0F)
        If rc.Width <= 0 OrElse rc.Height <= 0 Then Exit Sub
        rt.FillRectangle(New RawRectF(rc.Left, rc.Top, rc.Right, rc.Bottom), Brush(rt, c, alpha))
    End Sub

    Public Shared Sub FillCircle(rt As ID2D1RenderTarget, cx As Single, cy As Single, r As Single, c As DColor, Optional alpha As Single = 1.0F)
        If r <= 0 OrElse alpha <= 0 Then Exit Sub
        rt.FillEllipse(New Ellipse(New Vector2(cx, cy), r, r), Brush(rt, c, alpha))
    End Sub

    Public Shared Sub StrokeCircle(rt As ID2D1RenderTarget, cx As Single, cy As Single, r As Single, c As DColor, width As Single, Optional alpha As Single = 1.0F)
        If r <= 0 OrElse alpha <= 0 Then Exit Sub
        rt.DrawEllipse(New Ellipse(New Vector2(cx, cy), r, r), Brush(rt, c, alpha), width)
    End Sub

    Public Shared Sub Line(rt As ID2D1RenderTarget, x1 As Single, y1 As Single, x2 As Single, y2 As Single, c As DColor, width As Single, Optional alpha As Single = 1.0F)
        rt.DrawLine(New Vector2(x1, y1), New Vector2(x2, y2), Brush(rt, c, alpha), width, RoundStroke)
    End Sub

    ''' <summary>A polyline with round caps (check marks...).</summary>
    Public Shared Sub Polyline(rt As ID2D1RenderTarget, pts() As PointF, c As DColor, width As Single, Optional alpha As Single = 1.0F)
        If pts Is Nothing OrElse pts.Length < 2 Then Exit Sub
        Using geo As ID2D1PathGeometry = Factory.CreatePathGeometry()
            Using sink As ID2D1GeometrySink = geo.Open()
                sink.BeginFigure(New Vector2(pts(0).X, pts(0).Y), FigureBegin.Hollow)
                For i As Integer = 1 To pts.Length - 1
                    sink.AddLine(New Vector2(pts(i).X, pts(i).Y))
                Next
                sink.EndFigure(FigureEnd.Open)
                sink.Close()
            End Using
            rt.DrawGeometry(geo, Brush(rt, c, alpha), width, RoundStroke)
        End Using
    End Sub

    ''' <summary>
    ''' A circle cut to a rounded rectangle (ripples): the two shapes are intersected into
    ''' one geometry, which works on every render target (no layers needed).
    ''' </summary>
    Public Shared Sub FillCircleInRound(rt As ID2D1RenderTarget, cx As Single, cy As Single, r As Single,
                                        clip As DRectangleF, radius As Single, c As DColor, Optional alpha As Single = 1.0F)
        If r <= 0 OrElse alpha <= 0 OrElse clip.Width <= 0 OrElse clip.Height <= 0 Then Exit Sub
        Using ell As ID2D1EllipseGeometry = Factory.CreateEllipseGeometry(New Ellipse(New Vector2(cx, cy), r, r))
            FillIntersect(rt, ell, clip, radius, c, alpha)
        End Using
    End Sub

    ''' <summary>A rectangle cut to a rounded rectangle (bands and shines inside bars).</summary>
    Public Shared Sub FillRectInRound(rt As ID2D1RenderTarget, rect As DRectangleF,
                                      clip As DRectangleF, radius As Single, c As DColor, Optional alpha As Single = 1.0F)
        If alpha <= 0 OrElse rect.Width <= 0 OrElse clip.Width <= 0 OrElse clip.Height <= 0 Then Exit Sub
        Using g As ID2D1RectangleGeometry = Factory.CreateRectangleGeometry(New Vortice.RawRectF(rect.Left, rect.Top, rect.Right, rect.Bottom))
            FillIntersect(rt, g, clip, radius, c, alpha)
        End Using
    End Sub

    Private Shared Sub FillIntersect(rt As ID2D1RenderTarget, shape As ID2D1Geometry,
                                     clip As DRectangleF, radius As Single, c As DColor, alpha As Single)
        Using rounded As ID2D1RoundedRectangleGeometry = Factory.CreateRoundedRectangleGeometry(RR(clip.X, clip.Y, clip.Width, clip.Height, radius))
            Using pg As ID2D1PathGeometry = Factory.CreatePathGeometry()
                Using sink As ID2D1GeometrySink = pg.Open()
                    shape.CombineWithGeometry(rounded, CombineMode.Intersect, sink)
                    sink.Close()
                End Using
                rt.FillGeometry(pg, Brush(rt, c, alpha), Nothing)
            End Using
        End Using
    End Sub
    Public Shared Sub PushClip(rt As ID2D1RenderTarget, rc As DRectangleF)
        rt.PushAxisAlignedClip(New RawRectF(rc.Left, rc.Top, rc.Right, rc.Bottom), AntialiasMode.Aliased)
    End Sub

    Public Shared Sub PopClipRect(rt As ID2D1RenderTarget)
        rt.PopAxisAlignedClip()
    End Sub

    ' ------------------------------------------------------------------ text
    ''' <summary>Font size of a WinForms font in device pixels for a control.</summary>
    Public Shared Function FontPx(f As Font, c As Control) As Single
        Return f.SizeInPoints * If(c IsNot Nothing, c.DeviceDpi, 96) / 72.0F
    End Function

    Private Shared Function GetFormat(family As String, sizePx As Single, weight As FontWeight, italic As Boolean,
                                      h As M3Align, v As M3Align, wrap As Boolean) As IDWriteTextFormat
        Dim key As String = String.Join("|", family, sizePx.ToString("0.00", CultureInfo.InvariantCulture),
                                        CInt(weight), italic, CInt(h), CInt(v), wrap)
        Dim tf As IDWriteTextFormat = Nothing
        If formats.TryGetValue(key, tf) Then Return tf
        tf = DWrite.CreateTextFormat(family, Nothing, weight,
                                     If(italic, Vortice.DirectWrite.FontStyle.Italic, Vortice.DirectWrite.FontStyle.Normal),
                                     FontStretch.Normal, sizePx, CultureInfo.CurrentUICulture.Name)
        tf.TextAlignment = If(h = M3Align.Center, TextAlignment.Center, If(h = M3Align.Far, TextAlignment.Trailing, TextAlignment.Leading))
        tf.ParagraphAlignment = If(v = M3Align.Center, ParagraphAlignment.Center, If(v = M3Align.Far, ParagraphAlignment.Far, ParagraphAlignment.Near))
        tf.WordWrapping = If(wrap, WordWrapping.Wrap, WordWrapping.NoWrap)
        If wrap Then
            ' compact lines (close to the Tahoma layout the windows were made for)
            tf.SetLineSpacing(LineSpacingMethod.Uniform, sizePx * 1.2F, sizePx * 0.95F)
        End If
        Try
            Dim sign As IDWriteInlineObject = DWrite.CreateEllipsisTrimmingSign(tf)
            Dim tr As New Trimming()
            tr.Granularity = TrimmingGranularity.Character
            tf.SetTrimming(tr, sign)
        Catch
        End Try
        formats(key) = tf
        Return tf
    End Function

    ''' <summary>"&amp;OK" -> "OK" ("&amp;&amp;" stays as one "&amp;").</summary>
    Public Shared Function StripMnemonic(s As String) As String
        If String.IsNullOrEmpty(s) OrElse s.IndexOf("&"c) < 0 Then Return If(s, "")
        Dim sb As New Text.StringBuilder(s.Length)
        Dim i As Integer = 0
        While i < s.Length
            Dim ch As Char = s(i)
            If ch = "&"c AndAlso i + 1 < s.Length Then
                Dim nx As Char = s(i + 1)
                If nx = "&"c Then
                    sb.Append("&"c)
                    i += 2
                    Continue While
                ElseIf Not Char.IsWhiteSpace(nx) Then
                    ' mnemonic marker: dropped
                    i += 1
                    Continue While
                End If
            End If
            sb.Append(ch)
            i += 1
        End While
        Return sb.ToString()
    End Function

    Public Shared Function Weight(f As Font, Optional semibold As Boolean = False) As FontWeight
        If f.Bold Then Return FontWeight.Bold
        Return If(semibold, FontWeight.SemiBold, FontWeight.Normal)
    End Function

    ''' <summary>Draws text with DirectWrite (ClearType, trimmed with an ellipsis).</summary>
    Public Shared Sub Text(rt As ID2D1RenderTarget, s As String, f As Font, c As Control, rc As DRectangleF, color As DColor,
                           Optional h As M3Align = M3Align.Near, Optional v As M3Align = M3Align.Center,
                           Optional wrap As Boolean = False, Optional weight As FontWeight = CType(-1, FontWeight),
                           Optional alpha As Single = 1.0F, Optional sizePx As Single = 0)
        If String.IsNullOrEmpty(s) OrElse rc.Width <= 0 OrElse rc.Height <= 0 OrElse alpha <= 0 Then Exit Sub
        If CInt(weight) < 0 Then weight = If(f.Bold, FontWeight.Bold, FontWeight.Normal)
        If sizePx <= 0 Then sizePx = FontPx(f, c)
        Dim tf As IDWriteTextFormat = GetFormat(f.FontFamily.Name, sizePx, weight, f.Italic, h, v, wrap)
        rt.DrawText(s, tf, New Vortice.Mathematics.Rect(rc.X, rc.Y, rc.Width, rc.Height), Brush(rt, color, alpha), DrawTextOptions.Clip)
    End Sub

    ''' <summary>Width and height of a text in device pixels.</summary>
    Public Shared Function Measure(s As String, f As Font, c As Control, Optional weight As FontWeight = CType(-1, FontWeight),
                                   Optional maxWidth As Single = 100000.0F, Optional wrap As Boolean = False) As SizeF
        If String.IsNullOrEmpty(s) Then Return SizeF.Empty
        If CInt(weight) < 0 Then weight = If(f.Bold, FontWeight.Bold, FontWeight.Normal)
        Try
            Dim tf As IDWriteTextFormat = GetFormat(f.FontFamily.Name, FontPx(f, c), weight, f.Italic, M3Align.Near, M3Align.Near, wrap)
            Using tl As IDWriteTextLayout = DWrite.CreateTextLayout(s, tf, maxWidth, 100000.0F)
                Dim m As TextMetrics = tl.Metrics
                Return New SizeF(m.WidthIncludingTrailingWhitespace, m.Height)
            End Using
        Catch
            Dim sz As System.Drawing.Size = TextRenderer.MeasureText(s, f)
            Return New SizeF(sz.Width, sz.Height)
        End Try
    End Function

    ' ------------------------------------------------------------------ icons
    ''' <summary>True if the icon exists in <see cref="M3IconData"/>.</summary>
    Public Shared Function HasIcon(name As String) As Boolean
        Return Not String.IsNullOrEmpty(name) AndAlso M3IconData.Paths.ContainsKey(name)
    End Function

    Private Shared Function IconGeometry(name As String) As ID2D1PathGeometry
        Dim geo As ID2D1PathGeometry = Nothing
        If geometries.TryGetValue(name, geo) Then Return geo
        Dim data As String = Nothing
        If Not M3IconData.Paths.TryGetValue(name, data) Then Return Nothing
        geo = Factory.CreatePathGeometry()
        Using sink As ID2D1GeometrySink = geo.Open()
            sink.SetFillMode(FillMode.Winding)
            SvgPath.Build(data, sink)
            sink.Close()
        End Using
        geometries(name) = geo
        Return geo
    End Function

    ''' <summary>
    ''' Draws a Material Symbol in the square (x, y, size, size). <paramref name="rotation"/> in degrees
    ''' around the center, <paramref name="scaleBy"/> around the center (1 = normal).
    ''' </summary>
    Public Shared Sub Icon(rt As ID2D1RenderTarget, name As String, x As Single, y As Single, size As Single, c As DColor,
                           Optional alpha As Single = 1.0F, Optional rotation As Single = 0, Optional scaleBy As Single = 1.0F)
        If size <= 0 OrElse alpha <= 0 Then Exit Sub
        Dim geo As ID2D1PathGeometry = IconGeometry(name)
        If geo Is Nothing Then Exit Sub
        Dim old As Matrix3x2 = rt.Transform
        Dim s As Single = size / 960.0F
        ' viewBox 0 -960 960 960: move y up by 960 units, then to (x, y)
        Dim m As Matrix3x2 = Matrix3x2.CreateTranslation(0, 960.0F) * Matrix3x2.CreateScale(s)
        If rotation <> 0 OrElse scaleBy <> 1.0F Then
            Dim center As New Vector2(size / 2.0F, size / 2.0F)
            m = m * Matrix3x2.CreateScale(scaleBy, center) * Matrix3x2.CreateRotation(CSng(rotation * Math.PI / 180.0), center)
        End If
        m = m * Matrix3x2.CreateTranslation(x, y) * old
        rt.Transform = m
        rt.FillGeometry(geo, Brush(rt, c, alpha), Nothing)
        rt.Transform = old
    End Sub

    ''' <summary>
    ''' A Material Symbol rendered by Direct2D into a 32-bit GDI+ bitmap with alpha,
    ''' for the places that need an Image (tool bar, menus). The icon is drawn white on
    ''' black and the coverage becomes the alpha channel of the given color.
    ''' </summary>
    Public Shared Function IconBitmap(name As String, sizePx As Integer, c As DColor) As Bitmap
        If sizePx <= 0 OrElse Not HasIcon(name) Then Return Nothing
        Dim cover As New Bitmap(sizePx, sizePx, Imaging.PixelFormat.Format32bppRgb)
        Dim ok As Boolean = False
        Using g As Graphics = Graphics.FromImage(cover)
            g.Clear(DColor.Black)
            Dim rt As ID2D1RenderTarget = BeginDraw(g, New DRectangle(0, 0, sizePx, sizePx))
            If rt IsNot Nothing Then
                rt.Clear(New Color4(0, 0, 0, 1))
                rt.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale
                Icon(rt, name, 0, 0, sizePx, DColor.White)
                EndDraw()
                rt.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Cleartype
                ok = True
            End If
        End Using
        If Not ok Then
            cover.Dispose()
            Return Nothing
        End If

        Dim result As New Bitmap(sizePx, sizePx, Imaging.PixelFormat.Format32bppArgb)
        Dim rc As New DRectangle(0, 0, sizePx, sizePx)
        Dim src As BitmapData = cover.LockBits(rc, ImageLockMode.ReadOnly, Imaging.PixelFormat.Format32bppRgb)
        Dim dst As BitmapData = result.LockBits(rc, ImageLockMode.WriteOnly, Imaging.PixelFormat.Format32bppArgb)
        Try
            Dim n As Integer = src.Stride * sizePx
            Dim a(n - 1) As Byte
            Dim b(dst.Stride * sizePx - 1) As Byte
            Runtime.InteropServices.Marshal.Copy(src.Scan0, a, 0, n)
            For yy As Integer = 0 To sizePx - 1
                For xx As Integer = 0 To sizePx - 1
                    Dim i As Integer = yy * src.Stride + xx * 4
                    Dim j As Integer = yy * dst.Stride + xx * 4
                    Dim cov As Integer = Math.Max(a(i), Math.Max(a(i + 1), a(i + 2)))
                    b(j) = c.B
                    b(j + 1) = c.G
                    b(j + 2) = c.R
                    b(j + 3) = CByte(cov * c.A \ 255)
                Next
            Next
            Runtime.InteropServices.Marshal.Copy(b, 0, dst.Scan0, b.Length)
        Finally
            cover.UnlockBits(src)
            result.UnlockBits(dst)
            cover.Dispose()
        End Try
        Return result
    End Function

    ' ------------------------------------------------------------------ color math
    Public Shared Function Blend(a As DColor, b As DColor, t As Single) As DColor
        t = Math.Max(0.0F, Math.Min(1.0F, t))
        Return DColor.FromArgb(CInt(a.A + (CInt(b.A) - a.A) * t), CInt(a.R + (CInt(b.R) - a.R) * t),
                               CInt(a.G + (CInt(b.G) - a.G) * t), CInt(a.B + (CInt(b.B) - a.B) * t))
    End Function

    ''' <summary>The color of <paramref name="layer"/> laid with an opacity on <paramref name="baseColor"/> (M3 state layers).</summary>
    Public Shared Function Over(baseColor As DColor, layer As DColor, opacity As Single) As DColor
        Return Blend(baseColor, DColor.FromArgb(255, layer), opacity)
    End Function

End Class

''' <summary>SVG path data ("M10 10h20v20z"...) to a Direct2D geometry sink.</summary>
Friend NotInheritable Class SvgPath

    Private ReadOnly s As String
    Private pos As Integer

    Private Sub New(data As String)
        s = data
    End Sub

    Public Shared Sub Build(data As String, sink As ID2D1GeometrySink)
        Dim p As New SvgPath(data)
        p.Run(sink)
    End Sub

    Private Sub SkipSep()
        While pos < s.Length AndAlso (Char.IsWhiteSpace(s(pos)) OrElse s(pos) = ","c)
            pos += 1
        End While
    End Sub

    Private Function AtNumber() As Boolean
        SkipSep()
        If pos >= s.Length Then Return False
        Dim ch As Char = s(pos)
        Return Char.IsDigit(ch) OrElse ch = "-"c OrElse ch = "+"c OrElse ch = "."c
    End Function

    Private Function Num() As Single
        SkipSep()
        Dim start As Integer = pos
        If pos < s.Length AndAlso (s(pos) = "-"c OrElse s(pos) = "+"c) Then pos += 1
        Dim dot As Boolean = False
        While pos < s.Length
            Dim ch As Char = s(pos)
            If Char.IsDigit(ch) Then
                pos += 1
            ElseIf ch = "."c AndAlso Not dot Then
                dot = True
                pos += 1
            ElseIf (ch = "e"c OrElse ch = "E"c) Then
                pos += 1
                If pos < s.Length AndAlso (s(pos) = "-"c OrElse s(pos) = "+"c) Then pos += 1
            Else
                Exit While
            End If
        End While
        Return Single.Parse(s.Substring(start, pos - start), CultureInfo.InvariantCulture)
    End Function

    Private Function Flag() As Boolean
        SkipSep()
        Dim ch As Char = s(pos)
        pos += 1
        Return ch = "1"c
    End Function

    Private Sub Run(sink As ID2D1GeometrySink)
        Dim cur As Vector2 = Vector2.Zero
        Dim start As Vector2 = Vector2.Zero
        Dim lastCtrl As Vector2 = Vector2.Zero
        Dim lastCmd As Char = " "c
        Dim open As Boolean = False
        Dim cmd As Char = " "c

        While True
            SkipSep()
            If pos >= s.Length Then Exit While
            If Char.IsLetter(s(pos)) AndAlso s(pos) <> "e"c AndAlso s(pos) <> "E"c Then
                cmd = s(pos)
                pos += 1
            ElseIf cmd = " "c Then
                Exit While
            End If

            Dim rel As Boolean = Char.IsLower(cmd)
            Dim o As Vector2 = If(rel, cur, Vector2.Zero)
            Select Case Char.ToUpperInvariant(cmd)
                Case "M"c
                    If open Then sink.EndFigure(FigureEnd.Open)
                    Dim x As Single = Num(), y As Single = Num()
                    cur = New Vector2(o.X + x, o.Y + y)
                    start = cur
                    sink.BeginFigure(cur, FigureBegin.Filled)
                    open = True
                    ' following pairs are line-tos
                    cmd = If(rel, "l"c, "L"c)
                    lastCmd = "M"c
                    Continue While
                Case "L"c
                    Dim x As Single = Num(), y As Single = Num()
                    cur = New Vector2(o.X + x, o.Y + y)
                    sink.AddLine(cur)
                Case "H"c
                    Dim x As Single = Num()
                    cur = New Vector2(If(rel, cur.X + x, x), cur.Y)
                    sink.AddLine(cur)
                Case "V"c
                    Dim y As Single = Num()
                    cur = New Vector2(cur.X, If(rel, cur.Y + y, y))
                    sink.AddLine(cur)
                Case "C"c
                    Dim p1 As New Vector2(o.X + Num(), 0) : p1.Y = o.Y + Num()
                    Dim p2 As New Vector2(o.X + Num(), 0) : p2.Y = o.Y + Num()
                    Dim p3 As New Vector2(o.X + Num(), 0) : p3.Y = o.Y + Num()
                    sink.AddBezier(New BezierSegment(p1, p2, p3))
                    lastCtrl = p2
                    cur = p3
                Case "S"c
                    Dim p1 As Vector2 = If("CcSs".IndexOf(lastCmd) >= 0, cur * 2 - lastCtrl, cur)
                    Dim p2 As New Vector2(o.X + Num(), 0) : p2.Y = o.Y + Num()
                    Dim p3 As New Vector2(o.X + Num(), 0) : p3.Y = o.Y + Num()
                    sink.AddBezier(New BezierSegment(p1, p2, p3))
                    lastCtrl = p2
                    cur = p3
                Case "Q"c
                    Dim p1 As New Vector2(o.X + Num(), 0) : p1.Y = o.Y + Num()
                    Dim p2 As New Vector2(o.X + Num(), 0) : p2.Y = o.Y + Num()
                    Dim q As New QuadraticBezierSegment()
                    q.Point1 = p1
                    q.Point2 = p2
                    sink.AddQuadraticBezier(q)
                    lastCtrl = p1
                    cur = p2
                Case "T"c
                    Dim p1 As Vector2 = If("QqTt".IndexOf(lastCmd) >= 0, cur * 2 - lastCtrl, cur)
                    Dim p2 As New Vector2(o.X + Num(), 0) : p2.Y = o.Y + Num()
                    Dim q As New QuadraticBezierSegment()
                    q.Point1 = p1
                    q.Point2 = p2
                    sink.AddQuadraticBezier(q)
                    lastCtrl = p1
                    cur = p2
                Case "A"c
                    Dim rx As Single = Num(), ry As Single = Num(), rot As Single = Num()
                    Dim large As Boolean = Flag(), sweep As Boolean = Flag()
                    Dim p As New Vector2(o.X + Num(), 0) : p.Y = o.Y + Num()
                    sink.AddArc(New ArcSegment(p, New Vortice.Mathematics.Size(Math.Abs(rx), Math.Abs(ry)), rot,
                                               If(sweep, SweepDirection.Clockwise, SweepDirection.CounterClockwise),
                                               If(large, ArcSize.Large, ArcSize.Small)))
                    cur = p
                Case "Z"c
                    If open Then sink.EndFigure(FigureEnd.Closed)
                    open = False
                    cur = start
                    lastCmd = "Z"c
                    ' numbers right after Z are not valid SVG: stop there
                    If AtNumber() Then Exit While
                    Continue While
                Case Else
                    Exit While
            End Select
            lastCmd = cmd
        End While
        If open Then sink.EndFigure(FigureEnd.Open)
    End Sub

End Class
