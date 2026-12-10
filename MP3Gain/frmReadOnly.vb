'
'  frmReadOnly.vb - VB.NET conversion of frmReadOnly.frm (MP3GainGUI)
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

''' <summary>
''' "Yes / Yes to All / No / No to All / Cancel" question about one file.
''' Kept loaded (default instance) like in VB6; the answer is in intResponse:
''' 0 = Yes, 1 = Yes to All, 2 = No, 3 = No to All, 4 = Cancel.
''' </summary>
Public Class frmReadOnly

    Public intResponse As Integer

    Public Sub New()
        InitializeComponent()
        fillCaptions(Me)
    End Sub

    Private Sub Answer(intValue As Integer)
        intResponse = intValue
        Me.DialogResult = DialogResult.OK
    End Sub

    Private Sub cmdYes_Click(sender As Object, e As EventArgs) Handles cmdYes.Click
        Answer(0)
    End Sub

    Private Sub cmdYesAll_Click(sender As Object, e As EventArgs) Handles cmdYesAll.Click
        Answer(1)
    End Sub

    Private Sub cmdNo_Click(sender As Object, e As EventArgs) Handles cmdNo.Click
        Answer(2)
    End Sub

    Private Sub cmdNoAll_Click(sender As Object, e As EventArgs) Handles cmdNoAll.Click
        Answer(3)
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As EventArgs) Handles cmdCancel.Click
        Answer(4)
    End Sub

    Private Sub frmReadOnly_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        ' anything but a button (e.g. Alt+F4) counts as Cancel
        If Me.Visible Then intResponse = 4
    End Sub

End Class
