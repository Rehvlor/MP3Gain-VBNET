<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmMaximizing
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
        Me.Label2 = New System.Windows.Forms.LinkLabel()
        Me.Label5 = New M3Label()
        Me.Label4 = New System.Windows.Forms.LinkLabel()
        Me.OKButton = New M3Button()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(8, 8)
        Me.Label1.Size = New System.Drawing.Size(319, 39)
        Me.Label1.Text = """Maximizing,"" or normalizing the maximum amplitude of sound files, is NOT a good way to make them the same volume. For a technical explanation, go to"
        Me.Label1.Name = "Label1"
        '
        'Label2
        '
        Me.Label2.Location = New System.Drawing.Point(8, 48)
        Me.Label2.Size = New System.Drawing.Size(241, 13)
        Me.Label2.Text = "http://replaygain.hydrogenaudio.org/faq_norm.html"
        Me.Label2.TabStop = True
        Me.Label2.AutoSize = True
        Me.Label2.Name = "Label2"
        '
        'Label5
        '
        Me.Label5.Location = New System.Drawing.Point(8, 72)
        Me.Label5.Size = New System.Drawing.Size(313, 26)
        Me.Label5.Text = "Or go here to download some sound samples that demonstrate that maximizing is not the same as volume normalizing:"
        Me.Label5.Name = "Label5"
        '
        'Label4
        '
        Me.Label4.Location = New System.Drawing.Point(8, 100)
        Me.Label4.Size = New System.Drawing.Size(220, 13)
        Me.Label4.Text = "http://mp3gain.sourceforge.net/faq.php#peak"
        Me.Label4.TabStop = True
        Me.Label4.AutoSize = True
        Me.Label4.Name = "Label4"
        '
        'OKButton
        '
        Me.OKButton.Location = New System.Drawing.Point(128, 128)
        Me.OKButton.Size = New System.Drawing.Size(81, 25)
        Me.OKButton.Text = "&OK"
        Me.OKButton.TabIndex = 0
        Me.OKButton.UseVisualStyleBackColor = True
        Me.OKButton.Name = "OKButton"
        '
        'frmMaximizing
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ControlBox = False
        Me.ClientSize = New System.Drawing.Size(338, 163)
        Me.Text = "Note on Maximizing"
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Label5)
        Me.Controls.Add(Me.Label4)
        Me.Controls.Add(Me.OKButton)
        Me.AcceptButton = Me.OKButton
        Me.CancelButton = Me.OKButton
        Me.Name = "frmMaximizing"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As M3Label
    Friend WithEvents Label2 As System.Windows.Forms.LinkLabel
    Friend WithEvents Label5 As M3Label
    Friend WithEvents Label4 As System.Windows.Forms.LinkLabel
    Friend WithEvents OKButton As M3Button
End Class
