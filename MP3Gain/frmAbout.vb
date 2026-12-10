'
'  frmAbout.vb - VB.NET conversion of frmAbout.frm (MP3GainGUI)
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms
Imports Microsoft.VisualBasic

Public Class frmAbout

    Private Sub frmAbout_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim sBlah As String = ""
        Dim intVer As Integer
        Dim intVerLen As Integer

        Dim ico As Icon = LoadAppIcon()
        If ico IsNot Nothing Then
            Me.Icon = ico
            picIcon.Image = ico.ToBitmap()
        End If
        cmdDonate.Font = New Font(Me.Font, FontStyle.Bold)

        fillCaptions(Me)

        Dim diffDescription As Integer = FitLabelHeight(lblDescription)
        Dim diff2 As Integer = FitLabelHeight(Label2)
        Dim diff3 As Integer = FitLabelHeight(Label3)
        Dim diff5 As Integer = FitLabelHeight(Label5)
        Dim diff7 As Integer = FitLabelHeight(Label7)
        Dim diff10 As Integer = FitLabelHeight(Label10)
        Dim diffTranslation As Integer = FitLabelHeight(lblTranslation)

        Label2.Top += diffDescription
        Label1.Top += diffDescription + diff2
        Label3.Top += diffDescription + diff2
        Label4.Top += diffDescription + diff2 + diff3
        Label5.Top += diffDescription + diff2 + diff3
        Label6.Top += diffDescription + diff2 + diff3 + diff5
        Label7.Top += diffDescription + diff2 + diff3 + diff5
        lblMpglib.Top += diffDescription + diff2 + diff3 + diff5 + diff7
        Label10.Top += diffDescription + diff2 + diff3 + diff5 + diff7
        lblTranslation.Top += diffDescription + diff2 + diff3 + diff5 + diff7 + diff10
        Dim diffAll As Integer = diffDescription + diff2 + diff3 + diff5 + diff7 + diff10 + diffTranslation
        cmdDonate.Top += diffAll
        cmdOK.Top += diffAll
        Me.ClientSize = New Size(Me.ClientSize.Width, Me.ClientSize.Height + diffAll)

        If Len(lblTranslation.Text) > 0 Then lblTranslation.Visible = True

        Me.Text = Replace(GetLocalString("frmAbout.LCL_ABOUT_PROGRAM", "About %%programName%%"), "%%programName%%", AppTitle)
        lblVersion.Text = Replace(GetLocalString("frmAbout.LCL_VERSION_NUMBER", "Version %%versionNumber%%"), "%%versionNumber%%", AppVersionText)
        lblTitle.Text = AppTitle

        GetCommandOutput(sBlah, BackEnd & " /v", strAppPath, False, True, False)
        intVer = InStr(LCase(sBlah), "version")
        If intVer > 0 Then
            intVerLen = Len(Mid(sBlah, intVer + 8)) - 2
            If intVerLen > 0 Then
                lblBackEndTitle.Visible = True
                lblBackEndVersion.Text = Replace(GetLocalString("frmAbout.LCL_VERSION_NUMBER", "Version %%versionNumber%%"),
                                                 "%%versionNumber%%", Mid(sBlah, intVer + 8, intVerLen))
                lblBackEndVersion.Visible = True
                ' the program title / version must not cover the back end title / version (opaque labels)
                lblTitle.Width = Math.Max(10, lblBackEndTitle.Left - lblTitle.Left - LogicalToDeviceUnits(4))
                lblVersion.Width = Math.Max(10, lblBackEndVersion.Left - lblVersion.Left - LogicalToDeviceUnits(4))
            End If
        End If
    End Sub

    Private Sub cmdDonate_Click(sender As Object, e As EventArgs) Handles cmdDonate.Click
        Using f As New frmDonate()
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As EventArgs) Handles cmdOK.Click
        Me.Close()
    End Sub

    Private Sub Label1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles Label1.LinkClicked
        HyperJump(Label1.Text)
    End Sub

    Private Sub Label4_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles Label4.LinkClicked
        HyperJump(Label4.Text)
    End Sub

    Private Sub Label6_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles Label6.LinkClicked
        HyperJump("mailto:" & Label6.Text & "?subject=MP3Gain: ")
    End Sub

    Private Sub lblMpglib_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lblMpglib.LinkClicked
        HyperJump(lblMpglib.Text)
    End Sub

End Class
