<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmAbout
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
        Me.picIcon = New System.Windows.Forms.PictureBox()
        Me.lblTitle = New M3Label()
        Me.lblVersion = New M3Label()
        Me.lblBackEndTitle = New M3Label()
        Me.lblBackEndVersion = New M3Label()
        Me.lblDescription = New M3Label()
        Me.Label2 = New M3Label()
        Me.Label1 = New System.Windows.Forms.LinkLabel()
        Me.Label3 = New M3Label()
        Me.Label4 = New System.Windows.Forms.LinkLabel()
        Me.Label5 = New M3Label()
        Me.Label6 = New System.Windows.Forms.LinkLabel()
        Me.Label7 = New M3Label()
        Me.lblMpglib = New System.Windows.Forms.LinkLabel()
        Me.Label10 = New M3Label()
        Me.lblTranslation = New M3Label()
        Me.cmdDonate = New M3Button()
        Me.cmdOK = New M3Button()
        CType(Me.picIcon, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'picIcon
        '
        Me.picIcon.Location = New System.Drawing.Point(16, 16)
        Me.picIcon.Size = New System.Drawing.Size(34, 34)
        Me.picIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage
        Me.picIcon.TabStop = False
        Me.picIcon.Name = "picIcon"
        '
        'lblTitle
        '
        Me.lblTitle.Location = New System.Drawing.Point(72, 16)
        Me.lblTitle.Size = New System.Drawing.Size(259, 17)
        Me.lblTitle.Text = "Application Title"
        Me.lblTitle.Name = "lblTitle"
        '
        'lblVersion
        '
        Me.lblVersion.Location = New System.Drawing.Point(72, 32)
        Me.lblVersion.Size = New System.Drawing.Size(259, 17)
        Me.lblVersion.Text = "Version"
        Me.lblVersion.Name = "lblVersion"
        '
        'lblBackEndTitle
        '
        Me.lblBackEndTitle.Location = New System.Drawing.Point(216, 16)
        Me.lblBackEndTitle.Size = New System.Drawing.Size(169, 17)
        Me.lblBackEndTitle.Text = "Back end (mp3gain.exe)"
        Me.lblBackEndTitle.Visible = False
        Me.lblBackEndTitle.Name = "lblBackEndTitle"
        '
        'lblBackEndVersion
        '
        Me.lblBackEndVersion.Location = New System.Drawing.Point(216, 32)
        Me.lblBackEndVersion.Size = New System.Drawing.Size(145, 17)
        Me.lblBackEndVersion.Text = "Version 1.00"
        Me.lblBackEndVersion.Visible = False
        Me.lblBackEndVersion.Name = "lblBackEndVersion"
        '
        'lblDescription
        '
        Me.lblDescription.Location = New System.Drawing.Point(72, 56)
        Me.lblDescription.Size = New System.Drawing.Size(307, 13)
        Me.lblDescription.Text = "Performs ReplayGain analysis of MP3 files."
        Me.lblDescription.Name = "lblDescription"
        '
        'Label2
        '
        Me.Label2.Location = New System.Drawing.Point(72, 72)
        Me.Label2.Size = New System.Drawing.Size(305, 13)
        Me.Label2.Text = "For more information about ReplayGain, go to"
        Me.Label2.Name = "Label2"
        '
        'Label1
        '
        Me.Label1.Location = New System.Drawing.Point(72, 88)
        Me.Label1.Size = New System.Drawing.Size(305, 17)
        Me.Label1.Text = "http://replaygain.hydrogenaudio.org"
        Me.Label1.TabStop = True
        Me.Label1.Name = "Label1"
        '
        'Label3
        '
        Me.Label3.Location = New System.Drawing.Point(72, 116)
        Me.Label3.Size = New System.Drawing.Size(305, 13)
        Me.Label3.Text = "Latest version of MP3Gain at"
        Me.Label3.Name = "Label3"
        '
        'Label4
        '
        Me.Label4.Location = New System.Drawing.Point(72, 132)
        Me.Label4.Size = New System.Drawing.Size(305, 17)
        Me.Label4.Text = "http://mp3gain.sourceforge.net"
        Me.Label4.TabStop = True
        Me.Label4.Name = "Label4"
        '
        'Label5
        '
        Me.Label5.Location = New System.Drawing.Point(72, 156)
        Me.Label5.Size = New System.Drawing.Size(305, 13)
        Me.Label5.Text = "Contact the author, Glen Sawyer, at"
        Me.Label5.Name = "Label5"
        '
        'Label6
        '
        Me.Label6.Location = New System.Drawing.Point(72, 172)
        Me.Label6.Size = New System.Drawing.Size(305, 17)
        Me.Label6.Text = "mp3gain@hotmail.com"
        Me.Label6.TabStop = True
        Me.Label6.Name = "Label6"
        '
        'Label7
        '
        Me.Label7.Location = New System.Drawing.Point(72, 196)
        Me.Label7.Size = New System.Drawing.Size(305, 26)
        Me.Label7.Text = "The back end makes use of a modified version of mpglib. The original version of mpglib can be found at"
        Me.Label7.Name = "Label7"
        '
        'lblMpglib
        '
        Me.lblMpglib.Location = New System.Drawing.Point(72, 224)
        Me.lblMpglib.Size = New System.Drawing.Size(309, 17)
        Me.lblMpglib.Text = "http://www.mpg123.de"
        Me.lblMpglib.TabStop = True
        Me.lblMpglib.Name = "lblMpglib"
        '
        'Label10
        '
        Me.Label10.Location = New System.Drawing.Point(72, 248)
        Me.Label10.Size = New System.Drawing.Size(305, 39)
        Me.Label10.Text = "Thanks to Marc Heubeck for making the control buttons look nicer, and to Bill MacEachern for making the Help file more professional."
        Me.Label10.Name = "Label10"
        '
        'lblTranslation
        '
        Me.lblTranslation.Location = New System.Drawing.Point(72, 304)
        Me.lblTranslation.Size = New System.Drawing.Size(297, 1)
        Me.lblTranslation.Text = ""
        Me.lblTranslation.Visible = False
        Me.lblTranslation.Name = "lblTranslation"
        '
        'cmdDonate
        '
        Me.cmdDonate.Location = New System.Drawing.Point(32, 320)
        Me.cmdDonate.Size = New System.Drawing.Size(177, 65)
        Me.cmdDonate.Text = "I love this program so much, I'd like to know how to send a donation to the author!"
        Me.cmdDonate.TabIndex = 12
        Me.cmdDonate.UseVisualStyleBackColor = True
        Me.cmdDonate.Name = "cmdDonate"
        '
        'cmdOK
        '
        Me.cmdOK.Location = New System.Drawing.Point(280, 344)
        Me.cmdOK.Size = New System.Drawing.Size(84, 23)
        Me.cmdOK.Text = "&OK"
        Me.cmdOK.TabIndex = 0
        Me.cmdOK.UseVisualStyleBackColor = True
        Me.cmdOK.Name = "cmdOK"
        '
        'frmAbout
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.ClientSize = New System.Drawing.Size(396, 399)
        Me.Text = "About MyApp"
        Me.Controls.Add(Me.picIcon)
        Me.Controls.Add(Me.lblTitle)
        Me.Controls.Add(Me.lblVersion)
        Me.Controls.Add(Me.lblBackEndTitle)
        Me.Controls.Add(Me.lblBackEndVersion)
        Me.Controls.Add(Me.lblDescription)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.Label4)
        Me.Controls.Add(Me.Label5)
        Me.Controls.Add(Me.Label6)
        Me.Controls.Add(Me.Label7)
        Me.Controls.Add(Me.lblMpglib)
        Me.Controls.Add(Me.Label10)
        Me.Controls.Add(Me.lblTranslation)
        Me.Controls.Add(Me.cmdDonate)
        Me.Controls.Add(Me.cmdOK)
        Me.AcceptButton = Me.cmdOK
        Me.CancelButton = Me.cmdOK
        Me.Name = "frmAbout"
        CType(Me.picIcon, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents picIcon As System.Windows.Forms.PictureBox
    Friend WithEvents lblTitle As M3Label
    Friend WithEvents lblVersion As M3Label
    Friend WithEvents lblBackEndTitle As M3Label
    Friend WithEvents lblBackEndVersion As M3Label
    Friend WithEvents lblDescription As M3Label
    Friend WithEvents Label2 As M3Label
    Friend WithEvents Label1 As System.Windows.Forms.LinkLabel
    Friend WithEvents Label3 As M3Label
    Friend WithEvents Label4 As System.Windows.Forms.LinkLabel
    Friend WithEvents Label5 As M3Label
    Friend WithEvents Label6 As System.Windows.Forms.LinkLabel
    Friend WithEvents Label7 As M3Label
    Friend WithEvents lblMpglib As System.Windows.Forms.LinkLabel
    Friend WithEvents Label10 As M3Label
    Friend WithEvents lblTranslation As M3Label
    Friend WithEvents cmdDonate As M3Button
    Friend WithEvents cmdOK As M3Button
End Class
