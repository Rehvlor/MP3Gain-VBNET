'
'  frmLogs.vb - VB.NET conversion of frmLogs.frm (MP3GainGUI)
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

''' <summary>"Log options". Kept loaded (default instance).</summary>
Public Class frmLogs

    Public Sub New()
        InitializeComponent()

        Dim ico As Icon = LoadAppIcon()
        If ico IsNot Nothing Then Me.Icon = ico

        fillCaptions(Me)

        ToolTip1.SetToolTip(txtChangeLog, GetLocalString("frmLogs.txtChangeLog.ToolTipText", "Gain changes are logged to this file"))
        ToolTip1.SetToolTip(txtErrLog, GetLocalString("frmLogs.txtErrorLog.ToolTipText", "Errors are logged to this file"))
        ToolTip1.SetToolTip(txtAnalysisLog, GetLocalString("frmLogs.txtAnalysisLog.ToolTipText", "Analysis results are logged to this file"))
        ToolTip1.SetToolTip(Label1, GetLocalString("frmLogs.Label1.ToolTipText", "Errors are logged to this file"))
        ToolTip1.SetToolTip(Label2, GetLocalString("frmLogs.Label2.ToolTipText", "Analysis results are logged to this file"))
        ToolTip1.SetToolTip(Label3, GetLocalString("frmLogs.Label3.ToolTipText", "Gain changes are logged to this file"))
    End Sub

    Private Sub cmdBrowseClick(txtCur As TextBox, ctlNext As Control)
        Try
            Dim strCurPath As String
            Dim strCurFile As String

            If Len(txtCur.Text) > 0 AndAlso InStrRev(txtCur.Text, "\") > 0 Then
                strCurPath = Strings.Left(txtCur.Text, InStrRev(txtCur.Text, "\") - 1)
                strCurFile = Mid(txtCur.Text, InStrRev(txtCur.Text, "\") + 1)
            Else
                strCurPath = strAppPath
                strCurFile = ""
            End If

            Using dlg As New OpenFileDialog()
                dlg.Filter = GetLocalString("frmLogs.LCL_LOG_FILES", "Log files") & " (*.log)|*.log|" &
                             GetLocalString("frmLogs.LCL_TEXT_FILES", "Text files") & " (*.txt)|*.txt|" &
                             GetLocalString("frmMain.LCL_OPEN_FILE_FILTER2", "All files") & " (*.*)|*.*"
                dlg.CheckFileExists = False
                dlg.CheckPathExists = True
                If Directory.Exists(strCurPath) Then dlg.InitialDirectory = strCurPath
                dlg.FileName = strCurFile
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso Len(dlg.FileName) > 0 Then
                    txtCur.Text = dlg.FileName
                    ctlNext.Focus()
                End If
            End Using
        Catch
        End Try
    End Sub

    Private Sub cmdBrowseAnalysis_Click(sender As Object, e As EventArgs) Handles cmdBrowseAnalysis.Click
        cmdBrowseClick(txtAnalysisLog, txtChangeLog)
    End Sub

    Private Sub cmdBrowseChange_Click(sender As Object, e As EventArgs) Handles cmdBrowseChange.Click
        cmdBrowseClick(txtChangeLog, cmdOK)
    End Sub

    Private Sub cmdBrowseErr_Click(sender As Object, e As EventArgs) Handles cmdBrowseErr.Click
        cmdBrowseClick(txtErrLog, txtAnalysisLog)
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As EventArgs) Handles cmdCancel.Click
        txtAnalysisLog.Text = frmMain.strAnalysisLog
        txtChangeLog.Text = frmMain.strChangeLog
        txtErrLog.Text = frmMain.strErrLog
        Me.DialogResult = DialogResult.Cancel
    End Sub

    Private Shared Function CheckFile(strFile As String) As Boolean
        Try
            Using sw As StreamWriter = File.AppendText(strFile)
            End Using
            Return True
        Catch
            Return False
        End Try
    End Function

    Private Sub cmdOK_Click(sender As Object, e As EventArgs) Handles cmdOK.Click
        Try
            If chkAnalysisLog.Checked Then
                If Not CheckFile(txtAnalysisLog.Text) Then
                    MsgBox(Replace(GetLocalString("frmLogs.LCL_ANALYSIS_LOG", "Can't open or modify Analysis log file %%filename%%"), "%%filename%%", txtAnalysisLog.Text))
                    Exit Sub
                End If
            End If
            If chkChangeLog.Checked Then
                If Not CheckFile(txtChangeLog.Text) Then
                    MsgBox(Replace(GetLocalString("frmLogs.LCL_CHANGE_LOG", "Can't open or modify Change log file %%filename%%"), "%%filename%%", txtChangeLog.Text))
                    Exit Sub
                End If
            End If
            If chkErrLog.Checked Then
                If Not CheckFile(txtErrLog.Text) Then
                    MsgBox(Replace(GetLocalString("frmLogs.LCL_ERROR_LOG", "Can't open or modify Error log file %%filename%%"), "%%filename%%", txtErrLog.Text))
                    Exit Sub
                End If
            End If

            frmMain.strAnalysisLog = txtAnalysisLog.Text
            frmMain.strChangeLog = txtChangeLog.Text
            frmMain.strErrLog = txtErrLog.Text

            frmMain.blnAnalysisLog = chkAnalysisLog.Checked
            frmMain.blnChangeLog = chkChangeLog.Checked
            frmMain.blnErrLog = chkErrLog.Checked

            Me.DialogResult = DialogResult.OK

        Catch ex As Exception
            HandleError("cmdOK_Click_Error", ex)
        End Try
    End Sub

    ' VB6 Form_Activate: every time the dialog is shown
    Private Sub frmLogs_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Not Me.Visible Then Exit Sub
        Try
            txtAnalysisLog.Text = frmMain.strAnalysisLog
            txtChangeLog.Text = frmMain.strChangeLog
            txtErrLog.Text = frmMain.strErrLog

            chkAnalysisLog.Checked = frmMain.blnAnalysisLog
            chkChangeLog.Checked = frmMain.blnChangeLog
            chkErrLog.Checked = frmMain.blnErrLog
        Catch ex As Exception
            HandleError("Form_Activate_Error", ex)
        End Try
    End Sub

    Private Sub txtAnalysisLog_TextChanged(sender As Object, e As EventArgs) Handles txtAnalysisLog.TextChanged
        chkAnalysisLog.Checked = (txtAnalysisLog.Text <> "")
    End Sub

    Private Sub txtChangeLog_TextChanged(sender As Object, e As EventArgs) Handles txtChangeLog.TextChanged
        chkChangeLog.Checked = (txtChangeLog.Text <> "")
    End Sub

    Private Sub txtErrLog_TextChanged(sender As Object, e As EventArgs) Handles txtErrLog.TextChanged
        chkErrLog.Checked = (txtErrLog.Text <> "")
    End Sub

    Private Sub txtLog_Enter(sender As Object, e As EventArgs) Handles txtAnalysisLog.Enter, txtChangeLog.Enter, txtErrLog.Enter
        DirectCast(sender, TextBox).SelectAll()
    End Sub

    Private Sub txtAnalysisLog_KeyDown(sender As Object, e As KeyEventArgs) Handles txtAnalysisLog.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            txtChangeLog.Focus()
        End If
    End Sub

    Private Sub txtChangeLog_KeyDown(sender As Object, e As KeyEventArgs) Handles txtChangeLog.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            cmdOK.Focus()
        End If
    End Sub

    Private Sub txtErrLog_KeyDown(sender As Object, e As KeyEventArgs) Handles txtErrLog.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            txtAnalysisLog.Focus()
        End If
    End Sub

End Class
