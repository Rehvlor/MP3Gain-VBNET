<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmOptions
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
        Me.fraPriority = New M3GroupBox()
        Me.optReal = New M3RadioButton()
        Me.optHigh = New M3RadioButton()
        Me.optNorm = New M3RadioButton()
        Me.optIdle = New M3RadioButton()
        Me.Label1 = New M3Label()
        Me.Frame1 = New M3GroupBox()
        Me.Label3 = New M3Label()
        Me.chkNoTempFiles = New M3CheckBox()
        Me.chkNoShowFileStatus = New M3CheckBox()
        Me.chkMaximizing = New M3CheckBox()
        Me.cmdOK = New M3Button()
        Me.fraPriority.SuspendLayout()
        Me.Frame1.SuspendLayout()
        Me.SuspendLayout()
        '
        'fraPriority
        '
        Me.fraPriority.Controls.Add(Me.optReal)
        Me.fraPriority.Controls.Add(Me.optHigh)
        Me.fraPriority.Controls.Add(Me.optNorm)
        Me.fraPriority.Controls.Add(Me.optIdle)
        Me.fraPriority.Controls.Add(Me.Label1)
        Me.fraPriority.Location = New System.Drawing.Point(12, 12)
        Me.fraPriority.Size = New System.Drawing.Size(185, 177)
        Me.fraPriority.Text = "Thread Priority"
        Me.fraPriority.TabIndex = 0
        Me.fraPriority.TabStop = False
        Me.fraPriority.Name = "fraPriority"
        '
        'optReal
        '
        Me.optReal.Location = New System.Drawing.Point(16, 24)
        Me.optReal.Size = New System.Drawing.Size(137, 17)
        Me.optReal.Text = "Realtime"
        Me.optReal.TabIndex = 1
        Me.optReal.UseVisualStyleBackColor = True
        Me.optReal.Name = "optReal"
        '
        'optHigh
        '
        Me.optHigh.Location = New System.Drawing.Point(16, 48)
        Me.optHigh.Size = New System.Drawing.Size(137, 17)
        Me.optHigh.Text = "High"
        Me.optHigh.TabIndex = 2
        Me.optHigh.UseVisualStyleBackColor = True
        Me.optHigh.Name = "optHigh"
        '
        'optNorm
        '
        Me.optNorm.Location = New System.Drawing.Point(16, 72)
        Me.optNorm.Size = New System.Drawing.Size(137, 17)
        Me.optNorm.Text = "Normal"
        Me.optNorm.TabIndex = 3
        Me.optNorm.UseVisualStyleBackColor = True
        Me.optNorm.Name = "optNorm"
        '
        'optIdle
        '
        Me.optIdle.Location = New System.Drawing.Point(16, 96)
        Me.optIdle.Size = New System.Drawing.Size(137, 17)
        Me.optIdle.Text = "Idle"
        Me.optIdle.TabIndex = 4
        Me.optIdle.UseVisualStyleBackColor = True
        Me.optIdle.Name = "optIdle"
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(16, 120)
        Me.Label1.Size = New System.Drawing.Size(161, 49)
        Me.Label1.Text = "Note: High and Realtime are NOT Recommended"
        Me.Label1.Name = "Label1"
        '
        'Frame1
        '
        Me.Frame1.Controls.Add(Me.Label3)
        Me.Frame1.Controls.Add(Me.chkNoTempFiles)
        Me.Frame1.Controls.Add(Me.chkNoShowFileStatus)
        Me.Frame1.Location = New System.Drawing.Point(220, 12)
        Me.Frame1.Size = New System.Drawing.Size(209, 177)
        Me.Frame1.Text = "Performance"
        Me.Frame1.TabIndex = 10
        Me.Frame1.TabStop = False
        Me.Frame1.Name = "Frame1"
        '
        'Label3
        '
        Me.Label3.Location = New System.Drawing.Point(12, 16)
        Me.Label3.Size = New System.Drawing.Size(189, 73)
        Me.Label3.Text = "Enabling these options MIGHT make mp3gain run SLIGHTLY faster, but they also might make your computer freeze and force you to reboot..."
        Me.Label3.Name = "Label3"
        '
        'chkNoTempFiles
        '
        Me.chkNoTempFiles.Location = New System.Drawing.Point(20, 96)
        Me.chkNoTempFiles.Size = New System.Drawing.Size(169, 29)
        Me.chkNoTempFiles.Text = "Do not use Temp files"
        Me.chkNoTempFiles.TabIndex = 5
        Me.chkNoTempFiles.UseVisualStyleBackColor = True
        Me.chkNoTempFiles.Name = "chkNoTempFiles"
        '
        'chkNoShowFileStatus
        '
        Me.chkNoShowFileStatus.Location = New System.Drawing.Point(20, 128)
        Me.chkNoShowFileStatus.Size = New System.Drawing.Size(169, 33)
        Me.chkNoShowFileStatus.Text = "Do not show file progress"
        Me.chkNoShowFileStatus.TabIndex = 6
        Me.chkNoShowFileStatus.UseVisualStyleBackColor = True
        Me.chkNoShowFileStatus.Name = "chkNoShowFileStatus"
        '
        'chkMaximizing
        '
        Me.chkMaximizing.Location = New System.Drawing.Point(16, 200)
        Me.chkMaximizing.Size = New System.Drawing.Size(329, 17)
        Me.chkMaximizing.Text = "Enable ""Maximizing"" features"
        Me.chkMaximizing.TabIndex = 7
        Me.chkMaximizing.UseVisualStyleBackColor = True
        Me.chkMaximizing.Name = "chkMaximizing"
        '
        'cmdOK
        '
        Me.cmdOK.Location = New System.Drawing.Point(352, 200)
        Me.cmdOK.Size = New System.Drawing.Size(73, 25)
        Me.cmdOK.Text = "&OK"
        Me.cmdOK.TabIndex = 8
        Me.cmdOK.UseVisualStyleBackColor = True
        Me.cmdOK.Name = "cmdOK"
        '
        'frmOptions
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ControlBox = False
        Me.ClientSize = New System.Drawing.Size(444, 240)
        Me.Text = "Advanced Options"
        Me.Controls.Add(Me.fraPriority)
        Me.Controls.Add(Me.Frame1)
        Me.Controls.Add(Me.chkMaximizing)
        Me.Controls.Add(Me.cmdOK)
        Me.AcceptButton = Me.cmdOK
        Me.Name = "frmOptions"
        Me.Frame1.ResumeLayout(False)
        Me.Frame1.PerformLayout()
        Me.fraPriority.ResumeLayout(False)
        Me.fraPriority.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents fraPriority As M3GroupBox
    Friend WithEvents optReal As M3RadioButton
    Friend WithEvents optHigh As M3RadioButton
    Friend WithEvents optNorm As M3RadioButton
    Friend WithEvents optIdle As M3RadioButton
    Friend WithEvents Label1 As M3Label
    Friend WithEvents Frame1 As M3GroupBox
    Friend WithEvents Label3 As M3Label
    Friend WithEvents chkNoTempFiles As M3CheckBox
    Friend WithEvents chkNoShowFileStatus As M3CheckBox
    Friend WithEvents chkMaximizing As M3CheckBox
    Friend WithEvents cmdOK As M3Button
End Class
