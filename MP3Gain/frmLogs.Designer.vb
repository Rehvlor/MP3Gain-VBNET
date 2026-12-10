<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLogs
    Inherits M3Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Me.ToolTip1 = New System.Windows.Forms.ToolTip(Me.components)
        Me.chkErrLog = New M3CheckBox()
        Me.Label1 = New M3Label()
        Me.txtErrLog = New M3TextBox()
        Me.cmdBrowseErr = New M3Button()
        Me.chkAnalysisLog = New M3CheckBox()
        Me.Label2 = New M3Label()
        Me.txtAnalysisLog = New M3TextBox()
        Me.cmdBrowseAnalysis = New M3Button()
        Me.chkChangeLog = New M3CheckBox()
        Me.Label3 = New M3Label()
        Me.txtChangeLog = New M3TextBox()
        Me.cmdBrowseChange = New M3Button()
        Me.cmdOK = New M3Button()
        Me.cmdCancel = New M3Button()
        Me.SuspendLayout()
        '
        'ToolTip1
        '
        '
        'chkErrLog
        '
        Me.chkErrLog.Location = New System.Drawing.Point(8, 8)
        Me.chkErrLog.Size = New System.Drawing.Size(97, 17)
        Me.chkErrLog.Text = "Error Log"
        Me.chkErrLog.TabIndex = 0
        Me.chkErrLog.UseVisualStyleBackColor = True
        Me.chkErrLog.Visible = False
        Me.chkErrLog.Name = "chkErrLog"
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(0, 24)
        Me.Label1.Size = New System.Drawing.Size(105, 19)
        Me.Label1.Text = "Error Log"
        Me.Label1.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.Label1.Name = "Label1"
        '
        'txtErrLog
        '
        Me.txtErrLog.Location = New System.Drawing.Point(112, 24)
        Me.txtErrLog.Size = New System.Drawing.Size(305, 19)
        Me.txtErrLog.TabIndex = 1
        Me.txtErrLog.Name = "txtErrLog"
        '
        'cmdBrowseErr
        '
        Me.cmdBrowseErr.Location = New System.Drawing.Point(424, 21)
        Me.cmdBrowseErr.Size = New System.Drawing.Size(25, 25)
        Me.cmdBrowseErr.Text = "..."
        Me.cmdBrowseErr.TabIndex = 2
        Me.cmdBrowseErr.UseVisualStyleBackColor = True
        Me.cmdBrowseErr.Name = "cmdBrowseErr"
        '
        'chkAnalysisLog
        '
        Me.chkAnalysisLog.Location = New System.Drawing.Point(0, 48)
        Me.chkAnalysisLog.Size = New System.Drawing.Size(97, 17)
        Me.chkAnalysisLog.Text = "Analysis Log"
        Me.chkAnalysisLog.TabIndex = 9
        Me.chkAnalysisLog.UseVisualStyleBackColor = True
        Me.chkAnalysisLog.Visible = False
        Me.chkAnalysisLog.Name = "chkAnalysisLog"
        '
        'Label2
        '
        Me.Label2.Location = New System.Drawing.Point(0, 64)
        Me.Label2.Size = New System.Drawing.Size(105, 19)
        Me.Label2.Text = "Analysis Log"
        Me.Label2.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.Label2.Name = "Label2"
        '
        'txtAnalysisLog
        '
        Me.txtAnalysisLog.Location = New System.Drawing.Point(112, 64)
        Me.txtAnalysisLog.Size = New System.Drawing.Size(305, 19)
        Me.txtAnalysisLog.TabIndex = 3
        Me.txtAnalysisLog.Name = "txtAnalysisLog"
        '
        'cmdBrowseAnalysis
        '
        Me.cmdBrowseAnalysis.Location = New System.Drawing.Point(424, 61)
        Me.cmdBrowseAnalysis.Size = New System.Drawing.Size(25, 25)
        Me.cmdBrowseAnalysis.Text = "..."
        Me.cmdBrowseAnalysis.TabIndex = 4
        Me.cmdBrowseAnalysis.UseVisualStyleBackColor = True
        Me.cmdBrowseAnalysis.Name = "cmdBrowseAnalysis"
        '
        'chkChangeLog
        '
        Me.chkChangeLog.Location = New System.Drawing.Point(0, 88)
        Me.chkChangeLog.Size = New System.Drawing.Size(89, 17)
        Me.chkChangeLog.Text = "Change Log"
        Me.chkChangeLog.TabIndex = 10
        Me.chkChangeLog.UseVisualStyleBackColor = True
        Me.chkChangeLog.Visible = False
        Me.chkChangeLog.Name = "chkChangeLog"
        '
        'Label3
        '
        Me.Label3.Location = New System.Drawing.Point(0, 104)
        Me.Label3.Size = New System.Drawing.Size(105, 19)
        Me.Label3.Text = "Change Log"
        Me.Label3.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.Label3.Name = "Label3"
        '
        'txtChangeLog
        '
        Me.txtChangeLog.Location = New System.Drawing.Point(112, 104)
        Me.txtChangeLog.Size = New System.Drawing.Size(305, 19)
        Me.txtChangeLog.TabIndex = 5
        Me.txtChangeLog.Name = "txtChangeLog"
        '
        'cmdBrowseChange
        '
        Me.cmdBrowseChange.Location = New System.Drawing.Point(424, 101)
        Me.cmdBrowseChange.Size = New System.Drawing.Size(25, 25)
        Me.cmdBrowseChange.Text = "..."
        Me.cmdBrowseChange.TabIndex = 6
        Me.cmdBrowseChange.UseVisualStyleBackColor = True
        Me.cmdBrowseChange.Name = "cmdBrowseChange"
        '
        'cmdOK
        '
        Me.cmdOK.Location = New System.Drawing.Point(272, 152)
        Me.cmdOK.Size = New System.Drawing.Size(81, 25)
        Me.cmdOK.Text = "&OK"
        Me.cmdOK.TabIndex = 7
        Me.cmdOK.UseVisualStyleBackColor = True
        Me.cmdOK.Name = "cmdOK"
        '
        'cmdCancel
        '
        Me.cmdCancel.Location = New System.Drawing.Point(368, 152)
        Me.cmdCancel.Size = New System.Drawing.Size(81, 25)
        Me.cmdCancel.Text = "&Cancel"
        Me.cmdCancel.TabIndex = 8
        Me.cmdCancel.UseVisualStyleBackColor = True
        Me.cmdCancel.Name = "cmdCancel"
        '
        'frmLogs
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ClientSize = New System.Drawing.Size(462, 194)
        Me.Text = "Log options"
        Me.Controls.Add(Me.chkErrLog)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.txtErrLog)
        Me.Controls.Add(Me.cmdBrowseErr)
        Me.Controls.Add(Me.chkAnalysisLog)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.txtAnalysisLog)
        Me.Controls.Add(Me.cmdBrowseAnalysis)
        Me.Controls.Add(Me.chkChangeLog)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.txtChangeLog)
        Me.Controls.Add(Me.cmdBrowseChange)
        Me.Controls.Add(Me.cmdOK)
        Me.Controls.Add(Me.cmdCancel)
        Me.CancelButton = Me.cmdCancel
        Me.Name = "frmLogs"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents ToolTip1 As System.Windows.Forms.ToolTip
    Friend WithEvents chkErrLog As M3CheckBox
    Friend WithEvents Label1 As M3Label
    Friend WithEvents txtErrLog As M3TextBox
    Friend WithEvents cmdBrowseErr As M3Button
    Friend WithEvents chkAnalysisLog As M3CheckBox
    Friend WithEvents Label2 As M3Label
    Friend WithEvents txtAnalysisLog As M3TextBox
    Friend WithEvents cmdBrowseAnalysis As M3Button
    Friend WithEvents chkChangeLog As M3CheckBox
    Friend WithEvents Label3 As M3Label
    Friend WithEvents txtChangeLog As M3TextBox
    Friend WithEvents cmdBrowseChange As M3Button
    Friend WithEvents cmdOK As M3Button
    Friend WithEvents cmdCancel As M3Button
End Class
