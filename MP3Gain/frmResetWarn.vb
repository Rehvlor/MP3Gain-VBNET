'
'  frmResetWarn.vb - VB.NET conversion of frmResetWarn.frm (MP3GainGUI)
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

Public Class frmResetWarn

    Private Sub frmResetWarn_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        fillCaptions(Me)

        Dim diff1 As Integer = FitLabelHeight(Label1)

        chkShowResetWarn.Top += diff1
        cmdYes.Top += diff1
        cmdNo.Top += diff1
        Me.ClientSize = New Size(Me.ClientSize.Width, Me.ClientSize.Height + diff1)
    End Sub

    Private Sub cmdNo_Click(sender As Object, e As EventArgs) Handles cmdNo.Click
        frmMain.blnResetWarn = True
        frmMain.blnResetWarnResult = False
        Me.Close()
    End Sub

    Private Sub cmdYes_Click(sender As Object, e As EventArgs) Handles cmdYes.Click
        frmMain.blnResetWarn = Not chkShowResetWarn.Checked
        frmMain.blnResetWarnResult = True
        Me.Close()
    End Sub

End Class
