<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLayerCheckWarning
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
        Me.Label2 = New M3Label()
        Me.Label1 = New M3Label()
        Me.chkIGetIt = New M3CheckBox()
        Me.OKButton = New M3Button()
        Me.SuspendLayout()
        '
        'Label2
        '
        Me.Label2.Location = New System.Drawing.Point(8, 8)
        Me.Label2.Size = New System.Drawing.Size(283, 52)
        Me.Label2.Text = "MP3Gain will only work on mp3 files. Occasionally, mp3gain will mis-identify an mp3 file as an mp2 or mp1 file. Enabling this option forces mp3Gain to skip the safety check, allowing you to change the gain on these mis-identified files."
        Me.Label2.Name = "Label2"
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(8, 72)
        Me.Label1.Size = New System.Drawing.Size(281, 39)
        Me.Label1.Text = "But if you have any mp2 or mp1 files that are mis-named as mp3 files, then enabling this option will also allow you to corrupt the data in those mis-named files"
        Me.Label1.Name = "Label1"
        '
        'chkIGetIt
        '
        Me.chkIGetIt.Location = New System.Drawing.Point(8, 120)
        Me.chkIGetIt.Size = New System.Drawing.Size(289, 17)
        Me.chkIGetIt.Text = "Don't show this warning again"
        Me.chkIGetIt.TabIndex = 1
        Me.chkIGetIt.UseVisualStyleBackColor = True
        Me.chkIGetIt.Name = "chkIGetIt"
        '
        'OKButton
        '
        Me.OKButton.Location = New System.Drawing.Point(112, 144)
        Me.OKButton.Size = New System.Drawing.Size(81, 25)
        Me.OKButton.Text = "&OK"
        Me.OKButton.TabIndex = 0
        Me.OKButton.UseVisualStyleBackColor = True
        Me.OKButton.Name = "OKButton"
        '
        'frmLayerCheckWarning
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ClientSize = New System.Drawing.Size(302, 179)
        Me.Text = "WARNING!"
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.chkIGetIt)
        Me.Controls.Add(Me.OKButton)
        Me.AcceptButton = Me.OKButton
        Me.Name = "frmLayerCheckWarning"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label2 As M3Label
    Friend WithEvents Label1 As M3Label
    Friend WithEvents chkIGetIt As M3CheckBox
    Friend WithEvents OKButton As M3Button
End Class
