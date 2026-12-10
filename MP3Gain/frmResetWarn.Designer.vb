<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmResetWarn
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
        Me.chkShowResetWarn = New M3CheckBox()
        Me.cmdYes = New M3Button()
        Me.cmdNo = New M3Button()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(15, 8)
        Me.Label1.Size = New System.Drawing.Size(203, 26)
        Me.Label1.Text = "This will clear all current analysis results. Are you sure?"
        Me.Label1.TextAlign = System.Drawing.ContentAlignment.TopCenter
        Me.Label1.Name = "Label1"
        '
        'chkShowResetWarn
        '
        Me.chkShowResetWarn.Location = New System.Drawing.Point(8, 48)
        Me.chkShowResetWarn.Size = New System.Drawing.Size(217, 17)
        Me.chkShowResetWarn.Text = "Don't ask me again"
        Me.chkShowResetWarn.TabIndex = 3
        Me.chkShowResetWarn.UseVisualStyleBackColor = True
        Me.chkShowResetWarn.Name = "chkShowResetWarn"
        '
        'cmdYes
        '
        Me.cmdYes.Location = New System.Drawing.Point(32, 72)
        Me.cmdYes.Size = New System.Drawing.Size(65, 25)
        Me.cmdYes.Text = "&Yes"
        Me.cmdYes.TabIndex = 1
        Me.cmdYes.UseVisualStyleBackColor = True
        Me.cmdYes.Name = "cmdYes"
        '
        'cmdNo
        '
        Me.cmdNo.Location = New System.Drawing.Point(136, 72)
        Me.cmdNo.Size = New System.Drawing.Size(65, 25)
        Me.cmdNo.Text = "&No"
        Me.cmdNo.TabIndex = 2
        Me.cmdNo.UseVisualStyleBackColor = True
        Me.cmdNo.Name = "cmdNo"
        '
        'frmResetWarn
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ControlBox = False
        Me.ClientSize = New System.Drawing.Size(234, 106)
        Me.Text = "Clear Analysis?"
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.chkShowResetWarn)
        Me.Controls.Add(Me.cmdYes)
        Me.Controls.Add(Me.cmdNo)
        Me.AcceptButton = Me.cmdYes
        Me.CancelButton = Me.cmdNo
        Me.Name = "frmResetWarn"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As M3Label
    Friend WithEvents chkShowResetWarn As M3CheckBox
    Friend WithEvents cmdYes As M3Button
    Friend WithEvents cmdNo As M3Button
End Class
