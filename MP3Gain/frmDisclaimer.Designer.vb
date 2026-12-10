<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmDisclaimer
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
        Me.Frame1 = New M3GroupBox()
        Me.Label7 = New M3Label()
        Me.Label8 = New M3Label()
        Me.cmdOK = New M3Button()
        Me.Frame1.SuspendLayout()
        Me.SuspendLayout()
        '
        'Frame1
        '
        Me.Frame1.Controls.Add(Me.Label7)
        Me.Frame1.Controls.Add(Me.Label8)
        Me.Frame1.Location = New System.Drawing.Point(16, 16)
        Me.Frame1.Size = New System.Drawing.Size(345, 137)
        Me.Frame1.Text = "DISCLAIMER"
        Me.Frame1.TabIndex = 1
        Me.Frame1.TabStop = False
        Me.Frame1.Name = "Frame1"
        '
        'Label7
        '
        Me.Label7.Location = New System.Drawing.Point(16, 16)
        Me.Label7.Size = New System.Drawing.Size(313, 52)
        Me.Label7.Text = "This software and all the accompanying files are provided ""as is"" and without any warranties expressed or implied including but not limited to implied warranties of merchantability and fitness for a particular purpose."
        Me.Label7.Name = "Label7"
        '
        'Label8
        '
        Me.Label8.Location = New System.Drawing.Point(16, 72)
        Me.Label8.Size = New System.Drawing.Size(321, 52)
        Me.Label8.Text = "In no event will the author be liable for any damages whatsoever (including without limitation, damages for loss of business profits, business interruption, loss of business information, or any other pecuniary loss) arising out of the use or inability to use this product."
        Me.Label8.Name = "Label8"
        '
        'cmdOK
        '
        Me.cmdOK.Location = New System.Drawing.Point(144, 160)
        Me.cmdOK.Size = New System.Drawing.Size(81, 25)
        Me.cmdOK.Text = "&OK"
        Me.cmdOK.TabIndex = 0
        Me.cmdOK.UseVisualStyleBackColor = True
        Me.cmdOK.Name = "cmdOK"
        '
        'frmDisclaimer
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ClientSize = New System.Drawing.Size(376, 195)
        Me.Text = "DISCLAIMER"
        Me.Controls.Add(Me.Frame1)
        Me.Controls.Add(Me.cmdOK)
        Me.AcceptButton = Me.cmdOK
        Me.CancelButton = Me.cmdOK
        Me.Name = "frmDisclaimer"
        Me.Frame1.ResumeLayout(False)
        Me.Frame1.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Frame1 As M3GroupBox
    Friend WithEvents Label7 As M3Label
    Friend WithEvents Label8 As M3Label
    Friend WithEvents cmdOK As M3Button
End Class
