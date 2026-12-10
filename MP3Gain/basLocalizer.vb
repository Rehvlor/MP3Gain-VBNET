'
'  basLocalizer.vb - Localization code for MP3GainGUI
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of basLocalizer.bas
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
'  Language files are the same "*.mp3gain.ini" files used by the VB6 version.
'  Keys look like  [frmMain]  mnuFile.Caption=...   or   LCL_SOMETHING=...
'
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Public Module basLocalizer

    Private ReadOnly mcollStrings As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    Private mbLoaded As Boolean

    Public ReadOnly Property IsLocalized As Boolean
        Get
            Return mbLoaded
        End Get
    End Property

    ''' <summary>
    ''' The VB6 version switched the fonts by hand for some East Asian locales.
    ''' Windows font linking does most of that work nowadays; we still pick the
    ''' native UI font for those locales, keeping the size.
    ''' </summary>
    Public Sub SetProperFont(frm As Form)
        Try
            Dim strName As String = Nothing
            Select Case CultureInfo.CurrentCulture.LCID
                Case &H404 ' Traditional Chinese
                    strName = ChrW(&H65B0) & ChrW(&H7D30) & ChrW(&H660E) & ChrW(&H9AD4) 'New Ming-Li
                Case &H411 ' Japan
                    strName = ChrW(&HFF2D) & ChrW(&HFF33) & ChrW(&H20) & ChrW(&HFF30) & ChrW(&H30B4) & ChrW(&H30B7) & ChrW(&H30C3) & ChrW(&H30AF)
                Case &H412 ' Korea
                    strName = ChrW(&HAD74) & ChrW(&HB9BC)
                Case &H804 ' Simplified Chinese
                    strName = ChrW(&H5B8B) & ChrW(&H4F53)
            End Select
            If strName IsNot Nothing Then
                Using test As New Font(strName, 9.0F)
                    If String.Equals(test.Name, strName, StringComparison.OrdinalIgnoreCase) Then
                        frm.Font = New Font(strName, 9.0F)
                    End If
                End Using
            End If
        Catch
            ' keep the default font
        End Try
    End Sub

    Public Function DeMenufy(asMenuItem As String) As String
        Dim strTemp As String
        strTemp = Replace(asMenuItem, "&&", "^^TEMPAMP^^")
        strTemp = Replace(strTemp, "&", "")
        Return Replace(strTemp, "^^TEMPAMP^^", "&")
    End Function

    ''' <summary>Reads an INI file; uses the BOM if there is one, otherwise the ANSI code page.</summary>
    Private Function ReadIniLines(asFileName As String) As String()
        Using sr As New StreamReader(asFileName, AnsiEncoding(), True)
            Return sr.ReadToEnd().Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split(ChrW(10))
        End Using
    End Function

    Private Function LoadLocalStrings(asFileName As String) As Boolean
        Try
            Dim strSection As String = Nothing
            Dim blnHaveSection As Boolean = False

            mcollStrings.Clear()

            For Each strRaw As String In ReadIniLines(asFileName)
                Dim strLine As String = strRaw.Trim()
                If strLine.Length = 0 Then Continue For

                If strLine.StartsWith("[") AndAlso strLine.EndsWith("]") Then
                    strSection = strLine.Substring(1, strLine.Length - 2).Trim()
                    blnHaveSection = True
                    Continue For
                End If

                If strSection Is Nothing Then Continue For

                Dim intEq As Integer = strLine.IndexOf("="c)
                If intEq <= 0 Then Continue For ' not a key=value pair

                ' just in case we have any text strings that have a "=" in them,
                ' only the first "=" separates key and value
                Dim lsKey As String = strSection & "." & strLine.Substring(0, intEq).Trim()
                Dim lsValue As String = strLine.Substring(intEq + 1)
                If Not mcollStrings.ContainsKey(lsKey) Then
                    mcollStrings.Add(lsKey, lsValue)
                End If
            Next

            If Not blnHaveSection Then
                Throw New InvalidDataException("No section names")
            End If

            Return True

        Catch ex As Exception
            MsgBox("Error loading local language information from " & asFileName & vbCrLf &
                   vbCrLf &
                   ex.Message & vbCrLf &
                   vbCrLf &
                   AppTitle & " will continue, but in English", MsgBoxStyle.Exclamation)
            Return False
        End Try
    End Function

    Private Sub SetHelpFileFor(strLanguageCaption As String)
        Dim strLocalHelp As String = strAppPath & "MP3Gain" & strLanguageCaption & ".chm"
        If File.Exists(strLocalHelp) Then
            strHelpFile = strLocalHelp
        Else
            strHelpFile = strAppPath & "MP3Gain.chm"
        End If
    End Sub

    ''' <summary>Called when the user picks another language from the menu.</summary>
    Public Function ReloadLocalization(frm As frmMain, idx As Integer, asFile As String) As Boolean
        Try
            If idx = 0 Then
                mbLoaded = False
                strHelpFile = strAppPath & "MP3Gain.chm"
                Return True
            End If

            mbLoaded = LoadLocalStrings(asFile)

            If mbLoaded Then
                SetHelpFileFor(frm.mnuLanguages(idx).Text)
            End If

            Return mbLoaded

        Catch ex As Exception
            HandleError("ReloadLocalization", ex)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Builds the Language menu from the *.mp3gain.ini files next to the program
    ''' and loads the language stored in the settings (asFileName).
    ''' </summary>
    Public Sub LoadLocalization(frm As frmMain, asFileName As String)
        Try
            mbLoaded = False
            frm.intCurLanguage = 0

            Dim files As List(Of String) = Nothing
            Try
                files = Directory.GetFiles(strAppPath, "*.mp3gain.ini").
                        Select(Function(f) Path.GetFileName(f)).
                        Where(Function(f) f.EndsWith(".mp3gain.ini", StringComparison.OrdinalIgnoreCase)).
                        OrderBy(Function(f) f, StringComparer.Ordinal).
                        ToList()
            Catch
                files = New List(Of String)()
            End Try

            If files.Count = 0 Then
                Exit Sub
            End If

            frm.intCurLanguage = 1
            frm.mnuLanguageList.Available = True
            For Each lsFile As String In files
                frm.AddLanguageMenuItem(lsFile.Substring(0, lsFile.Length - 12), lsFile)
            Next

            If asFileName = "ORIGINAL" Then
                frm.intCurLanguage = 0
                Exit Sub
            End If

            For i As Integer = 1 To frm.mnuLanguages.Count - 1
                If String.Equals(CStr(frm.mnuLanguages(i).Tag), asFileName, StringComparison.OrdinalIgnoreCase) Then
                    frm.intCurLanguage = i
                    Exit For
                End If
            Next i
            frm.mnuLanguages(0).Checked = False
            frm.mnuLanguages(frm.intCurLanguage).Checked = True

            Dim lsPath As String = strAppPath & CStr(frm.mnuLanguages(frm.intCurLanguage).Tag)

            mbLoaded = LoadLocalStrings(lsPath)

            If Not mbLoaded Then
                frm.mnuLanguages(frm.intCurLanguage).Checked = False
                frm.mnuLanguages(0).Checked = True
                frm.intCurLanguage = 0
                strHelpFile = strAppPath & "MP3Gain.chm"
            Else
                SetHelpFileFor(frm.mnuLanguages(frm.intCurLanguage).Text)
            End If

        Catch ex As Exception
            mbLoaded = False
            MsgBox("Error loading local language information" & vbCrLf &
                   vbCrLf &
                   ex.Message & vbCrLf &
                   vbCrLf &
                   AppTitle & " will continue, but in English", MsgBoxStyle.Exclamation)
        End Try
    End Sub

    Public Function GetLocalString(asKey As String, asDefault As String) As String
        If Not mbLoaded Then Return asDefault
        Dim strValue As String = Nothing
        If mcollStrings.TryGetValue(asKey, strValue) Then Return strValue
        Return asDefault
    End Function

    ' ------------------------------------------------------------------
    ' Enumeration of everything that had a "Caption" in VB6
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Controls whose Text is a caption (VB6 Label, CommandButton, CheckBox,
    ''' OptionButton, Frame). Text boxes, lists etc. are left alone.
    ''' </summary>
    Private Function IsCaptionControl(c As Control) As Boolean
        Return TypeOf c Is Label OrElse TypeOf c Is ButtonBase OrElse TypeOf c Is GroupBox
    End Function

    Private Iterator Function AllMenuItems(items As ToolStripItemCollection) As IEnumerable(Of ToolStripMenuItem)
        For Each it As ToolStripItem In items
            Dim mi As ToolStripMenuItem = TryCast(it, ToolStripMenuItem)
            If mi IsNot Nothing Then
                Yield mi
                For Each child As ToolStripMenuItem In AllMenuItems(mi.DropDownItems)
                    Yield child
                Next
            End If
        Next
    End Function

    ''' <summary>
    ''' Every captioned object of a form, with its VB6 name: labels, buttons,
    ''' frames and the items of its menus (main menu + the given popup menus).
    ''' The tool bar and the status bar are handled separately, as in VB6.
    ''' </summary>
    Public Iterator Function CaptionObjects(root As Control, extraMenus As IEnumerable(Of ToolStrip)) As IEnumerable(Of Object)
        For Each c As Control In root.Controls
            If TypeOf c Is MenuStrip Then
                For Each mi As ToolStripMenuItem In AllMenuItems(DirectCast(c, MenuStrip).Items)
                    Yield mi
                Next
            ElseIf TypeOf c Is ToolStrip Then
                ' tool bar / status bar: not localized here
            Else
                If IsCaptionControl(c) Then Yield c
                If c.HasChildren Then
                    For Each o As Object In CaptionObjects(c, Nothing)
                        Yield o
                    Next
                End If
            End If
        Next
        If extraMenus IsNot Nothing Then
            For Each ts As ToolStrip In extraMenus
                For Each mi As ToolStripMenuItem In AllMenuItems(ts.Items)
                    Yield mi
                Next
            Next
        End If
    End Function

    Public Function CaptionName(o As Object) As String
        If TypeOf o Is Control Then Return DirectCast(o, Control).Name
        Return DirectCast(o, ToolStripItem).Name
    End Function

    Public Function GetCaption(o As Object) As String
        If TypeOf o Is Control Then Return DirectCast(o, Control).Text
        Return DirectCast(o, ToolStripItem).Text
    End Function

    Public Sub SetCaption(o As Object, value As String)
        If TypeOf o Is Control Then
            DirectCast(o, Control).Text = value
        Else
            DirectCast(o, ToolStripItem).Text = value
        End If
    End Sub

    ''' <summary>
    ''' Applies the loaded language to a form: every object named X gets the text of
    ''' the key "formName.X.Caption"; the form itself gets "formName.formName.Caption".
    ''' Language menu entries other than "Original" keep their own names.
    ''' </summary>
    Public Sub fillCaptions(afrmForm As Form, ParamArray extraMenus() As ToolStrip)
        SetProperFont(afrmForm)
        If Not mbLoaded Then Exit Sub

        Dim lsFormName As String = afrmForm.Name
        For Each o As Object In CaptionObjects(afrmForm, extraMenus)
            Dim strName As String = CaptionName(o)
            If String.IsNullOrEmpty(strName) OrElse strName = frmMain.LanguageItemName Then Continue For
            SetCaption(o, GetLocalString(lsFormName & "." & strName & ".Caption", GetCaption(o)))
        Next
        afrmForm.Text = GetLocalString(lsFormName & "." & lsFormName & ".Caption", afrmForm.Text)
    End Sub

End Module
