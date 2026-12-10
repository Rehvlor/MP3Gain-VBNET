'
'  Mp3ListItem.vb - one row of the main file list
'
'  The VB6 ListItem had a Key, a Tag and a Checked flag that MP3GainGUI used
'  as working state while processing. In .NET:
'     Key      -> ListViewItem.Name      (the 8.3 short path of the file)
'     Tag      -> StatusTag              ("U", "Y", "N", "X", "C", "F" or "")
'     Checked  -> Marked                 (the list shows no check boxes)
'
Option Explicit On

Imports System
Imports System.Collections
Imports System.Globalization
Imports System.Windows.Forms

Public Class Mp3ListItem
    Inherits ListViewItem

    ''' <summary>VB6 ListItem.Tag - processing state of the item.</summary>
    Public StatusTag As String = ""

    ''' <summary>VB6 ListItem.Checked - "this item takes part in the current operation".</summary>
    Public Marked As Boolean

    ''' <summary>Progress (0-100) of the work on this file, drawn in the "Progress" column; -1 = not being processed.</summary>
    Public Progress As Integer = -1

    ''' <summary>
    ''' "#": number given to the file when it entered the list (1, 2, 3...). It stays with
    ''' the file whatever the list is sorted by; sorting by "#" puts the files back in that order.
    ''' </summary>
    Public ListNumber As Integer

    ''' <summary>
    ''' The file is a video (video extension, or a video track inside): by a conversion its audio
    ''' is extracted to a new file, added to the list; the video itself is never changed, renamed or removed.
    ''' </summary>
    Public IsVideo As Boolean

    ''' <summary>
    ''' The file is the audio just extracted from a video by this conversion: it is converted
    ''' where it is (even with a "New folder": it is already there), and deleted (not sent to
    ''' the Recycle Bin) when the converted file gets another name.
    ''' </summary>
    Public ExtractedFromVideo As Boolean

    Public Sub New(text As String)
        MyBase.New(text)
        Me.UseItemStyleForSubItems = False
    End Sub

End Class

''' <summary>Sorts the main list by one column, as text or as numbers.</summary>
Public Class Mp3ListComparer
    Implements IComparer

    Private ReadOnly mColumn As Integer
    Private ReadOnly mDescending As Boolean
    Private ReadOnly mNumeric As Boolean
    Private ReadOnly mKeyOf As Func(Of ListViewItem, Double)

    Public Sub New(column As Integer, descending As Boolean, numeric As Boolean)
        mColumn = column
        mDescending = descending
        mNumeric = numeric
    End Sub

    ''' <summary>Sorts by a number of each row that is not its text (position added, progress).</summary>
    Public Sub New(keyOf As Func(Of ListViewItem, Double), descending As Boolean)
        mKeyOf = keyOf
        mDescending = descending
    End Sub

    Private Function CellText(o As Object) As String
        Dim it As ListViewItem = DirectCast(o, ListViewItem)
        If mColumn < it.SubItems.Count Then Return it.SubItems(mColumn).Text
        Return ""
    End Function

    ''' <summary>blank cells first, then numbers, then other text ("???", "Y")</summary>
    Private Shared Function Rank(s As String, ByRef value As Double) As Integer
        If String.IsNullOrWhiteSpace(s) Then Return 0
        If Double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, value) Then Return 1
        ' "192 kbps", "44.100 Hz": the number in front of the unit
        Dim intSpace As Integer = s.Trim().IndexOf(" "c)
        If intSpace > 0 AndAlso Double.TryParse(s.Trim().Substring(0, intSpace), NumberStyles.Float Or NumberStyles.AllowThousands, CultureInfo.CurrentCulture, value) Then Return 1
        Return 2
    End Function

    Public Function Compare(x As Object, y As Object) As Integer Implements IComparer.Compare
        If mKeyOf IsNot Nothing Then
            Dim rk As Integer = mKeyOf(DirectCast(x, ListViewItem)).CompareTo(mKeyOf(DirectCast(y, ListViewItem)))
            Return If(mDescending, -rk, rk)
        End If

        Dim a As String = CellText(x)
        Dim b As String = CellText(y)
        Dim r As Integer

        If mNumeric Then
            Dim dblA As Double, dblB As Double
            Dim ra As Integer = Rank(a, dblA)
            Dim rb As Integer = Rank(b, dblB)
            If ra <> rb Then
                r = ra.CompareTo(rb)
            ElseIf ra = 1 Then
                r = dblA.CompareTo(dblB)
            Else
                r = String.Compare(a, b, StringComparison.CurrentCultureIgnoreCase)
            End If
        Else
            r = String.Compare(a, b, StringComparison.CurrentCultureIgnoreCase)
        End If

        Return If(mDescending, -r, r)
    End Function

End Class
