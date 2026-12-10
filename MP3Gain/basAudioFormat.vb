'
'  basAudioFormat.vb - properties and stored tags of a file, read directly from
'  the file (no back end is run): what the "Format" and "Bitrate" columns of the
'  list show, and the volume values already saved in the file's tags.
'
'  Formats: MP3/MP2 (MPEG audio), AAC (ADTS), M4A/MP4 (AAC or ALAC), Opus and
'  Ogg Vorbis, WMA (ASF), FLAC and WAV.
'  Tags: APEv2 (where mp3gain/aacgain keeps its values), ID3v2 TXXX frames,
'  Vorbis comments (FLAC, Ogg, Opus), MP4 "----" items and ASF extended content.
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
Imports System.Text

Public Module basAudioFormat

    ''' <summary>What the list shows for one file.</summary>
    Public NotInheritable Class AudioFormatInfo
        ''' <summary>"MP3 CBR", "MP3 VBR", "AAC", "M4A AAC", "Opus", "Ogg Vorbis", "WMA", "FLAC 16-bit", "WAV 24-bit"... ("" if unknown)</summary>
        Public Format As String = ""
        ''' <summary>Kind of file: "mp3", "mp2", "mp1", "aac", "m4a", "opus", "ogg", "wma", "flac", "wav" ("" if unknown)</summary>
        Public Kind As String = ""
        ''' <summary>kbit/s (average for VBR), 0 if unknown</summary>
        Public Kbps As Integer
        ''' <summary>MP3 (MPEG layer III)</summary>
        Public IsMp3 As Boolean
        ''' <summary>variable bit rate (Xing or VBRI header)</summary>
        Public IsVbr As Boolean
        ''' <summary>LAME VBR quality V0-V9 from the Xing header, -1 if unknown</summary>
        Public VbrQuality As Integer = -1
        ''' <summary>sample rate in Hz, 0 if unknown</summary>
        Public SampleRate As Integer
        ''' <summary>bits per sample of lossless files (FLAC, WAV), 0 if unknown</summary>
        Public BitsPerSample As Integer
        ''' <summary>lossless audio (FLAC, WAV, ALAC, WMA Lossless)</summary>
        Public Lossless As Boolean
        ''' <summary>The file has a video track (MP4 H.264..., Ogg Theora, ASF video) or is a video container: only its audio is converted, to a new file.</summary>
        Public HasVideo As Boolean
        ''' <summary>Quality this program converted the file to ("CBR 192", "VBR V2", "FLAC Compression 5"...), "" if none</summary>
        Public ConvertMark As String = ""
        ''' <summary>Text tags found in the file (key in any case).</summary>
        Public ReadOnly Tags As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        ''' <summary>Only the items of the APEv2 tag (the only ones mp3gain.exe reads in MP3 files).</summary>
        Public ReadOnly ApeTags As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ' kbit/s by [table, index]: V1 L1, V1 L2, V1 L3, V2 L1, V2 L2/L3
    Private ReadOnly BitrateTable As Integer(,) = {
        {0, 32, 64, 96, 128, 160, 192, 224, 256, 288, 320, 352, 384, 416, 448},
        {0, 32, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384},
        {0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320},
        {0, 32, 48, 56, 64, 80, 96, 112, 128, 144, 160, 176, 192, 224, 256},
        {0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160}}

    Private ReadOnly SampleRateTable As Integer() = {44100, 48000, 32000}

    Private ReadOnly AdtsSampleRates As Integer() = {96000, 88200, 64000, 48000, 44100, 32000, 24000, 22050,
                                                     16000, 12000, 11025, 8000, 7350}

    ''' <summary>Name of the user text tag the conversion writes with the quality used.</summary>
    Public Const ConvertMarkTag As String = "MP3GAINCONVERT"

    ''' <summary>Biggest tag block read into memory (cover art can make tags big).</summary>
    Private Const MaxTagBytes As Integer = 16 * 1024 * 1024

    ' ------------------------------------------------------------------ byte helpers
    Private Function BigEndian(b As Byte(), i As Integer) As Long
        If i < 0 OrElse i + 4 > b.Length Then Return 0
        Return (CLng(b(i)) << 24) Or (CLng(b(i + 1)) << 16) Or (CLng(b(i + 2)) << 8) Or b(i + 3)
    End Function

    Private Function BigEndian64(b As Byte(), i As Integer) As Long
        If i < 0 OrElse i + 8 > b.Length Then Return 0
        Return (BigEndian(b, i) << 32) Or BigEndian(b, i + 4)
    End Function

    Private Function LE16(b As Byte(), i As Integer) As Integer
        If i < 0 OrElse i + 2 > b.Length Then Return 0
        Return b(i) Or (CInt(b(i + 1)) << 8)
    End Function

    Private Function LE32(b As Byte(), i As Integer) As Long
        If i < 0 OrElse i + 4 > b.Length Then Return 0
        Return b(i) Or (CLng(b(i + 1)) << 8) Or (CLng(b(i + 2)) << 16) Or (CLng(b(i + 3)) << 24)
    End Function

    Private Function LE64(b As Byte(), i As Integer) As Long
        If i < 0 OrElse i + 8 > b.Length Then Return 0
        Return LE32(b, i) Or (LE32(b, i + 4) << 32)
    End Function

    Private Function Ascii(b As Byte(), i As Integer, n As Integer) As String
        If i < 0 OrElse n < 0 OrElse i + n > b.Length Then Return ""
        Return Encoding.ASCII.GetString(b, i, n)
    End Function

    Private Function SameBytes(b As Byte(), i As Integer, key As Byte()) As Boolean
        If i < 0 OrElse i + key.Length > b.Length Then Return False
        For k As Integer = 0 To key.Length - 1
            If b(i + k) <> key(k) Then Return False
        Next
        Return True
    End Function

    ''' <summary>
    ''' An audio file opened for reading its headers: each read goes straight to the given
    ''' position (one system call, no buffer), and the length is asked only once.
    ''' </summary>
    Private NotInheritable Class AudioFile
        Implements IDisposable
        Private ReadOnly handle As Microsoft.Win32.SafeHandles.SafeFileHandle
        Public ReadOnly Length As Long

        Public Sub New(strFile As String)
            handle = File.OpenHandle(strFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete,
                                     FileOptions.RandomAccess)
            Length = RandomAccess.GetLength(handle)
        End Sub

        Public Function Read(buf As Byte(), intOffset As Integer, intCount As Integer, lngPos As Long) As Integer
            Return CInt(RandomAccess.Read(handle, New Memory(Of Byte)() {New Memory(Of Byte)(buf, intOffset, intCount)}, lngPos))
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            handle.Dispose()
        End Sub
    End Class

    ''' <summary>Reads up to <paramref name="n"/> bytes at <paramref name="lngPos"/> (fewer at the end of the file).</summary>
    Private Function ReadAt(fs As AudioFile, lngPos As Long, n As Long) As Byte()
        If lngPos < 0 OrElse lngPos >= fs.Length OrElse n <= 0 Then Return New Byte() {}
        Dim intLen As Integer = CInt(Math.Min(Math.Min(n, fs.Length - lngPos), MaxTagBytes))
        Dim buf(intLen - 1) As Byte
        Dim intRead As Integer = 0
        While intRead < intLen
            Dim r As Integer = fs.Read(buf, intRead, intLen - intRead, lngPos + intRead)
            If r <= 0 Then Exit While
            intRead += r
        End While
        If intRead < intLen Then Array.Resize(buf, intRead)
        Return buf
    End Function

    Private Sub AddTag(info As AudioFormatInfo, strKey As String, strValue As String)
        If String.IsNullOrEmpty(strKey) OrElse strValue Is Nothing Then Exit Sub
        info.Tags(strKey.Trim()) = strValue.TrimEnd(ChrW(0)).Trim()
    End Sub

    Private Function CalcKbps(lngBytes As Long, dblSeconds As Double) As Integer
        If lngBytes <= 0 OrElse dblSeconds <= 0 Then Return 0
        Return CInt(Math.Round(lngBytes * 8.0 / dblSeconds / 1000.0))
    End Function

    ' ------------------------------------------------------------------ entry point
    ''' <summary>Format, bit rate and stored tags of <paramref name="strFile"/>; never throws.</summary>
    ''' <summary>Extensions of video files: listed, and only converted (their audio extracted to a new file).</summary>
    Public ReadOnly VideoExtensions() As String = {".mp4", ".m4v", ".mkv", ".webm", ".avi", ".mov", ".wmv", ".flv",
                                                    ".mpg", ".mpeg", ".ts", ".m2ts", ".3gp", ".ogv", ".vob"}

    Public Function IsVideoExtension(strFile As String) As Boolean
        Try
            Return Array.IndexOf(VideoExtensions, LCase(Path.GetExtension(strFile))) >= 0
        Catch
            Return False
        End Try
    End Function

    Public Function ReadAudioFormat(strFile As String) As AudioFormatInfo
        Dim info As New AudioFormatInfo()
        Try
            Using fs As New AudioFile(strFile)
                Dim head As Byte() = ReadAt(fs, 0, 16)

                ' ID3v2 tag in front (MP3, but also some FLAC and AAC files)
                Dim lngStart As Long = 0
                If head.Length >= 10 AndAlso Ascii(head, 0, 3) = "ID3" Then
                    lngStart = 10 + ((CLng(head(6) And &H7F) << 21) Or (CLng(head(7) And &H7F) << 14) Or
                                     (CLng(head(8) And &H7F) << 7) Or (head(9) And &H7F))
                    If (head(5) And &H10) <> 0 Then lngStart += 10
                    ReadId3v2(ReadId3Tag(fs, lngStart), info)
                    head = ReadAt(fs, lngStart, 16)
                End If

                If Ascii(head, 0, 4) = "fLaC" Then
                    ReadFlac(fs, lngStart, info)
                ElseIf Ascii(head, 0, 4) = "OggS" Then
                    ReadOgg(fs, lngStart, info)
                ElseIf Ascii(head, 0, 4) = "RIFF" AndAlso Ascii(head, 8, 4) = "WAVE" Then
                    ReadWav(fs, lngStart, info)
                ElseIf SameBytes(head, 0, AsfHeaderGuid) Then
                    ReadAsf(fs, info)
                ElseIf Ascii(head, 4, 4) = "ftyp" Then
                    ReadMp4(fs, info, Path.GetExtension(strFile))
                ElseIf IsVideoExtension(strFile) Then
                    ' Matroska, AVI, MPEG-PS/TS...: not read (an MPEG audio frame would be found by chance)
                    info.HasVideo = True
                Else
                    ReadMpeg(fs, lngStart, info)
                End If

                ' mp3gain / aacgain keep their values in an APEv2 tag at the end
                If info.Kind = "" OrElse info.Kind.StartsWith("mp") OrElse info.Kind = "aac" Then ReadApe(fs, info)
            End Using

            Dim strMark As String = Nothing
            If info.Tags.TryGetValue(ConvertMarkTag, strMark) Then info.ConvertMark = strMark
        Catch
        End Try
        Return info
    End Function

    ' ------------------------------------------------------------------ MPEG audio (MP3, MP2) and AAC (ADTS)
    ''' <summary>One decoded MPEG audio frame header.</summary>
    Private Structure FrameHeader
        Public Version As Integer   ' 3 = MPEG1, 2 = MPEG2, 0 = MPEG2.5
        Public Layer As Integer     ' 1, 2 or 3
        Public Kbps As Integer
        Public SampleRate As Integer
        Public Mono As Boolean
        Public Length As Integer    ' bytes, header included
        Public Samples As Integer   ' samples per frame
    End Structure

    Private Function ParseHeader(b As Byte(), i As Integer, ByRef h As FrameHeader) As Boolean
        If i + 4 > b.Length Then Return False
        If b(i) <> &HFF OrElse (b(i + 1) And &HE0) <> &HE0 Then Return False
        Dim intVersion As Integer = (b(i + 1) >> 3) And 3
        Dim intLayerBits As Integer = (b(i + 1) >> 1) And 3
        Dim intBrIdx As Integer = b(i + 2) >> 4
        Dim intSrIdx As Integer = (b(i + 2) >> 2) And 3
        If intVersion = 1 OrElse intLayerBits = 0 OrElse intBrIdx = 0 OrElse intBrIdx = 15 OrElse intSrIdx = 3 Then Return False

        h.Version = intVersion
        h.Layer = 4 - intLayerBits
        Dim intTable As Integer
        If intVersion = 3 Then
            intTable = h.Layer - 1
        Else
            intTable = If(h.Layer = 1, 3, 4)
        End If
        h.Kbps = BitrateTable(intTable, intBrIdx)
        h.SampleRate = SampleRateTable(intSrIdx)
        If intVersion = 2 Then h.SampleRate \= 2
        If intVersion = 0 Then h.SampleRate \= 4
        h.Mono = ((b(i + 3) >> 6) And 3) = 3
        Dim intPad As Integer = (b(i + 2) >> 1) And 1

        Select Case h.Layer
            Case 1
                h.Samples = 384
                h.Length = (12 * h.Kbps * 1000 \ h.SampleRate + intPad) * 4
            Case 2
                h.Samples = 1152
                h.Length = 144 * h.Kbps * 1000 \ h.SampleRate + intPad
            Case Else
                h.Samples = If(intVersion = 3, 1152, 576)
                h.Length = If(intVersion = 3, 144, 72) * h.Kbps * 1000 \ h.SampleRate + intPad
        End Select
        Return h.Length >= 21
    End Function

    ''' <summary>Length of the ADTS (AAC) frame at <paramref name="i"/> and its sample rate; 0 if there is none.</summary>
    Private Function AdtsFrame(b As Byte(), i As Integer, ByRef intRate As Integer) As Integer
        If i + 7 > b.Length Then Return 0
        If b(i) <> &HFF OrElse (b(i + 1) And &HF6) <> &HF0 Then Return 0
        Dim intSr As Integer = (b(i + 2) >> 2) And &HF
        If intSr >= AdtsSampleRates.Length Then Return 0
        intRate = AdtsSampleRates(intSr)
        Dim intLen As Integer = ((b(i + 3) And 3) << 11) Or (CInt(b(i + 4)) << 3) Or (b(i + 5) >> 5)
        Return If(intLen >= 7, intLen, 0)
    End Function

    Private Sub ReadMpeg(fs As AudioFile, lngStart As Long, info As AudioFormatInfo)
        Dim lngSize As Long = fs.Length
        Dim buf As Byte() = Nothing
        Dim n As Integer = 0

        ' look for two frames in a row (one alone may be a false sync). A small read is
        ' tried first (the first frame is nearly always in it); 256 KB only when the small
        ' one can't tell (and for AAC, whose bit rate is the average of many frames)
        Dim h As FrameHeader
        Dim h2 As FrameHeader
        Dim intFrame As Integer = -1
        For Each intWant As Integer In New Integer() {16384, 262144}
            buf = ReadAt(fs, Math.Min(lngStart, lngSize), intWant)
            n = buf.Length
            Dim blnAll As Boolean = (n < intWant) ' the whole rest of the file is in buf
            Dim blnMore As Boolean = False
            For i As Integer = 0 To n - 4
                If ParseHeader(buf, i, h) Then
                    Dim j As Integer = i + h.Length
                    If j + 4 > n Then
                        ' the next frame is past the buffer: alright only at the end of the file
                        If blnAll OrElse intWant = 262144 Then intFrame = i Else blnMore = True
                        Exit For
                    End If
                    If ParseHeader(buf, j, h2) AndAlso h2.Layer = h.Layer AndAlso h2.SampleRate = h.SampleRate Then
                        intFrame = i
                        ' the Xing / VBRI header must be in the buffer too
                        If Not blnAll AndAlso intWant < 262144 AndAlso i + 200 > n Then
                            intFrame = -1
                            blnMore = True
                        End If
                        Exit For
                    End If
                Else
                    Dim intRate As Integer
                    Dim intLen As Integer = AdtsFrame(buf, i, intRate)
                    Dim intRate2 As Integer
                    If intLen > 0 AndAlso (i + intLen + 7 > n OrElse AdtsFrame(buf, i + intLen, intRate2) > 0) Then
                        If blnAll OrElse intWant = 262144 Then
                            ReadAdts(buf, i, intRate, info)
                            Exit Sub
                        End If
                        blnMore = True ' AAC: the average needs the big read
                        Exit For
                    End If
                End If
            Next
            If intFrame >= 0 OrElse blnAll Then Exit For
            ' nothing found in the small read: the big one is searched (as before)
            If Not blnMore AndAlso intWant = 262144 Then Exit For
        Next
        If intFrame < 0 Then Exit Sub

        Dim strName As String = "MP" & CStr(h.Layer)
        info.Kbps = h.Kbps
        info.SampleRate = h.SampleRate

        ' Xing / Info header (LAME, ...) after the side info of the first frame
        Dim intSide As Integer
        If h.Version = 3 Then
            intSide = If(h.Mono, 17, 32)
        Else
            intSide = If(h.Mono, 9, 17)
        End If
        Dim x As Integer = intFrame + 4 + intSide
        Dim strTag As String = Ascii(buf, x, 4)
        Dim lngFrames As Long = 0
        Dim lngBytes As Long = 0
        Dim blnVbr As Boolean = False
        If strTag = "Xing" OrElse strTag = "Info" Then
            Dim lngFlags As Long = BigEndian(buf, x + 4)
            Dim p As Integer = x + 8
            If (lngFlags And 1) <> 0 Then lngFrames = BigEndian(buf, p) : p += 4
            If (lngFlags And 2) <> 0 Then lngBytes = BigEndian(buf, p) : p += 4
            If (lngFlags And 4) <> 0 Then p += 100 ' seek table
            blnVbr = (strTag = "Xing")
            ' quality indicator: LAME writes 100 - 10 * V - (algorithm quality 0-9)
            If blnVbr AndAlso (lngFlags And 8) <> 0 Then
                Dim lngQ As Long = BigEndian(buf, p)
                If lngQ >= 1 AndAlso lngQ <= 100 Then info.VbrQuality = CInt(Math.Min(9, (100 - lngQ) \ 10))
            End If
        ElseIf Ascii(buf, intFrame + 36, 4) = "VBRI" Then
            lngBytes = BigEndian(buf, intFrame + 36 + 10)
            lngFrames = BigEndian(buf, intFrame + 36 + 14)
            blnVbr = True
        End If

        If blnVbr AndAlso lngFrames > 0 Then
            If lngBytes <= 0 Then
                lngBytes = lngSize - (lngStart + intFrame)
                If lngSize >= 128 AndAlso Ascii(ReadAt(fs, lngSize - 128, 3), 0, 3) = "TAG" Then lngBytes -= 128
            End If
            Dim dblSeconds As Double = lngFrames * CDbl(h.Samples) / h.SampleRate
            If dblSeconds > 0 AndAlso lngBytes > 0 Then info.Kbps = CalcKbps(lngBytes, dblSeconds)
        End If

        info.Format = strName & If(blnVbr, " VBR", " CBR")
        info.Kind = LCase(strName)
        info.IsMp3 = (h.Layer = 3)
        info.IsVbr = blnVbr
    End Sub

    ''' <summary>AAC in ADTS frames (.aac): the average bit rate of the frames in the buffer.</summary>
    Private Sub ReadAdts(buf As Byte(), intFirst As Integer, intRate As Integer, info As AudioFormatInfo)
        info.Format = "AAC"
        info.Kind = "aac"
        info.SampleRate = intRate
        Dim i As Integer = intFirst
        Dim lngBytes As Long = 0
        Dim intFrames As Integer = 0
        Dim intR As Integer
        While True
            Dim intLen As Integer = AdtsFrame(buf, i, intR)
            If intLen <= 0 OrElse i + intLen > buf.Length Then Exit While
            lngBytes += intLen
            intFrames += 1
            i += intLen
        End While
        If intFrames > 0 AndAlso intRate > 0 Then info.Kbps = CalcKbps(lngBytes, intFrames * 1024.0 / intRate)
    End Sub

    ' ------------------------------------------------------------------ ID3v2 and APEv2 tags
    ''' <summary>TXXX (user text) frames of an ID3v2.3 / 2.4 tag (the whole tag, header included).</summary>
    ''' <summary>
    ''' The ID3v2 tag at the start of the file (<paramref name="lngSize"/> bytes), without the
    ''' pictures and embedded files: their frames (APIC, GEOB, often hundreds of KB of cover
    ''' art) are skipped without being read. Only the text frames are needed.
    ''' </summary>
    Private Function ReadId3Tag(fs As AudioFile, lngSize As Long) As Byte()
        Const FirstRead As Integer = 65536
        Dim first As Byte() = ReadAt(fs, 0, Math.Min(lngSize, FirstRead))
        If lngSize <= FirstRead OrElse first.Length < 10 Then Return first
        Dim intVer As Integer = first(3)
        ' v2.2, unsynchronisation, extended header: read whole, as the parser expects
        If (intVer <> 3 AndAlso intVer <> 4) OrElse (first(5) And &HC0) <> 0 Then Return ReadAt(fs, 0, lngSize)

        Using ms As New MemoryStream()
            ms.Write(first, 0, 10)
            Dim lngTagEnd As Long = Math.Min(lngSize, fs.Length)
            Dim p As Long = 10
            While p + 10 <= lngTagEnd
                Dim hdr As Byte() = If(p + 10 <= first.Length, Nothing, ReadAt(fs, p, 10))
                Dim bh As Byte() = If(hdr, first)
                Dim intAt As Integer = If(hdr Is Nothing, CInt(p), 0)
                If bh.Length < intAt + 10 Then Exit While
                Dim strId As String = Ascii(bh, intAt, 4)
                If bh(intAt) = 0 OrElse strId.Trim() = "" Then Exit While ' padding
                Dim lngLen As Long = BigEndian(bh, intAt + 4)
                If intVer = 4 Then
                    lngLen = ((lngLen >> 24) And &H7F) << 21 Or ((lngLen >> 16) And &H7F) << 14 Or ((lngLen >> 8) And &H7F) << 7 Or (lngLen And &H7F)
                End If
                ' a broken frame: the whole tag, as before
                If lngLen <= 0 OrElse p + 10 + lngLen > lngTagEnd Then Return ReadAt(fs, 0, lngSize)
                If strId <> "APIC" AndAlso strId <> "GEOB" Then
                    If p + 10 + lngLen <= first.Length Then
                        ms.Write(first, CInt(p), CInt(10 + lngLen))
                    Else
                        Dim frame As Byte() = ReadAt(fs, p, 10 + lngLen)
                        ms.Write(frame, 0, frame.Length)
                    End If
                End If
                p += 10 + lngLen
            End While
            Return ms.ToArray()
        End Using
    End Function

    Private Sub ReadId3v2(tag As Byte(), info As AudioFormatInfo)
        Try
            If tag.Length < 10 Then Exit Sub
            Dim intVer As Integer = tag(3)
            If intVer < 3 OrElse intVer > 4 Then
                ReadConvertMarkRaw(tag, info)
                Exit Sub
            End If
            Dim p As Integer = 10
            If (tag(5) And &H40) <> 0 Then ' extended header
                Dim lngExt As Long = BigEndian(tag, 10)
                If intVer = 4 Then lngExt = ((lngExt >> 24) And &H7F) << 21 Or ((lngExt >> 16) And &H7F) << 14 Or ((lngExt >> 8) And &H7F) << 7 Or (lngExt And &H7F)
                p += CInt(If(intVer = 4, lngExt, lngExt + 4))
            End If
            While p + 10 <= tag.Length
                Dim strId As String = Ascii(tag, p, 4)
                If tag(p) = 0 OrElse strId.Trim() = "" Then Exit While
                Dim lngLen As Long = BigEndian(tag, p + 4)
                If intVer = 4 Then
                    lngLen = ((lngLen >> 24) And &H7F) << 21 Or ((lngLen >> 16) And &H7F) << 14 Or ((lngLen >> 8) And &H7F) << 7 Or (lngLen And &H7F)
                End If
                If lngLen <= 0 OrElse p + 10 + lngLen > tag.Length Then Exit While
                If strId = "TXXX" AndAlso lngLen > 1 Then
                    Dim parts As List(Of String) = Id3Strings(tag, p + 10, CInt(lngLen))
                    If parts.Count >= 2 Then AddTag(info, parts(0), parts(1))
                End If
                p += 10 + CInt(lngLen)
            End While
        Catch
        End Try
        If Not info.Tags.ContainsKey(ConvertMarkTag) Then ReadConvertMarkRaw(tag, info)
    End Sub

    ''' <summary>The null separated texts of an ID3v2 text frame (first byte: the encoding).</summary>
    Private Function Id3Strings(b As Byte(), intStart As Integer, intLen As Integer) As List(Of String)
        Dim lst As New List(Of String)()
        Dim intEnc As Integer = b(intStart)
        Dim enc As Encoding
        Dim intWidth As Integer = 1
        Select Case intEnc
            Case 1 : enc = Encoding.Unicode : intWidth = 2
            Case 2 : enc = Encoding.BigEndianUnicode : intWidth = 2
            Case 3 : enc = Encoding.UTF8
            Case Else : enc = Encoding.Latin1
        End Select
        Dim p As Integer = intStart + 1
        Dim intEnd As Integer = intStart + intLen
        While p < intEnd
            Dim q As Integer = p
            While q + intWidth <= intEnd
                If b(q) = 0 AndAlso (intWidth = 1 OrElse b(q + 1) = 0) Then Exit While
                q += intWidth
            End While
            Dim s As Integer = p
            Dim e As Encoding = enc
            If intEnc = 1 AndAlso q - s >= 2 Then ' byte order mark of each string
                If b(s) = &HFE AndAlso b(s + 1) = &HFF Then e = Encoding.BigEndianUnicode : s += 2
                If b(s) = &HFF AndAlso b(s + 1) = &HFE Then s += 2
            End If
            lst.Add(e.GetString(b, s, Math.Max(0, Math.Min(q, intEnd) - s)))
            p = q + intWidth
        End While
        Return lst
    End Function

    ''' <summary>Old way of finding the mark: "MP3GAINCONVERT" followed by a null and the ASCII value.</summary>
    Private Sub ReadConvertMarkRaw(tag As Byte(), info As AudioFormatInfo)
        Dim key As Byte() = Encoding.ASCII.GetBytes(ConvertMarkTag & ChrW(0))
        For i As Integer = 0 To tag.Length - key.Length
            If SameBytes(tag, i, key) Then
                Dim sb As New StringBuilder()
                Dim j As Integer = i + key.Length
                While j < tag.Length AndAlso tag(j) >= 32 AndAlso tag(j) < 127 AndAlso sb.Length < 40
                    sb.Append(ChrW(tag(j)))
                    j += 1
                End While
                If sb.ToString().Trim() <> "" Then AddTag(info, ConvertMarkTag, sb.ToString())
                Exit Sub
            End If
        Next
    End Sub

    ''' <summary>APEv2 tag at the end of the file (before an ID3v1 tag, if any): the one mp3gain writes.</summary>
    Private Sub ReadApe(fs As AudioFile, info As AudioFormatInfo)
        Try
            Dim lngSize As Long = fs.Length
            For Each lngFooter As Long In New Long() {lngSize - 32, lngSize - 128 - 32}
                If lngFooter < 0 Then Continue For
                Dim foot As Byte() = ReadAt(fs, lngFooter, 32)
                If Ascii(foot, 0, 8) <> "APETAGEX" Then Continue For
                Dim lngTagSize As Long = LE32(foot, 12)   ' items + footer
                Dim lngCount As Long = LE32(foot, 16)
                Dim lngItems As Long = lngFooter + 32 - lngTagSize
                If lngTagSize < 32 OrElse lngItems < 0 OrElse lngTagSize > MaxTagBytes Then Exit Sub
                Dim b As Byte() = ReadAt(fs, lngItems, lngTagSize - 32)
                Dim p As Integer = 0
                For k As Long = 1 To lngCount
                    If p + 9 > b.Length Then Exit For
                    Dim lngLen As Long = LE32(b, p)
                    Dim lngFlags As Long = LE32(b, p + 4)
                    Dim q As Integer = p + 8
                    While q < b.Length AndAlso b(q) <> 0
                        q += 1
                    End While
                    If q >= b.Length OrElse q + 1 + lngLen > b.Length Then Exit For
                    Dim strKey As String = Encoding.ASCII.GetString(b, p + 8, q - p - 8)
                    If ((lngFlags >> 1) And 3) = 0 Then ' text item
                        Dim strValue As String = Encoding.UTF8.GetString(b, q + 1, CInt(lngLen))
                        AddTag(info, strKey, strValue)
                        If strKey.Trim() <> "" Then info.ApeTags(strKey.Trim()) = strValue.TrimEnd(ChrW(0)).Trim()
                    End If
                    p = q + 1 + CInt(lngLen)
                Next
                Exit Sub
            Next
        Catch
        End Try
    End Sub

    ''' <summary>"KEY=value" comments of a Vorbis comment block (FLAC, Ogg Vorbis, Opus).</summary>
    Private Sub ReadVorbisComments(b As Byte(), intStart As Integer, info As AudioFormatInfo)
        Try
            Dim p As Integer = intStart
            Dim lngVendor As Long = LE32(b, p)
            p += 4 + CInt(Math.Min(lngVendor, b.Length))
            Dim lngCount As Long = LE32(b, p)
            p += 4
            For k As Long = 1 To lngCount
                If p + 4 > b.Length Then Exit For
                Dim lngLen As Long = LE32(b, p)
                p += 4
                If lngLen < 0 OrElse p + lngLen > b.Length Then Exit For
                Dim s As String = Encoding.UTF8.GetString(b, p, CInt(lngLen))
                Dim intEq As Integer = s.IndexOf("="c)
                If intEq > 0 Then AddTag(info, s.Substring(0, intEq), s.Substring(intEq + 1))
                p += CInt(lngLen)
            Next
        Catch
        End Try
    End Sub

    ' ------------------------------------------------------------------ FLAC
    Private Sub ReadFlac(fs As AudioFile, lngStart As Long, info As AudioFormatInfo)
        info.Kind = "flac"
        info.Format = "FLAC"
        info.Lossless = True
        Dim lngPos As Long = lngStart + 4
        Dim intRate As Integer = 0
        Dim lngSamples As Long = 0
        While lngPos + 4 <= fs.Length
            Dim hdr As Byte() = ReadAt(fs, lngPos, 4)
            If hdr.Length < 4 Then Exit While
            Dim blnLast As Boolean = (hdr(0) And &H80) <> 0
            Dim intType As Integer = hdr(0) And &H7F
            Dim lngLen As Long = (CLng(hdr(1)) << 16) Or (CLng(hdr(2)) << 8) Or hdr(3)
            If intType = 0 Then
                Dim si As Byte() = ReadAt(fs, lngPos + 4, 34)
                If si.Length >= 18 Then
                    intRate = (CInt(si(10)) << 12) Or (CInt(si(11)) << 4) Or (si(12) >> 4)
                    info.BitsPerSample = (((si(12) And 1) << 4) Or (si(13) >> 4)) + 1
                    lngSamples = (CLng(si(13) And &HF) << 32) Or (CLng(si(14)) << 24) Or (CLng(si(15)) << 16) Or
                                 (CLng(si(16)) << 8) Or si(17)
                End If
            ElseIf intType = 4 Then
                ReadVorbisComments(ReadAt(fs, lngPos + 4, lngLen), 0, info)
            ElseIf intType = 127 Then
                Exit While
            End If
            lngPos += 4 + lngLen
            If blnLast Then Exit While
        End While
        If info.BitsPerSample > 0 Then info.Format = "FLAC " & info.BitsPerSample & "-bit"
        info.SampleRate = intRate
        If intRate > 0 AndAlso lngSamples > 0 Then info.Kbps = CalcKbps(fs.Length - lngPos, lngSamples / CDbl(intRate))
    End Sub

    ' ------------------------------------------------------------------ Ogg (Vorbis, Opus)
    Private Sub ReadOgg(fs As AudioFile, lngStart As Long, info As AudioFormatInfo)
        ' the first two packets: identification and comments
        Dim packets As New List(Of Byte())()
        Dim cur As New MemoryStream()
        Dim lngPos As Long = lngStart
        Dim lngSerial As Long = -1
        Dim lngRead As Long = 0
        While packets.Count < 2 AndAlso lngPos + 27 <= fs.Length AndAlso lngRead < MaxTagBytes
            Dim hdr As Byte() = ReadAt(fs, lngPos, 27)
            If Ascii(hdr, 0, 4) <> "OggS" Then Exit While
            Dim intSegs As Integer = hdr(26)
            Dim lace As Byte() = ReadAt(fs, lngPos + 27, intSegs)
            If lace.Length < intSegs Then Exit While
            Dim lngBody As Long = 0
            For Each l As Byte In lace
                lngBody += l
            Next
            If (hdr(5) And &H2) <> 0 Then
                ' first page of a stream (they all come first): a video stream?
                Dim bos As Byte() = ReadAt(fs, lngPos + 27 + intSegs, Math.Min(lngBody, 8))
                If Ascii(bos, 1, 6) = "theora" OrElse Ascii(bos, 0, 5) = "OVP80" OrElse Ascii(bos, 1, 5) = "daala" Then
                    info.HasVideo = True
                End If
            End If
            If LE32(hdr, 14) = lngSerial OrElse lngSerial = -1 Then
                lngSerial = LE32(hdr, 14)
                Dim body As Byte() = ReadAt(fs, lngPos + 27 + intSegs, lngBody)
                Dim p As Integer = 0
                For Each l As Byte In lace
                    If p + l > body.Length Then Exit For
                    cur.Write(body, p, l)
                    p += l
                    If l < 255 Then
                        packets.Add(cur.ToArray())
                        cur = New MemoryStream()
                        If packets.Count >= 2 Then Exit For
                    End If
                Next
            End If
            lngRead += 27 + intSegs + lngBody
            lngPos += 27 + intSegs + lngBody
        End While
        If cur.Length > 0 AndAlso packets.Count = 1 Then packets.Add(cur.ToArray()) ' comments cut short: what there is

        If packets.Count = 0 Then Exit Sub
        Dim id As Byte() = packets(0)
        Dim intRate As Integer = 0
        Dim intPreSkip As Integer = 0
        Dim blnOpus As Boolean = False
        If Ascii(id, 0, 8) = "OpusHead" Then
            blnOpus = True
            info.Kind = "opus"
            info.Format = "Opus"
            intPreSkip = LE16(id, 10)
            intRate = 48000 ' Opus granule positions always count 48 kHz samples
            info.SampleRate = 48000 ' Opus is always decoded at 48 kHz
            If packets.Count > 1 AndAlso Ascii(packets(1), 0, 8) = "OpusTags" Then ReadVorbisComments(packets(1), 8, info)
        ElseIf id.Length > 7 AndAlso id(0) = 1 AndAlso Ascii(id, 1, 6) = "vorbis" Then
            info.Kind = "ogg"
            info.Format = "Ogg Vorbis"
            intRate = CInt(LE32(id, 12))
            info.SampleRate = intRate
            If packets.Count > 1 AndAlso packets(1).Length > 7 AndAlso packets(1)(0) = 3 AndAlso Ascii(packets(1), 1, 6) = "vorbis" Then
                ReadVorbisComments(packets(1), 7, info)
            End If
        ElseIf Ascii(id, 1, 4) = "FLAC" Then
            info.Kind = "ogg"
            info.Format = "Ogg FLAC"
        Else
            info.Kind = "ogg"
            info.Format = "Ogg"
            Exit Sub
        End If

        ' length: the granule position of the last page
        Dim lngTail As Long = Math.Min(fs.Length, 65536)
        Dim tail As Byte() = ReadAt(fs, fs.Length - lngTail, lngTail)
        Dim key As Byte() = Encoding.ASCII.GetBytes("OggS")
        For i As Integer = tail.Length - 27 To 0 Step -1
            If SameBytes(tail, i, key) AndAlso (lngSerial = -1 OrElse LE32(tail, i + 14) = lngSerial) Then
                Dim lngGranule As Long = LE64(tail, i + 6)
                If lngGranule > 0 AndAlso intRate > 0 Then
                    Dim dblSeconds As Double = (lngGranule - If(blnOpus, intPreSkip, 0)) / CDbl(intRate)
                    info.Kbps = CalcKbps(fs.Length - lngStart, dblSeconds)
                End If
                Exit For
            End If
        Next
    End Sub

    ' ------------------------------------------------------------------ WAV
    Private Sub ReadWav(fs As AudioFile, lngStart As Long, info As AudioFormatInfo)
        info.Kind = "wav"
        info.Format = "WAV"
        info.Lossless = True
        Dim lngPos As Long = lngStart + 12
        While lngPos + 8 <= fs.Length
            Dim hdr As Byte() = ReadAt(fs, lngPos, 8)
            Dim strId As String = Ascii(hdr, 0, 4)
            Dim lngLen As Long = LE32(hdr, 4)
            If strId = "fmt " Then
                Dim f As Byte() = ReadAt(fs, lngPos + 8, Math.Min(lngLen, 40))
                Dim intTag As Integer = LE16(f, 0)
                If intTag = &HFFFE AndAlso f.Length >= 26 Then intTag = LE16(f, 24) ' WAVE_FORMAT_EXTENSIBLE
                info.BitsPerSample = LE16(f, 14)
                info.SampleRate = CInt(LE32(f, 4))
                info.Kbps = CInt(Math.Round(LE32(f, 8) * 8.0 / 1000.0))
                Select Case intTag
                    Case 1 : info.Format = "WAV " & info.BitsPerSample & "-bit"
                    Case 3 : info.Format = "WAV " & info.BitsPerSample & "-bit float"
                    Case Else : info.Format = "WAV"
                End Select
            ElseIf strId = "data" Then
                Exit While
            End If
            lngPos += 8 + lngLen + (lngLen And 1)
        End While
    End Sub

    ' ------------------------------------------------------------------ WMA (ASF)
    Private ReadOnly AsfHeaderGuid As Byte() = {&H30, &H26, &HB2, &H75, &H8E, &H66, &HCF, &H11, &HA6, &HD9, &H0, &HAA, &H0, &H62, &HCE, &H6C}
    Private ReadOnly AsfFilePropsGuid As Byte() = {&HA1, &HDC, &HAB, &H8C, &H47, &HA9, &HCF, &H11, &H8E, &HE4, &H0, &HC0, &HC, &H20, &H53, &H65}
    Private ReadOnly AsfStreamPropsGuid As Byte() = {&H91, &H7, &HDC, &HB7, &HB7, &HA9, &HCF, &H11, &H8E, &HE6, &H0, &HC0, &HC, &H20, &H53, &H65}
    Private ReadOnly AsfAudioMediaGuid As Byte() = {&H40, &H9E, &H69, &HF8, &H4D, &H5B, &HCF, &H11, &HA8, &HFD, &H0, &H80, &H5F, &H5C, &H44, &H2B}
    Private ReadOnly AsfVideoMediaGuid As Byte() = {&HC0, &HEF, &H19, &HBC, &H4D, &H5B, &HCF, &H11, &HA8, &HFD, &H0, &H80, &H5F, &H5C, &H44, &H2B}
    Private ReadOnly AsfExtContentGuid As Byte() = {&H40, &HA4, &HD0, &HD2, &H7, &HE3, &HD2, &H11, &H97, &HF0, &H0, &HA0, &HC9, &H5E, &HA8, &H50}

    Private Sub ReadAsf(fs As AudioFile, info As AudioFormatInfo)
        info.Kind = "wma"
        info.Format = "WMA"
        Dim top As Byte() = ReadAt(fs, 0, 30)
        Dim hdr As Byte() = ReadAt(fs, 0, LE64(top, 16))
        Dim lngCount As Long = LE32(hdr, 24)
        Dim p As Integer = 30
        Dim dblSeconds As Double = 0
        For k As Long = 1 To lngCount
            If p + 24 > hdr.Length Then Exit For
            Dim lngLen As Long = LE64(hdr, p + 16)
            If lngLen < 24 OrElse p + lngLen > hdr.Length Then Exit For
            If SameBytes(hdr, p, AsfFilePropsGuid) Then
                Dim lngPlay As Long = LE64(hdr, p + 64)  ' 100 ns units
                Dim lngPreroll As Long = LE64(hdr, p + 80) ' ms
                dblSeconds = lngPlay / 10000000.0 - lngPreroll / 1000.0
            ElseIf SameBytes(hdr, p, AsfStreamPropsGuid) AndAlso SameBytes(hdr, p + 24, AsfVideoMediaGuid) Then
                info.HasVideo = True
            ElseIf SameBytes(hdr, p, AsfStreamPropsGuid) AndAlso SameBytes(hdr, p + 24, AsfAudioMediaGuid) AndAlso info.Kbps = 0 Then
                Dim w As Integer = p + 78 ' WAVEFORMATEX
                Select Case LE16(hdr, w)
                    Case &H162 : info.Format = "WMA Pro"
                    Case &H163 : info.Format = "WMA Lossless" : info.Lossless = True
                    Case &H160, &H161 : info.Format = "WMA"
                End Select
                info.SampleRate = CInt(LE32(hdr, w + 4))
                info.Kbps = CInt(Math.Round(LE32(hdr, w + 8) * 8.0 / 1000.0))
            ElseIf SameBytes(hdr, p, AsfExtContentGuid) Then
                Dim q As Integer = p + 24
                Dim intItems As Integer = LE16(hdr, q)
                q += 2
                For j As Integer = 1 To intItems
                    Dim intNameLen As Integer = LE16(hdr, q)
                    If q + 2 + intNameLen + 4 > p + lngLen Then Exit For
                    Dim strName As String = Encoding.Unicode.GetString(hdr, q + 2, intNameLen).TrimEnd(ChrW(0))
                    q += 2 + intNameLen
                    Dim intType As Integer = LE16(hdr, q)
                    Dim intValLen As Integer = LE16(hdr, q + 2)
                    q += 4
                    If q + intValLen > p + lngLen Then Exit For
                    If intType = 0 Then AddTag(info, strName, Encoding.Unicode.GetString(hdr, q, intValLen))
                    q += intValLen
                Next
            End If
            p += CInt(lngLen)
        Next
        If info.Kbps = 0 AndAlso dblSeconds > 0 Then info.Kbps = CalcKbps(fs.Length, dblSeconds)
    End Sub

    ' ------------------------------------------------------------------ M4A / MP4
    Private Sub ReadMp4(fs As AudioFile, info As AudioFormatInfo, strExt As String)
        info.Kind = "m4a"
        Dim strBox As String = If(LCase(strExt) = ".mp4", "MP4", "M4A")
        info.Format = strBox
        Dim lngPos As Long = 0
        Dim lngMdat As Long = 0
        Dim moov As Byte() = Nothing
        While lngPos + 8 <= fs.Length
            Dim hdr As Byte() = ReadAt(fs, lngPos, 16)
            Dim lngLen As Long = BigEndian(hdr, 0)
            Dim intHead As Integer = 8
            If lngLen = 1 Then
                lngLen = BigEndian64(hdr, 8)
                intHead = 16
            ElseIf lngLen = 0 Then
                lngLen = fs.Length - lngPos
            End If
            If lngLen < intHead Then Exit While
            Select Case Ascii(hdr, 4, 4)
                Case "moov" : moov = ReadAt(fs, lngPos + intHead, lngLen - intHead)
                Case "mdat" : lngMdat += lngLen - intHead
            End Select
            lngPos += lngLen
        End While
        If moov Is Nothing Then Exit Sub

        Dim state As New Mp4State()
        WalkMp4(moov, 0, moov.Length, "moov", state, info)
        If state.Codec <> "" Then info.Format = strBox & " " & state.Codec
        If state.Codec = "ALAC" Then info.Lossless = True
        info.SampleRate = state.SampleRate
        If state.Timescale > 0 AndAlso state.Duration > 0 Then
            info.Kbps = CalcKbps(If(lngMdat > 0, lngMdat, fs.Length), state.Duration / CDbl(state.Timescale))
        End If
    End Sub

    Private NotInheritable Class Mp4State
        Public Timescale As Long
        Public Duration As Long
        Public Codec As String = ""
        Public Handler As String = ""
        Public SampleRate As Integer
        ''' <summary>timescale of the current track (mdhd): the sample rate in audio tracks</summary>
        Public TrackTimescale As Long
    End Class

    Private Sub WalkMp4(b As Byte(), intStart As Integer, intEnd As Integer, strParent As String, st As Mp4State, info As AudioFormatInfo)
        Dim p As Integer = intStart
        While p + 8 <= intEnd
            Dim lngLen As Long = BigEndian(b, p)
            Dim intHead As Integer = 8
            If lngLen = 1 Then
                lngLen = BigEndian64(b, p + 8)
                intHead = 16
            ElseIf lngLen = 0 Then
                lngLen = intEnd - p
            End If
            If lngLen < intHead OrElse p + lngLen > intEnd Then Exit While
            Dim strType As String = Ascii(b, p + 4, 4)
            Dim s As Integer = p + intHead
            Dim e As Integer = p + CInt(lngLen)
            Select Case strType
                Case "trak"
                    st.Handler = ""
                    WalkMp4(b, s, e, strType, st, info)
                Case "mdia", "minf", "stbl", "udta", "ilst"
                    WalkMp4(b, s, e, strType, st, info)
                Case "meta"
                    ' a full box (version + flags) in M4A files, a plain one in QuickTime files
                    WalkMp4(b, If(Ascii(b, s + 4, 4) = "hdlr", s, s + 4), e, strType, st, info)
                Case "mvhd"
                    If b(s) = 1 Then
                        st.Timescale = BigEndian(b, s + 20)
                        st.Duration = BigEndian64(b, s + 24)
                    Else
                        st.Timescale = BigEndian(b, s + 12)
                        st.Duration = BigEndian(b, s + 16)
                    End If
                Case "mdhd"
                    st.TrackTimescale = If(b(s) = 1, BigEndian(b, s + 20), BigEndian(b, s + 12))
                Case "hdlr"
                    If strParent = "mdia" Then st.Handler = Ascii(b, s + 8, 4)
                Case "stsd"
                    If st.Handler = "vide" Then
                        ' a real video track (not the JPEG / PNG pictures of chapters)
                        Select Case Ascii(b, s + 12, 4)
                            Case "avc1", "avc3", "hvc1", "hev1", "mp4v", "av01", "vp08", "vp09", "s263", "mjp2", "dvh1", "dvhe"
                                info.HasVideo = True
                        End Select
                    End If
                    If st.Handler = "soun" AndAlso st.Codec = "" Then
                        Select Case Ascii(b, s + 12, 4)
                            Case "mp4a" : st.Codec = "AAC"
                            Case "alac" : st.Codec = "ALAC"
                            Case "Opus" : st.Codec = "Opus"
                            Case "fLaC" : st.Codec = "FLAC"
                            Case "ac-3" : st.Codec = "AC-3"
                            Case ".mp3" : st.Codec = "MP3"
                        End Select
                        ' the timescale of an audio track is its sample rate; else the 16.16 rate
                        ' of the audio sample entry (at s + 8, 32 bytes in; only up to 65535 Hz)
                        If st.TrackTimescale >= 8000 AndAlso st.TrackTimescale <= 768000 Then
                            st.SampleRate = CInt(st.TrackTimescale)
                        Else
                            Dim lngRate As Long = BigEndian(b, s + 8 + 32) >> 16
                            If lngRate > 1 Then st.SampleRate = CInt(lngRate)
                        End If
                    End If
                Case "----"
                    If strParent = "ilst" Then ReadMp4Freeform(b, s, e, info)
            End Select
            p = e
        End While
    End Sub

    ''' <summary>An iTunes "----" item (mean / name / data), e.g. replaygain_track_gain written by aacgain.</summary>
    Private Sub ReadMp4Freeform(b As Byte(), intStart As Integer, intEnd As Integer, info As AudioFormatInfo)
        Dim strName As String = ""
        Dim strValue As String = Nothing
        Dim p As Integer = intStart
        While p + 8 <= intEnd
            Dim lngLen As Long = BigEndian(b, p)
            If lngLen < 8 OrElse p + lngLen > intEnd Then Exit While
            Dim strType As String = Ascii(b, p + 4, 4)
            If strType = "name" AndAlso lngLen > 12 Then
                strName = Encoding.UTF8.GetString(b, p + 12, CInt(lngLen) - 12)
            ElseIf strType = "data" AndAlso lngLen > 16 Then
                strValue = Encoding.UTF8.GetString(b, p + 16, CInt(lngLen) - 16)
            End If
            p += CInt(lngLen)
        End While
        If strName <> "" AndAlso strValue IsNot Nothing Then AddTag(info, strName, strValue)
    End Sub

    ' ------------------------------------------------------------------ stored volume values
    ''' <summary>The first number in a tag value ("-3.450000 dB" -> -3.45); False if there is none.</summary>
    Public Function TagNumber(strValue As String, ByRef dblValue As Double) As Boolean
        If String.IsNullOrEmpty(strValue) Then Return False
        Dim m As System.Text.RegularExpressions.Match =
            System.Text.RegularExpressions.Regex.Match(strValue, "[+-]?\d+(?:[.,]\d+)?")
        If Not m.Success Then Return False
        Return Double.TryParse(m.Value.Replace(","c, "."c), NumberStyles.Float, CultureInfo.InvariantCulture, dblValue)
    End Function

End Module
