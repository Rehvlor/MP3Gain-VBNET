'
'  basFileNames.vb - clean names for the files to convert and their folders
'
'  When "Clean up names" is checked, Start renames the files to convert and their
'  folders before the conversion (ffmpeg does not take every character), by this rule:
'    * special characters (symbols, emoji, typographic quotes, ...) are removed;
'      letters, digits, spaces and - _ . , ' ( ) [ ] & are kept; full-width letters
'      become plain ones, brackets such as 【 】 become ( )
'    * a name in another language (Japanese, Chinese, Korean, Russian, German...) is
'      translated into English; names in English, Portuguese, Spanish and French are
'      not translated. Google Translate is asked first; when it refuses (it limits the
'      free use) MyMemory is asked
'    * only English letters are left: accents are removed (ç -> c, ã -> a, é -> e, ñ -> n),
'      special letters are spelled out (ß -> ss, æ -> ae, ø -> o)
'  When no translation can be had (no internet, both services refuse), a name in another
'  alphabet is spelled with English letters by the ICU library of Windows (夜に駆ける ->
'  "ye niqukeru", Кино -> "Kino"); what is still left is removed ("Untitled" if nothing is left).
'  The work runs on pool threads.
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.Collections.Concurrent
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Net.Http
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading

Public Module basFileNames

    ''' <summary>Languages whose names are not translated (codes as the translation services give them).</summary>
    Private ReadOnly KeptLanguages() As String = {"en", "pt", "es", "fr"}

    ''' <summary>Punctuation kept in a clean name, besides letters, digits and spaces.</summary>
    Private Const KEPT_PUNCTUATION As String = "-_.,'()[]&"

    ''' <summary>Longest clean name (without extension): a translation can be longer than the original.</summary>
    Private Const MAX_NAME_LENGTH As Integer = 180

    ''' <summary>Name given when nothing is left of the original one (only symbols).</summary>
    Private Const NO_NAME As String = "Untitled"

    ''' <summary>Names Windows does not allow for a file (even with an extension).</summary>
    Private ReadOnly ReservedNames() As String = {"CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"}

    Private ReadOnly http As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(10)}

    ''' <summary>Clean name -> English name ("" = keep it), for the names already asked.</summary>
    Private ReadOnly translatedNames As New ConcurrentDictionary(Of String, String)(StringComparer.Ordinal)

    ''' <summary>1 when the service refused or could not be reached in this run: it is not asked again.</summary>
    Private intGoogleFailed As Integer
    Private intMyMemoryFailed As Integer

    ''' <summary>At the start of a run: the translation services are tried again (the connection may be back).</summary>
    Public Sub ResetNameTranslation()
        Volatile.Write(intGoogleFailed, 0)
        Volatile.Write(intMyMemoryFailed, 0)
    End Sub

    ''' <summary>
    ''' The clean name (without extension) for a file or folder named <paramref name="strName"/>:
    ''' special characters removed, translated into English when in another language, only
    ''' English letters. May wait for the translation: call it on a pool thread.
    ''' </summary>
    Public Function CleanFileBaseName(strName As String) As String
        Dim strClean As String = RemoveSpecialCharacters(strName)
        If strClean <> "" Then
            Dim strEnglish As String = RemoveSpecialCharacters(TranslateName(strClean))
            If strEnglish <> "" Then strClean = strEnglish
        End If
        ' only English letters: accented letters become plain ones (ç -> c, ã -> a, ß -> ss...);
        ' other alphabets (not translated) are spelled with English letters
        strClean = RemoveSpecialCharacters(ToEnglishLetters(strClean))
        If strClean = "" Then strClean = NO_NAME
        Return strClean
    End Function

    ' ------------------------------------------------------------------ special characters
    ''' <summary>
    ''' <paramref name="strName"/> with only letters, digits, spaces and - _ . , ' ( ) [ ] &amp;
    ''' (fit for a file name; "" if nothing is left).
    ''' </summary>
    Public Function RemoveSpecialCharacters(strName As String) As String
        If String.IsNullOrEmpty(strName) Then Return ""

        ' compatibility forms (full-width letters, ligatures, superscripts...) become plain ones
        Dim s As String = strName.Normalize(NormalizationForm.FormKC)
        Dim sb As New StringBuilder(s.Length)
        Dim blnAfterLetter As Boolean = False
        For Each r As Rune In s.EnumerateRunes()
            Dim cat As UnicodeCategory = Rune.GetUnicodeCategory(r)
            If Rune.IsLetterOrDigit(r) Then
                sb.Append(r.ToString())
                blnAfterLetter = True
                Continue For
            End If
            If blnAfterLetter AndAlso (cat = UnicodeCategory.NonSpacingMark OrElse cat = UnicodeCategory.SpacingCombiningMark) Then
                ' accents and vowel signs of the letter before
                sb.Append(r.ToString())
                Continue For
            End If

            blnAfterLetter = False
            Dim v As Integer = r.Value
            If v < &H80 AndAlso KEPT_PUNCTUATION.IndexOf(ChrW(v)) >= 0 Then
                sb.Append(ChrW(v))
            ElseIf v = &H2018 OrElse v = &H2019 OrElse v = &H2BC OrElse v = &H60 OrElse v = &HB4 Then
                sb.Append("'"c) ' typographic apostrophes
            ElseIf cat = UnicodeCategory.DashPunctuation Then
                sb.Append("-"c)
            ElseIf cat = UnicodeCategory.OpenPunctuation Then
                sb.Append("("c)
            ElseIf cat = UnicodeCategory.ClosePunctuation Then
                sb.Append(")"c)
            Else
                sb.Append(" "c)
            End If
        Next

        Dim t As String = sb.ToString()
        ' brackets left empty by the removed symbols: "Song ( )" -> "Song"
        t = Regex.Replace(t, "\(\s*\)|\[\s*\]", " ")
        t = Regex.Replace(t, "\s+", " ")
        ' separators left side by side: "Song - - Live" -> "Song - Live"
        t = Regex.Replace(t, " -( -)+ ", " - ")
        ' Windows drops dots and spaces at the end of a name
        t = t.Trim(" "c, "."c, "-"c, "_"c, ","c)
        If t.Length > MAX_NAME_LENGTH Then t = t.Substring(0, MAX_NAME_LENGTH).TrimEnd(" "c, "."c, "-"c, "_"c, ","c)
        If Array.IndexOf(ReservedNames, t.ToUpperInvariant()) >= 0 Then t &= "_"
        Return t
    End Function

    ' ------------------------------------------------------------------ English letters only
    ''' <summary>
    ''' <paramref name="s"/> with only English letters: accents removed (ç -> c, ã -> a, é -> e,
    ''' ñ -> n, ü -> u), special letters spelled out (ß -> ss, æ -> ae, ø -> o), other alphabets
    ''' spelled with English letters (ICU of Windows; without it Cyrillic and Greek only);
    ''' what is left becomes spaces.
    ''' </summary>
    Public Function ToEnglishLetters(s As String) As String
        If String.IsNullOrEmpty(s) Then Return ""
        If IsAscii(s) Then Return s
        Dim strIcu As String = IcuToAscii(s)
        If strIcu IsNot Nothing Then s = strIcu

        ' what ICU did not do (or no ICU): FormD splits a letter from its accents (ã -> a + ~), the accents are dropped
        Dim d As String = s.Normalize(NormalizationForm.FormD)
        Dim sb As New StringBuilder(d.Length)
        For Each c As Char In d
            If AscW(c) < &H80 Then
                sb.Append(c)
                Continue For
            End If
            Dim cat As UnicodeCategory = Char.GetUnicodeCategory(c)
            If cat = UnicodeCategory.NonSpacingMark OrElse cat = UnicodeCategory.SpacingCombiningMark Then Continue For
            Dim strRep As String = Nothing
            If SpecialLetters.TryGetValue(c, strRep) Then
                sb.Append(strRep)
            ElseIf Char.IsUpper(c) AndAlso SpecialLetters.TryGetValue(Char.ToLowerInvariant(c), strRep) Then
                ' capital Cyrillic / Greek letter: the spelling with a capital first letter
                If strRep.Length > 0 Then sb.Append(Char.ToUpperInvariant(strRep(0))).Append(strRep.Substring(1))
            Else
                sb.Append(" "c)
            End If
        Next
        Return sb.ToString()
    End Function

    Private Function IsAscii(s As String) As Boolean
        For Each c As Char In s
            If AscW(c) >= &H80 Then Return False
        Next
        Return True
    End Function

    ''' <summary>Letters that are not plain letters of English, spelled with English letters (when ICU is not there).</summary>
    Private ReadOnly SpecialLetters As New Dictionary(Of Char, String) From {
        {"ß"c, "ss"}, {"ẞ"c, "SS"}, {"æ"c, "ae"}, {"Æ"c, "AE"}, {"œ"c, "oe"}, {"Œ"c, "OE"},
        {"ø"c, "o"}, {"Ø"c, "O"}, {"ł"c, "l"}, {"Ł"c, "L"}, {"đ"c, "d"}, {"Đ"c, "D"},
        {"ð"c, "d"}, {"Ð"c, "D"}, {"þ"c, "th"}, {"Þ"c, "Th"}, {"ı"c, "i"}, {"ħ"c, "h"}, {"Ħ"c, "H"},
        {"ŋ"c, "ng"}, {"Ŋ"c, "NG"}, {"ĸ"c, "k"}, {"ſ"c, "s"},
        {"а"c, "a"}, {"б"c, "b"}, {"в"c, "v"}, {"г"c, "g"}, {"д"c, "d"}, {"е"c, "e"}, {"ё"c, "yo"},
        {"ж"c, "zh"}, {"з"c, "z"}, {"и"c, "i"}, {"й"c, "y"}, {"к"c, "k"}, {"л"c, "l"}, {"м"c, "m"},
        {"н"c, "n"}, {"о"c, "o"}, {"п"c, "p"}, {"р"c, "r"}, {"с"c, "s"}, {"т"c, "t"}, {"у"c, "u"},
        {"ф"c, "f"}, {"х"c, "kh"}, {"ц"c, "ts"}, {"ч"c, "ch"}, {"ш"c, "sh"}, {"щ"c, "shch"},
        {"ъ"c, ""}, {"ы"c, "y"}, {"ь"c, ""}, {"э"c, "e"}, {"ю"c, "yu"}, {"я"c, "ya"},
        {"і"c, "i"}, {"ї"c, "yi"}, {"є"c, "ye"}, {"ґ"c, "g"},
        {"α"c, "a"}, {"β"c, "v"}, {"γ"c, "g"}, {"δ"c, "d"}, {"ε"c, "e"}, {"ζ"c, "z"}, {"η"c, "i"},
        {"θ"c, "th"}, {"ι"c, "i"}, {"κ"c, "k"}, {"λ"c, "l"}, {"μ"c, "m"}, {"ν"c, "n"}, {"ξ"c, "x"},
        {"ο"c, "o"}, {"π"c, "p"}, {"ρ"c, "r"}, {"σ"c, "s"}, {"ς"c, "s"}, {"τ"c, "t"}, {"υ"c, "y"},
        {"φ"c, "f"}, {"χ"c, "ch"}, {"ψ"c, "ps"}, {"ω"c, "o"}}

    ' ---- ICU of Windows (icu.dll, Windows 10 1903 and later): "Any-Latin; Latin-ASCII"
    <DllImport("icu.dll", CharSet:=CharSet.Unicode)>
    Private Function utrans_openU(id As String, idLength As Integer, dir As Integer, rules As IntPtr, rulesLength As Integer,
                                  parseError As IntPtr, ByRef status As Integer) As IntPtr
    End Function

    <DllImport("icu.dll", CharSet:=CharSet.Unicode)>
    Private Sub utrans_transUChars(trans As IntPtr, <[In], Out> text() As Char, ByRef textLength As Integer, textCapacity As Integer,
                                   start As Integer, ByRef limit As Integer, ByRef status As Integer)
    End Sub

    Private ReadOnly icuLock As New Object()
    Private hIcuTrans As IntPtr
    Private blnIcuTried As Boolean

    ''' <summary>
    ''' <paramref name="s"/> spelled with English letters by ICU (any alphabet -> Latin -> ASCII);
    ''' Nothing when ICU is not there.
    ''' </summary>
    Private Function IcuToAscii(s As String) As String
        SyncLock icuLock
            Try
                If Not blnIcuTried Then
                    blnIcuTried = True
                    Const ID As String = "Any-Latin; Latin-ASCII"
                    Dim st As Integer = 0
                    Dim h As IntPtr = utrans_openU(ID, ID.Length, 0, IntPtr.Zero, 0, IntPtr.Zero, st)
                    If st <= 0 Then hIcuTrans = h
                End If
                If hIcuTrans = IntPtr.Zero Then Return Nothing

                ' the result can be longer than the text (one letter -> several): room for it, more if needed
                Dim intCapacity As Integer = s.Length * 4 + 16
                For intTry As Integer = 1 To 3
                    Dim buf(intCapacity - 1) As Char
                    s.CopyTo(0, buf, 0, s.Length)
                    Dim intLength As Integer = s.Length
                    Dim intLimit As Integer = s.Length
                    Dim st As Integer = 0
                    utrans_transUChars(hIcuTrans, buf, intLength, intCapacity, 0, intLimit, st)
                    If st = 15 Then ' U_BUFFER_OVERFLOW_ERROR
                        intCapacity = Math.Max(intCapacity * 2, intLength + 16)
                        Continue For
                    End If
                    If st > 0 Then Return Nothing
                    Return New String(buf, 0, intLength)
                Next
            Catch
                ' no icu.dll (older Windows): the letters are spelled by the table
                hIcuTrans = IntPtr.Zero
            End Try
            Return Nothing
        End SyncLock
    End Function

    ' ------------------------------------------------------------------ translation
    ''' <summary>
    ''' The English text of <paramref name="strText"/>; "" when it has no letters, is in a
    ''' kept language, or can't be translated (Google Translate first, then MyMemory).
    ''' </summary>
    Private Function TranslateName(strText As String) As String
        Dim blnLetters As Boolean = False
        For Each c As Char In strText
            If Char.IsLetter(c) Then
                blnLetters = True
                Exit For
            End If
        Next
        If Not blnLetters Then Return ""

        Dim strCached As String = Nothing
        If translatedNames.TryGetValue(strText, strCached) Then Return strCached

        Dim strResult As String = Nothing
        If Volatile.Read(intGoogleFailed) = 0 Then
            strResult = AskGoogle(strText)
            If strResult Is Nothing Then Volatile.Write(intGoogleFailed, 1)
        End If
        If strResult Is Nothing AndAlso Volatile.Read(intMyMemoryFailed) = 0 Then
            strResult = AskMyMemory(strText)
            If strResult Is Nothing Then Volatile.Write(intMyMemoryFailed, 1)
        End If
        ' no answer: not kept, the name is asked again in the next run
        If strResult Is Nothing Then Return ""

        If String.Equals(strResult, strText, StringComparison.OrdinalIgnoreCase) Then strResult = ""
        translatedNames(strText) = strResult
        Return strResult
    End Function

    ''' <summary>Google Translate: the English text ("" = kept language), Nothing when there is no usable answer.</summary>
    Private Function AskGoogle(strText As String) As String
        Try
            Dim strUrl As String = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=en&dt=t&q=" &
                                   Uri.EscapeDataString(strText)
            Using resp As HttpResponseMessage = http.GetAsync(strUrl).GetAwaiter().GetResult()
                If Not resp.IsSuccessStatusCode Then Return Nothing ' 429: too many requests
                Dim strJson As String = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                ' [[["english","original",...],...],null,"ja",...]
                Using doc As JsonDocument = JsonDocument.Parse(strJson)
                    Dim root As JsonElement = doc.RootElement
                    If root.ValueKind <> JsonValueKind.Array OrElse root.GetArrayLength() < 3 Then Return Nothing
                    Dim strLang As String = If(root(2).ValueKind = JsonValueKind.String, root(2).GetString(), "")
                    If IsKeptLanguage(strLang) Then Return ""
                    If root(0).ValueKind <> JsonValueKind.Array Then Return Nothing
                    Dim sb As New StringBuilder()
                    For Each seg As JsonElement In root(0).EnumerateArray()
                        If seg.ValueKind = JsonValueKind.Array AndAlso seg.GetArrayLength() > 0 AndAlso
                           seg(0).ValueKind = JsonValueKind.String Then
                            sb.Append(seg(0).GetString())
                        End If
                    Next
                    Return sb.ToString().Trim()
                End Using
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    ''' <summary>MyMemory: the English text ("" = kept language), Nothing when there is no usable answer.</summary>
    Private Function AskMyMemory(strText As String) As String
        Try
            Dim strUrl As String = "https://api.mymemory.translated.net/get?langpair=Autodetect%7Cen&q=" &
                                   Uri.EscapeDataString(strText)
            Using resp As HttpResponseMessage = http.GetAsync(strUrl).GetAwaiter().GetResult()
                If Not resp.IsSuccessStatusCode Then Return Nothing
                Dim strJson As String = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                ' {"responseData":{"translatedText":"...","detectedLanguage":"ja"},"quotaFinished":false,"responseStatus":200,...}
                Using doc As JsonDocument = JsonDocument.Parse(strJson)
                    Dim root As JsonElement = doc.RootElement
                    Dim el As JsonElement
                    If root.TryGetProperty("quotaFinished", el) AndAlso el.ValueKind = JsonValueKind.True Then Return Nothing
                    If root.TryGetProperty("responseStatus", el) AndAlso el.ValueKind = JsonValueKind.Number AndAlso el.GetInt32() <> 200 Then Return Nothing
                    Dim data As JsonElement
                    If Not root.TryGetProperty("responseData", data) OrElse data.ValueKind <> JsonValueKind.Object Then Return Nothing
                    Dim strLang As String = ""
                    If data.TryGetProperty("detectedLanguage", el) AndAlso el.ValueKind = JsonValueKind.String Then strLang = el.GetString()
                    If IsKeptLanguage(strLang) Then Return ""
                    If Not data.TryGetProperty("translatedText", el) OrElse el.ValueKind <> JsonValueKind.String Then Return Nothing
                    Dim strResult As String = el.GetString().Trim()
                    ' answers such as "MYMEMORY WARNING: ..." or "INVALID LANGUAGE PAIR" are no translation
                    If strResult.StartsWith("MYMEMORY", StringComparison.OrdinalIgnoreCase) OrElse
                       strResult.StartsWith("INVALID", StringComparison.OrdinalIgnoreCase) Then Return Nothing
                    Return Net.WebUtility.HtmlDecode(strResult)
                End Using
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    ' ------------------------------------------------------------------ never over another file
    ''' <summary>"name (2).ext", "name (3).ext"... for <paramref name="n"/> = 2, 3...</summary>
    Public Function NumberedPath(strWanted As String, n As Integer) As String
        Return Path.Combine(Path.GetDirectoryName(strWanted),
                            Path.GetFileNameWithoutExtension(strWanted) & " (" & n & ")" & Path.GetExtension(strWanted))
    End Function

    ''' <summary>
    ''' <paramref name="strWanted"/>, or "name (2).ext", "name (3).ext"... when a file or folder
    ''' already has that name (or <paramref name="isTaken"/> says it is taken).
    ''' </summary>
    Public Function FreePath(strWanted As String, Optional isTaken As Func(Of String, Boolean) = Nothing) As String
        Dim strResult As String = strWanted
        Dim n As Integer = 2
        While File.Exists(strResult) OrElse Directory.Exists(strResult) OrElse (isTaken IsNot Nothing AndAlso isTaken(strResult))
            strResult = NumberedPath(strWanted, n)
            n += 1
        End While
        Return strResult
    End Function

    Private Function IsTakenError(ex As Exception, strTarget As String) As Boolean
        Return TypeOf ex Is IOException AndAlso (File.Exists(strTarget) OrElse Directory.Exists(strTarget))
    End Function

    ''' <summary>
    ''' Moves (renames) a file to <paramref name="strWanted"/>, or "name (2).ext", "name (3).ext"...
    ''' when that name is taken: another file is never replaced. Returns the path used.
    ''' </summary>
    Public Function MoveFileToFreeName(strSource As String, strWanted As String) As String
        Dim strTarget As String = FreePath(strWanted)
        For intTry As Integer = 1 To 100
            Try
                File.Move(strSource, strTarget, False)
                Return strTarget
            Catch ex As Exception When IsTakenError(ex, strTarget)
                strTarget = FreePath(strWanted) ' taken in the meantime: the next number
            End Try
        Next
        File.Move(strSource, strTarget, False)
        Return strTarget
    End Function

    ''' <summary>Copies a file to <paramref name="strWanted"/> or the next free "name (n).ext" (never over another file). Returns the path used.</summary>
    Public Function CopyFileToFreeName(strSource As String, strWanted As String) As String
        Dim strTarget As String = FreePath(strWanted)
        For intTry As Integer = 1 To 100
            Try
                File.Copy(strSource, strTarget, False)
                Return strTarget
            Catch ex As Exception When IsTakenError(ex, strTarget)
                strTarget = FreePath(strWanted)
            End Try
        Next
        File.Copy(strSource, strTarget, False)
        Return strTarget
    End Function

    ''' <summary>Renames a folder to <paramref name="strWanted"/> or the next free "name (n)" (never over another one). Returns the path used.</summary>
    Public Function MoveFolderToFreeName(strSource As String, strWanted As String) As String
        Dim strTarget As String = FreePath(strWanted)
        For intTry As Integer = 1 To 100
            Try
                Directory.Move(strSource, strTarget)
                Return strTarget
            Catch ex As Exception When IsTakenError(ex, strTarget)
                strTarget = FreePath(strWanted)
            End Try
        Next
        Directory.Move(strSource, strTarget)
        Return strTarget
    End Function

    ''' <summary>English, Portuguese, Spanish or French (or a language that was not found).</summary>
    Private Function IsKeptLanguage(strLang As String) As Boolean
        If String.IsNullOrEmpty(strLang) Then Return True
        Dim strBase As String = strLang.Split("-"c)(0).ToLowerInvariant()
        Return Array.IndexOf(KeptLanguages, strBase) >= 0
    End Function

End Module
