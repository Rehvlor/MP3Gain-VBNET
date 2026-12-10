'
'  M3Skin.vb - a skin: the Material Design 3 color roles plus shape, font and
'  motion settings. Skins are saved as JSON files (*.m3skin) in
'  %APPDATA%\MP3GainConvert\Skins; the built-in ones are made in code.
'
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Text.Json
Imports System.Text.Json.Nodes

''' <summary>The color roles of Material Design 3 used by the program.</summary>
Public Enum M3Role
    Primary
    OnPrimary
    PrimaryContainer
    OnPrimaryContainer
    Secondary
    OnSecondary
    SecondaryContainer
    OnSecondaryContainer
    Tertiary
    OnTertiary
    TertiaryContainer
    OnTertiaryContainer
    [Error]
    OnError
    ErrorContainer
    OnErrorContainer
    Surface
    SurfaceDim
    SurfaceContainerLowest
    SurfaceContainerLow
    SurfaceContainer
    SurfaceContainerHigh
    SurfaceContainerHighest
    OnSurface
    OnSurfaceVariant
    Outline
    OutlineVariant
    InverseSurface
    InverseOnSurface
    InversePrimary
End Enum

Public NotInheritable Class M3Skin

    Public Const FileExtension As String = ".m3skin"
    Public Shared ReadOnly RoleCount As Integer = [Enum].GetValues(GetType(M3Role)).Length

    Private ReadOnly colors(RoleCount - 1) As Color

    Public Property Name As String = "Skin"
    ''' <summary>Skins with the same family are the light and dark versions of one look.</summary>
    Public Property Family As String = ""
    Public Property IsDark As Boolean
    Public Property Seed As Color = Color.FromArgb(&H8F, &H24, &H1E)
    Public Property FontFamily As String = "Segoe UI"
    Public Property FontSize As Single = 8.25F
    ''' <summary>Corner radius of cards, lists and windows parts (logical pixels).</summary>
    Public Property CornerRadius As Single = 16
    ''' <summary>Corner radius of text fields, combo boxes and menus (logical pixels).</summary>
    Public Property ControlRadius As Single = 10
    ''' <summary>Fully rounded (pill) buttons, as in M3; otherwise ControlRadius.</summary>
    Public Property PillButtons As Boolean = True
    Public Property Animations As Boolean = True
    ''' <summary>1 = normal, 2 = twice as fast, 0.5 = slower.</summary>
    Public Property AnimationSpeed As Double = 1.0
    ''' <summary>True for the skins made in code (they cannot be overwritten or deleted).</summary>
    Public Property BuiltIn As Boolean
    ''' <summary>File the skin was loaded from / saved to (user skins).</summary>
    Public Property FilePath As String = ""

    Default Public Property Item(role As M3Role) As Color
        Get
            Return colors(CInt(role))
        End Get
        Set(value As Color)
            colors(CInt(role)) = Color.FromArgb(255, value)
        End Set
    End Property

    Public Function Clone() As M3Skin
        Dim s As New M3Skin()
        For i As Integer = 0 To RoleCount - 1
            s.colors(i) = colors(i)
        Next
        s.Name = Name
        s.Family = Family
        s.IsDark = IsDark
        s.Seed = Seed
        s.FontFamily = FontFamily
        s.FontSize = FontSize
        s.CornerRadius = CornerRadius
        s.ControlRadius = ControlRadius
        s.PillButtons = PillButtons
        s.Animations = Animations
        s.AnimationSpeed = AnimationSpeed
        s.BuiltIn = BuiltIn
        s.FilePath = FilePath
        Return s
    End Function

    ''' <summary>Colors of <paramref name="a"/> moved toward <paramref name="b"/> (t = 0..1), for the skin cross-fade.</summary>
    Public Shared Function Lerp(a As M3Skin, b As M3Skin, t As Single) As M3Skin
        Dim s As M3Skin = b.Clone()
        For i As Integer = 0 To RoleCount - 1
            s.colors(i) = M3Gfx.Blend(a.colors(i), b.colors(i), t)
        Next
        s.IsDark = If(t < 0.5F, a.IsDark, b.IsDark)
        Return s
    End Function

    Public Overrides Function ToString() As String
        Return Name
    End Function

    ' ------------------------------------------------------------------ JSON
    Public Shared Function ToHex(c As Color) As String
        Return "#" & c.R.ToString("X2") & c.G.ToString("X2") & c.B.ToString("X2")
    End Function

    Public Shared Function FromHex(s As String, fallback As Color) As Color
        Try
            s = s.Trim().TrimStart("#"c)
            If s.Length = 3 Then s = String.Concat(s(0), s(0), s(1), s(1), s(2), s(2))
            If s.Length <> 6 Then Return fallback
            Return Color.FromArgb(Integer.Parse(s.Substring(0, 2), NumberStyles.HexNumber),
                                  Integer.Parse(s.Substring(2, 2), NumberStyles.HexNumber),
                                  Integer.Parse(s.Substring(4, 2), NumberStyles.HexNumber))
        Catch
            Return fallback
        End Try
    End Function

    ''' <summary>camelCase name of a role in the JSON file ("primaryContainer").</summary>
    Public Shared Function RoleKey(r As M3Role) As String
        Dim n As String = r.ToString()
        Return Char.ToLowerInvariant(n(0)) & n.Substring(1)
    End Function

    Public Function ToJson() As String
        Dim o As New JsonObject()
        o("name") = Name
        o("family") = Family
        o("dark") = IsDark
        o("seed") = ToHex(Seed)
        o("fontFamily") = FontFamily
        o("fontSize") = FontSize
        o("cornerRadius") = CornerRadius
        o("controlRadius") = ControlRadius
        o("pillButtons") = PillButtons
        o("animations") = Animations
        o("animationSpeed") = AnimationSpeed
        Dim cs As New JsonObject()
        For Each r As M3Role In [Enum].GetValues(GetType(M3Role))
            cs(RoleKey(r)) = ToHex(Me(r))
        Next
        o("colors") = cs
        Return o.ToJsonString(New JsonSerializerOptions With {.WriteIndented = True})
    End Function

    ''' <summary>Reads a skin; missing colors come from the palette of its seed color.</summary>
    Public Shared Function FromJson(json As String) As M3Skin
        Dim o As JsonObject = JsonNode.Parse(json).AsObject()
        Dim dark As Boolean = GetBool(o, "dark", False)
        Dim seed As Color = FromHex(GetStr(o, "seed", "#8F241E"), Color.FromArgb(&H8F, &H24, &H1E))
        Dim s As M3Skin = FromSeed(GetStr(o, "name", "Skin"), seed, dark)
        s.Family = GetStr(o, "family", s.Name)
        s.FontFamily = GetStr(o, "fontFamily", s.FontFamily)
        s.FontSize = CSng(GetNum(o, "fontSize", s.FontSize))
        s.CornerRadius = CSng(GetNum(o, "cornerRadius", s.CornerRadius))
        s.ControlRadius = CSng(GetNum(o, "controlRadius", s.ControlRadius))
        s.PillButtons = GetBool(o, "pillButtons", s.PillButtons)
        s.Animations = GetBool(o, "animations", s.Animations)
        s.AnimationSpeed = GetNum(o, "animationSpeed", s.AnimationSpeed)
        Dim cs As JsonObject = TryCast(o("colors"), JsonObject)
        If cs IsNot Nothing Then
            For Each r As M3Role In [Enum].GetValues(GetType(M3Role))
                Dim v As String = GetStr(cs, RoleKey(r), Nothing)
                If v IsNot Nothing Then s(r) = FromHex(v, s(r))
            Next
        End If
        If s.FontSize < 6 OrElse s.FontSize > 16 Then s.FontSize = 8.25F
        s.CornerRadius = Math.Max(0, Math.Min(32, s.CornerRadius))
        s.ControlRadius = Math.Max(0, Math.Min(24, s.ControlRadius))
        s.AnimationSpeed = Math.Max(0.25, Math.Min(4, s.AnimationSpeed))
        Return s
    End Function

    Private Shared Function GetStr(o As JsonObject, k As String, d As String) As String
        Try
            Dim n As JsonNode = o(k)
            If n Is Nothing Then Return d
            Return n.GetValue(Of String)()
        Catch
            Return d
        End Try
    End Function

    Private Shared Function GetBool(o As JsonObject, k As String, d As Boolean) As Boolean
        Try
            Dim n As JsonNode = o(k)
            If n Is Nothing Then Return d
            Return n.GetValue(Of Boolean)()
        Catch
            Return d
        End Try
    End Function

    Private Shared Function GetNum(o As JsonObject, k As String, d As Double) As Double
        Try
            Dim n As JsonNode = o(k)
            If n Is Nothing Then Return d
            Return n.GetValue(Of Double)()
        Catch
            Return d
        End Try
    End Function

    Public Sub Save(path As String)
        Directory.CreateDirectory(IO.Path.GetDirectoryName(path))
        File.WriteAllText(path, ToJson(), New Text.UTF8Encoding(False))
        FilePath = path
    End Sub

    Public Shared Function Load(path As String) As M3Skin
        Dim s As M3Skin = FromJson(File.ReadAllText(path))
        s.FilePath = path
        s.BuiltIn = False
        Return s
    End Function

    ' ------------------------------------------------------------------ palettes
    ''' <summary>
    ''' A full scheme made from one color, like Material's "tonal spot": tones are CIE L*
    ''' (as in HCT), hue and chroma come from the seed.
    ''' </summary>
    Public Shared Function FromSeed(name As String, seed As Color, dark As Boolean) As M3Skin
        Dim s As New M3Skin()
        s.Name = name
        s.Family = name
        s.IsDark = dark
        s.Seed = seed

        Dim lab As Double() = Tone.ToLab(seed)
        Dim c As Double = Math.Sqrt(lab(1) * lab(1) + lab(2) * lab(2))
        Dim h As Double = Math.Atan2(lab(2), lab(1)) * 180 / Math.PI
        Dim pc As Double = If(c < 10, c, Math.Max(c, 48))
        Dim P As New Tone(h, pc)
        Dim S2 As New Tone(h, Math.Min(pc / 3, 18))
        Dim T As New Tone(h + 60, Math.Min(Math.Max(pc * 0.6, If(c < 10, c, 24)), 40))
        Dim N As New Tone(h, Math.Min(c, 5))
        Dim NV As New Tone(h, Math.Min(c, 10))

        If Not dark Then
            s(M3Role.Primary) = P(40) : s(M3Role.OnPrimary) = P(100)
            s(M3Role.PrimaryContainer) = P(90) : s(M3Role.OnPrimaryContainer) = P(10)
            s(M3Role.Secondary) = S2(40) : s(M3Role.OnSecondary) = S2(100)
            s(M3Role.SecondaryContainer) = S2(90) : s(M3Role.OnSecondaryContainer) = S2(10)
            s(M3Role.Tertiary) = T(40) : s(M3Role.OnTertiary) = T(100)
            s(M3Role.TertiaryContainer) = T(90) : s(M3Role.OnTertiaryContainer) = T(10)
            s(M3Role.Error) = Color.FromArgb(&HBA, &H1A, &H1A) : s(M3Role.OnError) = Color.White
            s(M3Role.ErrorContainer) = Color.FromArgb(&HFF, &HDA, &HD6) : s(M3Role.OnErrorContainer) = Color.FromArgb(&H41, &H0, &H2)
            s(M3Role.Surface) = N(98) : s(M3Role.SurfaceDim) = N(87)
            s(M3Role.SurfaceContainerLowest) = N(100) : s(M3Role.SurfaceContainerLow) = N(96)
            s(M3Role.SurfaceContainer) = N(94) : s(M3Role.SurfaceContainerHigh) = N(92)
            s(M3Role.SurfaceContainerHighest) = N(90)
            s(M3Role.OnSurface) = N(10) : s(M3Role.OnSurfaceVariant) = NV(30)
            s(M3Role.Outline) = NV(50) : s(M3Role.OutlineVariant) = NV(80)
            s(M3Role.InverseSurface) = N(20) : s(M3Role.InverseOnSurface) = N(95)
            s(M3Role.InversePrimary) = P(80)
        Else
            s(M3Role.Primary) = P(80) : s(M3Role.OnPrimary) = P(20)
            s(M3Role.PrimaryContainer) = P(30) : s(M3Role.OnPrimaryContainer) = P(90)
            s(M3Role.Secondary) = S2(80) : s(M3Role.OnSecondary) = S2(20)
            s(M3Role.SecondaryContainer) = S2(30) : s(M3Role.OnSecondaryContainer) = S2(90)
            s(M3Role.Tertiary) = T(80) : s(M3Role.OnTertiary) = T(20)
            s(M3Role.TertiaryContainer) = T(30) : s(M3Role.OnTertiaryContainer) = T(90)
            s(M3Role.Error) = Color.FromArgb(&HFF, &HB4, &HAB) : s(M3Role.OnError) = Color.FromArgb(&H69, &H0, &H5)
            s(M3Role.ErrorContainer) = Color.FromArgb(&H93, &H0, &HA) : s(M3Role.OnErrorContainer) = Color.FromArgb(&HFF, &HDA, &HD6)
            s(M3Role.Surface) = N(6) : s(M3Role.SurfaceDim) = N(6)
            s(M3Role.SurfaceContainerLowest) = N(4) : s(M3Role.SurfaceContainerLow) = N(10)
            s(M3Role.SurfaceContainer) = N(12) : s(M3Role.SurfaceContainerHigh) = N(17)
            s(M3Role.SurfaceContainerHighest) = N(22)
            s(M3Role.OnSurface) = N(90) : s(M3Role.OnSurfaceVariant) = NV(80)
            s(M3Role.Outline) = NV(60) : s(M3Role.OutlineVariant) = NV(30)
            s(M3Role.InverseSurface) = N(90) : s(M3Role.InverseOnSurface) = N(20)
            s(M3Role.InversePrimary) = P(40)
        End If
        Return s
    End Function

    ''' <summary>The skins that come with the program.</summary>
    Public Shared Function BuiltInSkins() As List(Of M3Skin)
        Dim list As New List(Of M3Skin)()

        ' "Crimson": the palette of the reference design (editar_jogo_material_design_3.html)
        Dim cl As M3Skin = FromSeed("Crimson", Color.FromArgb(&H8F, &H24, &H1E), False)
        SetHex(cl, M3Role.Primary, "8F241E") : SetHex(cl, M3Role.OnPrimary, "FFFFFF")
        SetHex(cl, M3Role.PrimaryContainer, "FFDAD6") : SetHex(cl, M3Role.OnPrimaryContainer, "3B0806")
        SetHex(cl, M3Role.Secondary, "535E78") : SetHex(cl, M3Role.OnSecondary, "FFFFFF")
        SetHex(cl, M3Role.SecondaryContainer, "D8E2FF") : SetHex(cl, M3Role.OnSecondaryContainer, "0F1B32")
        SetHex(cl, M3Role.Surface, "FCF8F8") : SetHex(cl, M3Role.SurfaceDim, "DDD9D9")
        SetHex(cl, M3Role.SurfaceContainerLowest, "FFFFFF") : SetHex(cl, M3Role.SurfaceContainerLow, "F6F2F2")
        SetHex(cl, M3Role.SurfaceContainer, "F1ECEC") : SetHex(cl, M3Role.SurfaceContainerHigh, "EBE7E7")
        SetHex(cl, M3Role.SurfaceContainerHighest, "E5E1E1")
        SetHex(cl, M3Role.OnSurface, "1C1B1B") : SetHex(cl, M3Role.OnSurfaceVariant, "4F4443")
        SetHex(cl, M3Role.Outline, "817473") : SetHex(cl, M3Role.OutlineVariant, "D3C3C2")
        SetHex(cl, M3Role.InverseSurface, "323030") : SetHex(cl, M3Role.InverseOnSurface, "F4EFEF")
        SetHex(cl, M3Role.InversePrimary, "FFB4AB")
        cl.Name = "Crimson Light"
        cl.Family = "Crimson"
        list.Add(cl)

        Dim cd As M3Skin = FromSeed("Crimson", Color.FromArgb(&H8F, &H24, &H1E), True)
        SetHex(cd, M3Role.Primary, "FFB4AB") : SetHex(cd, M3Role.OnPrimary, "56110E")
        SetHex(cd, M3Role.PrimaryContainer, "731A16") : SetHex(cd, M3Role.OnPrimaryContainer, "FFDAD6")
        SetHex(cd, M3Role.Secondary, "BBC6E4") : SetHex(cd, M3Role.OnSecondary, "253048")
        SetHex(cd, M3Role.SecondaryContainer, "3B465F") : SetHex(cd, M3Role.OnSecondaryContainer, "D8E2FF")
        SetHex(cd, M3Role.Surface, "141313") : SetHex(cd, M3Role.SurfaceDim, "141313")
        SetHex(cd, M3Role.SurfaceContainerLowest, "0F0E0E") : SetHex(cd, M3Role.SurfaceContainerLow, "1C1B1B")
        SetHex(cd, M3Role.SurfaceContainer, "211F1F") : SetHex(cd, M3Role.SurfaceContainerHigh, "2B2929")
        SetHex(cd, M3Role.SurfaceContainerHighest, "363434")
        SetHex(cd, M3Role.OnSurface, "E6E1E1") : SetHex(cd, M3Role.OnSurfaceVariant, "D3C3C2")
        SetHex(cd, M3Role.Outline, "9C8D8C") : SetHex(cd, M3Role.OutlineVariant, "4F4443")
        SetHex(cd, M3Role.InverseSurface, "E6E1E1") : SetHex(cd, M3Role.InverseOnSurface, "323030")
        SetHex(cd, M3Role.InversePrimary, "8F241E")
        cd.Name = "Crimson Dark"
        cd.Family = "Crimson"
        list.Add(cd)

        For Each kv As KeyValuePair(Of String, String) In New Dictionary(Of String, String) From {
                {"Violet", "6750A4"}, {"Ocean", "0061A4"}, {"Teal", "006A6A"},
                {"Forest", "386A20"}, {"Amber", "8B5000"}, {"Rose", "984061"}, {"Graphite", "5F6368"}}
            Dim seed As Color = FromHex(kv.Value, Color.Gray)
            For Each dk As Boolean In {False, True}
                Dim s As M3Skin = FromSeed(kv.Key & If(dk, " Dark", " Light"), seed, dk)
                s.Family = kv.Key
                list.Add(s)
            Next
        Next

        For Each s As M3Skin In list
            s.BuiltIn = True
        Next
        Return list
    End Function

    Private Shared Sub SetHex(s As M3Skin, r As M3Role, hex As String)
        s(r) = FromHex(hex, s(r))
    End Sub

End Class

''' <summary>A tonal palette: one hue and chroma (CIE LCh), any tone (L* 0..100).</summary>
Friend NotInheritable Class Tone

    Private ReadOnly hue As Double
    Private ReadOnly chroma As Double

    Public Sub New(hueDeg As Double, chroma As Double)
        hue = hueDeg * Math.PI / 180
        Me.chroma = chroma
    End Sub

    Default Public ReadOnly Property Item(t As Double) As Color
        Get
            If t >= 100 Then Return Color.White
            If t <= 0 Then Return Color.Black
            ' less chroma until the color fits in sRGB
            Dim c As Double = chroma
            ' very light / dark tones cannot hold much chroma
            For i As Integer = 0 To 40
                Dim rgb As Double() = LabToRgb(t, c * Math.Cos(hue), c * Math.Sin(hue))
                If rgb(0) >= -0.0005 AndAlso rgb(0) <= 1.0005 AndAlso rgb(1) >= -0.0005 AndAlso rgb(1) <= 1.0005 AndAlso
                   rgb(2) >= -0.0005 AndAlso rgb(2) <= 1.0005 Then
                    Return Color.FromArgb(To255(rgb(0)), To255(rgb(1)), To255(rgb(2)))
                End If
                c *= 0.9
            Next
            Dim g As Double() = LabToRgb(t, 0, 0)
            Return Color.FromArgb(To255(g(0)), To255(g(1)), To255(g(2)))
        End Get
    End Property

    Private Shared Function To255(v As Double) As Integer
        Return CInt(Math.Round(Math.Max(0, Math.Min(1, v)) * 255))
    End Function

    Private Shared Function Lin(v As Double) As Double
        Return If(v <= 0.04045, v / 12.92, Math.Pow((v + 0.055) / 1.055, 2.4))
    End Function

    Private Shared Function Gam(v As Double) As Double
        Return If(v <= 0.0031308, 12.92 * v, 1.055 * Math.Pow(Math.Max(0, v), 1 / 2.4) - 0.055)
    End Function

    Private Const Xn As Double = 0.95047, Yn As Double = 1.0, Zn As Double = 1.08883

    Public Shared Function ToLab(c As Color) As Double()
        Dim r As Double = Lin(c.R / 255.0), g As Double = Lin(c.G / 255.0), b As Double = Lin(c.B / 255.0)
        Dim x As Double = (0.4124564 * r + 0.3575761 * g + 0.1804375 * b) / Xn
        Dim y As Double = (0.2126729 * r + 0.7151522 * g + 0.072175 * b) / Yn
        Dim z As Double = (0.0193339 * r + 0.119192 * g + 0.9503041 * b) / Zn
        Dim fx As Double = F(x), fy As Double = F(y), fz As Double = F(z)
        Return {116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)}
    End Function

    Private Shared Function F(t As Double) As Double
        Return If(t > 216.0 / 24389.0, Math.Pow(t, 1.0 / 3.0), (24389.0 / 27.0 * t + 16) / 116)
    End Function

    Private Shared Function FInv(t As Double) As Double
        Dim t3 As Double = t * t * t
        Return If(t3 > 216.0 / 24389.0, t3, (116 * t - 16) / (24389.0 / 27.0))
    End Function

    Private Shared Function LabToRgb(l As Double, a As Double, b As Double) As Double()
        Dim fy As Double = (l + 16) / 116
        Dim fx As Double = fy + a / 500
        Dim fz As Double = fy - b / 200
        Dim x As Double = FInv(fx) * Xn, y As Double = FInv(fy) * Yn, z As Double = FInv(fz) * Zn
        Dim r As Double = 3.2404542 * x - 1.5371385 * y - 0.4985314 * z
        Dim g As Double = -0.969266 * x + 1.8760108 * y + 0.041556 * z
        Dim bb As Double = 0.0556434 * x - 0.2040259 * y + 1.0572252 * z
        Return {Gam(r), Gam(g), Gam(bb)}
    End Function

End Class
