'
'  frmDisclaimer.vb - VB.NET conversion of frmDisclaimer.frm (MP3GainGUI)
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

Public Class frmDisclaimer

    Private Sub frmDisclaimer_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim ico As Icon = LoadAppIcon()
        If ico IsNot Nothing Then Me.Icon = ico

        ' the frame caption is bold, its labels are not (VB6 controls did not inherit the font)
        Dim fntRegular As Font = Me.Font
        Frame1.Font = New Font(Me.Font, FontStyle.Bold)
        Label7.Font = fntRegular
        Label8.Font = fntRegular

        fillCaptions(Me)

        Dim diff7 As Integer = FitLabelHeight(Label7)
        Dim diff8 As Integer = FitLabelHeight(Label8)

        Label8.Top += diff7
        Frame1.Height += diff7 + diff8
        cmdOK.Top += diff7 + diff8
        Me.ClientSize = New Size(Me.ClientSize.Width, Me.ClientSize.Height + diff7 + diff8)
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As EventArgs) Handles cmdOK.Click
        Me.Close()
    End Sub

End Class
