'
'  frmOptions.vb - VB.NET conversion of frmOptions.frm (MP3GainGUI)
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

''' <summary>"Advanced Options". Kept loaded (default instance).</summary>
Public Class frmOptions

    Private blnActivating As Boolean

    Public Sub New()
        InitializeComponent()
        fillCaptions(Me)
    End Sub

    ' VB6 Form_Activate: every time the dialog is shown
    Private Sub frmOptions_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Not Me.Visible Then Exit Sub

        blnActivating = True
        Try
            Select Case lngThreadPriority
                Case IDLE_PRIORITY_CLASS
                    optIdle.Checked = True
                    Me.ActiveControl = optIdle
                Case HIGH_PRIORITY_CLASS
                    optHigh.Checked = True
                    Me.ActiveControl = optHigh
                Case NORMAL_PRIORITY_CLASS
                    optNorm.Checked = True
                    Me.ActiveControl = optNorm
                Case REALTIME_PRIORITY_CLASS
                    optReal.Checked = True
                    Me.ActiveControl = optReal
            End Select

            chkMaximizing.Checked = frmMain.MaximizingFeatures
            chkNoTempFiles.Checked = Not frmMain.blnUseTempFiles
            chkNoShowFileStatus.Checked = Not frmMain.blnShowFileStatus
        Finally
            blnActivating = False
        End Try
    End Sub

    Private Sub chkMaximizing_CheckedChanged(sender As Object, e As EventArgs) Handles chkMaximizing.CheckedChanged
        If blnActivating Then Exit Sub

        If chkMaximizing.Checked Then
            Using f As New frmMaximizing()
                f.ShowDialog(Me)
            End Using
            frmMain.SetMaximizingFeatures(True)
        Else
            frmMain.SetMaximizingFeatures(False)
        End If
        frmMain.ResetColumnWidths()
    End Sub

    Private Sub chkNoShowFileStatus_CheckedChanged(sender As Object, e As EventArgs) Handles chkNoShowFileStatus.CheckedChanged
        If blnActivating Then Exit Sub
        frmMain.SetShowFileStatus(Not chkNoShowFileStatus.Checked)
    End Sub

    Private Sub chkNoTempFiles_CheckedChanged(sender As Object, e As EventArgs) Handles chkNoTempFiles.CheckedChanged
        If blnActivating Then Exit Sub
        frmMain.blnUseTempFiles = Not chkNoTempFiles.Checked
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As EventArgs) Handles cmdOK.Click
        Me.DialogResult = DialogResult.OK
    End Sub

    Private Sub optHigh_CheckedChanged(sender As Object, e As EventArgs) Handles optHigh.CheckedChanged
        If optHigh.Checked Then lngThreadPriority = HIGH_PRIORITY_CLASS
    End Sub

    Private Sub optIdle_CheckedChanged(sender As Object, e As EventArgs) Handles optIdle.CheckedChanged
        If optIdle.Checked Then lngThreadPriority = IDLE_PRIORITY_CLASS
    End Sub

    Private Sub optNorm_CheckedChanged(sender As Object, e As EventArgs) Handles optNorm.CheckedChanged
        If optNorm.Checked Then lngThreadPriority = NORMAL_PRIORITY_CLASS
    End Sub

    Private Sub optReal_CheckedChanged(sender As Object, e As EventArgs) Handles optReal.CheckedChanged
        If optReal.Checked Then lngThreadPriority = REALTIME_PRIORITY_CLASS
    End Sub

End Class
