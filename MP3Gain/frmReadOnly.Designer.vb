<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmReadOnly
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
        Me.lblTitle = New M3Label()
        Me.lblFile = New M3Label()
        Me.Label1 = New M3Label()
        Me.cmdYes = New M3Button()
        Me.cmdYesAll = New M3Button()
        Me.cmdNo = New M3Button()
        Me.cmdNoAll = New M3Button()
        Me.cmdCancel = New M3Button()
        Me.SuspendLayout()
        '
        'lblTitle
        '
        Me.lblTitle.Location = New System.Drawing.Point(16, 16)
        Me.lblTitle.Size = New System.Drawing.Size(457, 17)
        Me.lblTitle.Text = "Warning- Read-only file will not be able to be modified:"
        Me.lblTitle.TextAlign = System.Drawing.ContentAlignment.TopCenter
        Me.lblTitle.Name = "lblTitle"
        '
        'lblFile
        '
        Me.lblFile.Location = New System.Drawing.Point(16, 32)
        Me.lblFile.Size = New System.Drawing.Size(457, 17)
        Me.lblFile.Text = ""
        Me.lblFile.TextAlign = System.Drawing.ContentAlignment.TopCenter
        Me.lblFile.AutoEllipsis = True
        Me.lblFile.Name = "lblFile"
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(16, 48)
        Me.Label1.Size = New System.Drawing.Size(457, 17)
        Me.Label1.Text = "Add file to list anyway?"
        Me.Label1.TextAlign = System.Drawing.ContentAlignment.TopCenter
        Me.Label1.Name = "Label1"
        '
        'cmdYes
        '
        Me.cmdYes.Location = New System.Drawing.Point(8, 80)
        Me.cmdYes.Size = New System.Drawing.Size(81, 33)
        Me.cmdYes.Text = "&Yes"
        Me.cmdYes.TabIndex = 0
        Me.cmdYes.UseVisualStyleBackColor = True
        Me.cmdYes.Name = "cmdYes"
        '
        'cmdYesAll
        '
        Me.cmdYesAll.Location = New System.Drawing.Point(104, 80)
        Me.cmdYesAll.Size = New System.Drawing.Size(81, 33)
        Me.cmdYesAll.Text = "Yes to &All"
        Me.cmdYesAll.TabIndex = 1
        Me.cmdYesAll.UseVisualStyleBackColor = True
        Me.cmdYesAll.Name = "cmdYesAll"
        '
        'cmdNo
        '
        Me.cmdNo.Location = New System.Drawing.Point(200, 80)
        Me.cmdNo.Size = New System.Drawing.Size(81, 33)
        Me.cmdNo.Text = "&No"
        Me.cmdNo.TabIndex = 2
        Me.cmdNo.UseVisualStyleBackColor = True
        Me.cmdNo.Name = "cmdNo"
        '
        'cmdNoAll
        '
        Me.cmdNoAll.Location = New System.Drawing.Point(296, 80)
        Me.cmdNoAll.Size = New System.Drawing.Size(81, 33)
        Me.cmdNoAll.Text = "N&o to All"
        Me.cmdNoAll.TabIndex = 3
        Me.cmdNoAll.UseVisualStyleBackColor = True
        Me.cmdNoAll.Name = "cmdNoAll"
        '
        'cmdCancel
        '
        Me.cmdCancel.Location = New System.Drawing.Point(392, 80)
        Me.cmdCancel.Size = New System.Drawing.Size(81, 33)
        Me.cmdCancel.Text = "Cancel"
        Me.cmdCancel.TabIndex = 4
        Me.cmdCancel.UseVisualStyleBackColor = True
        Me.cmdCancel.Name = "CancelButton"
        '
        'frmReadOnly
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ControlBox = False
        Me.ClientSize = New System.Drawing.Size(484, 127)
        Me.Text = "Read-only file"
        Me.Controls.Add(Me.lblTitle)
        Me.Controls.Add(Me.lblFile)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.cmdYes)
        Me.Controls.Add(Me.cmdYesAll)
        Me.Controls.Add(Me.cmdNo)
        Me.Controls.Add(Me.cmdNoAll)
        Me.Controls.Add(Me.cmdCancel)
        Me.AcceptButton = Me.cmdYes
        Me.CancelButton = Me.cmdCancel
        Me.Name = "frmReadOnly"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents lblTitle As M3Label
    Friend WithEvents lblFile As M3Label
    Friend WithEvents Label1 As M3Label
    Friend WithEvents cmdYes As M3Button
    Friend WithEvents cmdYesAll As M3Button
    Friend WithEvents cmdNo As M3Button
    Friend WithEvents cmdNoAll As M3Button
    Friend WithEvents cmdCancel As M3Button
End Class
