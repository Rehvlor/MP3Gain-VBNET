'
'  frmGetGain.vb - VB.NET conversion of frmGetGain.frm (MP3GainGUI)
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

''' <summary>Asks for the "Constant Gain" change. Kept loaded (default instance).</summary>
Public Class frmGetGain

    Public blnGotGain As Boolean
    Public intGainChange As Integer

    Public Sub New()
        InitializeComponent()

        Dim ico As Icon = LoadAppIcon()
        If ico IsNot Nothing Then Me.Icon = ico

        fillCaptions(Me)
        chkConstOneChannel.BringToFront()
        intGainChange = 0
    End Sub

    Private Shared Function GainText(intMp3Gain As Integer) As String
        Return Format(CDbl(intMp3Gain) * 5.0 * Math.Log(2.0) / Math.Log(10.0), "0.0")
    End Function

    ' VB6 Form_Activate: every time the dialog is shown
    Private Sub frmGetGain_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Not Me.Visible Then Exit Sub
        blnGotGain = False
        Slider1.Value = Math.Max(Slider1.Minimum, Math.Min(Slider1.Maximum, intGainChange))
        lblMp3Gain.Text = CStr(Slider1.Value)
        lbldBGain.Text = GainText(Slider1.Value)
    End Sub

    Private Sub Slider1_ValueChanged(sender As Object, e As EventArgs) Handles Slider1.ValueChanged
        lblMp3Gain.Text = CStr(Slider1.Value)
        lbldBGain.Text = GainText(Slider1.Value)
    End Sub

    Private Sub chkConstOneChannel_CheckedChanged(sender As Object, e As EventArgs) Handles chkConstOneChannel.CheckedChanged
        If chkConstOneChannel.Checked Then
            If frmMain.blnStereoWarning Then
                Using f As New frmStereoWarning()
                    f.ShowDialog(Me)
                End Using
            End If
            optLeft.Enabled = True
            optRight.Enabled = True
        Else
            optLeft.Enabled = False
            optRight.Enabled = False
        End If
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As EventArgs) Handles cmdCancel.Click
        blnGotGain = False
        Me.DialogResult = DialogResult.Cancel
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As EventArgs) Handles cmdOK.Click
        If IsNumeric(lblMp3Gain.Text) Then
            intGainChange = CInt(lblMp3Gain.Text)
            blnGotGain = True
        Else
            blnGotGain = False
        End If
        Me.DialogResult = DialogResult.OK
    End Sub

End Class
