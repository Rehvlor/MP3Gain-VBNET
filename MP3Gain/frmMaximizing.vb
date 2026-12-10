'
'  frmMaximizing.vb - VB.NET conversion of frmMaximizing.frm (MP3GainGUI)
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

Public Class frmMaximizing

    Private Sub frmMaximizing_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim intWidth2 As Integer = Label2.Width

        fillCaptions(Me)

        Dim diff1 As Integer = FitLabelHeight(Label1)
        Dim diff5 As Integer = FitLabelHeight(Label5)
        Dim diff2 As Integer = Label2.Width - intWidth2

        Label2.Top += diff1
        Label5.Top += diff1
        Label4.Top += diff1 + diff5
        OKButton.Top += diff1 + diff5
        Me.ClientSize = New Size(Me.ClientSize.Width, Me.ClientSize.Height + diff1 + diff5)

        If diff2 > 0 Then
            Me.ClientSize = New Size(Me.ClientSize.Width + diff2, Me.ClientSize.Height)
        End If
        OKButton.Left = (Me.ClientSize.Width - OKButton.Width) \ 2
    End Sub

    Private Sub OKButton_Click(sender As Object, e As EventArgs) Handles OKButton.Click
        Me.Close()
    End Sub

    Private Sub Label2_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles Label2.LinkClicked
        HyperJump(Label2.Text)
    End Sub

    Private Sub Label4_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles Label4.LinkClicked
        HyperJump(Label4.Text)
    End Sub

End Class
