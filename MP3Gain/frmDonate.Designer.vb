<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmDonate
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
        Me.lblDonate = New M3Label()
        Me.Label1 = New M3Label()
        Me.lblEMail = New System.Windows.Forms.LinkLabel()
        Me.imgDonate = New System.Windows.Forms.PictureBox()
        Me.Label3 = New M3Label()
        Me.cmdOK = New M3Button()
        CType(Me.imgDonate, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'lblDonate
        '
        Me.lblDonate.Location = New System.Drawing.Point(8, 8)
        Me.lblDonate.Size = New System.Drawing.Size(305, 52)
        Me.lblDonate.Text = "This program is completely freeware. There are no time limits, restrictions, disabled features, or anything like that. I wrote this program just because I wanted to, and if other people find it useful that's fine with me."
        Me.lblDonate.Name = "lblDonate"
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(8, 64)
        Me.Label1.Size = New System.Drawing.Size(305, 52)
        Me.Label1.Text = "BUT, if you feel like contributing something you can either donate money through PayPal (including the option to pay by credit card) by clicking on the ""Donate"" button, or e-mail me at this address to make other arrangements:"
        Me.Label1.Name = "Label1"
        '
        'lblEMail
        '
        Me.lblEMail.Location = New System.Drawing.Point(8, 116)
        Me.lblEMail.Size = New System.Drawing.Size(305, 17)
        Me.lblEMail.Text = "mp3gain@hotmail.com"
        Me.lblEMail.TabStop = True
        Me.lblEMail.Name = "lblEMail"
        '
        'imgDonate
        '
        Me.imgDonate.Location = New System.Drawing.Point(136, 136)
        Me.imgDonate.Size = New System.Drawing.Size(62, 31)
        Me.imgDonate.Cursor = System.Windows.Forms.Cursors.Hand
        Me.imgDonate.TabStop = False
        Me.imgDonate.Name = "imgDonate"
        '
        'Label3
        '
        Me.Label3.Location = New System.Drawing.Point(8, 176)
        Me.Label3.Size = New System.Drawing.Size(313, 39)
        Me.Label3.Text = "Again, let me emphasize that this is COMPLETELY optional. You have full rights to use this program forever whether or not you make a donation."
        Me.Label3.Name = "Label3"
        '
        'cmdOK
        '
        Me.cmdOK.Location = New System.Drawing.Point(136, 224)
        Me.cmdOK.Size = New System.Drawing.Size(65, 25)
        Me.cmdOK.Text = "&OK"
        Me.cmdOK.TabIndex = 0
        Me.cmdOK.UseVisualStyleBackColor = True
        Me.cmdOK.Name = "cmdOK"
        '
        'frmDonate
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ClientSize = New System.Drawing.Size(330, 260)
        Me.Text = "Donations"
        Me.Controls.Add(Me.lblDonate)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.lblEMail)
        Me.Controls.Add(Me.imgDonate)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.cmdOK)
        Me.AcceptButton = Me.cmdOK
        Me.CancelButton = Me.cmdOK
        Me.Name = "frmDonate"
        CType(Me.imgDonate, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents lblDonate As M3Label
    Friend WithEvents Label1 As M3Label
    Friend WithEvents lblEMail As System.Windows.Forms.LinkLabel
    Friend WithEvents imgDonate As System.Windows.Forms.PictureBox
    Friend WithEvents Label3 As M3Label
    Friend WithEvents cmdOK As M3Button
End Class
