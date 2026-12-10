'
'  basReencode.vb - settings and helpers of the conversion (re-encode with ffmpeg)
'
'  Two check boxes of the tool bar decide what the Start button does:
'    "Apply Gain" - the gain chosen on the Gain button (Track / Album / Constant)
'    "Convert"    - decode every file and encode it again with ffmpeg, in the
'                   chosen format (MP3, AAC, M4A, Opus, OGG, WMA, FLAC or WAV)
'                   and quality; lossy formats can't be undone
'  With both on and MP3 as output, the files are converted first and the gain
'  is then applied to the converted files by mp3gain.exe (lossless). mp3gain.exe
'  only changes MP3 files, so with another output format the files are first
'  measured by ffmpeg (its "replaygain" filter) and the gain is applied while
'  they are encoded (ffmpeg "volume" filter).
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Text.RegularExpressions

Public Module basReencode

    ''' <summary>"Convert": Start converts (re-encodes) the files with ffmpeg.</summary>
    Public blnReencode As Boolean
    ''' <summary>"Apply Gain": Start applies the gain chosen on the Gain button.</summary>
    Public blnApplyGain As Boolean = True
    ''' <summary>ffmpeg.exe chosen by the user ("" = look in the "ffmpeg" folder of the program, next to it, then in the PATH).</summary>
    Public strFfmpegPath As String = ""
    ''' <summary>MP3: True = variable bitrate (-q:a), False = constant bitrate (-b:a).</summary>
    Public blnReencodeVBR As Boolean
    Public intReencodeBitrate As Integer = 192
    ''' <summary>MP3: LAME VBR quality, 0 (best) .. 9 (smallest).</summary>
    Public intReencodeVbrQuality As Integer = 2
    ''' <summary>True: write the new files to strReencodeFolder; False: replace the original files.</summary>
    Public blnReencodeToFolder As Boolean
    Public strReencodeFolder As String = ""

    ''' <summary>Sample rate of the converted files in Hz (0 = the same as the original file).</summary>
    Public intReencodeSampleRate As Integer = 0

    ''' <summary>Every sample rate offered (each format takes only some of them, see FormatSampleRates).</summary>
    Public ReadOnly AllSampleRates() As Integer = {8000, 11025, 12000, 16000, 22050, 24000, 32000, 44100, 48000,
                                                    88200, 96000, 176400, 192000}

    ''' <summary>Constant bitrates offered for MP3 (kbps), the MPEG-1 layer III ones.</summary>
    Public ReadOnly ReencodeBitrates() As Integer = {32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320}

    ' ------------------------------------------------------------------ output formats
    Public Const FMT_MP3 As Integer = 0
    Public Const FMT_AAC As Integer = 1
    Public Const FMT_M4A As Integer = 2
    Public Const FMT_OPUS As Integer = 3
    Public Const FMT_OGG As Integer = 4
    Public Const FMT_WMA As Integer = 5
    Public Const FMT_FLAC As Integer = 6
    Public Const FMT_WAV As Integer = 7

    ''' <summary>One output format of the conversion.</summary>
    Public NotInheritable Class OutputFormat
        ''' <summary>Shown in the list and used in the registry: "MP3", "AAC", ...</summary>
        Public Name As String
        ''' <summary>Extension of the converted files: ".mp3", ".aac", ...</summary>
        Public Extension As String
        ''' <summary>ffmpeg muxer (-f)</summary>
        Public Muxer As String
        ''' <summary>AudioFormatInfo.Kind of files in this format</summary>
        Public Kind As String
        ''' <summary>the container can hold the cover picture</summary>
        Public KeepCover As Boolean
        Public Lossless As Boolean
        ''' <summary>quality used until the user picks one (index of FormatChoices)</summary>
        Public DefaultChoice As Integer

        Public Sub New(strName As String, strExt As String, strMuxer As String, strKind As String,
                       blnCover As Boolean, blnLossless As Boolean, intDefault As Integer)
            Name = strName
            Extension = strExt
            Muxer = strMuxer
            Kind = strKind
            KeepCover = blnCover
            Lossless = blnLossless
            DefaultChoice = intDefault
        End Sub
    End Class

    ''' <summary>One quality of an output format.</summary>
    Public NotInheritable Class QualityChoice
        ''' <summary>Text of the quality list</summary>
        Public Text As String
        ''' <summary>ffmpeg encoder options ("-c:a aac -b:a 192k")</summary>
        Public Args As String
        ''' <summary>Written in the converted files (tag MP3GAINCONVERT) to recognise them later</summary>
        Public Mark As String
        ''' <summary>nominal kbit/s (0: none)</summary>
        Public Kbps As Integer
        ''' <summary>WAV: bits per sample</summary>
        Public Bits As Integer
    End Class

    Public ReadOnly OutputFormats() As OutputFormat = {
        New OutputFormat("MP3", ".mp3", "mp3", "mp3", True, False, 10),
        New OutputFormat("AAC", ".aac", "adts", "aac", False, False, 4),
        New OutputFormat("M4A", ".m4a", "ipod", "m4a", True, False, 4),
        New OutputFormat("Opus", ".opus", "opus", "opus", False, False, 4),
        New OutputFormat("OGG", ".ogg", "ogg", "ogg", False, False, 5),
        New OutputFormat("WMA", ".wma", "asf", "wma", False, False, 2),
        New OutputFormat("FLAC", ".flac", "flac", "flac", True, True, 5),
        New OutputFormat("WAV", ".wav", "wav", "wav", False, True, 0)}

    ''' <summary>Output format of the conversion (index of OutputFormats).</summary>
    Public intReencodeFormat As Integer = FMT_MP3
    ''' <summary>Chosen quality of every format but MP3 (index of FormatChoices; -1 = the default).</summary>
    Public ReadOnly intFormatQuality() As Integer = {-1, -1, -1, -1, -1, -1, -1, -1}

    Private ReadOnly OggNominalKbps() As Integer = {64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 500}

    Private Function Choice(strText As String, strArgs As String, strMark As String, intKbps As Integer,
                            Optional intBits As Integer = 0) As QualityChoice
        Dim c As New QualityChoice()
        c.Text = strText
        c.Args = strArgs
        c.Mark = strMark
        c.Kbps = intKbps
        c.Bits = intBits
        Return c
    End Function

    ''' <summary>The qualities offered for an output format, best first where it makes sense.</summary>
    Public Function FormatChoices(intFormat As Integer) As List(Of QualityChoice)
        Dim lst As New List(Of QualityChoice)()
        Select Case intFormat
            Case FMT_MP3
                For Each n As Integer In ReencodeBitrates
                    lst.Add(Choice("CBR " & n & " kbps", "-c:a libmp3lame -b:a " & n & "k", "CBR " & n, n))
                Next
                For i As Integer = 0 To 9
                    Dim strItem As String = "VBR V" & i
                    If i = 0 Then strItem &= " " & GetLocalString("frmMain.LCL_VBR_BEST", "(best quality)")
                    If i = 9 Then strItem &= " " & GetLocalString("frmMain.LCL_VBR_SMALLEST", "(smallest file)")
                    lst.Add(Choice(strItem, "-c:a libmp3lame -q:a " & i, "VBR V" & i, 0))
                Next
            Case FMT_AAC, FMT_M4A
                For Each n As Integer In New Integer() {64, 96, 128, 160, 192, 224, 256, 320}
                    lst.Add(Choice(n & " kbps", "-c:a aac -b:a " & n & "k", n & "k", n))
                Next
            Case FMT_OPUS
                For Each n As Integer In New Integer() {32, 48, 64, 96, 128, 160, 192, 256}
                    lst.Add(Choice("VBR " & n & " kbps", "-c:a libopus -b:a " & n & "k -vbr on", n & "k", n))
                Next
            Case FMT_OGG
                For q As Integer = 0 To 10
                    lst.Add(Choice("q" & q & " (~" & OggNominalKbps(q) & " kbps)", "-c:a libvorbis -q:a " & q, "q" & q, OggNominalKbps(q)))
                Next
            Case FMT_WMA
                For Each n As Integer In New Integer() {64, 96, 128, 160, 192}
                    lst.Add(Choice("CBR " & n & " kbps", "-c:a wmav2 -b:a " & n & "k", n & "k", n))
                Next
            Case FMT_FLAC
                Dim strLevel As String = GetLocalString("frmMain.LCL_FLAC_LEVEL", "Compression")
                For i As Integer = 0 To 8
                    Dim strItem As String = strLevel & " " & i
                    If i = 0 Then strItem &= " " & GetLocalString("frmMain.LCL_FLAC_FASTEST", "(fastest)")
                    If i = 5 Then strItem &= " " & GetLocalString("frmMain.LCL_FLAC_DEFAULT", "(default)")
                    If i = 8 Then strItem &= " " & GetLocalString("frmMain.LCL_VBR_SMALLEST", "(smallest file)")
                    lst.Add(Choice(strItem, "-c:a flac -compression_level " & i, "level " & i, 0))
                Next
            Case FMT_WAV
                lst.Add(Choice("PCM 16-bit", "-c:a pcm_s16le", "16-bit", 0, 16))
                lst.Add(Choice("PCM 24-bit", "-c:a pcm_s24le", "24-bit", 0, 24))
                lst.Add(Choice("PCM 32-bit float", "-c:a pcm_f32le", "32-bit float", 0, 32))
        End Select
        Return lst
    End Function

    Private Function ClampFormat(intFormat As Integer) As Integer
        Return Math.Max(0, Math.Min(OutputFormats.Length - 1, intFormat))
    End Function

    ''' <summary>The sample rates the encoder of a format takes (Hz).</summary>
    Public Function FormatSampleRates(intFormat As Integer) As Integer()
        Dim intMax As Integer
        Select Case ClampFormat(intFormat)
            Case FMT_OPUS
                Return New Integer() {8000, 12000, 16000, 24000, 48000}
            Case FMT_WMA
                Return New Integer() {8000, 11025, 16000, 22050, 32000, 44100, 48000}
            Case FMT_MP3
                intMax = 48000
            Case FMT_AAC, FMT_M4A
                intMax = 96000
            Case Else ' OGG, FLAC, WAV
                intMax = 192000
        End Select
        Return Array.FindAll(AllSampleRates, Function(r) r <= intMax)
    End Function

    ''' <summary>The sample rate the conversion writes (Hz); 0 = the one of the original file.</summary>
    Public Function CurrentSampleRate() As Integer
        If intReencodeSampleRate <= 0 Then Return 0
        If Array.IndexOf(FormatSampleRates(intReencodeFormat), intReencodeSampleRate) < 0 Then Return 0
        Return intReencodeSampleRate
    End Function

    ''' <summary>"44.100 Hz" (thousands separator of the language of Windows); "" for 0.</summary>
    Public Function SampleRateText(intHz As Integer) As String
        If intHz <= 0 Then Return ""
        Return intHz.ToString("N0", CultureInfo.CurrentCulture) & " Hz"
    End Function

    ''' <summary>The chosen output format.</summary>
    Public Function CurrentFormat() As OutputFormat
        Return OutputFormats(ClampFormat(intReencodeFormat))
    End Function

    ''' <summary>True when the conversion writes MP3 files (the gain is then applied by mp3gain.exe).</summary>
    Public Function ConvertsToMp3() As Boolean
        Return ClampFormat(intReencodeFormat) = FMT_MP3
    End Function

    ''' <summary>Index of the current quality in the list of QualityChoices (MP3: CBR first, then VBR V0..V9).</summary>
    Public Function QualityIndex() As Integer
        Dim intFormat As Integer = ClampFormat(intReencodeFormat)
        If intFormat = FMT_MP3 Then
            If blnReencodeVBR Then Return ReencodeBitrates.Length + Math.Max(0, Math.Min(9, intReencodeVbrQuality))
            Return Math.Max(0, Array.IndexOf(ReencodeBitrates, intReencodeBitrate))
        End If
        Dim intCount As Integer = FormatChoices(intFormat).Count
        Dim i As Integer = intFormatQuality(intFormat)
        If i < 0 OrElse i >= intCount Then i = OutputFormats(intFormat).DefaultChoice
        Return Math.Max(0, Math.Min(intCount - 1, i))
    End Function

    ''' <summary>Sets the quality of the current format from an index of the QualityChoices list.</summary>
    Public Sub SetQualityIndex(intIndex As Integer)
        If intIndex < 0 Then Exit Sub
        Dim intFormat As Integer = ClampFormat(intReencodeFormat)
        If intFormat <> FMT_MP3 Then
            intFormatQuality(intFormat) = intIndex
            Exit Sub
        End If
        If intIndex < ReencodeBitrates.Length Then
            blnReencodeVBR = False
            intReencodeBitrate = ReencodeBitrates(intIndex)
        Else
            blnReencodeVBR = True
            intReencodeVbrQuality = Math.Min(9, intIndex - ReencodeBitrates.Length)
        End If
    End Sub

    ''' <summary>The chosen quality of the chosen format.</summary>
    Public Function CurrentChoice() As QualityChoice
        Return FormatChoices(ClampFormat(intReencodeFormat))(QualityIndex())
    End Function

    ''' <summary>Texts of the quality list of the current format.</summary>
    Public Function QualityChoices() As List(Of String)
        Dim lst As New List(Of String)()
        For Each c As QualityChoice In FormatChoices(ClampFormat(intReencodeFormat))
            lst.Add(c.Text)
        Next
        Return lst
    End Function

    ''' <summary>Tags that describe the old volume and would be wrong after the re-encode.</summary>
    Private ReadOnly StaleTags() As String = {"REPLAYGAIN_TRACK_GAIN", "REPLAYGAIN_TRACK_PEAK",
                                              "REPLAYGAIN_ALBUM_GAIN", "REPLAYGAIN_ALBUM_PEAK",
                                              "R128_TRACK_GAIN", "R128_ALBUM_GAIN",
                                              "MP3GAIN_MINMAX", "MP3GAIN_ALBUM_MINMAX", "MP3GAIN_UNDO"}

    ''' <summary>
    ''' Full path of ffmpeg.exe, or "" if it can't be found. Looked for in this order:
    ''' the one chosen with the "ffmpeg..." button, the "ffmpeg" folder of the program
    ''' (ffmpeg\bin\ffmpeg.exe, as in the ffmpeg downloads, or ffmpeg\ffmpeg.exe), next to
    ''' the program, then the PATH.
    ''' </summary>
    Public Function FfmpegExe() As String
        Try
            If strFfmpegPath <> "" AndAlso File.Exists(strFfmpegPath) Then Return strFfmpegPath

            For Each strLocal As String In New String() {strAppPath & "ffmpeg\bin\ffmpeg.exe",
                                                         strAppPath & "ffmpeg\ffmpeg.exe",
                                                         strAppPath & "ffmpeg.exe"}
                If File.Exists(strLocal) Then Return strLocal
            Next

            Dim strPath As String = If(Environment.GetEnvironmentVariable("PATH"), "")
            For Each strDir As String In strPath.Split(";"c)
                Dim strClean As String = strDir.Trim().Trim(""""c)
                If strClean = "" Then Continue For
                Try
                    Dim strCandidate As String = Path.Combine(strClean, "ffmpeg.exe")
                    If File.Exists(strCandidate) Then Return strCandidate
                Catch
                End Try
            Next
        Catch
        End Try
        Return ""
    End Function

    ''' <summary>
    ''' ffmpeg command line: decode <paramref name="strSource"/> and encode it in the
    ''' chosen format and quality into <paramref name="strTarget"/> (whatever its name).
    ''' Tags (and the cover art, where the format can hold it) are kept, except the
    ''' ReplayGain/MP3Gain tags, which would describe the old file.
    ''' <paramref name="strFilter"/>: audio filter ("volume=-3.2dB"), "" for none.
    ''' <paramref name="intSourceBits"/>: bits per sample of a lossless source (FLAC keeps
    ''' 16 or 24 bits; 0 = lossy source, 16 bits). The progress goes to STDOUT ("out_time_us=").
    ''' </summary>
    Public Function ReencodeCommandLine(strFfmpeg As String, strSource As String, strTarget As String,
                                        Optional strFilter As String = "", Optional intSourceBits As Integer = 0,
                                        Optional blnVideoSource As Boolean = False) As String
        Dim fmt As OutputFormat = CurrentFormat()
        ' one thread per ffmpeg (decoder, filters, encoder): the program already runs one
        ' ffmpeg per file at the same time, so more threads in each one only compete for the cores
        Dim s As String = """" & strFfmpeg & """ -hide_banner -nostdin -y -threads 1 -i """ & strSource & """"
        s &= " -filter_threads 1 -threads 1"
        s &= " -map 0:a:0"
        ' (from a video only the audio is taken: its video stream is not a cover picture)
        If fmt.KeepCover AndAlso Not blnVideoSource Then
            s &= " -map 0:v? -c:v copy"
            If ClampFormat(intReencodeFormat) <> FMT_MP3 Then s &= " -disposition:v attached_pic"
        Else
            s &= " -vn"
        End If
        s &= " -map_metadata 0"
        If ClampFormat(intReencodeFormat) = FMT_MP3 Then s &= " -id3v2_version 3"
        For Each strTag As String In StaleTags
            s &= " -metadata " & strTag & "="
        Next
        s &= " -metadata " & ConvertMarkTag & "=""" & ReencodeQualityMark() & """"
        If strFilter <> "" Then s &= " -af """ & strFilter & """"
        s &= " " & CurrentChoice().Args
        If CurrentSampleRate() > 0 Then s &= " -ar " & CurrentSampleRate().ToString(CultureInfo.InvariantCulture)
        If ClampFormat(intReencodeFormat) = FMT_FLAC Then
            ' the decoders and the volume filter give 32-bit samples: keep the bits of the source
            s &= If(intSourceBits > 16, " -sample_fmt s32 -bits_per_raw_sample 24", " -sample_fmt s16")
        End If
        s &= " -progress pipe:1 -nostats -f " & fmt.Muxer & " """ & strTarget & """"
        Return s
    End Function

    ''' <summary>
    ''' ffmpeg command line that only measures a file (ReplayGain, as mp3gain.exe does:
    ''' the gain to 89 dB and the peak). The result is in STDERR (see ParseReplayGain).
    ''' </summary>
    Public Function GainAnalysisCommandLine(strFfmpeg As String, strSource As String) As String
        Return """" & strFfmpeg & """ -hide_banner -nostdin -threads 1 -i """ & strSource & """ -filter_threads 1 -map 0:a:0 -af replaygain" &
               " -progress pipe:1 -nostats -f null -"
    End Function

    ''' <summary>The "track_gain = -3.21 dB" and "track_peak = 0.98" lines of the replaygain filter.</summary>
    Public Function ParseReplayGain(strOutput As String, ByRef dblGain As Double, ByRef dblPeak As Double) As Boolean
        Dim mg As Match = Regex.Match(strOutput, "track_gain\s*=\s*([+-]?\d+(?:\.\d+)?)\s*dB")
        If Not mg.Success Then Return False
        dblGain = Double.Parse(mg.Groups(1).Value, CultureInfo.InvariantCulture)
        Dim mp As Match = Regex.Match(strOutput, "track_peak\s*=\s*(\d+(?:\.\d+)?)")
        dblPeak = If(mp.Success, Double.Parse(mp.Groups(1).Value, CultureInfo.InvariantCulture), 0)
        Return True
    End Function

    ''' <summary>ffmpeg audio filter that changes the volume by <paramref name="dblDb"/> dB ("" for no change).</summary>
    Public Function VolumeFilter(dblDb As Double, Optional blnOneChannel As Boolean = False,
                                 Optional blnLeft As Boolean = True) As String
        If Math.Abs(dblDb) < 0.005 Then Return ""
        If blnOneChannel Then
            Dim strFactor As String = Math.Pow(10.0, dblDb / 20.0).ToString("0.######", CultureInfo.InvariantCulture)
            If blnLeft Then Return "pan=stereo|c0=" & strFactor & "*c0|c1=c1"
            Return "pan=stereo|c0=c0|c1=" & strFactor & "*c1"
        End If
        Return "volume=" & dblDb.ToString("0.00", CultureInfo.InvariantCulture) & "dB"
    End Function

    ''' <summary>The chosen quality as written in the converted files: "CBR 192" or "VBR V2" (MP3), "Opus 128k", "FLAC level 5"...</summary>
    Public Function ReencodeQualityMark() As String
        If ClampFormat(intReencodeFormat) = FMT_MP3 Then
            If blnReencodeVBR Then Return "VBR V" & Math.Max(0, Math.Min(9, intReencodeVbrQuality))
            Return "CBR " & intReencodeBitrate
        End If
        Return CurrentFormat().Name & " " & CurrentChoice().Mark
    End Function

    ''' <summary>
    ''' True when the file already is in the chosen format and quality, so converting
    ''' it again would only lose quality (or time):
    '''   MP3: CBR with the same bit rate, or VBR with the same V level (from the mark
    '''        of this program or the LAME quality of the Xing header);
    '''   other formats: the mark of this program, or (AAC, M4A, WMA) about the same
    '''        bit rate, or (WAV) the same bits per sample.
    ''' </summary>
    Public Function AlreadyInReencodeQuality(fmt As AudioFormatInfo) As Boolean
        If fmt Is Nothing Then Return False
        ' another sample rate chosen: the file must be converted
        If CurrentSampleRate() > 0 AndAlso fmt.SampleRate <> CurrentSampleRate() Then Return False
        Dim intFormat As Integer = ClampFormat(intReencodeFormat)
        If intFormat = FMT_MP3 Then
            If Not fmt.IsMp3 Then Return False
            If blnReencodeVBR Then
                ' the mark is only believed when the file really is VBR (another program may have copied the tag)
                Return fmt.IsVbr AndAlso
                    (String.Equals(fmt.ConvertMark, ReencodeQualityMark(), StringComparison.OrdinalIgnoreCase) OrElse
                     fmt.VbrQuality = Math.Max(0, Math.Min(9, intReencodeVbrQuality)))
            End If
            Return Not fmt.IsVbr AndAlso fmt.Kbps = intReencodeBitrate
        End If

        Dim target As OutputFormat = OutputFormats(intFormat)
        If fmt.Kind <> target.Kind Then Return False
        If intFormat = FMT_M4A AndAlso Not fmt.Format.EndsWith("AAC") Then Return False ' ALAC in .m4a
        If String.Equals(fmt.ConvertMark, ReencodeQualityMark(), StringComparison.OrdinalIgnoreCase) Then Return True
        Dim c As QualityChoice = CurrentChoice()
        Select Case intFormat
            Case FMT_WAV
                Return fmt.BitsPerSample = c.Bits AndAlso (c.Bits = 32) = fmt.Format.EndsWith("float")
            Case FMT_AAC, FMT_M4A, FMT_WMA
                Return c.Kbps > 0 AndAlso fmt.Kbps > 0 AndAlso Math.Abs(fmt.Kbps - c.Kbps) <= Math.Max(8, c.Kbps * 0.08)
        End Select
        Return False
    End Function

    ''' <summary>The last lines ffmpeg wrote that are not progress lines (for the error log).</summary>
    Public Function FfmpegErrorText(strOutput As String) As String
        Dim lines As New List(Of String)()
        For Each strLine As String In Regex.Split(strOutput, "\r\n|\r|\n")
            Dim t As String = strLine.Trim()
            If t = "" OrElse Regex.IsMatch(t, "^[a-z_0-9]+=") Then Continue For
            lines.Add(t)
        Next
        Dim intFirst As Integer = Math.Max(0, lines.Count - 3)
        Return String.Join(vbCrLf, lines.GetRange(intFirst, lines.Count - intFirst))
    End Function

    ''' <summary>
    ''' Follows the output of one ffmpeg run: the duration comes from STDERR
    ''' ("Duration: 00:03:21.45"), the position from the "-progress" lines on STDOUT.
    ''' </summary>
    Public NotInheritable Class FfmpegProgress
        Private strOut As String = ""
        Private strErr As String = ""
        Private dblDuration As Double

        ''' <summary>Length of the input in seconds (0 until ffmpeg wrote it).</summary>
        Public ReadOnly Property Duration As Double
            Get
                Return dblDuration
            End Get
        End Property

        ''' <summary>Returns the percentage done, or -1 if it did not change.</summary>
        Public Function Feed(strText As String, blnStdErr As Boolean) As Integer
            Dim intResult As Integer = -1

            If blnStdErr Then
                If dblDuration <= 0 Then
                    strErr &= strText
                    Dim m As Match = Regex.Match(strErr, "Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)")
                    If m.Success Then
                        dblDuration = CDbl(m.Groups(1).Value) * 3600.0 + CDbl(m.Groups(2).Value) * 60.0 +
                                      Double.Parse(m.Groups(3).Value, CultureInfo.InvariantCulture)
                        strErr = ""
                    ElseIf strErr.Length > 65536 Then
                        strErr = strErr.Substring(strErr.Length - 4096)
                    End If
                End If
            Else
                strOut &= strText
                Dim intLF As Integer = strOut.LastIndexOf(vbLf)
                If intLF >= 0 Then
                    Dim strComplete As String = strOut.Substring(0, intLF)
                    strOut = strOut.Substring(intLF + 1)
                    For Each strLine As String In strComplete.Split(CChar(vbLf))
                        Dim t As String = strLine.Trim()
                        Dim lngUs As Long
                        If t.StartsWith("out_time_us=") AndAlso dblDuration > 0 AndAlso
                           Long.TryParse(t.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, lngUs) Then
                            intResult = CInt(Math.Max(0, Math.Min(100, lngUs / 10000.0 / dblDuration)))
                        ElseIf t = "progress=end" Then
                            intResult = 100
                        End If
                    Next
                End If
            End If

            Return intResult
        End Function
    End Class

End Module
