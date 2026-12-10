'
'  frmDonate.vb - VB.NET conversion of frmDonate.frm (MP3GainGUI)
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

Public Class frmDonate

    Private Const DonateUrl As String =
        "https://www.paypal.com/xclick/business=mp3gain%40hotmail.com&item_name=MP3+Gain+Donation&no_shipping=1&return=http%3A//mp3gain.sourceforge.net/thanks.php"

    Private Sub frmDonate_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim ico As Icon = LoadAppIcon()
        If ico IsNot Nothing Then Me.Icon = ico

        imgDonate.Image = LoadResImage("donate.gif")
        imgDonate.Tag = DonateUrl

        fillCaptions(Me)

        Dim diffDonate As Integer = FitLabelHeight(lblDonate)
        Dim diff1 As Integer = FitLabelHeight(Label1)
        Dim diff3 As Integer = FitLabelHeight(Label3)

        Label1.Top += diffDonate
        lblEMail.Top += diffDonate + diff1
        imgDonate.Top += diffDonate + diff1
        Label3.Top += diffDonate + diff1
        cmdOK.Top += diffDonate + diff1 + diff3
        Me.ClientSize = New Size(Me.ClientSize.Width, Me.ClientSize.Height + diffDonate + diff1 + diff3)
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As EventArgs) Handles cmdOK.Click
        Me.Close()
    End Sub

    Private Sub imgDonate_Click(sender As Object, e As EventArgs) Handles imgDonate.Click
        HyperJump(CStr(imgDonate.Tag))
    End Sub

    Private Sub lblEMail_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lblEMail.LinkClicked
        HyperJump("mailto:" & lblEMail.Text)
    End Sub

End Class
