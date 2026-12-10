'
'  frmLayerCheckWarning.vb - VB.NET conversion of frmLayerCheckWarning.frm (MP3GainGUI)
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

Public Class frmLayerCheckWarning

    Private Sub frmLayerCheckWarning_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim ico As Icon = LoadAppIcon()
        If ico IsNot Nothing Then Me.Icon = ico

        fillCaptions(Me)

        Dim diff2 As Integer = FitLabelHeight(Label2)
        Dim diff1 As Integer = FitLabelHeight(Label1)

        Label1.Top += diff2
        chkIGetIt.Top += diff2 + diff1
        OKButton.Top += diff2 + diff1
        Me.ClientSize = New Size(Me.ClientSize.Width, Me.ClientSize.Height + diff2 + diff1)
    End Sub

    Private Sub OKButton_Click(sender As Object, e As EventArgs) Handles OKButton.Click
        frmMain.blnRecklessWarning = Not chkIGetIt.Checked
        Me.Close()
    End Sub

End Class
