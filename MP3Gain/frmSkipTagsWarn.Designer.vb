<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmSkipTagsWarn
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
        Me.chkIGetIt = New M3CheckBox()
        Me.OKButton = New M3Button()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(8, 8)
        Me.Label1.Size = New System.Drawing.Size(251, 47)
        Me.Label1.Text = "If ""Ignore Tags"" is turned on, then ""undo"" information will not be stored in the mp3 files. You will NOT be able to automatically undo changes."
        Me.Label1.Name = "Label1"
        '
        'chkIGetIt
        '
        Me.chkIGetIt.Location = New System.Drawing.Point(8, 64)
        Me.chkIGetIt.Size = New System.Drawing.Size(249, 17)
        Me.chkIGetIt.Text = "Don't show this warning again"
        Me.chkIGetIt.TabIndex = 1
        Me.chkIGetIt.UseVisualStyleBackColor = True
        Me.chkIGetIt.Name = "chkIGetIt"
        '
        'OKButton
        '
        Me.OKButton.Location = New System.Drawing.Point(88, 96)
        Me.OKButton.Size = New System.Drawing.Size(81, 25)
        Me.OKButton.Text = "&OK"
        Me.OKButton.TabIndex = 0
        Me.OKButton.UseVisualStyleBackColor = True
        Me.OKButton.Name = "OKButton"
        '
        'frmSkipTagsWarn
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ControlBox = False
        Me.ClientSize = New System.Drawing.Size(267, 130)
        Me.Text = "WARNING!"
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.chkIGetIt)
        Me.Controls.Add(Me.OKButton)
        Me.AcceptButton = Me.OKButton
        Me.Name = "frmSkipTagsWarn"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As M3Label
    Friend WithEvents chkIGetIt As M3CheckBox
    Friend WithEvents OKButton As M3Button
End Class
