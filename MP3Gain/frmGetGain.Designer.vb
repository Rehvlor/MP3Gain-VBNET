<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmGetGain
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
        Me.Label1 = New M3Label()
        Me.Slider1 = New M3TrackBar()
        Me.lblMp3Gain = New M3Label()
        Me.Label2 = New M3Label()
        Me.lbldBGain = New M3Label()
        Me.Label4 = New M3Label()
        Me.chkConstOneChannel = New M3CheckBox()
        Me.Frame1 = New M3GroupBox()
        Me.optLeft = New M3RadioButton()
        Me.optRight = New M3RadioButton()
        Me.cmdOK = New M3Button()
        Me.cmdCancel = New M3Button()
        CType(Me.Slider1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.Frame1.SuspendLayout()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(8, 8)
        Me.Label1.Size = New System.Drawing.Size(233, 30)
        Me.Label1.Text = "Select gain change to apply to all files"
        Me.Label1.TextAlign = System.Drawing.ContentAlignment.TopCenter
        Me.Label1.Name = "Label1"
        '
        'Slider1
        '
        Me.Slider1.Location = New System.Drawing.Point(8, 40)
        Me.Slider1.Size = New System.Drawing.Size(233, 45)
        Me.Slider1.Minimum = -8
        Me.Slider1.Maximum = 8
        Me.Slider1.LargeChange = 4
        Me.Slider1.SmallChange = 1
        Me.Slider1.TickFrequency = 1
        Me.Slider1.TabIndex = 0
        Me.Slider1.TickStyle = System.Windows.Forms.TickStyle.BottomRight
        Me.Slider1.Name = "Slider1"
        '
        'lblMp3Gain
        '
        Me.lblMp3Gain.Location = New System.Drawing.Point(8, 72)
        Me.lblMp3Gain.Size = New System.Drawing.Size(33, 17)
        Me.lblMp3Gain.Text = "0"
        Me.lblMp3Gain.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.lblMp3Gain.Visible = False
        Me.lblMp3Gain.Name = "lblMp3Gain"
        '
        'Label2
        '
        Me.Label2.Location = New System.Drawing.Point(48, 72)
        Me.Label2.Size = New System.Drawing.Size(57, 17)
        Me.Label2.Text = "mp3 gain"
        Me.Label2.Visible = False
        Me.Label2.Name = "Label2"
        '
        'lbldBGain
        '
        Me.lbldBGain.Location = New System.Drawing.Point(104, 88)
        Me.lbldBGain.Size = New System.Drawing.Size(33, 17)
        Me.lbldBGain.Text = "0.0"
        Me.lbldBGain.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.lbldBGain.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.lbldBGain.Name = "lbldBGain"
        '
        'Label4
        '
        Me.Label4.Location = New System.Drawing.Point(144, 89)
        Me.Label4.Size = New System.Drawing.Size(33, 17)
        Me.Label4.Text = "dB"
        Me.Label4.Name = "Label4"
        '
        'chkConstOneChannel
        '
        Me.chkConstOneChannel.Location = New System.Drawing.Point(24, 117)
        Me.chkConstOneChannel.Size = New System.Drawing.Size(190, 22)
        Me.chkConstOneChannel.Text = "Apply to only one channel"
        Me.chkConstOneChannel.TabIndex = 9
        Me.chkConstOneChannel.UseVisualStyleBackColor = True
        Me.chkConstOneChannel.Name = "chkConstOneChannel"
        '
        'Frame1
        '
        Me.Frame1.Controls.Add(Me.optLeft)
        Me.Frame1.Controls.Add(Me.optRight)
        Me.Frame1.Location = New System.Drawing.Point(16, 120)
        Me.Frame1.Size = New System.Drawing.Size(217, 73)
        Me.Frame1.Text = ""
        Me.Frame1.TabIndex = 8
        Me.Frame1.TabStop = False
        Me.Frame1.Name = "Frame1"
        '
        'optLeft
        '
        Me.optLeft.Location = New System.Drawing.Point(16, 32)
        Me.optLeft.Size = New System.Drawing.Size(145, 17)
        Me.optLeft.Text = "Channel 1 (Left)"
        Me.optLeft.TabIndex = 10
        Me.optLeft.UseVisualStyleBackColor = True
        Me.optLeft.Enabled = False
        Me.optLeft.Checked = True
        Me.optLeft.TabStop = True
        Me.optLeft.Name = "optLeft"
        '
        'optRight
        '
        Me.optRight.Location = New System.Drawing.Point(16, 50)
        Me.optRight.Size = New System.Drawing.Size(145, 17)
        Me.optRight.Text = "Channel 2 (Right)"
        Me.optRight.TabIndex = 11
        Me.optRight.UseVisualStyleBackColor = True
        Me.optRight.Enabled = False
        Me.optRight.Name = "optRight"
        '
        'cmdOK
        '
        Me.cmdOK.Location = New System.Drawing.Point(16, 208)
        Me.cmdOK.Size = New System.Drawing.Size(76, 26)
        Me.cmdOK.Text = "&OK"
        Me.cmdOK.TabIndex = 1
        Me.cmdOK.UseVisualStyleBackColor = True
        Me.cmdOK.Name = "cmdOK"
        '
        'cmdCancel
        '
        Me.cmdCancel.Location = New System.Drawing.Point(160, 208)
        Me.cmdCancel.Size = New System.Drawing.Size(76, 26)
        Me.cmdCancel.Text = "&Cancel"
        Me.cmdCancel.TabIndex = 2
        Me.cmdCancel.UseVisualStyleBackColor = True
        Me.cmdCancel.Name = "cmdCancel"
        '
        'frmGetGain
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ClientSize = New System.Drawing.Size(249, 249)
        Me.Text = "Constant Gain Change"
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.Slider1)
        Me.Controls.Add(Me.lblMp3Gain)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.lbldBGain)
        Me.Controls.Add(Me.Label4)
        Me.Controls.Add(Me.chkConstOneChannel)
        Me.Controls.Add(Me.Frame1)
        Me.Controls.Add(Me.cmdOK)
        Me.Controls.Add(Me.cmdCancel)
        Me.AcceptButton = Me.cmdOK
        Me.CancelButton = Me.cmdCancel
        Me.Name = "frmGetGain"
        Me.Frame1.ResumeLayout(False)
        Me.Frame1.PerformLayout()
        CType(Me.Slider1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As M3Label
    Friend WithEvents Slider1 As M3TrackBar
    Friend WithEvents lblMp3Gain As M3Label
    Friend WithEvents Label2 As M3Label
    Friend WithEvents lbldBGain As M3Label
    Friend WithEvents Label4 As M3Label
    Friend WithEvents chkConstOneChannel As M3CheckBox
    Friend WithEvents Frame1 As M3GroupBox
    Friend WithEvents optLeft As M3RadioButton
    Friend WithEvents optRight As M3RadioButton
    Friend WithEvents cmdOK As M3Button
    Friend WithEvents cmdCancel As M3Button
End Class
